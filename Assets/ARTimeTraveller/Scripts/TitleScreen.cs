using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The first screen of the game: logo, title, and Play / How to Play / Credits buttons.
/// How to Play and Credits open as pages on the same screen, with a Back button.
/// </summary>
public class TitleScreen : MonoBehaviour
{
    // EDIT ME: write your team's names here. They appear on the Credits page.
    private static readonly string[] TeamMembers =
    {
        "Anish Bandaru - SE24UCSE007",
        "Patnam Venkata Thrivikram - SE24UCSE051",
        "Manikandan Nandigama - SE24UCSE133",
        "Jiya Peddireddy - SE24UCSE067",
        "Pannala Dhathrika - SE24UCSE097",
        "Kamishetty Rishi - SE24UARI025",
        "Anchuri Harshith Sai - SE24UARI100",
    };

    private const string HowToPlayText =
        "<color=#F7BC42>1.</color>  Slowly walk around and point your phone at the floor to scan the room.\n\n" +
        "<color=#F7BC42>2.</color>  Tap the floor where the ruins should be. A time portal opens.\n\n" +
        "<color=#F7BC42>3.</color>  Walk through the glowing doorway to travel back in time.\n\n" +
        "<color=#F7BC42>4.</color>  Five stones are buried around the room. Follow the arrow, the light beams and the ping.\n\n" +
        "<color=#F7BC42>5.</color>  Tap a stone to dig it up, then carry it to the pulsing gap. Raise or lower your phone to line it up.\n\n" +
        "<color=#F7BC42>Stay safe:</color> watch out for furniture and people while you walk.";

    public event Action PlayPressed;

    private RectTransform column;
    private GameObject titlePage, infoPage;
    private TMP_Text infoTitle, infoBody;

    public bool IsShowing => gameObject.activeSelf;

    public static TitleScreen Create(Transform canvasRoot)
    {
        Image background = UiFactory.CreateImage(canvasRoot, "Title Screen", new Color32(24, 19, 15, 245), Vector2.zero, Vector2.one);
        background.raycastTarget = true; // nothing behind the title screen can be tapped
        TitleScreen screen = background.gameObject.AddComponent<TitleScreen>();
        screen.Build();
        return screen;
    }

    public void Show()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        ShowPage(titlePage);
    }

    public void Hide() { gameObject.SetActive(false); }

    private void Update()
    {
        // Keep the content in a centred column that fits portrait and landscape screens.
        Rect screen = ((RectTransform)transform).rect;
        column.sizeDelta = new Vector2(Mathf.Min(screen.width - 48f, 620f), Mathf.Min(screen.height - 40f, 940f));
    }

    private void ShowPage(GameObject page)
    {
        titlePage.SetActive(page == titlePage);
        infoPage.SetActive(page == infoPage);
    }

    private void ShowInfo(string title, string body)
    {
        infoTitle.text = title;
        infoBody.text = body;
        ShowPage(infoPage);
    }

    private string CreditsText()
    {
        return "<color=#F7BC42>MADE BY</color>\n" + string.Join("\n", TeamMembers) +
               "\n\n<color=#F7BC42>COURSE</color>\nFoundations of Immersive Technology" +
               "\n\n<color=#F7BC42>BUILT WITH</color>\nUnity 6, AR Foundation and ARCore";
    }

    private void Build()
    {
        column = UiFactory.CreateRect(transform, "Title Column", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        column.sizeDelta = new Vector2(620f, 940f);

        // ----- Title page -----
        titlePage = UiFactory.CreateRect(column, "Title Page", Vector2.zero, Vector2.one).gameObject;
        Image emblem = UiFactory.CreateImage(titlePage.transform, "Emblem", Color.white, new Vector2(0.15f, 0.56f), new Vector2(0.85f, 1f));
        emblem.sprite = Resources.Load<Sprite>("TitleEmblem");
        emblem.preserveAspect = true;

        TMP_Text title = UiFactory.CreateText(titlePage.transform, "Game Title", "AR TIME TRAVELLER", new Vector2(0f, 0.46f), new Vector2(1f, 0.56f), 56f, TextAlignmentOptions.Center);
        title.color = TimeTravellerPalette.RepairGold;
        title.characterSpacing = 6f;
        UiFactory.CreateImage(titlePage.transform, "Title Line", TimeTravellerPalette.RepairGold, new Vector2(0.3f, 0.455f), new Vector2(0.7f, 0.458f));
        TMP_Text tagline = UiFactory.CreateText(titlePage.transform, "Tagline", "Step through time and rebuild the wonders of the ancient world", new Vector2(0.05f, 0.37f), new Vector2(0.95f, 0.45f), 22f, TextAlignmentOptions.Center);
        tagline.fontStyle = FontStyles.Italic;

        Button play = UiFactory.CreateButton(titlePage.transform, "Play Button", "PLAY", new Vector2(0.15f, 0.25f), new Vector2(0.85f, 0.34f), TimeTravellerPalette.RepairGold);
        TMP_Text playLabel = play.GetComponentInChildren<TMP_Text>();
        playLabel.color = TimeTravellerPalette.DoorShadow;
        playLabel.outlineWidth = 0f;
        playLabel.characterSpacing = 8f;
        play.onClick.AddListener(OnPlayClicked);

        Button howTo = UiFactory.CreateButton(titlePage.transform, "How To Play Button", "How to Play", new Vector2(0.15f, 0.14f), new Vector2(0.49f, 0.22f), TimeTravellerPalette.CutStone);
        howTo.onClick.AddListener(() => ShowInfo("HOW TO PLAY", HowToPlayText));
        Button credits = UiFactory.CreateButton(titlePage.transform, "Credits Button", "Credits", new Vector2(0.51f, 0.14f), new Vector2(0.85f, 0.22f), TimeTravellerPalette.CutStone);
        credits.onClick.AddListener(() => ShowInfo("CREDITS", CreditsText()));


        // ----- Info page (How to Play / Credits) -----
        infoPage = UiFactory.CreateRect(column, "Info Page", Vector2.zero, Vector2.one).gameObject;
        infoTitle = UiFactory.CreateText(infoPage.transform, "Info Title", "", new Vector2(0f, 0.89f), new Vector2(1f, 0.98f), 40f, TextAlignmentOptions.Center);
        infoTitle.color = TimeTravellerPalette.RepairGold;
        infoTitle.characterSpacing = 6f;
        UiFactory.CreateImage(infoPage.transform, "Info Line", TimeTravellerPalette.RepairGold, new Vector2(0.3f, 0.885f), new Vector2(0.7f, 0.888f));
        infoBody = UiFactory.CreateText(infoPage.transform, "Info Body", "", new Vector2(0.04f, 0.15f), new Vector2(0.96f, 0.86f), 24f, TextAlignmentOptions.TopLeft);
        infoBody.fontStyle = FontStyles.Normal;
        Button back = UiFactory.CreateButton(infoPage.transform, "Back Button", "Back", new Vector2(0.3f, 0.03f), new Vector2(0.7f, 0.11f), TimeTravellerPalette.CutStone);
        back.onClick.AddListener(() => ShowPage(titlePage));

        ShowPage(titlePage);
    }

    private void OnPlayClicked()
    {
        if (PlayPressed != null) PlayPressed();
    }
}
