using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Restyles only the runtime dialogue pages of level 02 using the
/// visual language of level 03's DialogueRunner. No quest logic is changed.
/// Lines that start with "You:" are spoken by the grandson: the name above the
/// text becomes Player Name and the "You:" prefix is removed from the text.
/// </summary>
[DisallowMultipleComponent]
public sealed class Level02DialogueStyle : MonoBehaviour
{
    private static readonly string[] CanvasNames =
        { "ForestQuest_UI", "BridgeQuest_UI", "DeerRescue_UI" };

    [Header("Stile comune ai livelli")]
    [SerializeField] private Color panelColor = new Color(.025f, .065f, .04f, .85f);
    [SerializeField] private Color buttonColor = new Color(.20f, .35f, .23f, 1f);
    [SerializeField] private Color npcColor = new Color(1f, .85f, .4f);
    [SerializeField] private Color playerColor = new Color(.62f, .9f, .62f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private bool showPlayerName = true;
    [Tooltip("Nome mostrato sopra le battute del nipote (le righe che iniziano con \"You:\").")]
    [SerializeField] private string playerName = "You";
    [Tooltip("Toglie \"You:\" dal testo delle battute del nipote, visto che il nome è già sopra.")]
    [SerializeField] private bool hidePlayerPrefix = true;

    private sealed class PageState
    {
        public RectTransform page;
        public TMP_Text speaker;
        public TMP_Text speech;
        public string npcName;
        public readonly List<Button> buttons = new List<Button>();
        public bool choices;
        public float width = -1f;
        public string lastSpeech;
    }

    private readonly GameObject[] roots = new GameObject[CanvasNames.Length];
    private readonly PageState[] states = new PageState[CanvasNames.Length];
    private float nextSearch;

    private void LateUpdate()
    {
        bool search = Time.unscaledTime >= nextSearch;
        if (search) nextSearch = Time.unscaledTime + .4f;

        for (int i = 0; i < CanvasNames.Length; i++)
        {
            if (roots[i] == null && search)
            {
                GameObject candidate = GameObject.Find(CanvasNames[i]);
                if (candidate != null && candidate.scene == gameObject.scene)
                    roots[i] = candidate;
            }
            if (roots[i] == null || !roots[i].activeInHierarchy) continue;

            RectTransform page = CurrentDialoguePage(roots[i].transform);
            if (page == null) { states[i] = null; continue; }

            PageState state = states[i];
            if (state == null || state.page != page)
            {
                state = ReadPage(page);
                states[i] = state;
            }
            if (state == null) continue;

            RectTransform canvasRect = page.parent as RectTransform;
            float available = canvasRect != null ? canvasRect.rect.width : 1280f;
            if (available < 10f) continue;
            float width = Mathf.Min(1100f, available - 36f);
            if (!Mathf.Approximately(width, state.width)) Layout(state, width);
            UpdateSpeaker(state);
        }
    }

    private static RectTransform CurrentDialoguePage(Transform root)
    {
        foreach (Transform child in root)
        {
            if (child.name != "Page" || !child.gameObject.activeInHierarchy) continue;
            if (child.Find("PushTrack") != null) continue; // mini-game for roof pieces
            RectTransform rect = child as RectTransform;
            if (rect == null) continue;
            // Fullscreen quest minigames use centred anchors; leave them alone.
            if (Mathf.Abs(rect.anchorMin.y) > .01f || Mathf.Abs(rect.anchorMax.y) > .01f ||
                Mathf.Abs(rect.pivot.y) > .01f) continue;
            return rect;
        }
        return null;
    }

    private static PageState ReadPage(RectTransform page)
    {
        var state = new PageState { page = page };
        var labels = new List<TMP_Text>();
        foreach (Transform child in page)
        {
            if (!child.gameObject.activeSelf) continue;
            Button button = child.GetComponent<Button>();
            if (button != null) { state.buttons.Add(button); continue; }
            TMP_Text label = child.GetComponent<TMP_Text>();
            if (label != null) labels.Add(label);
        }
        // Precisely the two direct text labels of the dialogue pages.
        // No changes to other UI panels or to minigames.
        if (labels.Count != 2 || state.buttons.Count == 0) return null;
        state.speaker = labels[0];
        state.speech = labels[1];
        state.npcName = state.speaker.text;
        bool hasNext = false;
        foreach (Button button in state.buttons)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null && label.text.Trim().StartsWith("Next", System.StringComparison.OrdinalIgnoreCase))
                hasNext = true;
        }
        state.choices = !hasNext;
        return state;
    }

    private void Layout(PageState state, float width)
    {
        state.width = width;
        RectTransform panel = state.page;
        int count = state.buttons.Count;
        float height = state.choices ? 158f + count * 46f + 10f : 210f;
        // Same width, margin, colours and text sizes as DialogueRunner in level 03.
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, 0f);
        panel.pivot = new Vector2(.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 20f);
        panel.sizeDelta = new Vector2(width, height);
        Image background = panel.GetComponent<Image>();
        if (background != null) background.color = panelColor;

        SetRect(state.speaker.rectTransform, 30f, 10f, width - 60f, 28f);
        state.speaker.fontSize = 22f;
        state.speaker.fontStyle = FontStyles.Bold;
        state.speaker.color = npcColor;
        state.speaker.alignment = TextAlignmentOptions.MidlineLeft;

        SetRect(state.speech.rectTransform, 30f, 40f, width - 60f, 106f);
        state.speech.fontSize = 23f;
        state.speech.enableAutoSizing = true;
        state.speech.fontSizeMin = 18f;
        state.speech.fontSizeMax = 23f;
        state.speech.alignment = TextAlignmentOptions.TopLeft;
        state.speech.textWrappingMode = TextWrappingModes.Normal;
        state.speech.color = textColor;
        state.speech.overflowMode = TextOverflowModes.Truncate;

        for (int i = 0; i < count; i++)
        {
            Button button = state.buttons[i];
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null) continue;
            RectTransform rect = button.transform as RectTransform;
            if (rect == null) continue;

            if (state.choices)
            {
                SetRect(rect, 30f, 158f + i * 46f, width - 60f, 40f);
                label.alignment = TextAlignmentOptions.MidlineLeft;
            }
            else
            {
                float buttonWidth = Mathf.Min(220f, (width - 80f) * .5f);
                bool left = label.text.Trim().Equals("Close", System.StringComparison.OrdinalIgnoreCase);
                SetRect(rect, left ? 30f : width - 30f - buttonWidth, height - 54f, buttonWidth, 40f);
                label.alignment = TextAlignmentOptions.Center;
            }

            Image image = button.targetGraphic as Image;
            if (image != null) image.color = buttonColor;
            label.color = textColor;
            label.fontSize = 20f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 15f;
            label.fontSizeMax = 20f;
            label.margin = new Vector4(14f, 0f, 14f, 0f);
            label.textWrappingMode = TextWrappingModes.Normal;
        }
    }

    private static void SetRect(RectTransform rect, float left, float top, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(left, -top);
        rect.sizeDelta = new Vector2(width, height);
    }

    private void UpdateSpeaker(PageState state)
    {
        string speech = state.speech.text ?? "";
        if (state.lastSpeech == speech) return;
        string trimmed = speech.TrimStart();
        bool playerSpeaking = showPlayerName && trimmed.StartsWith("You:", System.StringComparison.OrdinalIgnoreCase);
        if (playerSpeaking && hidePlayerPrefix)
        {
            // Removes only the "You:" prefix. The typewriters reveal text through
            // maxVisibleCharacters, which is not touched here, so they keep working.
            speech = trimmed.Substring(4).TrimStart();
            state.speech.text = speech;
        }
        state.lastSpeech = speech;
        state.speaker.text = playerSpeaking ? playerName : state.npcName;
        state.speaker.color = playerSpeaking ? playerColor : npcColor;
    }
}