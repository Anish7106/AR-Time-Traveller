using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Interaction.Toolkit.Samples.ARStarterAssets;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR.Templates.AR;

/// <summary>
/// Runs the repair mission:
///  1. scan the room (RoomScanner), 2. place the ruins, 3. bury the stones around the room (PieceScatterer),
///  4. find and carry the stones into their gaps (PieceFinder + PieceCarrier),
///  5. play the restoration reveal and completion card, then move to the next level.
/// </summary>
public class RepairMissionController : MonoBehaviour
{
    public GameObject[] levelPrefabs = System.Array.Empty<GameObject>();

    private ObjectSpawner objectSpawner;
    private ARInteractorSpawnTrigger spawnTrigger;
    private RepairableStructure activeStructure;
    private RestorationReveal activeReveal;
    private bool hasPlacedStructure;
    private ARPlaneManager planeManager;

    // Excavation helpers
    private RoomScanner roomScanner;
    private PieceCarrier pieceCarrier;
    private PieceFinder pieceFinder;

    // Time travel
    private PastWorld pastWorld;
    private PortalTransition portalTransition;
    private TimePortal activePortal;
    private bool isTravelling;
    private AudioClip portalOpenSound, portalEnterSound;
    private RepairableStructure travellingTo; // the hidden landmark waiting behind the portal

    // Menus
    private TitleScreen titleScreen;
    private JourneyMap journeyMap;
    private GameMenu gameMenu;
    private int chosenLevel = 1;
    private bool missionStarted;

    // Mission panel (top of the screen)
    private GameObject missionPanel;
    private RectTransform missionPanelRect;
    private Image eraStripe;
    private RectTransform progressFill;
    private TMP_Text titleText, detailText, progressText, statusText;
    private Button resetButton, putDownButton;

    // Extra presentation
    private CompletionCard completionCard;
    private CanvasGroup levelBanner;
    private TMP_Text levelBannerText;
    private AudioSource audioSource;
    private AudioClip snapSound, revealSound, pickupSound;

    private int LevelCount => levelPrefabs != null && levelPrefabs.Length > 0 ? levelPrefabs.Length : 3;

    private void Awake()
    {
        BuildMissionPanel();
        BuildLevelBanner();
        if (GetComponent<Canvas>() != null) completionCard = CompletionCard.Create(transform);
        if (missionPanel != null) missionPanel.SetActive(false);

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // plain 2D sound, same volume wherever the phone is
        snapSound = GameSounds.CreateSnapSound();
        revealSound = GameSounds.CreateRevealSound();
        pickupSound = GameSounds.CreatePickupSound();

        // Excavation helpers: room scan, carrying stones, and finding stones.
        pieceCarrier = gameObject.AddComponent<PieceCarrier>();
        pieceCarrier.PiecePickedUp += OnPiecePickedUp;
        if (GetComponent<Canvas>() != null)
        {
            roomScanner = RoomScanner.Create(transform);
            roomScanner.ScanFinished += OnScanFinished;
            pieceFinder = PieceFinder.Create(transform, pieceCarrier, audioSource);
            portalTransition = PortalTransition.Create(transform);

            // Menus: title screen -> journey map -> game, plus the in-game menu button.
            gameMenu = GameMenu.Create(transform);
            gameMenu.RestartPressed += ResetRepairs;
            gameMenu.JourneyMapPressed += ReturnToJourneyMap;
            journeyMap = JourneyMap.Create(transform);
            journeyMap.LevelChosen += OnLevelChosen;
            journeyMap.BackPressed += () => { journeyMap.Hide(); titleScreen.Show(); };
            titleScreen = TitleScreen.Create(transform);
            titleScreen.PlayPressed += () => { titleScreen.Hide(); journeyMap.Show(); };
        }
        planeManager = FindAnyObjectByType<ARPlaneManager>();

        // Time travel: era scenery and portal sounds.
        pastWorld = PastWorld.Create();
        portalOpenSound = GameSounds.CreatePortalOpenSound();
        portalEnterSound = GameSounds.CreatePortalEnterSound();

        objectSpawner = FindAnyObjectByType<ObjectSpawner>();
        spawnTrigger = FindAnyObjectByType<ARInteractorSpawnTrigger>();
        if (spawnTrigger != null) spawnTrigger.enabled = false;
        // Our own title screen replaces the AR template's greeting card.
        Transform templateGreeting = transform.Find("Greeting Prompt");
        if (templateGreeting != null && titleScreen != null) templateGreeting.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (objectSpawner == null) objectSpawner = FindAnyObjectByType<ObjectSpawner>();
        if (objectSpawner != null) objectSpawner.objectSpawned += OnObjectSpawned;
        if (planeManager == null) planeManager = FindAnyObjectByType<ARPlaneManager>();
        if (planeManager != null) planeManager.trackablesChanged.AddListener(OnPlanesChanged);
    }

