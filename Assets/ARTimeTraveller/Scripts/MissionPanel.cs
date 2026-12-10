using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The panel at the top of the screen during a level: the level title, instructions,
/// a progress bar ("STONES PLACED 2 / 5"), a status line and the Reset / Put Down buttons.
/// Also shows the level banner that fades in when a level starts.
/// Created by RepairMissionController.
/// </summary>
public class MissionPanel : MonoBehaviour
{
    public event System.Action ResetPressed;
    public event System.Action PutDownPressed;

    private RectTransform canvasRect;
    private RectTransform panelRect;
    private Image eraStripe;
    private RectTransform progressFill;
    private TMP_Text titleText, detailText, progressText, statusText;
    private Button putDownButton;
    private CanvasGroup banner;
    private TMP_Text bannerText;

    public static MissionPanel Create(Transform canvasRoot)
    {
        GameObject holder = new GameObject("Mission Panel", typeof(RectTransform));
        holder.transform.SetParent(canvasRoot, false);
        RectTransform holderRect = (RectTransform)holder.transform;
        holderRect.anchorMin = Vector2.zero;
        holderRect.anchorMax = Vector2.one;
        holderRect.offsetMin = Vector2.zero;
        holderRect.offsetMax = Vector2.zero;

        MissionPanel panel = holder.AddComponent<MissionPanel>();
        panel.canvasRect = (RectTransform)canvasRoot;
        panel.BuildPanel();
        panel.BuildBanner();
        panel.Show(false);
        return panel;
    }

    public bool IsShowing
    {
        get { return panelRect.gameObject.activeSelf; }
    }

    public void Show(bool show)
    {
        if (panelRect.gameObject.activeSelf != show) panelRect.gameObject.SetActive(show);
    }

    public void SetDetail(string text) { detailText.text = text; }
    public void SetStatus(string text) { statusText.text = text; }
    public void SetPutDownVisible(bool visible)
    {
        if (putDownButton.gameObject.activeSelf != visible) putDownButton.gameObject.SetActive(visible);
    }

    /// <summary>Fills in the panel for the start of a level.</summary>
    public void ShowLevelStart(RepairableStructure structure, int levelCount)
    {
        LandmarkInfo info = LandmarkLibrary.ForLevel(structure.levelIndex);
        titleText.text = "LEVEL " + structure.levelIndex + " OF " + levelCount + "  •  " + structure.levelTitle;
        detailText.text = "Five stones are buried around the room. Follow the arrow and light beams, then tap a stone to dig it up.";
        statusText.text = "Look around for the light beams";
        eraStripe.color = info.Accent;
        ShowProgress(structure);
    }

    /// <summary>Updates the "STONES PLACED" text and the progress bar.</summary>
    public void ShowProgress(RepairableStructure structure)
    {
        progressText.text = "STONES PLACED  " + structure.RepairsDone + " / " + structure.TotalRepairs;
        float fraction = 0f;
        if (structure.TotalRepairs > 0) fraction = (float)structure.RepairsDone / structure.TotalRepairs;
        progressFill.anchorMax = new Vector2(fraction, 1f);
    }

    /// <summary>Keeps the status line up to date: distance to the nearest stone, or to the gap while carrying.</summary>
    public void UpdateStatus(RepairableStructure structure, PieceCarrier carrier, PieceFinder finder)
    {
        SetPutDownVisible(structure != null && carrier.IsCarrying);
        if (structure == null || structure.IsComplete || structure.IsFitting) return;

        if (carrier.ActiveMessage != null)
        {
            statusText.text = carrier.ActiveMessage; // for example "Walk closer to dig it up"
        }
        else if (carrier.IsCarrying)
        {
            float centimetres = structure.DistanceToGap(carrier.CarriedIndex) * 100f;
            if (centimetres < 35f) statusText.text = "Almost there! Line it up with the gap";
            else statusText.text = "Carry it to the pulsing gap: " + Mathf.RoundToInt(centimetres) + " cm";
        }
        else if (finder.NearestStoneDistance >= 0f)
        {
            float metres = finder.NearestStoneDistance;
            if (metres <= carrier.reachDistance) statusText.text = "Stone in reach - tap it to dig it up";
            else statusText.text = "Nearest stone: " + metres.ToString("0.0") + " m";
        }
    }

    /// <summary>Shows the level name in a banner that fades in, stays for a moment, then fades out.</summary>
    public void ShowBanner(int level, int levelCount, LandmarkInfo info)
    {
        bannerText.text = "LEVEL " + level + " OF " + levelCount + "\n<size=150%>" + info.Name.ToUpper() + "</size>\n<size=80%>" + info.Era + "</size>";
        StopAllCoroutines();
        StartCoroutine(PlayBanner());
    }

