using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Level02.BridgeMission;

/// <summary>
/// E skips the full current Level 02 narration while invoking the original
/// Next callbacks, including mission transitions. Does not skip minigames.
/// Invoked by Level02DialogueStyle, which also displays the keyboard hint.
/// </summary>
[DisallowMultipleComponent]
public sealed class Level02DialogueSkip : MonoBehaviour
{
    static readonly string[] RootNames =
        { "ForestQuest_UI", "BridgeQuest_UI", "DeerRescue_UI" };

    [Header("Skip dialogue")]
    [SerializeField] Key skipKey = Key.E;
    [Tooltip("If true, E also selects the known positive mission offer. If false, leave the final yes/later choice to the player.")]
    [SerializeField] bool acceptMissionOnSkip = true;
    [SerializeField] string hintText = "Press E to skip dialogue";
    [SerializeField] Color hintColor = new Color(1f, .85f, .4f);
    [SerializeField, Range(12f, 24f)] float hintFontSize = 17f;

    public string ShortcutHint =>
        string.IsNullOrEmpty(hintText) || hintText == "Press E to skip dialogue"
            ? "[" + skipKey.ToString().ToUpperInvariant() + "] Skip dialogue" : hintText;

    static int RootIndex(GameObject root)
    {
        return root == null ? -1 : Array.IndexOf(RootNames, root.name);
    }

    public bool CanSkip(GameObject root, RectTransform page)
    {
        return FindPage(root, out _) == page && CanSkip(page, RootIndex(root));
    }

    public bool TrySkip(GameObject root, RectTransform page)
    {
        if (Keyboard.current == null || !Keyboard.current[skipKey].wasPressedThisFrame ||
            !CanSkip(root, page)) return false;
        SkipConversation(root, RootIndex(root));
        return true;
    }

    public static string Unnumbered(string caption)
    {
        caption = (caption ?? "").Trim();
        int i = 0;
        while (i < caption.Length && char.IsDigit(caption[i])) i++;
        if (i > 0 && i < caption.Length && caption[i] == '.')
            return caption.Substring(i + 1).TrimStart();
        return caption;
    }

    static RectTransform FindPage(GameObject root, out TMP_Text speech)
    {
        speech = null;
        if (root == null || !root.activeInHierarchy) return null;
        foreach (Transform child in root.transform)
        {
            if (child.name != "Page" || !child.gameObject.activeInHierarchy ||
                child.Find("PushTrack") != null) continue;

            RectTransform panel = child as RectTransform;
            // All three original dialogue panels are bottom anchored.
            // Full-screen mushroom, bridge etc. games are centered.
            if (panel == null || Mathf.Abs(panel.anchorMin.y) > .01f ||
                Mathf.Abs(panel.anchorMax.y) > .01f ||
                Mathf.Abs(panel.pivot.y) > .01f) continue;

            int labels = 0;
            TMP_Text candidate = null;
            foreach (Transform item in child)
            {
                if (!item.gameObject.activeInHierarchy || item.name == "KeyHint") continue;
                TMP_Text label = item.GetComponent<TMP_Text>();
                if (label == null) continue;
                if (++labels == 2) candidate = label;
            }
            if (labels != 2 || candidate == null) continue;
            speech = candidate;
            return panel;
        }
        return null;
    }

    static string Caption(Button button)
    {
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        return label != null ? Unnumbered(label.text) : "";
    }

    static bool IsNext(Button button)
    {
        return Caption(button).StartsWith("Next", StringComparison.OrdinalIgnoreCase);
    }

    static Button FindNext(RectTransform page, bool active)
    {
        foreach (Transform child in page)
        {
            Button button = child.GetComponent<Button>();
            if (button == null || !button.enabled || !button.interactable ||
                child.gameObject.activeInHierarchy != active) continue;
            if (IsNext(button)) return button;
        }
        return null;
    }

