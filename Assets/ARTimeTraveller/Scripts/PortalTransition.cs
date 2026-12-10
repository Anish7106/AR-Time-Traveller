using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The screen effects for time travel:
///  - a prompt panel ("Walk through the portal...") with an Enter Portal button,
///  - a white flash when you step through,
///  - a faint colour tint over the camera view that gives each era its own mood.
/// </summary>
public class PortalTransition : MonoBehaviour
{
    private RectTransform promptPanel;
    private TMP_Text promptBody;
    private Button enterButton;

    /// <summary>The player tapped Enter Portal.</summary>
    public event Action EnterPressed;
    private Image flash;
    private Image eraTint;

    public static PortalTransition Create(Transform canvasRoot)
    {
        RectTransform root = UiFactory.CreateRect(canvasRoot, "Portal Transition", Vector2.zero, Vector2.one);
        PortalTransition transition = root.gameObject.AddComponent<PortalTransition>();
        transition.Build(canvasRoot);
        return transition;
    }

    public void ShowPrompt(LandmarkInfo info)
    {
        promptBody.text = "Walk through the glowing doorway to travel to " + info.Era + ".";
        promptPanel.gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    public void HidePrompt()
    {
        promptPanel.gameObject.SetActive(false);
    }

    public void Flash()
    {
        StartCoroutine(FlashRoutine());
    }

    /// <summary>Fades the era colour tint in (very faint, so the real room stays clear).</summary>
    public void SetEraTint(Color colour)
    {
        StartCoroutine(TintRoutine(colour));
    }

    /// <summary>Removes the era colour (used when going back to the journey map).</summary>
    public void ClearEraTint()
    {
        StopAllCoroutines();
        eraTint.color = Color.clear;
    }

    private void Update()
    {
        Rect screen = ((RectTransform)transform).rect;
        promptPanel.sizeDelta = new Vector2(Mathf.Min(screen.width - 32f, 700f), promptPanel.sizeDelta.y);
    }

    private IEnumerator FlashRoutine()
    {
        flash.gameObject.SetActive(true);
        flash.transform.SetAsLastSibling();
        float time = 0f;
        while (time < 0.8f)
        {
            time += Time.unscaledDeltaTime;
            flash.color = new Color(1f, 0.97f, 0.9f, 1f - time / 0.8f);
            yield return null;
        }
        flash.gameObject.SetActive(false);
    }

    private IEnumerator TintRoutine(Color target)
    {
        target.a = 0.10f;
        Color start = eraTint.color;
        float time = 0f;
        while (time < 1.2f)
        {
            time += Time.unscaledDeltaTime;
            eraTint.color = Color.Lerp(start, target, time / 1.2f);
            yield return null;
        }
        eraTint.color = target;
    }

    private void Build(Transform canvasRoot)
    {
        // The tint sits behind all other UI, the flash in front of everything. Neither blocks taps.
        eraTint = UiFactory.CreateImage(canvasRoot, "Era Colour Tint", Color.clear, Vector2.zero, Vector2.one);
        eraTint.transform.SetAsFirstSibling();
        flash = UiFactory.CreateImage(canvasRoot, "Time Travel Flash", Color.clear, Vector2.zero, Vector2.one);
        flash.gameObject.SetActive(false);

        Image background = UiFactory.CreateImage(transform, "Portal Prompt", TimeTravellerPalette.Panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        background.raycastTarget = true;
        promptPanel = background.rectTransform;
        promptPanel.pivot = new Vector2(0.5f, 0f);
        promptPanel.sizeDelta = new Vector2(700f, 230f);
        promptPanel.anchoredPosition = new Vector2(0f, 40f);

        UiFactory.CreateImage(promptPanel, "Prompt Accent", TimeTravellerPalette.RepairGold, new Vector2(0f, 0.97f), new Vector2(1f, 1f));
        TMP_Text title = UiFactory.CreateText(promptPanel, "Prompt Title", "TIME PORTAL OPEN", new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.93f), 28f, TextAlignmentOptions.MidlineLeft);
        title.color = TimeTravellerPalette.RepairGold;
        promptBody = UiFactory.CreateText(promptPanel, "Prompt Body", "", new Vector2(0.05f, 0.36f), new Vector2(0.95f, 0.72f), 21f, TextAlignmentOptions.TopLeft);
        promptBody.fontStyle = FontStyles.Normal;
        TMP_Text hint = UiFactory.CreateText(promptPanel, "Prompt Hint", "Can't walk through? Tap the button.", new Vector2(0.05f, 0.06f), new Vector2(0.58f, 0.30f), 16f, TextAlignmentOptions.MidlineLeft);
        hint.fontStyle = FontStyles.Normal;

        enterButton = UiFactory.CreateButton(promptPanel, "Enter Portal Button", "Enter Portal", new Vector2(0.60f, 0.06f), new Vector2(0.96f, 0.30f), TimeTravellerPalette.RepairGold);
        TMP_Text label = enterButton.GetComponentInChildren<TMP_Text>();
        label.color = TimeTravellerPalette.DoorShadow;
        label.outlineWidth = 0f;
        enterButton.onClick.AddListener(OnEnterClicked);

        promptPanel.gameObject.SetActive(false);
    }

    private void OnEnterClicked()
    {
        if (EnterPressed != null) EnterPressed();
    }
}
