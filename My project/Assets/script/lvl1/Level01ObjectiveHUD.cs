using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Compatible with existing Level01ObjectiveHUD.Draw(this, "...") calls.
// NPCs and exit guidance still decide which objectives are active.
// The graphics are rendered by a Canvas rather than the IMGUI repaint pass.
[DisallowMultipleComponent]
public sealed class Level01ObjectiveHUD : MonoBehaviour
{
    private const float Margin = 20f;
    private const float BoxWidth = 510f;
    private const float BoxHeight = 72f;
    private const float Gap = 8f;

    private sealed class Entry
    {
        public MonoBehaviour owner;
        public RectTransform panel;
        public Text label;
        public int lastSeen;
    }

    private static Level01ObjectiveHUD instance;
    private readonly List<Entry> entries = new List<Entry>();
    private Font font;
    private Sprite boxSprite;
    private Color textColor = new Color(0.86f, 0.86f, 0.86f, 1f);
    private int fontSize = 18;
    private FontStyle fontStyle = FontStyle.Normal;
    private TextAnchor textAlignment = TextAnchor.UpperCenter;
    private RectOffset textPadding = new RectOffset(4, 4, 4, 4);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() { instance = null; }

    public static void Draw(MonoBehaviour owner, string objective)
    {
        if (!Application.isPlaying || !owner || !owner.isActiveAndEnabled ||
            string.IsNullOrEmpty(objective)) return;

        if (!instance)
        {
            var root = new GameObject("Level01_ObjectiveHUD_Runtime",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            if (owner.gameObject.scene.IsValid() && owner.gameObject.scene.isLoaded)
                SceneManager.MoveGameObjectToScene(root, owner.gameObject.scene);

            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80; // Above ordinary HUD, below minigames/dialogues.

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            // Match the fixed pixel dimensions of the Level 2 GUI.Box HUD.
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;

            instance = root.AddComponent<Level01ObjectiveHUD>();
            instance.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            instance.ReadOriginalBoxStyle();
        }

        instance.Report(owner, objective);
    }

    // Level 2 displays its objectives using the default GUI.skin.box.
    // Copy its appearance during the NPC's existing OnGUI call so this
    // Canvas keeps the old visual style without relying on IMGUI rendering.
    private void ReadOriginalBoxStyle()
    {
        if (Event.current == null) return;

        GUIStyle style = GUI.skin.box;
        if (style == null) return;

        font = style.font != null ? style.font :
            (GUI.skin.font != null ? GUI.skin.font : font);
        fontSize = 18; // Level 1: larger, readable objective text.
        fontStyle = style.fontStyle;
        textColor = style.normal.textColor;
        textAlignment = TextAnchor.MiddleCenter;
        textPadding = new RectOffset(Mathf.Max(8, style.padding.left), Mathf.Max(8, style.padding.right), Mathf.Max(6, style.padding.top), Mathf.Max(6, style.padding.bottom));

        Texture2D texture = style.normal.background;
        if (!texture) return;

        // Preserve the skin's border and rounded edges using a sliced sprite.
        RectOffset b = style.border;
        float sx = Mathf.Min(1f, texture.width / Mathf.Max(1f, b.left + b.right));
        float sy = Mathf.Min(1f, texture.height / Mathf.Max(1f, b.top + b.bottom));
        Vector4 border = new Vector4(b.left * sx, b.bottom * sy,
            b.right * sx, b.top * sy);
        boxSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    private void Report(MonoBehaviour owner, string objective)
    {
        Entry entry = null;
        foreach (Entry candidate in entries)
        {
            if (candidate.owner == owner)
            {
                entry = candidate;
                break;
            }
        }

        if (entry == null)
        {
            entry = CreateEntry(owner);
            entries.Add(entry);
            Layout();
        }

        entry.lastSeen = Time.frameCount;
        if (entry.label.text != objective)
            entry.label.text = objective;
    }

    private Entry CreateEntry(MonoBehaviour owner)
    {
        var panelObject = new GameObject("Objective_" + owner.name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform panel = panelObject.GetComponent<RectTransform>();
        panel.SetParent(transform, false);
        panel.anchorMin = panel.anchorMax = new Vector2(0f, 1f);
        panel.pivot = new Vector2(0f, 1f);
        panel.sizeDelta = new Vector2(Mathf.Min(BoxWidth, Mathf.Max(1f, Screen.width - Margin * 2f)), BoxHeight);

        Image background = panelObject.GetComponent<Image>();
        background.raycastTarget = false;
        if (boxSprite)
        {
            background.sprite = boxSprite;
            background.type = Image.Type.Sliced;
            background.color = Color.white;
        }
        else
        {
            // Fallback if the GUI skin has no usable background texture.
            background.color = new Color(0.20f, 0.20f, 0.20f, 0.25f);
            Outline outline = panelObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.12f, 0.12f, 0.40f);
            outline.effectDistance = new Vector2(1f, 1f);
        }

        var textObject = new GameObject("Text",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.SetParent(panel, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(textPadding.left, textPadding.bottom);
        textRect.offsetMax = new Vector2(-textPadding.right, -textPadding.top);
        Text label = textObject.GetComponent<Text>();
        label.font = font;
        label.fontSize = fontSize;
        label.fontStyle = fontStyle;
        label.alignment = textAlignment;
        label.color = textColor;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.resizeTextForBestFit = false;

        return new Entry { owner = owner, panel = panel, label = label, lastSeen = Time.frameCount };
    }

    private void LateUpdate()
    {
        bool changed = false;
        // The NPC OnGUI normally runs after LateUpdate. Give it one frame
        // to report again; remove completed/disabled objectives automatically.
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            Entry entry = entries[i];
            if (entry.owner && entry.owner.isActiveAndEnabled &&
                entry.lastSeen >= Time.frameCount - 1)
                continue;

            if (entry.panel)
            {
                entry.panel.gameObject.SetActive(false);
                Destroy(entry.panel.gameObject);
            }
            entries.RemoveAt(i);
            changed = true;
        }
        if (changed) Layout();
    }

    private void Layout()
    {
        for (int i = 0; i < entries.Count; i++)
            entries[i].panel.anchoredPosition =
                new Vector2(Margin, -Margin - i * (BoxHeight + Gap));
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (boxSprite) Destroy(boxSprite);
    }
}