    static Button FindChoice(RectTransform page, params string[] captions)
    {
        // Only known positive narrative choices are eligible.
        // Never invoke Close, Later or minigame controls.
        foreach (string caption in captions)
        {
            foreach (Transform child in page)
            {
                if (!child.gameObject.activeInHierarchy) continue;
                Button button = child.GetComponent<Button>();
                if (button == null || !button.isActiveAndEnabled ||
                    !button.IsInteractable()) continue;
                if (string.Equals(Caption(button), caption,
                    StringComparison.OrdinalIgnoreCase)) return button;
            }
        }
        return null;
    }

    static Button OpeningChoice(RectTransform page, int rootIndex)
    {
        // The first Peter/Noah question screen hides Next. All existing
        // branches converge on the same mission offer.
        if (FindNext(page, false) == null) return null;
        if (rootIndex == 0)
            return FindChoice(page, "I am your old friend's grandchild.",
                "Why are there so few mushrooms?", "Have you lived here long?");
        if (rootIndex == 1)
            return FindChoice(page, "Can I help you?", "What happened to the bridge?",
                "You knew my grandfather?");
        return null;
    }

    static Button MissionChoice(RectTransform page, int rootIndex)
    {
        switch (rootIndex)
        {
            case 0: return FindChoice(page, "Yes, I will help!", "Find mushrooms");
            case 1: return FindChoice(page, "I will find the woodcutter.");
            case 2: return FindChoice(page, "Let's pull together!");
            default: return null;
        }
    }

    bool CanSkip(RectTransform page, int rootIndex)
    {
        if (page == null || rootIndex < 0) return false;
        return FindNext(page, true) != null ||
            (rootIndex == 1 && NoahController(page) != null) ||
            OpeningChoice(page, rootIndex) != null ||
            (acceptMissionOnSkip && MissionChoice(page, rootIndex) != null);
    }

    static BridgeQuestController NoahController(RectTransform page)
    {
        foreach (var controller in FindObjectsByType<BridgeQuestController>(FindObjectsSortMode.None))
            if (controller.IsNoahNarration(page)) return controller;
        return null;
    }

    void SkipConversation(GameObject root, int rootIndex)
    {
        // Each Next click first reveals a typing line, then advances it.
        // The bounded loop processes those original callbacks in the same frame.
        // If a callback opens a game (or closes the canvas), FindPage returns null.
        for (int step = 0; step < 128; step++)
        {
            RectTransform page = FindPage(root, out TMP_Text speech);
            if (page == null) return;

            // The new LLM tree contains meaningful agreement/disagreement
            // answers. Skip to the existing mission offer without selecting
            // an answer or altering conversationScore.
            if (rootIndex == 1)
            {
                var noah = NoahController(page);
                if (noah != null && noah.TrySkipNoahNarration(page)) continue;
            }

            Button next = FindNext(page, true);
            if (next != null)
            {
                string beforeText = speech.text;
                int beforeVisible = speech.maxVisibleCharacters;
                next.onClick.Invoke();

                RectTransform after = FindPage(root, out TMP_Text afterSpeech);
                if (after == null) return;
                // A failed/unchanged callback should not be invoked over and over.
                if (after == page && afterSpeech == speech &&
                    afterSpeech.text == beforeText &&
                    afterSpeech.maxVisibleCharacters == beforeVisible) return;
                continue;
            }

            Button opening = OpeningChoice(page, rootIndex);
            if (opening != null)
            {
                // The normal hidden Next handler stops the typewriter,
                // permitting the original choice callback to run.
                Button hiddenNext = FindNext(page, false);
                if (hiddenNext != null) hiddenNext.onClick.Invoke();
                if (page == null || !page.gameObject.activeInHierarchy) continue;
                opening.onClick.Invoke();
                if (FindPage(root, out _) == page) return;
                continue;
            }

            // Optional: accept only the existing known affirmative offer.
            // Do not mark the mission completed or skip the minigame.
            if (acceptMissionOnSkip)
            {
                Button accept = MissionChoice(page, rootIndex);
                if (accept != null) accept.onClick.Invoke();
            }
            return;
        }
        Debug.LogWarning("[Level 02 Dialogue Skip] Safety limit reached; continue with Next.", this);
    }

}
