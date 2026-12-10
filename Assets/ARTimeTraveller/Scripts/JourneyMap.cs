using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Remembers which landmarks the player has restored, even after closing the app (PlayerPrefs).
/// </summary>
public static class JourneyProgress
{
    private const string SaveKey = "HighestLevelRestored";

    public static int HighestRestored => PlayerPrefs.GetInt(SaveKey, 0);

    public static bool IsUnlocked(int level) => level <= HighestRestored + 1;
    public static bool IsRestored(int level) => level <= HighestRestored;

    public static void MarkRestored(int level)
    {
        if (level <= HighestRestored) return;
        PlayerPrefs.SetInt(SaveKey, level);
        PlayerPrefs.Save();
    }
}

/// <summary>
/// The level select screen: a timeline with one stop per landmark.
/// A landmark unlocks when the one before it is restored.
/// </summary>
public class JourneyMap : MonoBehaviour
{
    public event Action<int> LevelChosen; // level number, starting at 1
    public event Action BackPressed;

    private RectTransform column;
    private readonly Button[] stopButtons = new Button[3];
    private readonly TMP_Text[] stopStatus = new TMP_Text[3];
    private readonly Image[] stopNodes = new Image[3];

    public bool IsShowing => gameObject.activeSelf;

    public static JourneyMap Create(Transform canvasRoot)
    {
        Image background = UiFactory.CreateImage(canvasRoot, "Journey Map", new Color32(24, 19, 15, 245), Vector2.zero, Vector2.one);
        background.raycastTarget = true;
        JourneyMap map = background.gameObject.AddComponent<JourneyMap>();
        map.Build();
        map.gameObject.SetActive(false);
        return map;
    }

    public void Show()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Refresh();
    }

    public void Hide() { gameObject.SetActive(false); }

    private void Update()
    {
        Rect screen = ((RectTransform)transform).rect;
        column.sizeDelta = new Vector2(Mathf.Min(screen.width - 48f, 640f), Mathf.Min(screen.height - 40f, 940f));
    }

    /// <summary>Updates each stop: restored, ready to play, or locked.</summary>
    private void Refresh()
    {
        for (int i = 0; i < stopButtons.Length; i++)
        {
            int level = i + 1;
            LandmarkInfo info = LandmarkLibrary.ForLevel(level);
            bool unlocked = JourneyProgress.IsUnlocked(level);
            bool restored = JourneyProgress.IsRestored(level);

            stopButtons[i].interactable = unlocked;
            stopNodes[i].color = restored ? TimeTravellerPalette.RepairGold : (unlocked ? (Color)info.Accent : new Color32(90, 80, 70, 255));
            if (restored) stopStatus[i].text = "<color=#F7BC42>RESTORED</color>  •  Tap to play again";
            else if (unlocked) stopStatus[i].text = "<color=#FFFFFF>READY</color>  •  Tap to travel here";
            else stopStatus[i].text = "LOCKED  •  Restore the previous landmark first";
        }
    }

    private void Build()
    {
        column = UiFactory.CreateRect(transform, "Journey Column", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        column.sizeDelta = new Vector2(640f, 940f);

        TMP_Text header = UiFactory.CreateText(column, "Journey Title", "YOUR JOURNEY THROUGH TIME", new Vector2(0f, 0.9f), new Vector2(1f, 0.98f), 38f, TextAlignmentOptions.Center);
        header.color = TimeTravellerPalette.RepairGold;
        header.characterSpacing = 4f;
        TMP_Text subtitle = UiFactory.CreateText(column, "Journey Subtitle", "Choose a landmark to travel to", new Vector2(0f, 0.85f), new Vector2(1f, 0.9f), 22f, TextAlignmentOptions.Center);
        subtitle.fontStyle = FontStyles.Italic;

        // The timeline: a gold line with a diamond for each stop.
        UiFactory.CreateImage(column, "Timeline Line", new Color32(247, 188, 66, 120), new Vector2(0.075f, 0.2f), new Vector2(0.085f, 0.78f));
        for (int i = 0; i < stopButtons.Length; i++)
        {
            float top = 0.82f - i * 0.22f;
            BuildStop(i, top - 0.19f, top);
        }

        Button back = UiFactory.CreateButton(column, "Journey Back Button", "Back", new Vector2(0.3f, 0.03f), new Vector2(0.7f, 0.11f), TimeTravellerPalette.CutStone);
        back.onClick.AddListener(OnBackClicked);
    }

    private void BuildStop(int index, float bottom, float top)
    {
        int level = index + 1;
        LandmarkInfo info = LandmarkLibrary.ForLevel(level);

        Image node = UiFactory.CreateImage(column, "Stop Diamond " + level, info.Accent, new Vector2(0.08f, (bottom + top) / 2f), new Vector2(0.08f, (bottom + top) / 2f));
        node.rectTransform.sizeDelta = new Vector2(34f, 34f);
        node.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        stopNodes[index] = node;

        Button card = UiFactory.CreateButton(column, "Stop Card " + level, "", new Vector2(0.16f, bottom), new Vector2(1f, top), new Color32(58, 48, 39, 255));
        card.onClick.AddListener(() => ChooseLevel(level)); // each card remembers its own level number
        stopButtons[index] = card;

        TMP_Text era = UiFactory.CreateText(card.transform, "Era", "LEVEL " + level + "  •  " + info.Era.ToUpper(), new Vector2(0.06f, 0.68f), new Vector2(0.96f, 0.92f), 18f, TextAlignmentOptions.MidlineLeft);
        era.color = info.Accent;
        UiFactory.CreateText(card.transform, "Name", info.Name, new Vector2(0.06f, 0.36f), new Vector2(0.96f, 0.68f), 30f, TextAlignmentOptions.MidlineLeft);
        stopStatus[index] = UiFactory.CreateText(card.transform, "Status", "", new Vector2(0.06f, 0.08f), new Vector2(0.96f, 0.34f), 17f, TextAlignmentOptions.MidlineLeft);
        stopStatus[index].fontStyle = FontStyles.Normal;
    }

    private void OnBackClicked()
    {
        if (BackPressed != null) BackPressed();
    }

    private void ChooseLevel(int level)
    {
        if (LevelChosen != null) LevelChosen(level);
    }
}
