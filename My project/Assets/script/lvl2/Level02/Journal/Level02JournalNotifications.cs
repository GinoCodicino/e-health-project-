using UnityEngine;
using UnityEngine.UI;

// Add only to a new scene object in scene2, not to a shared prefab.
// Uses the existing journal events and quest marker without changing their scripts.
[DisallowMultipleComponent]
public sealed class Level02JournalNotifications : MonoBehaviour
{
    [Header("References (automatic if left empty)")]
    [SerializeField] JournalBookController_lvl2 journal;
    [SerializeField] Button bookButton;
    [SerializeField] ForestQuest peter;
    [Tooltip("Optional: a marker dedicated ONLY to Peter's initial objective.")]
    [SerializeField] QuestMarker existingPeterMarker;

    [Header("Unread notification")]
    [SerializeField] Color badgeColor = new Color(0.94f, 0.19f, 0.22f);
    [SerializeField, Range(0.1f, 0.5f)] float badgeSizeRatio = 0.27f;
    [SerializeField, Min(1f)] float repeatEvery = 5f;
    [SerializeField, Range(1f, 15f)] float shakeAngle = 8f;
    [SerializeField, Range(0.2f, 1f)] float shakeDuration = 0.55f;

    [Header("First objective")]
    [SerializeField] bool guideToPeter = true;

    static readonly string[] tracked = {
        DiarioProgressi.Funghi, DiarioProgressi.Tetto,
        DiarioProgressi.Ponte, DiarioProgressi.Cervo
    };
    readonly bool[] completed = new bool[4];
    readonly Sprite[] photos = new Sprite[4];

    bool initialized, unread = true, readOnce, firstObjectiveFinished;
    float shakeStart;
    RectTransform icon;
    RectTransform badge;
    Image badgeImage;
    Texture2D badgeTexture;
    Sprite badgeSprite;
    Quaternion restingRotation;
    bool shaking;
    QuestMarker marker;
    bool ownsMarker;
    bool showingGuide;
    float nextSearch;

    void OnEnable()
    {
        DiarioProgressi.Cambiato += OnJournalChanged;
    }

    void Start()
    {
        CaptureProgress();
        initialized = true;
        SetUnread();
        ResolveReferences();
        UpdateGuide();
    }

    void OnDisable()
    {
        DiarioProgressi.Cambiato -= OnJournalChanged;
        StopShake();
        if (badge != null) badge.gameObject.SetActive(false);
        if (marker != null) marker.Hide();
        showingGuide = false;
    }

    void OnDestroy()
    {
        if (badge != null) Destroy(badge.gameObject);
        if (badgeSprite != null) Destroy(badgeSprite);
        if (badgeTexture != null) Destroy(badgeTexture);
        if (ownsMarker && marker != null) Destroy(marker);
    }

    bool CaptureProgress()
    {
        bool changed = false;
        for (int i = 0; i < tracked.Length; i++)
        {
            bool done = DiarioProgressi.IsCompletata(tracked[i]);
            DiarioProgressi.TryGetFoto(tracked[i], out Sprite photo);
            if (done != completed[i] || photo != photos[i]) changed = true;
            completed[i] = done;
            photos[i] = photo;
        }
        return changed;
    }

    void OnJournalChanged()
    {
        if (!CaptureProgress()) return;
        // Already reading the journal: there is nothing unread.
        if (journal != null && journal.IsOpen)
        {
            unread = false;
            return;
        }
        SetUnread();
    }

    void SetUnread()
    {
        unread = true;
        StopShake();
        shakeStart = Time.unscaledTime;
    }

    void ResolveReferences()
    {
        if (journal == null)
            journal = FindFirstObjectByType<JournalBookController_lvl2>();

        if (peter == null)
        {
            GameObject npc = GameObject.Find("NPC_funghi");
            if (npc != null) peter = npc.GetComponent<ForestQuest>();
            if (peter == null)
            {
                foreach (ForestQuest candidate in FindObjectsByType<ForestQuest>(FindObjectsSortMode.None))
                {
                    if (string.Equals(candidate.speakerName, "Peter", System.StringComparison.OrdinalIgnoreCase))
                    {
                        peter = candidate;
                        break;
                    }
                }
            }
        }

        // Match the actual ToggleJournal listener rather than an arbitrary UI button.
        if (bookButton == null && journal != null)
        {
            foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                {
                    if (button.onClick.GetPersistentTarget(i) == journal &&
                        button.onClick.GetPersistentMethodName(i) == "ToggleJournal")
                    {
                        bookButton = button;
                        break;
                    }
                }
                if (bookButton != null) break;
            }
        }

        // Some versions add the click listener at runtime. The unique JournalButton
        // component is a safe fallback; with several candidates, use the Inspector.
        if (bookButton == null)
        {
            JournalButton[] candidates = FindObjectsByType<JournalButton>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (candidates.Length == 1)
                bookButton = candidates[0].GetComponent<Button>();
        }

        if (badge == null && bookButton != null)
            CreateBadge();

