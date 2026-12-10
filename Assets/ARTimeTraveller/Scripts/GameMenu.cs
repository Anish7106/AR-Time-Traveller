using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A small menu button in the corner of the screen. It opens a panel with
/// Resume, Sound On/Off, Restart Level and Journey Map.
/// </summary>
public class GameMenu : MonoBehaviour
{
    private const string SoundKey = "SoundOn";

    public event Action RestartPressed;
    public event Action JourneyMapPressed;

    private GameObject menuButton;
    private GameObject panel;
    private Button soundButton;

    public bool IsOpen => panel.activeSelf;

    public static GameMenu Create(Transform canvasRoot)
    {
        RectTransform root = UiFactory.CreateRect(canvasRoot, "Game Menu", Vector2.zero, Vector2.one);
        GameMenu menu = root.gameObject.AddComponent<GameMenu>();
        menu.Build();
        AudioListener.volume = PlayerPrefs.GetInt(SoundKey, 1) == 1 ? 1f : 0f; // remember the sound setting
        menu.UpdateSoundLabel();
        return menu;
    }

    /// <summary>Shows or hides the corner button (it is hidden on the title screen).</summary>
    public void SetButtonVisible(bool visible)
    {
        if (menuButton.activeSelf != visible) menuButton.SetActive(visible);
        if (!visible) panel.SetActive(false);
    }

    public void Open()
    {
        panel.SetActive(true);
        transform.SetAsLastSibling();
    }

    public void Close() { panel.SetActive(false); }

    private void ToggleSound()
    {
        bool soundOn = AudioListener.volume < 0.5f;
        AudioListener.volume = soundOn ? 1f : 0f;
        PlayerPrefs.SetInt(SoundKey, soundOn ? 1 : 0);
        PlayerPrefs.Save();
        UpdateSoundLabel();
    }

    private void UpdateSoundLabel()
    {
        UiFactory.SetButtonLabel(soundButton, AudioListener.volume > 0.5f ? "Sound: On" : "Sound: Off");
    }

    private void Build()
    {
        // The corner button: three gold bars (a "hamburger" menu icon).
        Button corner = UiFactory.CreateButton(transform, "Menu Button", "", new Vector2(1f, 1f), new Vector2(1f, 1f), TimeTravellerPalette.Panel);
        RectTransform cornerRect = (RectTransform)corner.transform;
        cornerRect.pivot = new Vector2(1f, 1f);
        cornerRect.sizeDelta = new Vector2(72f, 72f);
        cornerRect.anchoredPosition = new Vector2(-16f, -272f);
        for (int i = 0; i < 3; i++)
        {
            float y = 0.3f + i * 0.18f;
            UiFactory.CreateImage(cornerRect, "Menu Bar", TimeTravellerPalette.RepairGold, new Vector2(0.25f, y), new Vector2(0.75f, y + 0.06f));
        }
        corner.onClick.AddListener(Open);
        menuButton = corner.gameObject;
        menuButton.SetActive(false);

        // The menu panel: a dark full-screen shade with a box of buttons in the middle.
        Image shade = UiFactory.CreateImage(transform, "Menu Shade", new Color32(0, 0, 0, 150), Vector2.zero, Vector2.one);
        shade.raycastTarget = true;
        panel = shade.gameObject;
        Image box = UiFactory.CreateImage(shade.transform, "Menu Box", TimeTravellerPalette.Panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        box.rectTransform.sizeDelta = new Vector2(420f, 470f);
        UiFactory.CreateImage(box.rectTransform, "Menu Accent", TimeTravellerPalette.RepairGold, new Vector2(0f, 0.985f), Vector2.one);

        TMP_Text title = UiFactory.CreateText(box.rectTransform, "Menu Title", "MENU", new Vector2(0f, 0.84f), new Vector2(1f, 0.97f), 34f, TextAlignmentOptions.Center);
        title.color = TimeTravellerPalette.RepairGold;
        title.characterSpacing = 8f;

        AddMenuButton(box.rectTransform, 0, "Resume", TimeTravellerPalette.RepairGold, Close);
        soundButton = AddMenuButton(box.rectTransform, 1, "Sound: On", TimeTravellerPalette.CutStone, ToggleSound);
        AddMenuButton(box.rectTransform, 2, "Restart Level", TimeTravellerPalette.CutStone, OnRestartClicked);
        AddMenuButton(box.rectTransform, 3, "Journey Map", TimeTravellerPalette.Turquoise, OnJourneyMapClicked);
        panel.SetActive(false);
    }

    private Button AddMenuButton(RectTransform box, int row, string label, Color colour, UnityEngine.Events.UnityAction onClick)
    {
        float top = 0.80f - row * 0.195f;
        Button button = UiFactory.CreateButton(box, label + " Button", label, new Vector2(0.1f, top - 0.155f), new Vector2(0.9f, top), colour);
        if (row == 0)
        {
            TMP_Text text = button.GetComponentInChildren<TMP_Text>();
            text.color = TimeTravellerPalette.DoorShadow;
            text.outlineWidth = 0f;
        }
        button.onClick.AddListener(onClick);
        return button;
    }

    private void OnRestartClicked()
    {
        Close();
        if (RestartPressed != null) RestartPressed();
    }

    private void OnJourneyMapClicked()
    {
        Close();
        if (JourneyMapPressed != null) JourneyMapPressed();
    }
}
