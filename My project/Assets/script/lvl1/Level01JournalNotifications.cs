using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Attach only to Journal_Level01 in Scene_lvl1, never to the shared player prefab.
// This script manages the journal button and unread notifications only.
[DisallowMultipleComponent]
public sealed class Level01JournalNotifications : MonoBehaviour
{
    [Header("References (scene instances)")]
    [SerializeField] JournalBookController_lvl2 journal;
    [SerializeField] Button bookButton;
    [Tooltip("Existing JournalButton_PressB sprite. Used only if no book button exists.")]
    [SerializeField] Sprite bookSprite;

    [Header("HUD (only for a newly created button)")]
    [SerializeField] Vector2 buttonSize = new Vector2(220f, 94f);
    [SerializeField] Vector2 margin = new Vector2(24f, 24f);

    [Header("Unread")]
    [SerializeField] Color badgeColor = new Color(0.94f, 0.19f, 0.22f);
    [SerializeField, Min(1f)] float repeatEvery = 5f;
    [SerializeField, Range(1f, 15f)] float shakeAngle = 8f;
    [SerializeField, Range(0.2f, 1f)] float shakeDuration = 0.55f;

    static readonly string[] tracked = {
        Level01JournalProgress.VegetableGarden, Level01JournalProgress.VegetableGardenDone,
        Level01JournalProgress.GreenPastures, Level01JournalProgress.GreenPasturesDone,
        Level01JournalProgress.WoodlandWalk, Level01JournalProgress.WoodlandWalkDone
    };
    readonly bool[] completed = new bool[6];
    readonly Sprite[] photos = new Sprite[6];

    bool unread = true, started, shaking, clickAdded;
    float shakeStart;
    Quaternion restingRotation;
    RectTransform icon;
    GameObject ownedCanvas;
    Image badge;
    Texture2D badgeTexture;
    Sprite badgeSprite;

    T FindUnique<T>() where T : Component
    {
        T result = null;
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            foreach (T candidate in root.GetComponentsInChildren<T>(true))
            {
                if (result != null) return null;
                result = candidate;
            }
        }
        return result;
    }

    void OnEnable()
    {
        DiarioProgressi.Cambiato += OnJournalChanged;
        if (started)
        {
            if (ownedCanvas != null) ownedCanvas.SetActive(true);
            if (CaptureProgress()) SetUnread();
        }
    }

    void Start()
    {
        if (journal == null) journal = FindUnique<JournalBookController_lvl2>();
        if (journal == null)
        {
            Debug.LogWarning("[Journal L1] Assign the JournalBook in Scene_lvl1.", this);
            return;
        }
        if (bookButton == null) bookButton = FindExistingButton();
        if (bookButton == null) CreateButton();
        icon = bookButton.transform as RectTransform;
        if (!HasPersistentToggle(bookButton))
        {
            bookButton.onClick.AddListener(ToggleBook);
            clickAdded = true;
        }

        // Do not let SPACE submit the book button while playing.
        Navigation navigation = bookButton.navigation;
        navigation.mode = Navigation.Mode.None;
        bookButton.navigation = navigation;

        CreateBadge();
        CaptureProgress();
        started = true;
        SetUnread();
    }

    Button FindExistingButton()
    {
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
                if (HasPersistentToggle(button)) return button;
        JournalButton existing = FindUnique<JournalButton>();
        return existing != null ? existing.GetComponent<Button>() : null;
    }

    bool HasPersistentToggle(Button button)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            if (button.onClick.GetPersistentTarget(i) == journal &&
                button.onClick.GetPersistentMethodName(i) == "ToggleJournal")
                return true;
        return false;
    }

    void ToggleBook()
    {
        if (!isActiveAndEnabled || journal == null) return;
        journal.ToggleJournal();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    void CreateButton()
    {
        ownedCanvas = new GameObject("JournalHUD_Level01_Runtime", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        ownedCanvas.transform.SetParent(transform, false);
        Canvas canvas = ownedCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = ownedCanvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject go = new GameObject("BookButton", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image), typeof(Button));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(ownedCanvas.transform, false);
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.one;
        rect.anchoredPosition = -margin;
        rect.sizeDelta = buttonSize;

        Image image = go.GetComponent<Image>();
        bookButton = go.GetComponent<Button>();
        bookButton.targetGraphic = image;
        if (bookSprite != null)
        {
            image.sprite = bookSprite;
            image.preserveAspect = true;
        }
        else
        {
            image.color = new Color(0.25f, 0.18f, 0.11f, 0.92f);
            GameObject label = new GameObject("Label", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Text));
            RectTransform textRect = label.GetComponent<RectTransform>();
            textRect.SetParent(rect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            Text text = label.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = "BOOK\nPress B";
            text.fontSize = 23;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            Debug.LogWarning("[Journal L1] No book sprite assigned; using a text button.", this);
        }
    }

    void CreateBadge()
    {
        const int size = 64;
        badgeTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        badgeTexture.filterMode = FilterMode.Bilinear;
        badgeTexture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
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

        GameObject go = new GameObject("UnreadJournalDot_Runtime", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image));
        badge = go.GetComponent<Image>();
        RectTransform rect = badge.rectTransform;
        rect.SetParent(icon, false);
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.SetAsLastSibling();
        badge.sprite = badgeSprite;
        badge.raycastTarget = false;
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

    void LateUpdate()
    {
        if (!started || journal == null || badge == null || icon == null) return;
        bool reading = journal.IsOpen;
        if (reading) unread = false;
        bool show = unread && !reading;
        float side = Mathf.Max(12f, Mathf.Min(icon.rect.width, icon.rect.height) * 0.27f);
        badge.rectTransform.sizeDelta = new Vector2(side, side);
        badge.rectTransform.anchoredPosition = new Vector2(-side * 0.15f, -side * 0.15f);
        badge.gameObject.SetActive(show);
        if (!show || !icon.gameObject.activeInHierarchy)
        {
            StopShake();
            return;
        }

        float duration = Mathf.Max(0.1f, shakeDuration);
        float phase = Mathf.Max(0f, Time.unscaledTime - shakeStart) %
            Mathf.Max(repeatEvery, duration + 0.1f);
        if (phase >= duration)
        {
            StopShake();
            return;
        }
        if (!shaking)
        {
            restingRotation = icon.localRotation;
            shaking = true;
        }
        float t = phase / duration;
        float angle = Mathf.Sin(t * Mathf.PI * 6f) * Mathf.Sin(t * Mathf.PI) * shakeAngle;
        icon.localRotation = restingRotation * Quaternion.Euler(0f, 0f, angle);
    }

    void StopShake()
    {
        if (shaking && icon != null) icon.localRotation = restingRotation;
        shaking = false;
    }

    void OnDisable()
    {
        DiarioProgressi.Cambiato -= OnJournalChanged;
        StopShake();
        if (badge != null) badge.gameObject.SetActive(false);
        if (ownedCanvas != null) ownedCanvas.SetActive(false);
    }

    void OnDestroy()
    {
        if (clickAdded && bookButton != null) bookButton.onClick.RemoveListener(ToggleBook);
        if (badge != null) Destroy(badge.gameObject);
        if (badgeSprite != null) Destroy(badgeSprite);
        if (badgeTexture != null) Destroy(badgeTexture);
        if (ownedCanvas != null) Destroy(ownedCanvas);
    }
}
