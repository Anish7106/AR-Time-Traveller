using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Small helpers that build UI objects from code with the game's colours and font.
/// "min" and "max" are anchors: 0 is the left/bottom edge of the parent, 1 is the right/top edge.
/// </summary>
public static class UiFactory
{
    public static RectTransform CreateRect(Transform parent, string objectName, Vector2 min, Vector2 max)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    public static Image CreateImage(Transform parent, string objectName, Color color, Vector2 min, Vector2 max)
    {
        RectTransform rect = CreateRect(parent, objectName, min, max);
        rect.gameObject.AddComponent<CanvasRenderer>();
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static TMP_Text CreateText(Transform parent, string objectName, string value, Vector2 min, Vector2 max, float size, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(parent, objectName, min, max);
        rect.gameObject.AddComponent<CanvasRenderer>();
        TMP_Text text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.color = TimeTravellerPalette.Text;
        text.alignment = alignment;
        text.outlineColor = new Color32(35, 28, 22, 220);
        text.outlineWidth = 0.12f;
        text.raycastTarget = false;

        // Shrink long text so it always fits on small phone screens.
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = Mathf.Min(size, 12f);
        return text;
    }

    public static Button CreateButton(Transform parent, string objectName, string label, Vector2 min, Vector2 max, Color color)
    {
        Image image = CreateImage(parent, objectName, color, min, max);
        image.raycastTarget = true;
        RectTransform rect = image.rectTransform;
        rect.offsetMin = new Vector2(0f, 2f);
        rect.offsetMax = new Vector2(-4f, -2f);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        CreateText(rect, objectName + " Label", label, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), 21f, TextAlignmentOptions.Center);
        return button;
    }

    public static void SetButtonLabel(Button button, string label)
    {
        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
            text.text = label;
    }
}
