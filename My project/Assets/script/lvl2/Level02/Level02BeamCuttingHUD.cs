using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Level02.BridgeMission;

/// <summary>
/// Replaces only the floating 3D instruction label during the beam minigame
/// with a compact, responsive, non-interactive screen overlay.
/// Attach to the same object as BeamCuttingGame.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(BeamCuttingGame))]
[DefaultExecutionOrder(200)]
public sealed class Level02BeamCuttingHUD : MonoBehaviour
{
    [Header("Pannello minigioco")]
    [SerializeField, Range(450f, 1050f)] private float maximumWidth = 850f;
    [SerializeField, Range(8f, 40f)] private float topMargin = 18f;
    [SerializeField] private Color panelColor = new Color(.025f, .065f, .04f, .85f);
    [SerializeField] private Color titleColor = new Color(1f, .85f, .4f);
    [SerializeField] private Color textColor = Color.white;

    private BeamCuttingGame game;
    private TextMeshPro worldLabel;
    private MeshRenderer worldRenderer;
    private bool rendererWasForcedOff, rendererHidden;
    private GameObject hud;
    private RectTransform canvasRect, safeRect, panel;
    private TextMeshProUGUI heading, instructions;

    private void Awake() => game = GetComponent<BeamCuttingGame>();

    private void LateUpdate()
    {
        if (game == null || !game.isActiveAndEnabled || !game.IsPlaying)
        {
            Hide();
            return;
        }

        // Original BeamCuttingGame.Build creates this direct child at runtime.
        // Reacquire when ResetGame has recreated the visual.
        if (worldLabel == null)
        {
            RestoreWorldLabel();
            Transform child = transform.Find("Label");
            if (child != null)
                worldLabel = child.GetComponent<TextMeshPro>();
            if (worldLabel == null) return;
            worldRenderer = worldLabel.GetComponent<MeshRenderer>();
        }

        if (hud == null) CreateHud();
        if (hud == null) return;
        if (!hud.activeSelf) hud.SetActive(true);

        // Keep the original TMP component alive so the minigame updates its
        // title, cut count, instructions and hit/miss feedback as before.
        if (worldRenderer != null)
        {
            if (!rendererHidden)
                rendererWasForcedOff = worldRenderer.forceRenderingOff;
            worldRenderer.forceRenderingOff = true;
            rendererHidden = true;
        }

        Layout();
        string title = game.title ?? "";
        string original = worldLabel.text ?? "";
        string body = original;
        if (body.StartsWith(title + "\n", StringComparison.Ordinal))
            body = body.Substring(title.Length + 1);
        else if (body == title)
            body = "";
        // The world text uses a relative size tag; the HUD has its own size.
        body = body.Replace("<size=70%>", "").Replace("</size>", "").Trim();
        if (heading.text != title) heading.text = title;
        if (instructions.text != body) instructions.text = body;
        instructions.color = body == game.okText
            ? new Color(.67f, .96f, .66f)
            : body == game.missText ? new Color(1f, .77f, .60f) : textColor;
    }

    private void CreateHud()
    {
        hud = new GameObject("BeamCuttingHUD_Level02",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        SceneManager.MoveGameObjectToScene(hud, gameObject.scene);
        Canvas canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
        canvasRect = hud.GetComponent<RectTransform>();

        safeRect = NewRect("SafeArea", canvasRect);
        safeRect.anchorMin = Vector2.zero;
        safeRect.anchorMax = Vector2.one;
        safeRect.offsetMin = safeRect.offsetMax = Vector2.zero;

        panel = NewRect("InstructionsPanel", safeRect);
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, 1f);
        panel.pivot = new Vector2(.5f, 1f);
        Image image = panel.gameObject.AddComponent<Image>();
        image.color = panelColor;
        image.raycastTarget = false;

        heading = CreateText("Title", 23f, 16f, titleColor, FontStyles.Bold);
        instructions = CreateText("Status", 19f, 13f, textColor, FontStyles.Normal);
        // No GraphicRaycaster or interactive controls: space, mouse, Esc
        // remain handled exclusively by BeamCuttingGame.
    }

    private TextMeshProUGUI CreateText(string name, float max, float min,
                                      Color color, FontStyles style)
    {
        RectTransform rect = NewRect(name, panel);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (worldLabel != null && worldLabel.font != null)
            label.font = worldLabel.font;
        label.fontSize = max;
        label.enableAutoSizing = true;
        label.fontSizeMin = min;
        label.fontSizeMax = max;
        label.fontStyle = style;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Truncate;
        label.raycastTarget = false;
        return label;
    }

    private void Layout()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        Rect safe = Screen.safeArea;
        safeRect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        safeRect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        safeRect.offsetMin = safeRect.offsetMax = Vector2.zero;

        float width = Mathf.Min(maximumWidth, Mathf.Max(1f, canvasRect.rect.width * safe.width / Screen.width - 32f));
        panel.anchoredPosition = new Vector2(0f, -topMargin);
        float headerHeight = width < 500f ? 48f : 34f;
        float bodyHeight = width < 500f ? 80f : 62f;
        panel.sizeDelta = new Vector2(width, 20f + headerHeight + bodyHeight);
        TopRow(heading.rectTransform, 14f, 8f, headerHeight);
        TopRow(instructions.rectTransform, 14f, 10f + headerHeight, bodyHeight);
    }

    private static RectTransform NewRect(string name, RectTransform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        var rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static void TopRow(RectTransform rect, float margin, float top, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(.5f, 1f);
        rect.sizeDelta = new Vector2(-2f * margin, height);
        rect.anchoredPosition = new Vector2(0f, -top);
    }

    private void RestoreWorldLabel()
    {
        if (rendererHidden && worldRenderer != null)
            worldRenderer.forceRenderingOff = rendererWasForcedOff;
        rendererHidden = false;
    }

    private void Hide()
    {
        RestoreWorldLabel();
        if (hud != null && hud.activeSelf) hud.SetActive(false);
    }

    private void OnDisable() => Hide();

    private void OnDestroy()
    {
        Hide();
        if (hud != null) Destroy(hud);
    }
}