    public void HideBanner()
    {
        StopAllCoroutines();
        banner.gameObject.SetActive(false);
    }

    private IEnumerator PlayBanner()
    {
        banner.gameObject.SetActive(true);
        float time = 0f;
        while (time < 3f)
        {
            time += Time.unscaledDeltaTime;
            if (time < 0.3f) banner.alpha = time / 0.3f;          // fade in
            else if (time > 2.4f) banner.alpha = (3f - time) / 0.6f; // fade out
            else banner.alpha = 1f;
            yield return null;
        }
        banner.gameObject.SetActive(false);
    }

    private void Update()
    {
        // Keep the panel and banner inside the screen in both portrait and landscape.
        float screenWidth = canvasRect.rect.width;
        panelRect.sizeDelta = new Vector2(Mathf.Min(screenWidth - 24f, 960f), panelRect.sizeDelta.y);
        RectTransform bannerRect = (RectTransform)banner.transform;
        bannerRect.sizeDelta = new Vector2(Mathf.Min(screenWidth - 32f, 640f), bannerRect.sizeDelta.y);
    }

    private void BuildPanel()
    {
        Image panelImage = UiFactory.CreateImage(transform, "Repair Mission Panel", TimeTravellerPalette.Panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        panelImage.raycastTarget = true; // taps on the panel must not put down a carried stone
        panelRect = panelImage.rectTransform;
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.sizeDelta = new Vector2(960f, 240f);
        panelRect.anchoredPosition = new Vector2(0f, -18f);

        eraStripe = UiFactory.CreateImage(panelRect, "Era Colour Stripe", TimeTravellerPalette.Turquoise, new Vector2(0f, 0f), new Vector2(0.012f, 1f));
        titleText = UiFactory.CreateText(panelRect, "Mission Title", "", new Vector2(0.05f, 0.73f), new Vector2(0.95f, 0.96f), 30f, TextAlignmentOptions.MidlineLeft);
        detailText = UiFactory.CreateText(panelRect, "Mission Instructions", "", new Vector2(0.05f, 0.43f), new Vector2(0.95f, 0.73f), 23f, TextAlignmentOptions.MidlineLeft);
        progressText = UiFactory.CreateText(panelRect, "Repair Progress", "", new Vector2(0.05f, 0.22f), new Vector2(0.32f, 0.43f), 20f, TextAlignmentOptions.MidlineLeft);

        Image progressTrack = UiFactory.CreateImage(panelRect, "Progress Bar", new Color32(255, 255, 255, 45), new Vector2(0.33f, 0.29f), new Vector2(0.50f, 0.36f));
        progressFill = UiFactory.CreateImage(progressTrack.rectTransform, "Progress Fill", TimeTravellerPalette.RepairGold, Vector2.zero, new Vector2(0f, 1f)).rectTransform;

        Button resetButton = UiFactory.CreateButton(panelRect, "Reset Pieces", "Reset", new Vector2(0.03f, 0.04f), new Vector2(0.23f, 0.22f), TimeTravellerPalette.CutStone);
        resetButton.onClick.AddListener(OnResetClicked);
        putDownButton = UiFactory.CreateButton(panelRect, "Put Down Stone", "Put Down", new Vector2(0.25f, 0.04f), new Vector2(0.45f, 0.22f), TimeTravellerPalette.Turquoise);
        putDownButton.onClick.AddListener(OnPutDownClicked);
        putDownButton.gameObject.SetActive(false);

        statusText = UiFactory.CreateText(panelRect, "Repair Status", "", new Vector2(0.47f, 0.04f), new Vector2(0.98f, 0.22f), 18f, TextAlignmentOptions.MidlineRight);
        statusText.color = TimeTravellerPalette.RepairGold;
    }

    private void BuildBanner()
    {
        Image bannerImage = UiFactory.CreateImage(transform, "Level Intro Banner", new Color32(41, 35, 29, 200), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        RectTransform bannerRect = bannerImage.rectTransform;
        bannerRect.pivot = new Vector2(0.5f, 1f);
        bannerRect.sizeDelta = new Vector2(640f, 150f);
        bannerRect.anchoredPosition = new Vector2(0f, -280f); // just below the mission panel
        banner = bannerImage.gameObject.AddComponent<CanvasGroup>();
        banner.blocksRaycasts = false; // never blocks touches on the AR scene
        banner.interactable = false;
        bannerText = UiFactory.CreateText(bannerRect, "Level Intro Text", "", new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), 22f, TextAlignmentOptions.Center);
        bannerText.color = TimeTravellerPalette.Text;
        banner.gameObject.SetActive(false);
    }

    private void OnResetClicked()
    {
        if (ResetPressed != null) ResetPressed();
    }

    private void OnPutDownClicked()
    {
        if (PutDownPressed != null) PutDownPressed();
    }
}
