using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Presentation-only overlay for LVL2INTO3 (formerly Grandpaphotos_lvl2).
/// Attach to the same object as GrandpaMemories. No changes to its sequence,
/// pictures, audio, timing, captions or scene transition are required.
/// </summary>
[DisallowMultipleComponent]
public sealed class Level02MemoriesStyle : MonoBehaviour
{
    [Header("Archive palette")]
    [SerializeField] private Color background = new Color32(28, 25, 23, 255);
    [SerializeField] private Color paper = new Color32(237, 224, 201, 255);
    [SerializeField] private Color ivory = new Color32(255, 241, 217, 255);
    [SerializeField] private Color gold = new Color32(179, 151, 107, 255);
    [SerializeField] private bool neutralPhotoTint = true;

    [Header("Typography")]
    [SerializeField] private string eyebrow = "CHAPTER II  /  GRANDPA'S MEMORIES";
    [SerializeField] private float titleSize = 68f;
    [SerializeField] private float captionSize = 36f;
    [SerializeField, Min(1)] private int memoryCount = 3;

    private RectTransform photoArea;
    private Image[] photos;
    private TextMeshProUGUI counter;
    private Transform lastLayer;
    private Sprite lastSprite;
    private int currentMemory;
    private bool ready;

    // The transition scene was renamed during integration. Only style chapter II.
    private static bool IsLevel02Transition(string sceneName)
        => sceneName == "LVL2INTO3" || sceneName == "Grandpaphotos_lvl2";

