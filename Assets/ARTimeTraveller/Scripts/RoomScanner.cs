using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Step 1 of the excavation: the player sweeps the phone across the floor until
/// enough floor has been found. A progress bar shows how much of the "dig site" is scanned.
/// The landmark can only be placed once scanning has finished.
/// </summary>
public class RoomScanner : MonoBehaviour
{
    public float targetFloorArea = 2.5f;      // square metres of floor needed for a full scan
    public float skipAfterSeconds = 12f;      // small rooms: allow continuing early after this long

    public event Action ScanFinished;
    public bool IsScanning { get; private set; }

    private ARPlaneManager planeManager;
    private float scanStartTime;
    private RectTransform panel;
    private TMP_Text titleText, bodyText, percentText;
    private RectTransform progressFill;
    private Button continueButton;

    public static RoomScanner Create(Transform canvasRoot)
    {
        RectTransform root = UiFactory.CreateRect(canvasRoot, "Room Scanner", Vector2.zero, Vector2.one);
        RoomScanner scanner = root.gameObject.AddComponent<RoomScanner>();
        scanner.BuildPanel();
        scanner.panel.gameObject.SetActive(false);
        return scanner;
    }

    public void BeginScan()
    {
        planeManager = FindAnyObjectByType<ARPlaneManager>();
        scanStartTime = Time.time;
        IsScanning = true;
        panel.gameObject.SetActive(true);
        titleText.text = "SCANNING THE DIG SITE";
        bodyText.text = "Point your phone at the floor and sweep it slowly. Walk around to scan more of the room.";
        continueButton.gameObject.SetActive(false);
    }

    public void Hide()
    {
        IsScanning = false;
        panel.gameObject.SetActive(false);
    }

    /// <summary>Adds up the size of every flat, upward-facing surface ARCore has found.</summary>
    public static float MeasureFloorArea(ARPlaneManager planes)
    {
        if (planes == null) return 0f;
        float area = 0f;
        foreach (ARPlane plane in planes.trackables)
        {
            if (plane.alignment == PlaneAlignment.HorizontalUp && plane.subsumedBy == null)
                area += plane.size.x * plane.size.y;
        }
        return area;
    }

    private void Update()
    {
        Rect screen = ((RectTransform)transform).rect;
        panel.sizeDelta = new Vector2(Mathf.Min(screen.width - 32f, 700f), panel.sizeDelta.y);
        if (!IsScanning) return;

        float area = MeasureFloorArea(planeManager);
        float progress = Mathf.Clamp01(area / targetFloorArea);
        progressFill.anchorMax = new Vector2(progress, 1f);
        percentText.text = Mathf.RoundToInt(progress * 100f) + "%   •   " + area.ToString("0.0") + " / " + targetFloorArea.ToString("0.0") + " sq m of floor";

        // In a small room the player can continue once a reasonable patch of floor is found.
        bool canSkip = Time.time - scanStartTime > skipAfterSeconds && area > 0.6f;
        continueButton.gameObject.SetActive(canSkip && progress < 1f);

        if (progress >= 1f)
            FinishScan();
    }

    private void FinishScan()
    {
        IsScanning = false;
        progressFill.anchorMax = Vector2.one;
        titleText.text = "DIG SITE READY";
        bodyText.text = "Tap the floor where the ruins should be. A time portal will open between you and that spot.";
        continueButton.gameObject.SetActive(false);
        if (ScanFinished != null) ScanFinished();
    }

    private void BuildPanel()
    {
        Image background = UiFactory.CreateImage(transform, "Scan Panel", TimeTravellerPalette.Panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        background.raycastTarget = true;
        panel = background.rectTransform;
        panel.pivot = new Vector2(0.5f, 0f);
        panel.sizeDelta = new Vector2(700f, 250f);
        panel.anchoredPosition = new Vector2(0f, 40f);

        UiFactory.CreateImage(panel, "Scan Accent", TimeTravellerPalette.Turquoise, new Vector2(0f, 0.97f), new Vector2(1f, 1f));
        titleText = UiFactory.CreateText(panel, "Scan Title", "", new Vector2(0.05f, 0.74f), new Vector2(0.95f, 0.94f), 28f, TextAlignmentOptions.MidlineLeft);
        titleText.color = TimeTravellerPalette.RepairGold;
        bodyText = UiFactory.CreateText(panel, "Scan Instructions", "", new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.74f), 21f, TextAlignmentOptions.TopLeft);
        bodyText.fontStyle = FontStyles.Normal;

        Image track = UiFactory.CreateImage(panel, "Scan Progress", new Color32(255, 255, 255, 45), new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.38f));
        progressFill = UiFactory.CreateImage(track.rectTransform, "Scan Progress Fill", TimeTravellerPalette.Turquoise, Vector2.zero, new Vector2(0f, 1f)).rectTransform;
        percentText = UiFactory.CreateText(panel, "Scan Percent", "", new Vector2(0.05f, 0.06f), new Vector2(0.62f, 0.26f), 18f, TextAlignmentOptions.MidlineLeft);

        continueButton = UiFactory.CreateButton(panel, "Continue Scan Button", "Room is small - continue", new Vector2(0.62f, 0.05f), new Vector2(0.96f, 0.26f), TimeTravellerPalette.CutStone);
        continueButton.onClick.AddListener(FinishScan);
    }
}