        if (marker == null && peter != null && guideToPeter)
        {
            // Reuse a dedicated initial marker, if already present.
            marker = existingPeterMarker;
            if (marker == null)
            {
                foreach (QuestMarker candidate in FindObjectsByType<QuestMarker>(FindObjectsSortMode.None))
                {
                    if (candidate.target == peter.transform)
                    {
                        marker = candidate;
                        break;
                    }
                }
            }
            if (marker == null)
            {
                marker = gameObject.AddComponent<QuestMarker>();
                ownsMarker = true;
                marker.radius = peter.markerRadius;
                marker.height = peter.markerHeight;
                marker.color = peter.markerColor;
                marker.title = "PETER";
                marker.insideText = "[E] Talk";
                marker.lineWidth = 0.08f;
            }
            marker.Hide();
            if (peter.player != null) marker.player = peter.player.transform;
        }
    }

    void CreateBadge()
    {
        icon = bookButton.transform as RectTransform;
        if (icon == null) return;
        if (badgeSprite != null) Destroy(badgeSprite);
        if (badgeTexture != null) Destroy(badgeTexture);
        const int size = 64;
        badgeTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        badgeTexture.name = "JournalUnreadDot_Runtime";
        badgeTexture.filterMode = FilterMode.Bilinear;
        badgeTexture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        // Anti-aliased red circle with a thin cream outline.
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
            Color pixel = Color.Lerp(Color.white, badgeColor, Mathf.Clamp01(28f - d));
            pixel.a = Mathf.Clamp01(31f - d);
            pixels[y * size + x] = pixel;
        }
        badgeTexture.SetPixels(pixels);
        badgeTexture.Apply();
        badgeSprite = Sprite.Create(badgeTexture, new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f), size);

        GameObject dot = new GameObject("UnreadJournalDot_Runtime",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        badge = dot.GetComponent<RectTransform>();
        badge.SetParent(icon, false);
        badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
        badge.pivot = new Vector2(0.5f, 0.5f);
        badge.SetAsLastSibling();
        badgeImage = dot.GetComponent<Image>();
        badgeImage.sprite = badgeSprite;
        badgeImage.raycastTarget = false;
        ResizeBadge();
        dot.SetActive(unread);
    }

    void ResizeBadge()
    {
        float side = Mathf.Max(8f, Mathf.Min(icon.rect.width, icon.rect.height) * badgeSizeRatio);
        badge.sizeDelta = new Vector2(side, side);
        badge.anchoredPosition = new Vector2(-side * 0.3f, -side * 0.3f);
    }

    void LateUpdate()
    {
        if (!initialized) return;
        if ((journal == null || peter == null || bookButton == null || badge == null) &&
            Time.unscaledTime >= nextSearch)
        {
            nextSearch = Time.unscaledTime + 2f;
            ResolveReferences();
        }

        bool reading = journal != null && journal.IsOpen;
        if (reading)
        {
            unread = false;
            readOnce = true;
        }

        if (badge != null)
        {
            ResizeBadge();
            bool visible = unread && !reading && icon.gameObject.activeInHierarchy;
            badge.gameObject.SetActive(unread && !reading);
            if (!visible) StopShake();
            else AnimateIcon();
        }
        else StopShake();
        UpdateGuide();
    }

    void AnimateIcon()
    {
        float elapsed = Mathf.Max(0f, Time.unscaledTime - shakeStart);
        float phase = elapsed % Mathf.Max(repeatEvery, shakeDuration + 0.1f);
        if (phase >= shakeDuration)
        {
            StopShake();
            return;
        }
        if (!shaking)
        {
            restingRotation = icon.localRotation;
            shaking = true;
        }
        float t = Mathf.Clamp01(phase / shakeDuration);
        float angle = Mathf.Sin(t * Mathf.PI * 6f) * Mathf.Sin(t * Mathf.PI) * shakeAngle;
        icon.localRotation = restingRotation * Quaternion.Euler(0f, 0f, angle);
    }

    void StopShake()
    {
        if (shaking && icon != null) icon.localRotation = restingRotation;
        shaking = false;
    }

    void UpdateGuide()
    {
        if (peter != null && peter.CurrentStage != ForestQuest.Stage.Introduction)
            firstObjectiveFinished = true;
        bool shouldShow = guideToPeter && readOnce && !firstObjectiveFinished &&
            journal != null && !journal.IsOpen && peter != null && peter.isActiveAndEnabled &&
            !peter.IsOpen && peter.player != null && marker != null;

        if (shouldShow)
        {
            marker.player = peter.player.transform;
            if (!showingGuide || marker.target != peter.transform)
                marker.SetTarget(peter.transform, peter.markerRadius, "PETER");
            if (!marker.enabled) marker.enabled = true;
        }
        else if (showingGuide && marker != null) marker.Hide();
        showingGuide = shouldShow;
    }

    void OnGUI()
    {
        if (!showingGuide || peter == null || peter.player == null ||
            journal == null || journal.IsOpen || peter.IsOpen) return;

        int metres = Mathf.CeilToInt(Vector3.Distance(peter.player.transform.position,
            peter.transform.position));
        GUI.Box(new Rect(20, 20, 420, 58),
            "OBJECTIVE: Talk to Peter\nFollow the marker - " + metres + " m");

        if (metres <= peter.interactionDistance) return;
        Camera camera = Camera.main;
        if (camera == null) return;
        Vector3 screen = camera.WorldToScreenPoint(peter.transform.position + Vector3.up * peter.markerHeight);
        if (screen.z > 0f)
        {
            float x = Mathf.Clamp(screen.x, 110f, Screen.width - 110f);
            float y = Mathf.Clamp(Screen.height - screen.y, 95f, Screen.height - 115f);
            GUI.Box(new Rect(x - 100f, y - 20f, 200f, 40f), "PETER - " + metres + " m");
        }
        else
            GUI.Box(new Rect(Screen.width / 2f - 160f, 90f, 320f, 35f),
                "Turn around to find the marker");
    }
}