    // Also recover the style if the scene merge removed its component.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= EnsureStyle;
        SceneManager.sceneLoaded += EnsureStyle;
    }

    private static void EnsureStyle(Scene scene, LoadSceneMode mode)
    {
        if (!IsLevel02Transition(scene.name)) return;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (GrandpaMemories memories in root.GetComponentsInChildren<GrandpaMemories>(true))
            {
                if (!memories.TryGetComponent<Level02MemoriesStyle>(out var style))
                    style = memories.gameObject.AddComponent<Level02MemoriesStyle>();
                style.enabled = true;
            }
        }
    }

    private void Start()
    {
        // GrandpaMemories constructs its Canvas in Awake, before Start.
        if (!IsLevel02Transition(gameObject.scene.name)) return;
        Transform canvas = transform.Find("Memories Canvas");
        if (canvas == null)
        {
            Debug.LogWarning("[Level02 Memories] Original Memories Canvas not found.", this);
            return;
        }

        photoArea = canvas.Find("Photos") as RectTransform;
        Transform curtain = canvas.Find("Black Screen");
        var title = FindText(canvas, "Title");
        var caption = FindText(canvas, "Caption");
        var skip = FindText(canvas, "Skip Hint");
        var end = FindText(canvas, "End Text");

        if (photoArea == null || curtain == null || title == null || caption == null || skip == null)
        {
            Debug.LogWarning("[Level02 Memories] Original UI structure differs; no styling applied.", this);
            return;
        }

        Image backdrop = canvas.Find("Background")?.GetComponent<Image>();
        if (backdrop != null) backdrop.color = background;

        Hide(canvas, "Vignette");
        Hide(canvas, "Top Bar");
        Hide(canvas, "Bottom Bar");

        // An inset photograph, rather than a picture stretched across the screen.
        RectTransform matte = MakeImage("Archive Matte", canvas, paper);
        matte.SetSiblingIndex(photoArea.GetSiblingIndex());
        Anchors(matte, .145f, .165f, .855f, .835f);

        RectTransform outer = MakeImage("Archive Border", canvas, gold);
        outer.SetSiblingIndex(matte.GetSiblingIndex());
        Anchors(outer, .145f, .165f, .855f, .835f);
        outer.offsetMin = new Vector2(-2f, -2f);
        outer.offsetMax = new Vector2(2f, 2f);

        Anchors(photoArea, .153f, .179f, .847f, .821f);
        if (!photoArea.TryGetComponent<RectMask2D>(out _))
            photoArea.gameObject.AddComponent<RectMask2D>();

        photos = photoArea.GetComponentsInChildren<Image>(true);
        foreach (Image photo in photos)
        {
            var fitter = photo.GetComponent<AspectRatioFitter>();
            if (fitter != null) fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            if (neutralPhotoTint) SetRgb(photo, Color.white);
        }

        // Keep the original labels: their alpha and captions are still animated
        // by GrandpaMemories. New decorations are below its black fade screen.
        Anchors(title.rectTransform, .15f, .853f, .85f, .941f);
        Style(title, titleSize, FontStyles.Normal, ivory, 1f);

        Anchors(caption.rectTransform, .23f, .052f, .77f, .142f);
        Style(caption, captionSize, FontStyles.Italic, ivory, .25f);

        Anchors(skip.rectTransform, .79f, .018f, .965f, .063f);
        Style(skip, 20f, FontStyles.Normal, gold, .2f);
        skip.alignment = TextAlignmentOptions.Right;

        if (end != null)
            Style(end, 48f, FontStyles.Italic, ivory, .5f);

        var chapter = MakeText("Archive Chapter", canvas, curtain, title.font, eyebrow, 24f, gold);
        Anchors(chapter.rectTransform, .19f, .946f, .81f, .987f);
        chapter.characterSpacing = 2.5f;

        counter = MakeText("Archive Counter", canvas, curtain, title.font, "", 24f, gold);
        Anchors(counter.rectTransform, .06f, .064f, .22f, .126f);
        counter.alignment = TextAlignmentOptions.Left;

        var ruleLeft = MakeImage("Header Rule Left", canvas, gold);
        ruleLeft.SetSiblingIndex(curtain.GetSiblingIndex());
        Anchors(ruleLeft, .08f, .909f, .15f, .909f);
        ruleLeft.offsetMin = new Vector2(0f, -.6f);
        ruleLeft.offsetMax = new Vector2(0f, .6f);

        var ruleRight = MakeImage("Header Rule Right", canvas, gold);
        ruleRight.SetSiblingIndex(curtain.GetSiblingIndex());
        Anchors(ruleRight, .85f, .909f, .92f, .909f);
        ruleRight.offsetMin = new Vector2(0f, -.6f);
        ruleRight.offsetMax = new Vector2(0f, .6f);

        ready = true;
    }

    private void LateUpdate()
    {
        if (!ready) return;

        // The original script sets its tint every time a new picture is loaded.
        // Change only the RGB multiplier, never the animation's opacity.
        if (neutralPhotoTint)
            foreach (Image photo in photos)
                if (photo != null) SetRgb(photo, Color.white);

        // GrandpaMemories places the incoming photo layer last for crossfade.
        if (photoArea.childCount == 0) return;
        Transform top = photoArea.GetChild(photoArea.childCount - 1);
        Image incoming = top.GetComponentInChildren<Image>();
        if (incoming == null || incoming.sprite == null || incoming.color.a < .03f) return;
        if (top == lastLayer && incoming.sprite == lastSprite) return;

        lastLayer = top;
        lastSprite = incoming.sprite;
        currentMemory = Mathf.Min(currentMemory + 1, memoryCount);
        counter.text = $"{currentMemory:00} / {memoryCount:00}";
    }

    private static void Style(TextMeshProUGUI label, float size, FontStyles style, Color color, float spacing)
    {
        label.fontStyle = style;
        label.characterSpacing = spacing;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * .55f;
        label.fontSizeMax = size;
        label.fontSize = size;
        SetRgb(label, color);
        // TMP creates a local material instance for this property.
        if (label.font != null) label.outlineWidth = 0f;
    }

    private static TextMeshProUGUI FindText(Transform root, string name)
        => root.Find(name)?.GetComponent<TextMeshProUGUI>();

    private static void Hide(Transform root, string name)
    {
        Transform child = root.Find(name);
        if (child != null) child.gameObject.SetActive(false);
    }

    private static void SetRgb(Graphic graphic, Color rgb)
    {
        Color c = graphic.color;
        c.r = rgb.r; c.g = rgb.g; c.b = rgb.b;
        graphic.color = c;
    }

    private static RectTransform MakeImage(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return (RectTransform)go.transform;
    }

    private static TextMeshProUGUI MakeText(string name, Transform parent, Transform curtain,
        TMP_FontAsset font, string value, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        go.transform.SetSiblingIndex(curtain.GetSiblingIndex());
        var text = go.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = size * .6f;
        text.fontSizeMax = size;
        text.raycastTarget = false;
        return text;
    }

    private static void Anchors(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
