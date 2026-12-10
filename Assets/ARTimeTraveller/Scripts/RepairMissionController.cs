using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Interaction.Toolkit.Samples.ARStarterAssets;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

/// <summary>
/// The main script of the game. Attach it to the UI object (the template's Canvas) and fill in Level Prefabs.
/// It creates all the other screens and helpers, and runs each level:
///  1. scan the room (RoomScanner),
///  2. tap the floor to place the landmark (the template's Object Spawner),
///  3. walk through a time portal (TimeTravel),
///  4. find, carry and fit the five buried stones (PieceScatterer, PieceFinder, PieceCarrier, RepairableStructure),
///  5. watch the restoration (RestorationReveal) and read the history card (CompletionCard).
/// </summary>
public class RepairMissionController : MonoBehaviour
{
    [Tooltip("The landmarks in level order: RepairableTemple, RepairableObelisk, RepairableRomanGate.")]
    public GameObject[] levelPrefabs;

    // From the AR template's scene
    private ObjectSpawner objectSpawner;
    private ARInteractorSpawnTrigger spawnTrigger;
    private ARPlaneManager planeManager;

    // Our screens and helpers (all created in Awake)
    private ARTemplateCleanup templateCleanup;
    private TitleScreen titleScreen;
    private JourneyMap journeyMap;
    private GameMenu gameMenu;
    private MissionPanel missionPanel;
    private CompletionCard completionCard;
    private RoomScanner roomScanner;
    private PieceCarrier pieceCarrier;
    private PieceFinder pieceFinder;
    private TimeTravel timeTravel;

    // Sounds
    private AudioSource audioSource;
    private AudioClip snapSound, revealSound, pickupSound;

    // The level being played
    private RepairableStructure activeStructure;
    private int chosenLevel = 1;
    private bool missionStarted;

    private void Awake()
    {
        objectSpawner = FindAnyObjectByType<ObjectSpawner>();
        spawnTrigger = FindAnyObjectByType<ARInteractorSpawnTrigger>();
        spawnTrigger.enabled = false; // no tapping to place until the room is scanned
        planeManager = FindAnyObjectByType<ARPlaneManager>();
        templateCleanup = gameObject.AddComponent<ARTemplateCleanup>();

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        snapSound = GameSounds.CreateSnapSound();
        revealSound = GameSounds.CreateRevealSound();
        pickupSound = GameSounds.CreatePickupSound();

        // The order matters: screens created later are drawn on top.
        missionPanel = MissionPanel.Create(transform);
        missionPanel.ResetPressed += ResetRepairs;
        completionCard = CompletionCard.Create(transform);

        pieceCarrier = gameObject.AddComponent<PieceCarrier>();
        pieceCarrier.PiecePickedUp += OnPiecePickedUp;
        missionPanel.PutDownPressed += pieceCarrier.PutDown;
        roomScanner = RoomScanner.Create(transform);
        roomScanner.ScanFinished += OnScanFinished;
        pieceFinder = PieceFinder.Create(transform, pieceCarrier, audioSource);
        timeTravel = TimeTravel.Create(transform, audioSource);
        timeTravel.LandmarkArrived += StartLevel;

        gameMenu = GameMenu.Create(transform);
        gameMenu.RestartPressed += ResetRepairs;
        gameMenu.JourneyMapPressed += ReturnToJourneyMap;
        journeyMap = JourneyMap.Create(transform);
        journeyMap.LevelChosen += OnLevelChosen;
        journeyMap.BackPressed += OnJourneyMapBack;
        titleScreen = TitleScreen.Create(transform);
        titleScreen.PlayPressed += OnPlayPressed;
    }

    private void OnEnable()
    {
        objectSpawner.objectSpawned += OnObjectSpawned;
    }

    private void OnDisable()
    {
        objectSpawner.objectSpawned -= OnObjectSpawned;
    }

