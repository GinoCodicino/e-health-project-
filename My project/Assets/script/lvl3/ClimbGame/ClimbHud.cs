using UnityEngine;

/// <summary>
/// Mini-game UI, drawn with OnGUI: vertical stamina gauge on the left, altitude and weather,
/// section announcement, gust warning and controls reminder.
/// Everything scales with the screen height (designed for 1080p).
/// </summary>
public class ClimbHud : MonoBehaviour
{
    [SerializeField] private LaneClimber climber;
    [SerializeField] private ClimbWeather weather;
    [SerializeField] private HazardSpawner spawner;

    [Header("Style (empty = loaded from Resources/ClimbGame)")]
    [SerializeField] private Font font;
    [Tooltip("Frame of the stamina gauge (made in Blender), drawn over the fill.")]
    [SerializeField] private Texture2D staminaFrame;
    [Tooltip("Where the fill goes inside the frame image (normalized, y from the top).")]
    [SerializeField] private Rect fillArea = new Rect(0.3f, 0.22f, 0.4f, 0.72f);
    [Tooltip("Gauge height, as a fraction of the screen height.")]
    [SerializeField] private float gaugeHeight = 0.5f;

    /// <summary>Summit altitude, shown in "x / summit m".</summary>
    public float SummitHeight { get; set; } = 120f;
    /// <summary>False = no more announcements (after victory).</summary>
    public bool ShowBanners { get; set; } = true;

    static readonly Color Full = new Color(0.35f, 0.85f, 0.45f);
    static readonly Color Empty = new Color(0.92f, 0.22f, 0.18f);
    static readonly Color Accent = new Color(1f, 0.82f, 0.25f);

    private string banner;
    private float bannerTimer, shownStamina = 1f;
    private GUIStyle hudStyle, smallStyle, bannerStyle, arrowStyle;
    private int styledFor = -1;

    /// <summary>Shows a large message at the upper middle of the screen for duration seconds.</summary>
    public void ShowBanner(string text, float duration)
    {
        banner = text;
        bannerTimer = duration;
    }

    private void Awake()
    {
        if (font == null) font = Resources.Load<Font>("ClimbGame/HudFont");
        if (staminaFrame == null) staminaFrame = Resources.Load<Texture2D>("ClimbGame/StaminaFrame");
    }

    private void Update()
    {
        bannerTimer -= Time.deltaTime;
        // The gauge glides instead of jumping (hits, bottles).
        shownStamina = Mathf.MoveTowards(shownStamina, climber.Stamina.Normalized, Time.deltaTime * 1.5f);
    }

    private void BuildStyles(float s)
    {
        styledFor = Screen.height;
        hudStyle = new GUIStyle(GUI.skin.label)
        {
            font = font, fontSize = Mathf.RoundToInt(30 * s), alignment = TextAnchor.MiddleLeft,
            normal = { textColor = Color.white }
        };
        smallStyle = new GUIStyle(hudStyle) { fontSize = Mathf.RoundToInt(20 * s) };
        bannerStyle = new GUIStyle(hudStyle) { fontSize = Mathf.RoundToInt(72 * s), alignment = TextAnchor.MiddleCenter };
        arrowStyle = new GUIStyle(bannerStyle) { fontSize = Mathf.RoundToInt(54 * s), normal = { textColor = Accent } };
    }

    private void OnGUI()
    {
        float s = Screen.height / 1080f;
        if (hudStyle == null || styledFor != Screen.height) BuildStyles(s);

        DrawStaminaGauge(s);

        // Altitude and weather, top-left next to the gauge.
        float x = 140f * s, y = 30f * s;
        float altitude = Mathf.Clamp(climber.Height, 0f, SummitHeight);
        Shadowed(new Rect(x, y, 600f * s, 40f * s), $"{altitude:0} / {SummitHeight:0} m", hudStyle);
        if (weather.Current != null)
            Shadowed(new Rect(x, y + 40f * s, 600f * s, 30f * s), weather.Current.name.ToUpper(), smallStyle, Accent);

        // Announcement (new section, fall)
        if (ShowBanners && bannerTimer > 0f && !string.IsNullOrEmpty(banner))
        {
            float a = Mathf.Clamp01(bannerTimer * 2f);   // fades out in the last half second
            Shadowed(new Rect(0, Screen.height * 0.18f, Screen.width, 90f * s), banner.ToUpper(), bannerStyle, new Color(1f, 1f, 1f, a));
        }

        // Incoming gust
        GustHazard gust = spawner.ActiveGust;
        if (gust != null && gust.IsWarning)
        {
            string arrows = gust.Direction > 0 ? "GUST  >>>" : "<<<  GUST";
            Shadowed(new Rect(0, Screen.height * 0.3f, Screen.width, 70f * s), arrows, arrowStyle, Accent);
        }

        var controls = new GUIStyle(smallStyle) { alignment = TextAnchor.MiddleCenter };
        Shadowed(new Rect(0, Screen.height - 50f * s, Screen.width, 30f * s),
                 "LEFT / RIGHT : change lane     ·     ESC : quit", controls, new Color(1f, 1f, 1f, 0.8f));
    }

    // Vertical gauge on the left, vertically centered; fills from the bottom.
    private void DrawStaminaGauge(float s)
    {
        float h = Screen.height * gaugeHeight;
        float w = staminaFrame != null ? h * staminaFrame.width / staminaFrame.height : 60f * s;
        var frame = new Rect(30f * s, (Screen.height - h) * 0.5f, w, h);

        Rect inner = staminaFrame != null
            ? new Rect(frame.x + fillArea.x * w, frame.y + fillArea.y * h, fillArea.width * w, fillArea.height * h)
            : new Rect(frame.x + 6f * s, frame.y + 6f * s, w - 12f * s, h - 12f * s);

        float k = Mathf.Clamp01(shownStamina);
        Color fill = Color.Lerp(Empty, Full, k);
        // Pulses when almost empty.
        if (k < 0.25f) fill = Color.Lerp(fill, Color.white, (Mathf.Sin(Time.time * 10f) + 1f) * 0.2f);

        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(inner, Texture2D.whiteTexture);
        GUI.color = fill;
        float fh = inner.height * k;
        GUI.DrawTexture(new Rect(inner.x, inner.yMax - fh, inner.width, fh), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (staminaFrame != null)
            GUI.DrawTexture(frame, staminaFrame, ScaleMode.StretchToFill, true);

        var label = new GUIStyle(smallStyle) { alignment = TextAnchor.UpperCenter };
        Shadowed(new Rect(frame.x - 20f * s, frame.yMax + 8f * s, w + 40f * s, 30f * s), "ENERGY", label);
    }

    private static void Shadowed(Rect r, string text, GUIStyle style) => Shadowed(r, text, style, style.normal.textColor);

    private static void Shadowed(Rect r, string text, GUIStyle style, Color color)
    {
        Color old = style.normal.textColor;
        float o = Mathf.Max(2f, style.fontSize / 18f);
        style.normal.textColor = new Color(0f, 0f, 0f, 0.7f * color.a);
        GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), text, style);
        style.normal.textColor = color;
        GUI.Label(r, text, style);
        style.normal.textColor = old;
    }
}
