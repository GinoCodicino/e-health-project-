using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Leo's sheet music 1/3" on the left of the screen while the player looks for Leo's pages,
/// with the look of the level 2 UI (MushroomUI). Hidden before Leo asks and once the pages are back.
/// When a page is picked up, the IPCC fact written on its back is shown at the bottom of the screen
/// for a few seconds (E / Space hides it sooner).
/// </summary>
public class SheetQuestHud : MonoBehaviour
{
    [SerializeField] private string label = "Leo's sheet music";

    [SerializeField] private float factDuration = 9f;

    static readonly Color SourceColor = new Color(0.6f, 0.85f, 1f, 0.9f);
    static readonly Color PanelColor = new Color(0.025f, 0.065f, 0.04f, 0.85f);
    static readonly Color TitleColor = new Color(1f, 0.85f, 0.4f);

    private GameObject root;
    private TMP_Text countText, hintText;
    private GameObject factPanel;
    private TMP_Text factText, factSource;
    private float factUntil;

    /// <summary>The fact of a page is on screen (other texts wait).</summary>
    public static bool ShowingFact { get; private set; }

    private void OnEnable()
    {
        LeoSheetQuest.Changed += Refresh;
        SheetMusicPage.PickedUp += ShowFact;
        Refresh();
    }

    private void OnDisable()
    {
        LeoSheetQuest.Changed -= Refresh;
        SheetMusicPage.PickedUp -= ShowFact;
    }

    private void Update()
    {
        if (factPanel != null && factPanel.activeSelf)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool skip = kb != null && Time.time > factUntil - factDuration + 0.5f
                        && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
            if (skip || Time.time > factUntil || DialogueRunner.IsOpen) factPanel.SetActive(false);
        }
        ShowingFact = factPanel != null && factPanel.activeInHierarchy;
    }

    private void OnDestroy() => ShowingFact = false;

    private void ShowFact(SheetMusicPage page)
    {
        if (root == null) Build();
        factText.text = page.fact;
        factSource.text = string.IsNullOrEmpty(page.source) ? "" : "Source: " + page.source;
        factUntil = Time.time + factDuration;
        factPanel.SetActive(true);
    }

    private void Build()
    {
        RectTransform canvas = MushroomUI.Canvas("SheetQuest_UI");
        canvas.SetParent(transform, false);
        root = canvas.gameObject;

        Image panel = MushroomUI.Image("Panel", canvas, PanelColor);
        RectTransform rect = panel.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(20f, 120f);
        rect.sizeDelta = new Vector2(250f, 84f);

        TMP_Text title = MushroomUI.Text("Title", rect, label, 19f, TitleColor);
        title.fontStyle = FontStyles.Bold;
        MushroomUI.Place(title.rectTransform, 0f, 20f, 226f, 28f);
        countText = MushroomUI.Text("Count", rect, "", 26f, Color.white);
        countText.fontStyle = FontStyles.Bold;
        MushroomUI.Place(countText.rectTransform, 0f, -10f, 226f, 32f);
        hintText = MushroomUI.Text("Hint", rect, "", 14f, new Color(1f, 1f, 1f, 0.7f));
        MushroomUI.Place(hintText.rectTransform, 0f, -32f, 226f, 18f);
        foreach (var t in new[] { title, countText, hintText }) t.alignment = TextAlignmentOptions.Center;

        // bottom panel: the fact on the back of the page, like a dialogue line
        Image bottom = MushroomUI.Image("FactPanel", canvas, PanelColor);
        RectTransform b = bottom.rectTransform;
        b.anchorMin = b.anchorMax = new Vector2(0.5f, 0f);
        b.pivot = new Vector2(0.5f, 0f);
        b.anchoredPosition = new Vector2(0f, 20f);
        b.sizeDelta = new Vector2(1100f, 170f);
        factPanel = bottom.gameObject;

        TMP_Text heading = MushroomUI.Text("Heading", b, "Written on the back of the page", 20f, TitleColor);
        heading.fontStyle = FontStyles.Bold;
        MushroomUI.Place(heading.rectTransform, 0f, 60f, 1040f, 28f);
        factText = MushroomUI.Text("Fact", b, "", 23f, Color.white);
        factText.textWrappingMode = TextWrappingModes.Normal;
        factText.overflowMode = TextOverflowModes.Overflow;
        MushroomUI.Place(factText.rectTransform, 0f, 5f, 1040f, 76f);
        factSource = MushroomUI.Text("Source", b, "", 16f, SourceColor);
        factSource.fontStyle = FontStyles.Italic;
        MushroomUI.Place(factSource.rectTransform, 0f, -62f, 1040f, 22f);
        foreach (var t in new[] { heading, factText, factSource }) t.alignment = TextAlignmentOptions.Left;
        factPanel.SetActive(false);
    }

    private void Refresh()
    {
        bool show = LeoSheetQuest.Started && !LeoSheetQuest.Done;
        if (show && root == null) Build();
        if (root == null) return;
        root.SetActive(show);
        countText.text = $"{LeoSheetQuest.PagesFound}/{LeoSheetQuest.TotalPages}";
        hintText.text = ""; // what to do next is told by the objective (QuestObjectiveHud)
    }
}