    private void Update()
    {
        // The mission panel shows during a level, but not while travelling or while the history card is up.
        bool inLevel = activeStructure != null && !timeTravel.IsTravelling;
        missionPanel.Show(inLevel && !completionCard.IsShowing);

        // The menu button shows during the game, but not on top of the title screen, map or history card.
        bool menusShowing = titleScreen.IsShowing || journeyMap.IsShowing || completionCard.IsShowing;
        gameMenu.SetButtonVisible(missionStarted && !menusShowing);

        missionPanel.UpdateStatus(activeStructure, pieceCarrier, pieceFinder);
    }

    // ---------- Menus ----------

    private void OnPlayPressed()
    {
        titleScreen.Hide();
        journeyMap.Show();
    }

    private void OnJourneyMapBack()
    {
        journeyMap.Hide();
        titleScreen.Show();
    }

    /// <summary>The player picked a landmark on the journey map: start scanning the room.</summary>
    private void OnLevelChosen(int level)
    {
        chosenLevel = level;
        journeyMap.Hide();
        missionStarted = true;
        templateCleanup.HideTemplateMenus();
        roomScanner.BeginScan();
    }

    /// <summary>Menu > Journey Map: leave the current landmark behind and go back to the level select.</summary>
    private void ReturnToJourneyMap()
    {
        timeTravel.Cancel();
        if (activeStructure != null)
        {
            activeStructure.PieceSnapped -= OnPieceSnapped;
            Destroy(activeStructure.gameObject);
        }
        activeStructure = null;
        missionStarted = false;

        pieceCarrier.Structure = null;
        pieceFinder.SetStructure(null, Color.white);
        completionCard.Hide();
        roomScanner.Hide();
        missionPanel.HideBanner();
        spawnTrigger.enabled = false;
        journeyMap.Show();
    }

    // ---------- Placing the landmark ----------

    /// <summary>Enough floor has been found: the player may now tap the floor to place the landmark.</summary>
    private void OnScanFinished()
    {
        spawnTrigger.enabled = true;
    }

    /// <summary>The template's Object Spawner placed an object where the player tapped.</summary>
    private void OnObjectSpawned(GameObject spawnedObject)
    {
        RepairableStructure structure = spawnedObject.GetComponent<RepairableStructure>();
        if (structure == null) return;
        spawnTrigger.enabled = false;
        roomScanner.Hide();

        // The spawner always places level 1. If the player chose another level on the map, swap it.
        if (structure.levelIndex != chosenLevel)
        {
            GameObject chosen = Instantiate(levelPrefabs[chosenLevel - 1], spawnedObject.transform.position, spawnedObject.transform.rotation);
            Destroy(spawnedObject);
            structure = chosen.GetComponent<RepairableStructure>();
        }
        completionCard.Hide();
        timeTravel.Travel(structure, activeStructure); // the ruins wait on the other side of a time portal
    }

    // ---------- Playing a level ----------

    /// <summary>The landmark has appeared after the portal: bury its stones and start the level.</summary>
    private void StartLevel(RepairableStructure structure)
    {
        if (activeStructure != null) activeStructure.PieceSnapped -= OnPieceSnapped;
        activeStructure = structure;
        activeStructure.PieceSnapped += OnPieceSnapped;
        activeStructure.ResetRepairs();
        PieceScatterer.Scatter(activeStructure, planeManager); // bury the stones around the room

        // Every landmark gets a reveal component for the restoration animation.
        // (Set up after burying, so it also clears away the dirt mounds at the end.)
        RestorationReveal reveal = activeStructure.gameObject.AddComponent<RestorationReveal>();
        reveal.Setup(activeStructure);

        LandmarkInfo info = LandmarkLibrary.ForLevel(activeStructure.levelIndex);
        pieceCarrier.Structure = activeStructure;
        pieceFinder.SetStructure(activeStructure, info.Accent);
        missionPanel.ShowLevelStart(activeStructure, levelPrefabs.Length);
        missionPanel.ShowBanner(activeStructure.levelIndex, levelPrefabs.Length, info);
    }

    private void OnPiecePickedUp(int index)
    {
        audioSource.PlayOneShot(pickupSound);
        missionPanel.SetDetail("You dug up " + activeStructure.PieceName(index) + "! Carry it to the pulsing gap. Raise or lower your phone to change its height.");
    }