    private void OnDisable()
    {
        if (objectSpawner != null) objectSpawner.objectSpawned -= OnObjectSpawned;
        if (planeManager != null) planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);
    }

    /// <summary>
    /// ARCore finds floor surfaces ("planes") and normally draws them as dotted patches.
    /// The game still uses the planes (for scanning and burying stones), but they are kept invisible.
    /// </summary>
    private void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> changes)
    {
        foreach (ARPlane plane in changes.added) HidePlaneDots(plane);
    }

    private static void HidePlaneDots(ARPlane plane)
    {
        ARPlaneMeshVisualizer visualizer = plane.GetComponent<ARPlaneMeshVisualizer>();
        if (visualizer != null) visualizer.enabled = false; // stops it switching the dots back on
        foreach (Renderer dots in plane.GetComponentsInChildren<Renderer>()) dots.enabled = false;
    }

    private void Start()
    {
        HideTemplateMenus();
        if (planeManager != null)
            foreach (ARPlane plane in planeManager.trackables) HidePlaneDots(plane);
    }

    /// <summary>The AR template has its own buttons (create, delete, options) and tutorial cards. This game has its own menus instead.</summary>
    private void HideTemplateMenus()
    {
        ARTemplateMenuManager menu = FindAnyObjectByType<ARTemplateMenuManager>();
        if (menu != null)
        {
            menu.enabled = false; // stops it switching its Create button back on every frame
            menu.createButton.gameObject.SetActive(false);
            menu.deleteButton.gameObject.SetActive(false);
            menu.objectMenu.SetActive(false);
            menu.modalMenu.SetActive(false);
        }
        Transform optionsButton = transform.Find("Options Button");
        if (optionsButton != null) optionsButton.gameObject.SetActive(false);

        GoalManager coaching = FindAnyObjectByType<GoalManager>();
        if (coaching == null) return;
        coaching.StopAllCoroutines();
        coaching.enabled = false;
        foreach (GoalManager.Step step in coaching.stepList)
            if (step.stepObject != null) step.stepObject.SetActive(false);
    }

    private void Update()
    {
        // The mission panel hides while the completion card is up, so the screen stays clear for the landmark.
        bool showPanel = hasPlacedStructure && !isTravelling && (completionCard == null || !completionCard.IsShowing);
        if (missionPanel != null && missionPanel.activeSelf != showPanel) missionPanel.SetActive(showPanel);
        if (hasPlacedStructure && activeStructure == null)
        {
            hasPlacedStructure = false;
            if (missionPanel != null) missionPanel.SetActive(false);
            if (completionCard != null) completionCard.Hide();
        }

        // The menu button shows during the game, but not on top of the title screen, map or restoration card.
        if (gameMenu != null)
        {
            bool menusShowing = titleScreen.IsShowing || journeyMap.IsShowing;
            bool cardShowing = completionCard != null && completionCard.IsShowing;
            gameMenu.SetButtonVisible(missionStarted && !menusShowing && !cardShowing);
        }

        FitPanelsToScreen();
        UpdatePlacementGuide();
    }

    /// <summary>The player picked a landmark on the journey map.</summary>
    private void OnLevelChosen(int level)
    {
        chosenLevel = level;
        journeyMap.Hide();
        BeginMission();
    }

    /// <summary>Start scanning the room. The ruins can be placed once the scan is done.</summary>
    private void BeginMission()
    {
        missionStarted = true;
        HideTemplateMenus();
        if (roomScanner != null) roomScanner.BeginScan();
        else OnScanFinished();
    }

    /// <summary>Menu > Journey Map: leave the current landmark behind and go back to the level select.</summary>
    private void ReturnToJourneyMap()
    {
        StopAllCoroutines();
        isTravelling = false;
        if (activePortal != null) Destroy(activePortal.gameObject);
        activePortal = null;
        if (travellingTo != null && travellingTo != activeStructure) Destroy(travellingTo.gameObject);
        travellingTo = null;
        if (activeStructure != null)
        {
            activeStructure.PieceSnapped -= OnPieceSnapped;
            Destroy(activeStructure.gameObject);
        }
        activeStructure = null;
        activeReveal = null;
        hasPlacedStructure = false;
        missionStarted = false;

        pieceCarrier.Structure = null;
        if (pieceFinder != null) pieceFinder.SetStructure(null, Color.white);
        pastWorld.Clear();
        if (portalTransition != null) { portalTransition.HidePrompt(); portalTransition.ClearEraTint(); }
        if (completionCard != null) completionCard.Hide();
        if (roomScanner != null) roomScanner.Hide();
        if (spawnTrigger != null) spawnTrigger.enabled = false;
        if (levelBanner != null) levelBanner.gameObject.SetActive(false);
        journeyMap.Show();
    }

    private void OnScanFinished()
    {
        if (spawnTrigger != null) spawnTrigger.enabled = true;
    }

    private void OnObjectSpawned(GameObject spawnedObject)
    {
        RepairableStructure structure = spawnedObject.GetComponentInChildren<RepairableStructure>(true);
        if (structure == null) return;
        if (spawnTrigger != null) spawnTrigger.enabled = false;
        if (roomScanner != null) roomScanner.Hide();

        // The AR template always places level 1. If the player chose another level on the map, swap it.
        if (structure.levelIndex != chosenLevel && levelPrefabs != null && chosenLevel <= levelPrefabs.Length)
        {
            GameObject chosen = Instantiate(levelPrefabs[chosenLevel - 1], spawnedObject.transform.position, spawnedObject.transform.rotation);
            Destroy(spawnedObject);
            structure = chosen.GetComponent<RepairableStructure>();
        }
        StartTimeTravel(structure); // the ruins wait on the other side of a time portal
    }

    // ---------- Time travel ----------

    /// <summary>
    /// Hides the next landmark and opens a portal between the player and it.
    /// The landmark appears once the player walks through (or taps Enter Portal).
    /// </summary>
    private void StartTimeTravel(RepairableStructure next)
    {
        isTravelling = true;
        travellingTo = next;
        if (completionCard != null) completionCard.Hide();
        next.gameObject.SetActive(false);

        // Put the portal on the line between the player and the landmark spot.
        Camera arCamera = Camera.main;
        Vector3 landmarkSpot = next.transform.position;
        Vector3 playerPosition = arCamera != null ? arCamera.transform.position : landmarkSpot + next.transform.forward * 2f;
        Vector3 toPlayer = playerPosition - landmarkSpot;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;
        Vector3 direction = distance > 0.01f ? toPlayer / distance : next.transform.forward;
        Vector3 portalSpot = landmarkSpot + direction * Mathf.Clamp(distance * 0.5f, 0.6f, 1.0f);

        LandmarkInfo info = LandmarkLibrary.ForLevel(next.levelIndex);
        Material glow = next.slotIndicators != null && next.slotIndicators.Length > 0 ? next.slotIndicators[0].sharedMaterial : next.repairedMaterial;
        activePortal = TimePortal.Open(portalSpot, playerPosition, info.Accent, next.repairedMaterial, glow);
        activePortal.Entered += () => ArriveInThePast(next);
        if (portalTransition != null) portalTransition.ShowPrompt(info, () => { if (activePortal != null) activePortal.Enter(); });
        PlaySound(portalOpenSound);
    }

    /// <summary>The player stepped through: flash, change the era, and bring in the landmark.</summary>
    private void ArriveInThePast(RepairableStructure next)
    {
        activePortal = null;
        travellingTo = null;
        LandmarkInfo info = LandmarkLibrary.ForLevel(next.levelIndex);
        PlaySound(portalEnterSound);
        if (portalTransition != null)
        {
            portalTransition.HidePrompt();
            portalTransition.Flash();
            portalTransition.SetEraTint(info.EraTint);
        }

        // The landmark from the previous era is left behind.
        if (activeStructure != null && activeStructure != next)
        {
            activeStructure.PieceSnapped -= OnPieceSnapped;
            Destroy(activeStructure.gameObject);
            activeStructure = null;
            activeReveal = null;
        }

        next.gameObject.SetActive(true);
        pastWorld.Show(info, next.transform, next.repairedMaterial);
        StartCoroutine(MaterializeLandmark(next));
    }

    /// <summary>The landmark grows out of thin air, then the level starts.</summary>
    private IEnumerator MaterializeLandmark(RepairableStructure next)
    {
        Transform landmark = next.transform;
        Vector3 normalScale = landmark.localScale;
        float time = 0f;
        while (time < 0.8f)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / 0.8f);
            float overshoot = 1f + 2.70158f * Mathf.Pow(t - 1f, 3f) + 1.70158f * Mathf.Pow(t - 1f, 2f); // "ease out back"
            landmark.localScale = normalScale * Mathf.Max(0.01f, overshoot);
            yield return null;
        }
        landmark.localScale = normalScale;
        isTravelling = false;
        AttachStructure(next, true);
    }

    private void AttachStructure(RepairableStructure structure, bool reset)
    {
        if (activeStructure != null) activeStructure.PieceSnapped -= OnPieceSnapped;
        activeStructure = structure;
        hasPlacedStructure = true;
        if (missionPanel != null) missionPanel.SetActive(true);
        activeStructure.PieceSnapped += OnPieceSnapped;

        if (reset)
        {
            activeStructure.ResetRepairs();
            if (planeManager == null) planeManager = FindAnyObjectByType<ARPlaneManager>();
            PieceScatterer.Scatter(activeStructure, planeManager); // bury the stones around the room
        }

        // Every landmark gets a reveal component that plays the restoration animation.
        // (Set up after scattering, so it also clears away the dig mounds at the end.)
        activeReveal = activeStructure.GetComponent<RestorationReveal>();
        if (activeReveal == null) activeReveal = activeStructure.gameObject.AddComponent<RestorationReveal>();
        activeReveal.Setup(activeStructure);

        LandmarkInfo info = LandmarkLibrary.ForLevel(activeStructure.levelIndex);
        pieceCarrier.Structure = activeStructure;
        if (pieceFinder != null) pieceFinder.SetStructure(activeStructure, info.Accent);
        ShowLevelStartText();
        ShowLevelBanner();
    }

    private void ShowLevelStartText()
    {
        LandmarkInfo info = LandmarkLibrary.ForLevel(activeStructure.levelIndex);
        titleText.text = "LEVEL " + activeStructure.levelIndex + " OF " + LevelCount + "  •  " + activeStructure.levelTitle;
        detailText.text = "Five stones are buried around the room. Follow the arrow and light beams, then tap a stone to dig it up.";
        statusText.text = "Look around for the light beams";
        eraStripe.color = info.Accent;
        if (completionCard != null) completionCard.Hide();
        SetRepairControlsVisible(true);
        RefreshProgress();
    }

    private void OnPieceSnapped(int repairedCount)
    {
        RefreshProgress();
        PlaySound(snapSound);
        if (!activeStructure.IsComplete)
        {
            Haptics.StoneFitted();
            int left = activeStructure.StonesLeft;
            detailText.text = "Perfect fit! " + left + (left == 1 ? " stone" : " stones") + " still buried. Follow the arrow to the next light beam.";
            return;
        }
        Haptics.LandmarkRestored();
        StartRestorationReveal();
    }

    // ---------- Restoration reveal ----------

    private void StartRestorationReveal()
    {
        LandmarkInfo info = LandmarkLibrary.ForLevel(activeStructure.levelIndex);
        detailText.text = "All five stones are in place. Watch the " + info.Name + " return to its former glory!";
        statusText.text = "Restoring...";
        SetRepairControlsVisible(false);
        PlaySound(revealSound);
        activeReveal.Play(info, () => ShowCompletionCard(info));
    }

    private void ShowCompletionCard(LandmarkInfo info)
    {
        JourneyProgress.MarkRestored(activeStructure.levelIndex); // unlocks the next stop on the journey map
        bool isFinalLevel = activeStructure.levelIndex >= LevelCount;
        detailText.text = info.Name + " restored! " + (isFinalLevel ? "This was the final landmark." : "Your next site is waiting.");
        statusText.text = "Level complete";
        if (completionCard == null) return;

        string label = "RESTORED  •  " + info.Era;
        if (isFinalLevel)
            completionCard.Show(label, info.Name, "DID YOU KNOW?", info.Fact, info.Accent,
                "Replay", ResetRepairs, "Complete Journey", ShowJourneyComplete);
        else
            completionCard.Show(label, info.Name, "DID YOU KNOW?", info.Fact, info.Accent,
                "Replay", ResetRepairs, "Next Level", AdvanceLevel);
    }

    /// <summary>The final screen after the last landmark is restored.</summary>
    private void ShowJourneyComplete()
    {
        PlaySound(revealSound);
        int totalStones = LevelCount * activeStructure.TotalRepairs;
        string summary = "You rebuilt the Ancient Egyptian Temple, the Desert Obelisk and the Roman Archway. "
                       + totalStones + " stones placed across more than 1,500 years of history.";
        completionCard.Show("JOURNEY COMPLETE  •  ALL " + LevelCount + " LANDMARKS RESTORED", "Master Time Traveller",
            "YOUR JOURNEY", summary, TimeTravellerPalette.RepairGold,
            "Replay Level", ResetRepairs, "Play Again", AdvanceLevel);
        detailText.text = "Every landmark is restored. Thank you for travelling through time!";
        statusText.text = "All levels complete";
    }

    // ---------- Buttons ----------

    private void AdvanceLevel()
    {
        if (activeStructure == null || isTravelling || levelPrefabs == null || levelPrefabs.Length == 0) return;
        int nextIndex = activeStructure.levelIndex;
        if (nextIndex >= levelPrefabs.Length) nextIndex = 0; // after the last level, start again at level 1

        // The next landmark will appear exactly where the player placed the last one,
        // after they walk through a new time portal. The restored landmark stays until then.
        GameObject next = Instantiate(levelPrefabs[nextIndex], activeStructure.transform.position, activeStructure.transform.rotation);
        RepairableStructure nextStructure = next.GetComponent<RepairableStructure>();
        if (nextStructure != null) StartTimeTravel(nextStructure);
    }

    /// <summary>Reset button and Replay button: put the stones back and undo the reveal, in the same place.</summary>
    private void ResetRepairs()
    {
        if (activeStructure == null) return;
        if (activeReveal != null) activeReveal.ResetReveal();
        activeStructure.ResetRepairs();
        ShowLevelStartText();
    }

    private void OnPiecePickedUp(int index)
    {
        PlaySound(pickupSound);
        detailText.text = "You dug up " + activeStructure.PieceName(index) + "! Carry it to the pulsing gap. Raise or lower your phone to change its height.";
    }

    // ---------- Feedback ----------

    /// <summary>Keeps the status line up to date: distance to the nearest stone, or to the gap while carrying.</summary>
    private void UpdatePlacementGuide()
    {
        bool carrying = activeStructure != null && pieceCarrier.IsCarrying;
        if (putDownButton != null && putDownButton.gameObject.activeSelf != carrying) putDownButton.gameObject.SetActive(carrying);
        if (activeStructure == null || activeStructure.IsComplete || activeStructure.IsFitting) return;

        string message = pieceCarrier.ActiveMessage;
        if (message != null)
        {
            statusText.text = message;
        }
        else if (carrying)
        {
            float centimetres = activeStructure.DistanceToGap(pieceCarrier.CarriedIndex) * 100f;
            statusText.text = centimetres < 35f ? "Almost there! Line it up with the gap" : "Carry it to the pulsing gap: " + Mathf.RoundToInt(centimetres) + " cm";
        }
        else if (pieceFinder != null && pieceFinder.NearestStoneDistance >= 0f)
        {
            float metres = pieceFinder.NearestStoneDistance;
            statusText.text = metres <= pieceCarrier.reachDistance ? "Stone in reach - tap it to dig it up" : "Nearest stone: " + metres.ToString("0.0") + " m";
        }
    }

    private void RefreshProgress()
    {
        if (activeStructure == null) return;
        progressText.text = "STONES PLACED  " + activeStructure.RepairsDone + " / " + activeStructure.TotalRepairs;
        float fraction = activeStructure.TotalRepairs > 0 ? activeStructure.RepairsDone / (float)activeStructure.TotalRepairs : 0f;
        progressFill.anchorMax = new Vector2(fraction, 1f);
        resetButton.interactable = true;
    }

    private void SetRepairControlsVisible(bool visible)
    {
        if (!visible) putDownButton.gameObject.SetActive(false);
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    private void ShowLevelBanner()
    {
        if (levelBanner == null || activeStructure == null) return;
        LandmarkInfo info = LandmarkLibrary.ForLevel(activeStructure.levelIndex);
        levelBannerText.text = "LEVEL " + activeStructure.levelIndex + " OF " + LevelCount + "\n<size=150%>" + info.Name.ToUpper() + "</size>\n<size=80%>" + info.Era + "</size>";
        StopCoroutine(nameof(PlayLevelBanner));
        StartCoroutine(nameof(PlayLevelBanner));
    }

    /// <summary>Fades the level title in, holds it, then fades it out.</summary>
    private IEnumerator PlayLevelBanner()
    {
        levelBanner.gameObject.SetActive(true);
        float time = 0f;
        while (time < 3f)
        {
            time += Time.unscaledDeltaTime;
            levelBanner.alpha = time < 0.3f ? time / 0.3f : (time > 2.4f ? (3f - time) / 0.6f : 1f);
            yield return null;
        }
        levelBanner.gameObject.SetActive(false);
    }

    // ---------- Building the UI ----------

    /// <summary>Keeps the panels inside the screen in both portrait and landscape.</summary>
    private void FitPanelsToScreen()
    {
        if (missionPanelRect == null) return;
        float screenWidth = ((RectTransform)transform).rect.width;
        missionPanelRect.sizeDelta = new Vector2(Mathf.Min(screenWidth - 24f, 960f), missionPanelRect.sizeDelta.y);
        if (levelBanner != null)
        {
            RectTransform bannerRect = (RectTransform)levelBanner.transform;
            bannerRect.sizeDelta = new Vector2(Mathf.Min(screenWidth - 32f, 640f), bannerRect.sizeDelta.y);
        }
    }

    private void BuildMissionPanel()
    {
        if (GetComponent<Canvas>() == null) return;
        Image panelImage = UiFactory.CreateImage(transform, "Repair Mission Panel", TimeTravellerPalette.Panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        panelImage.raycastTarget = true; // taps on the panel must not put down a carried stone
        missionPanel = panelImage.gameObject;
        missionPanelRect = panelImage.rectTransform;
        missionPanelRect.pivot = new Vector2(0.5f, 1f);
        missionPanelRect.sizeDelta = new Vector2(960f, 240f);
        missionPanelRect.anchoredPosition = new Vector2(0f, -18f);

        eraStripe = UiFactory.CreateImage(missionPanelRect, "Era Colour Stripe", TimeTravellerPalette.Turquoise, new Vector2(0f, 0f), new Vector2(0.012f, 1f));
        titleText = UiFactory.CreateText(missionPanelRect, "Mission Title", "REPAIR THE ANCIENT TEMPLE", new Vector2(0.05f, 0.73f), new Vector2(0.95f, 0.96f), 30f, TextAlignmentOptions.MidlineLeft);
        detailText = UiFactory.CreateText(missionPanelRect, "Mission Instructions", "", new Vector2(0.05f, 0.43f), new Vector2(0.95f, 0.73f), 23f, TextAlignmentOptions.MidlineLeft);
        progressText = UiFactory.CreateText(missionPanelRect, "Repair Progress", "", new Vector2(0.05f, 0.22f), new Vector2(0.32f, 0.43f), 20f, TextAlignmentOptions.MidlineLeft);

        Image progressTrack = UiFactory.CreateImage(missionPanelRect, "Progress Bar", new Color32(255, 255, 255, 45), new Vector2(0.33f, 0.29f), new Vector2(0.50f, 0.36f));
        progressFill = UiFactory.CreateImage(progressTrack.rectTransform, "Progress Fill", TimeTravellerPalette.RepairGold, Vector2.zero, new Vector2(0f, 1f)).rectTransform;

        resetButton = UiFactory.CreateButton(missionPanelRect, "Reset Pieces", "Reset", new Vector2(0.03f, 0.04f), new Vector2(0.23f, 0.22f), TimeTravellerPalette.CutStone);
        resetButton.onClick.AddListener(ResetRepairs);
        putDownButton = UiFactory.CreateButton(missionPanelRect, "Put Down Stone", "Put Down", new Vector2(0.25f, 0.04f), new Vector2(0.45f, 0.22f), TimeTravellerPalette.Turquoise);
        putDownButton.onClick.AddListener(() => pieceCarrier.PutDown());
        putDownButton.gameObject.SetActive(false);
        statusText = UiFactory.CreateText(missionPanelRect, "Repair Status", "", new Vector2(0.47f, 0.04f), new Vector2(0.98f, 0.22f), 18f, TextAlignmentOptions.MidlineRight);
        statusText.color = TimeTravellerPalette.RepairGold;
    }

    private void BuildLevelBanner()
    {
        if (GetComponent<Canvas>() == null) return;
        Image bannerImage = UiFactory.CreateImage(transform, "Level Intro Banner", new Color32(41, 35, 29, 200), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        RectTransform bannerRect = bannerImage.rectTransform;
        bannerRect.pivot = new Vector2(0.5f, 1f);
        bannerRect.sizeDelta = new Vector2(640f, 150f);
        bannerRect.anchoredPosition = new Vector2(0f, -280f); // just below the mission panel
        levelBanner = bannerImage.gameObject.AddComponent<CanvasGroup>();
        levelBanner.blocksRaycasts = false; // never blocks touches on the AR scene
        levelBanner.interactable = false;
        levelBannerText = UiFactory.CreateText(bannerRect, "Level Intro Text", "", new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), 22f, TextAlignmentOptions.Center);
        levelBannerText.color = TimeTravellerPalette.Text;
        levelBanner.gameObject.SetActive(false);
    }
}
