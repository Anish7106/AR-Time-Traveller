using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The card that slides up from the bottom of the screen after a landmark is restored.
/// It shows the landmark name, a history fact and two buttons. It sits low on the screen
/// so the restored landmark stays visible, and it can be hidden to look at the landmark.
/// </summary>
public class CompletionCard : MonoBehaviour
{
    private const float MaxCardWidth = 760f;
    private const float BottomMargin = 24f;

    private RectTransform card;
    private CanvasGroup cardGroup;
    private Image accentStrip;
    private TMP_Text labelText, titleText, factHeadingText, factText;
    private Button replayButton, primaryButton, hideButton, showButton;
    private Action replayAction, primaryAction;

    /// <summary>Creates the card inside the given canvas. It starts hidden.</summary>
    public static CompletionCard Create(Transform canvasRoot)
    {
        RectTransform root = UiFactory.CreateRect(canvasRoot, "Restoration Completion Card", Vector2.zero, Vector2.one);
        CompletionCard completionCard = root.gameObject.AddComponent<CompletionCard>();
        completionCard.Build();
        root.gameObject.SetActive(false);
        return completionCard;
    }

    public bool IsShowing => gameObject.activeSelf;

    public void Show(string label, string title, string factHeading, string fact, Color accent,
                     string replayLabel, Action onReplay, string primaryLabel, Action onPrimary)
    {
        labelText.text = label;
        titleText.text = title;
        factHeadingText.text = factHeading;
        factText.text = fact;
        accentStrip.color = accent;
        labelText.color = accent;
        factHeadingText.color = accent;

        UiFactory.SetButtonLabel(replayButton, replayLabel);
        UiFactory.SetButtonLabel(primaryButton, primaryLabel);
        replayAction = onReplay;
        primaryAction = onPrimary;

        gameObject.SetActive(true);
        transform.SetAsLastSibling(); // draw above the mission panel
        card.gameObject.SetActive(true);
        showButton.gameObject.SetActive(false);
        UpdateSize();
        StopAllCoroutines();
        StartCoroutine(SlideIn());
    }

    public void Hide()
    {
        StopAllCoroutines();
        isSliding = false;
        gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        UpdateSize();
    }

    /// <summary>
    /// Keeps the card a comfortable size. In portrait it sits along the bottom edge;
    /// in landscape it moves to the right side so the landmark stays visible on the left.
    /// </summary>
    private void UpdateSize()
    {
        Rect screen = ((RectTransform)transform).rect;
        bool landscape = screen.width > screen.height;
        if (landscape)
        {
            card.anchorMin = card.anchorMax = new Vector2(1f, 0f);
            card.pivot = new Vector2(1f, 0f);
            card.sizeDelta = new Vector2(Mathf.Min(screen.width * 0.48f, 600f), Mathf.Min(screen.height - 2f * BottomMargin, 420f));
            restPosition = new Vector2(-BottomMargin, BottomMargin);
        }
        else
        {
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0f);
            card.pivot = new Vector2(0.5f, 0f);
            card.sizeDelta = new Vector2(Mathf.Min(screen.width - 32f, MaxCardWidth), Mathf.Clamp(screen.height - 290f, 250f, 360f));
            restPosition = new Vector2(0f, BottomMargin);
        }
        if (!isSliding)
            card.anchoredPosition = restPosition;
    }

    private Vector2 restPosition = new Vector2(0f, BottomMargin);
    private bool isSliding;

    private IEnumerator SlideIn()
    {
        isSliding = true;
        float time = 0f;
        const float duration = 0.35f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, time / duration);
            cardGroup.alpha = t;
            card.anchoredPosition = restPosition + Vector2.down * 60f * (1f - t);
            yield return null;
        }
        cardGroup.alpha = 1f;
        isSliding = false;
        card.anchoredPosition = restPosition;
    }

    private void SetCollapsed(bool collapsed)
    {
        card.gameObject.SetActive(!collapsed);
        showButton.gameObject.SetActive(collapsed);
    }

    private void Build()
    {
        // Main card, anchored to the bottom centre of the screen.
        Image background = UiFactory.CreateImage(transform, "Card Background", TimeTravellerPalette.Panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        background.raycastTarget = true; // stops taps on the card from reaching the AR scene
        card = background.rectTransform;
        card.pivot = new Vector2(0.5f, 0f);
        card.anchoredPosition = new Vector2(0f, BottomMargin);
        cardGroup = card.gameObject.AddComponent<CanvasGroup>();

        accentStrip = UiFactory.CreateImage(card, "Era Colour Strip", Color.white, new Vector2(0f, 0.975f), new Vector2(1f, 1f));

        labelText = UiFactory.CreateText(card, "Card Label", "", new Vector2(0.05f, 0.80f), new Vector2(0.78f, 0.95f), 18f, TextAlignmentOptions.MidlineLeft);
        labelText.textWrappingMode = TextWrappingModes.NoWrap; // keep on one line; auto-size shrinks it instead
        hideButton = UiFactory.CreateButton(card, "Hide Card", "Hide", new Vector2(0.80f, 0.81f), new Vector2(0.97f, 0.95f), new Color32(255, 255, 255, 40));
        titleText = UiFactory.CreateText(card, "Landmark Name", "", new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.80f), 40f, TextAlignmentOptions.MidlineLeft);
        factHeadingText = UiFactory.CreateText(card, "Fact Heading", "", new Vector2(0.05f, 0.53f), new Vector2(0.95f, 0.62f), 17f, TextAlignmentOptions.MidlineLeft);
        factText = UiFactory.CreateText(card, "History Fact", "", new Vector2(0.05f, 0.24f), new Vector2(0.95f, 0.53f), 22f, TextAlignmentOptions.TopLeft);
        factText.fontStyle = FontStyles.Normal;

        replayButton = UiFactory.CreateButton(card, "Replay Button", "Replay", new Vector2(0.04f, 0.04f), new Vector2(0.38f, 0.21f), TimeTravellerPalette.CutStone);
        primaryButton = UiFactory.CreateButton(card, "Next Button", "Next Level", new Vector2(0.40f, 0.04f), new Vector2(0.96f, 0.21f), TimeTravellerPalette.RepairGold);
        primaryButton.GetComponentInChildren<TMP_Text>().color = TimeTravellerPalette.DoorShadow;
        primaryButton.GetComponentInChildren<TMP_Text>().outlineWidth = 0f;

        // Small button shown while the card is hidden, so the player can bring it back.
        showButton = UiFactory.CreateButton(transform, "Show Card Button", "Show Restoration Card", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), TimeTravellerPalette.Panel);
        RectTransform showRect = (RectTransform)showButton.transform;
        showRect.pivot = new Vector2(0.5f, 0f);
        showRect.sizeDelta = new Vector2(380f, 64f);
        showRect.anchoredPosition = new Vector2(0f, BottomMargin);
        showButton.gameObject.SetActive(false);

        replayButton.onClick.AddListener(OnReplayClicked);
        primaryButton.onClick.AddListener(OnPrimaryClicked);
        hideButton.onClick.AddListener(() => SetCollapsed(true));
        showButton.onClick.AddListener(() => SetCollapsed(false));
    }

    private void OnReplayClicked()
    {
        if (replayAction != null) replayAction();
    }

    private void OnPrimaryClicked()
    {
        if (primaryAction != null) primaryAction();
    }
}
