using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shared visual presentation for the three level 1 NPC dialogue scripts.
// The original NPC controls, animations, dialogue arrays and mission callbacks
// remain responsible for opening, advancing, skipping and closing each dialogue.
[DisallowMultipleComponent]
public sealed class Level01DialogueStyle : MonoBehaviour
{
    const float PanelWidth = 1100f;
    const float PanelHeight = 210f;
    const float TextWidth = 1040f;
    static readonly Color PanelColor = new Color(.025f, .065f, .04f, .85f);
    static readonly Color ButtonColor = new Color(.20f, .35f, .23f, 1f);
    static readonly Color NpcColor = new Color(1f, .85f, .4f);
    static readonly Color PlayerColor = new Color(.62f, .9f, .62f);

    MonoBehaviour owner;
    GameObject root;
    RectTransform panel, nextArea;
    TMP_Text speaker, speech, hint, nextLabel;

    public static void Show(MonoBehaviour npc, string name, string line, bool last)
    {
        if (npc == null) return;
        Level01DialogueStyle view = npc.GetComponent<Level01DialogueStyle>();
        if (view == null) view = npc.gameObject.AddComponent<Level01DialogueStyle>();
        view.owner = npc;
        view.Present(name, line, last);
    }

    public static void Hide(MonoBehaviour npc)
    {
        if (npc == null) return;
        Level01DialogueStyle view = npc.GetComponent<Level01DialogueStyle>();
        if (view != null) view.HidePanel();
    }

    void Build()
    {
        // Match MushroomUI.Canvas used by DialogueRunner, without changing
        // EventSystem or adding a second handler for the NPC's existing input.
        root = new GameObject("DialogueUI_Level01_Runtime", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform, false);
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        Image background = MushroomUI.Image("Panel", root.transform, PanelColor);
        background.raycastTarget = false;
        panel = background.rectTransform;
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, 0f);
        panel.pivot = new Vector2(.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 20f);
        panel.sizeDelta = new Vector2(PanelWidth, PanelHeight);

        speaker = MushroomUI.Text("Speaker", panel, "", 22f, NpcColor);
        speaker.fontStyle = FontStyles.Bold;
        speaker.alignment = TextAlignmentOptions.MidlineLeft;

        speech = MushroomUI.Text("Speech", panel, "", 23f, Color.white);
        speech.alignment = TextAlignmentOptions.TopLeft;
        speech.textWrappingMode = TextWrappingModes.Normal;
        speech.overflowMode = TextOverflowModes.Overflow;

        hint = MushroomUI.Text("Hint", panel, "", 15f, new Color(1f, 1f, 1f, .65f));
        hint.alignment = TextAlignmentOptions.MidlineLeft;

        // The green Next/Close area looks like the other levels. The original
        // NPC script already handles all left clicks, so no extra Button
        // callback is registered (otherwise one click could skip two lines).
        Image nextImage = MushroomUI.Image("Next", panel, ButtonColor);
        nextImage.raycastTarget = false;
        nextArea = nextImage.rectTransform;
        nextLabel = MushroomUI.Text("Label", nextArea, "", 20f, Color.white);
        nextLabel.alignment = TextAlignmentOptions.Center;
        MushroomUI.Fill(nextLabel.rectTransform, 8f);
    }

    void Present(string name, string line, bool last)
    {
        if (root == null) Build();
        root.SetActive(true);

        string body = line ?? "";
        bool playerSpeaks = body.TrimStart().StartsWith("You:", System.StringComparison.OrdinalIgnoreCase);
        speaker.text = playerSpeaks ? "You" : name;
        speaker.color = playerSpeaks ? PlayerColor : NpcColor;
        speech.text = body;
        hint.text = "[SPACE / Click] " + (last ? "Close" : "Continue") + "    |    [E] Skip dialogue";
        nextLabel.text = last ? "Close" : "Next";

        // Keep the shared 210px panel for normal lines; expand it for longer
        // passages instead of cutting the original dialogue text.
        float speechHeight = Mathf.Max(106f, Mathf.Ceil(speech.GetPreferredValues(body, TextWidth, 0f).y) + 4f);
        float height = PanelHeight + speechHeight - 106f;
        panel.sizeDelta = new Vector2(PanelWidth, height);
        Place(speaker.rectTransform, 30f, 10f, TextWidth, 28f);
        Place(speech.rectTransform, 30f, 40f, TextWidth, speechHeight);
        Place(hint.rectTransform, 30f, height - 54f, 800f, 40f);
        Place(nextArea, PanelWidth - 250f, height - 54f, 220f, 40f);
    }

    static void Place(RectTransform rect, float left, float top, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(left, -top);
        rect.sizeDelta = new Vector2(width, height);
    }

    void HidePanel()
    {
        if (root != null) root.SetActive(false);
    }

    void LateUpdate()
    {
        // Also hide if the NPC component is disabled independently.
        if (root != null && root.activeSelf && (owner == null || !owner.isActiveAndEnabled))
            HidePanel();
    }

    void OnDisable() => HidePanel();
    void OnDestroy()
    {
        if (root != null) Destroy(root);
    }
}
