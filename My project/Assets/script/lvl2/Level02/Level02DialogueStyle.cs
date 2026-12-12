using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Restyles only the runtime dialogue pages of level 02 using the
/// visual language of level 03's DialogueRunner. No quest logic is changed.
/// Lines that start with "You:" are spoken by the grandson: the name above the
/// text becomes Player Name and the "You:" prefix is removed from the text.
/// Keyboard only, like level 03 (there is no cursor during play):
/// answers are numbered "1.", "2.", "3." and picked with the keys 1, 2, 3;
/// single lines advance with Space; E skips narration (Esc still closes).
/// </summary>
[DisallowMultipleComponent]
public sealed class Level02DialogueStyle : MonoBehaviour
{
    private static readonly string[] CanvasNames =
        { "ForestQuest_UI", "BridgeQuest_UI", "DeerRescue_UI" };

    private static readonly Key[] DigitKeys =
        { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
    private static readonly Key[] NumpadKeys =
        { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };
    private const string HintName = "KeyHint";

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

    [Header("Tastiera (niente cursore, come nel livello 3)")]
    [Tooltip("Risposte numerate 1. 2. 3. e scelte con i tasti 1, 2, 3 (anche dal tastierino numerico).")]
    [SerializeField] private bool numberKeysForChoices = true;
    [Tooltip("Barra spaziatrice = Next nelle battute singole. Il pulsante Close viene nascosto (Esc chiude ancora).")]
    [SerializeField] private bool spaceForNext = true;
    [Tooltip("Scritta accanto al pulsante Next.")]
    [SerializeField] private string nextHint = "Space: next";

    private sealed class PageState
    {
        public RectTransform page;
        public TMP_Text speaker;
        public TMP_Text speech;
        public TMP_Text hint;
        public Button next;
        public string npcName;
        public readonly List<Button> buttons = new List<Button>();
        public bool choices;
        public float width = -1f;
        public string lastSpeech;
        public bool wasComplete;
    }

    private readonly GameObject[] roots = new GameObject[CanvasNames.Length];
    private readonly PageState[] states = new PageState[CanvasNames.Length];
    private float nextSearch;
    private Level02DialogueSkip skip;

    private void Awake()
    {
        skip = GetComponent<Level02DialogueSkip>();
        if (skip == null)
        {
            foreach (var existing in FindObjectsByType<Level02DialogueSkip>(FindObjectsSortMode.None))
            {
                if (existing.gameObject.scene == gameObject.scene)
                { skip = existing; break; }
            }
        }
        // The existing style component is enough: no new Inspector setup.
        if (skip == null) skip = gameObject.AddComponent<Level02DialogueSkip>();
        skip.enabled = true;
    }

    private void LateUpdate()
    {
        bool search = Time.unscaledTime >= nextSearch;
        if (search) nextSearch = Time.unscaledTime + .4f;

        // E may create a dialogue canvas for the first time in Update.
        // Discover it now, without waiting for the periodic search.
        bool openingInput = Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame;

        for (int i = 0; i < CanvasNames.Length; i++)
        {
            if (roots[i] == null && (search || openingInput))
            {
                GameObject candidate = GameObject.Find(CanvasNames[i]);
                if (candidate != null && candidate.scene == gameObject.scene)
                    roots[i] = candidate;
            }

            PageState previous = states[i];
            PageState state = RefreshPage(i);
            if (state == null) continue;
            bool alreadyOpen = previous == state;

            // E that opened this page must not immediately skip it.
            if (alreadyOpen && skip != null && skip.isActiveAndEnabled &&
                skip.TrySkip(roots[i], state.page))
            {
                // Skipping can replace the page synchronously. Apply the
                // common style before rendering, without processing E again.
                state = RefreshPage(i);
                if (state != null) state.wasComplete = IsComplete(state.speech);
                return;
            }

            if (HandleKeys(state))
            {
                // Next and numbered choices can destroy the current page
                // and create a new unstyled one in this very LateUpdate.
                // Refresh the new page immediately (also refreshes speaker
                // when Next changes only the text). Never replay the input.
                state = RefreshPage(i);
            }
            if (state != null) state.wasComplete = IsComplete(state.speech);
        }
    }

    private PageState RefreshPage(int i)
    {
        GameObject root = roots[i];
        if (root == null || !root.activeInHierarchy)
        { states[i] = null; return null; }

        RectTransform page = CurrentDialoguePage(root.transform);
        if (page == null) { states[i] = null; return null; }

        PageState state = states[i];
        if (state == null || state.page != page)
        {
            state = ReadPage(page);
            states[i] = state;
        }
        if (state == null) return null;

        RectTransform canvasRect = page.parent as RectTransform;
        float available = canvasRect != null ? canvasRect.rect.width : 1280f;
        // A newly created canvas may not yet have its final rect this frame.
        // Still style the page now; normal layout corrects the width next frame.
        if (available < 10f) available = 1280f;
        float width = Mathf.Min(1100f, available - 36f);
        if (!Mathf.Approximately(width, state.width)) Layout(state, width);
        UpdateSpeaker(state);
        UpdateHint(state, root);
        return state;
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

    private PageState ReadPage(RectTransform page)
    {
        var state = new PageState { page = page };
        var labels = new List<TMP_Text>();
        foreach (Transform child in page)
        {
            if (!child.gameObject.activeSelf || child.name == HintName) continue;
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
        foreach (Button button in state.buttons)
            if (ButtonText(button).StartsWith("Next", System.StringComparison.OrdinalIgnoreCase))
                state.next = button;
        state.choices = state.next == null;

        if (!state.choices)
        {
            // Single line: only "Next", like level 03. Esc still closes the dialogue.
            if (spaceForNext)
            {
                for (int i = state.buttons.Count - 1; i >= 0; i--)
                {
                    if (!ButtonText(state.buttons[i]).Equals("Close", System.StringComparison.OrdinalIgnoreCase)) continue;
                    state.buttons[i].gameObject.SetActive(false);
                    state.buttons.RemoveAt(i);
                }
            }
            TMP_Text nextLabel = state.next.GetComponentInChildren<TMP_Text>(true);
            if (nextLabel != null) nextLabel.text = "Next";
        }
        else if (numberKeysForChoices)
        {
            // Answers: "1. ...", "2. ...", "3. ..." picked with the number keys.
            for (int i = 0; i < state.buttons.Count && i < DigitKeys.Length; i++)
            {
                TMP_Text label = state.buttons[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                    label.text = (i + 1) + ". " + Level02DialogueSkip.Unnumbered(label.text);
            }
        }
        return state;
    }

    private static string ButtonText(Button button)
    {
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        return label != null && label.text != null ? label.text.Trim() : "";
    }

    private void Layout(PageState state, float width)
    {
        state.width = width;
        RectTransform panel = state.page;
        int count = state.buttons.Count;
        float height = state.choices ? 158f + count * 46f + 42f : 210f;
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
        if (state.lastSpeech == null) state.speaker.color = npcColor;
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

        float buttonWidth = Mathf.Min(220f, (width - 80f) * .5f);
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

        // A nested hint leaves exactly two direct TMP labels on Page.
        // This is required both by the speech audio and the skip detector.
        if (state.hint == null) state.hint = CreateHint(state);
        var hintRect = (RectTransform)state.hint.transform.parent;
        if (state.choices)
            SetRect(hintRect, 30f, height - 38f, width - 60f, 30f);
        else
            SetRect(hintRect, 30f, height - 54f, width - 76f - buttonWidth, 40f);
    }

    private TMP_Text CreateHint(PageState state)
    {
        var container = new GameObject(HintName, typeof(RectTransform));
        container.transform.SetParent(state.page, false);
        var go = new GameObject("Shortcuts", typeof(RectTransform));
        go.transform.SetParent(container.transform, false);
        var hint = go.AddComponent<TextMeshProUGUI>();
        hint.font = state.speech.font;
        hint.fontSize = 15f;
        hint.enableAutoSizing = true;
        hint.fontSizeMin = 11f;
        hint.fontSizeMax = 15f;
        hint.color = new Color(textColor.r, textColor.g, textColor.b, .75f);
        hint.alignment = TextAlignmentOptions.MidlineLeft;
        hint.raycastTarget = false;
        MushroomUI.Fill(hint.rectTransform);
        return hint;
    }

    private void UpdateHint(PageState state, GameObject root)
    {
        if (state.hint == null) return;
        string controls = "";
        if (state.choices && numberKeysForChoices)
        {
            int n = Mathf.Min(state.buttons.Count, DigitKeys.Length);
            controls = (n == 1 ? "[1]" : "[1-" + n + "]") + " Choose answer";
            if (!IsComplete(state.speech)) controls = "[SPACE] Show text    |    " + controls;
        }
        else if (!state.choices && spaceForNext)
            controls = nextHint == "Space: next" || string.IsNullOrEmpty(nextHint)
                ? "[SPACE] Continue" : nextHint;
        if (skip != null && skip.isActiveAndEnabled && skip.CanSkip(root, state.page))
            controls += (controls.Length == 0 ? "" : "    |    ") + skip.ShortcutHint;
        state.hint.text = controls;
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

    // Keys 1, 2, 3... pick an answer; Space presses Next.
    private bool HandleKeys(PageState state)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return false;
        if (state.choices)
        {
            if (!numberKeysForChoices) return false;
            for (int i = 0; i < state.buttons.Count && i < DigitKeys.Length; i++)
            {
                if (!keyboard[DigitKeys[i]].wasPressedThisFrame && !keyboard[NumpadKeys[i]].wasPressedThisFrame) continue;
                Press(state.buttons[i]);
                return true;
            }
            return false;
        }
        if (!spaceForNext || state.next == null || !keyboard.spaceKey.wasPressedThisFrame) return false;
        // Preserve the original two-step Space behavior: reveal first,
        // advance only if allowed by the existing completion check.
        if (state.wasComplete || !IsComplete(state.speech))
        {
            Press(state.next);
            return true;
        }
        return false;
    }

    private static void Press(Button button)
    {
        if (button != null && button.isActiveAndEnabled && button.interactable) button.onClick.Invoke();
    }

    private static bool IsComplete(TMP_Text text)
    {
        return text == null || text.maxVisibleCharacters >= text.textInfo.characterCount;
    }
}