    /// <summary>A stone was fitted into its gap.</summary>
    private void OnPieceSnapped(int repairedCount)
    {
        missionPanel.ShowProgress(activeStructure);
        audioSource.PlayOneShot(snapSound);

        if (!activeStructure.IsComplete)
        {
            Haptics.StoneFitted();
            int left = activeStructure.StonesLeft;
            string stones = " stones";
            if (left == 1) stones = " stone";
            missionPanel.SetDetail("Perfect fit! " + left + stones + " still buried. Follow the arrow to the next light beam.");
            return;
        }

        // That was the last stone: play the restoration.
        Haptics.LandmarkRestored();
        LandmarkInfo info = LandmarkLibrary.ForLevel(activeStructure.levelIndex);
        missionPanel.SetDetail("All five stones are in place. Watch the " + info.Name + " return to its former glory!");
        missionPanel.SetStatus("Restoring...");
        missionPanel.SetPutDownVisible(false);
        audioSource.PlayOneShot(revealSound);
        activeStructure.GetComponent<RestorationReveal>().Play(info, ShowCompletionCard);
    }

    /// <summary>After the restoration: save progress and show the history card.</summary>
    private void ShowCompletionCard()
    {
        LandmarkInfo info = LandmarkLibrary.ForLevel(activeStructure.levelIndex);
        JourneyProgress.MarkRestored(activeStructure.levelIndex); // unlocks the next stop on the journey map
        bool isFinalLevel = activeStructure.levelIndex >= levelPrefabs.Length;
        missionPanel.SetStatus("Level complete");

        string label = "RESTORED  •  " + info.Era;
        if (isFinalLevel)
        {
            missionPanel.SetDetail(info.Name + " restored! This was the final landmark.");
            completionCard.Show(label, info.Name, "DID YOU KNOW?", info.Fact, info.Accent,
                "Replay", ResetRepairs, "Complete Journey", ShowJourneyComplete);
        }
        else
        {
            missionPanel.SetDetail(info.Name + " restored! Your next site is waiting.");
            completionCard.Show(label, info.Name, "DID YOU KNOW?", info.Fact, info.Accent,
                "Replay", ResetRepairs, "Next Level", AdvanceLevel);
        }
    }

    /// <summary>The final card after the last landmark is restored.</summary>
    private void ShowJourneyComplete()
    {
        audioSource.PlayOneShot(revealSound);
        int totalStones = levelPrefabs.Length * activeStructure.TotalRepairs;
        string summary = "You rebuilt the Ancient Egyptian Temple, the Desert Obelisk and the Roman Archway. "
                       + totalStones + " stones placed across more than 1,500 years of history.";
        completionCard.Show("JOURNEY COMPLETE  •  ALL " + levelPrefabs.Length + " LANDMARKS RESTORED", "Master Time Traveller",
            "YOUR JOURNEY", summary, TimeTravellerPalette.RepairGold,
            "Replay Level", ResetRepairs, "Play Again", AdvanceLevel);
        missionPanel.SetDetail("Every landmark is restored. Thank you for travelling through time!");
        missionPanel.SetStatus("All levels complete");
    }

    /// <summary>Next Level button: open a portal to the next landmark, on the same spot as this one.</summary>
    private void AdvanceLevel()
    {
        if (activeStructure == null || timeTravel.IsTravelling) return;
        int nextIndex = activeStructure.levelIndex; // level numbers start at 1, the list starts at 0
        if (nextIndex >= levelPrefabs.Length) nextIndex = 0; // after the last level, start again at level 1

        Transform here = activeStructure.transform;
        GameObject next = Instantiate(levelPrefabs[nextIndex], here.position, here.rotation);
        completionCard.Hide();
        timeTravel.Travel(next.GetComponent<RepairableStructure>(), activeStructure); // the restored landmark stays until the player steps through
    }

    /// <summary>Reset and Replay buttons: put the stones back and undo the restoration, in the same place.</summary>
    private void ResetRepairs()
    {
        if (activeStructure == null) return;
        activeStructure.GetComponent<RestorationReveal>().ResetReveal();
        activeStructure.ResetRepairs();
        completionCard.Hide();
        missionPanel.ShowLevelStart(activeStructure, levelPrefabs.Length);
    }
}
