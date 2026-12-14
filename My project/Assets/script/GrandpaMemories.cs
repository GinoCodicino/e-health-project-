using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Scena "ricordo" del nonno: mostra in sequenza le foto del percorso com'era
/// prima del riscaldamento climatico, in stile filmato (dissolvenze, zoom lento,
/// bande nere, tinta da foto d'epoca) con il titolo fisso in alto.
/// Alla fine carica la scena successiva.
///
/// COME SI USA
/// 1. Crea una scena nuova (es. "GrandpaMemories") e lascia la Main Camera.
/// 2. Crea un GameObject vuoto e aggiungi questo script.
///    L'interfaccia (Canvas, immagini, testi) viene creata da codice.
/// 3. Nell'Inspector aggiungi le foto in ordine e scrivi il nome della scena successiva.
/// 4. Le foto devono avere Texture Type = "Sprite (2D and UI)".
/// </summary>
public class GrandpaMemories : MonoBehaviour
{
    [System.Serializable]
    public class MemoryPhoto
    {
        [Tooltip("The photo (Texture Type: Sprite (2D and UI)).")]
        public Sprite photo;

        [Tooltip("Text shown at the bottom while this photo is on screen. Can be left empty.")]
        [TextArea(2, 4)]
        public string caption;

        [Tooltip("Seconds for this photo. 0 = use the default photo duration.")]
        [Min(0f)]
        public float duration;
    }

    [Header("Grandpa's Path Photos (in order)")]
    [SerializeField] private List<MemoryPhoto> photos = new();

    [Header("Texts")]
    [Tooltip("Title shown at the top for the whole sequence.")]
    [SerializeField] private string title = "The path Grandpa walked";
    [Tooltip("Message shown on a black screen at the end, before the scene changes. Empty = none.")]
    [SerializeField, TextArea(2, 4)] private string endText = "";
    [SerializeField] private string skipText = "Press SPACE to skip";
    [Tooltip("TextMeshPro font. If empty, the default font is used.")]
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Color textColor = new(1f, 0.95f, 0.85f);
    [SerializeField, Min(10f)] private float titleSize = 56f;
    [SerializeField, Min(10f)] private float captionSize = 34f;

    [Header("Timing (seconds)")]
    [SerializeField, Min(0.5f)] private float photoDuration = 5f;
    [SerializeField, Min(0f)] private float fadeDuration = 1.2f;
    [SerializeField, Min(0f)] private float endTextDuration = 3f;

    [Header("Film Style")]
    [Tooltip("On: the photo fills the screen (edges may be cropped). Off: the whole photo is shown with black borders.")]
    [SerializeField] private bool fillScreen = true;
    [Tooltip("Slow zoom and pan on each photo (documentary effect).")]
    [SerializeField] private bool slowZoom = true;
    [SerializeField, Range(1f, 1.4f)] private float maxZoom = 1.15f;
    [Tooltip("Black cinema bars at the top and bottom of the screen.")]
    [SerializeField] private bool letterbox = true;
    [SerializeField, Range(0f, 0.2f)] private float letterboxHeight = 0.11f;
    [Tooltip("Photo tint. A light sepia gives an 'old photo' look. White = original colors.")]
    [SerializeField] private Color photoTint = new(1f, 0.93f, 0.8f);
    [Tooltip("Dark edges around the photos. 0 = off.")]
    [SerializeField, Range(0f, 1f)] private float vignette = 0.55f;
    [Tooltip("Subtle old film flicker.")]
    [SerializeField] private bool filmFlicker = true;

    [Header("Music (optional)")]
    [SerializeField] private AudioClip music;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.7f;

    [Header("End")]
    [Tooltip("Scene to load when the sequence ends.")]
    [SerializeField] private string nextSceneName;
    [Tooltip("Space, Esc or the gamepad Start button skip the sequence.")]
    [SerializeField] private bool allowSkip = true;

    [Header("Final Credits (END only)")]
    [Tooltip("Show scrolling credits before the final title in the END scene.")]
    [SerializeField] private bool showCredits = true;
    [SerializeField] private string creditsHeading = "Created by";
    [Tooltip("Enter one name per line, or add roles and other acknowledgements. An empty field disables the credits.")]
    [SerializeField, TextArea(5, 14)] private string creditsText = "";
    [Tooltip("Minimum seconds for the credits to scroll across the screen. Long lists may take longer for readability.")]
    [SerializeField, Min(1f)] private float creditsDuration = 22f;
    [SerializeField, Min(16f)] private float creditsFontSize = 52f;

    // Due "strati" di foto che si alternano, per fare la dissolvenza incrociata.
    private class Layer
    {
        public RectTransform root;
        public Image image;
        public AspectRatioFitter fitter;
        public Coroutine animation;
    }

    private readonly Layer[] layers = new Layer[2];
    private RectTransform photoContainer;
    private Image vignetteImage;
    private Image blackScreen;
    private TextMeshProUGUI titleLabel;
    private TextMeshProUGUI captionLabel;
    private TextMeshProUGUI skipLabel;
    private TextMeshProUGUI endLabel;
    private AudioSource audioSource;
    private Texture2D vignetteTexture;
    private Sprite vignetteSprite;

    private bool isEnding;
    private bool isLoading;
    private bool fontWarningShown;

    // ------------------------------------------------------------------
    // Ciclo di vita
    // ------------------------------------------------------------------

    private void Awake()
    {
        BuildInterface();
    }

    private void Start()
    {
        StartCoroutine(PlaySequence());
    }

    private void Update()
    {
        // Sfarfallio leggero della vignettatura, come una vecchia pellicola.
        if (filmFlicker && vignetteImage != null)
        {
            float noise = Mathf.PerlinNoise(Time.unscaledTime * 8f, 0f) - 0.5f;
            SetAlpha(vignetteImage, Mathf.Clamp01(vignette + noise * 0.12f));
        }

        if (allowSkip && !isEnding && SkipPressed())
        {
            StopAllCoroutines();
            StartCoroutine(Ending(fast: true));
        }
    }

    private void OnDestroy()
    {
        if (vignetteSprite != null)
            Destroy(vignetteSprite);

        if (vignetteTexture != null)
            Destroy(vignetteTexture);
    }

    // ------------------------------------------------------------------
    // Sequenza del filmato
    // ------------------------------------------------------------------

    private IEnumerator PlaySequence()
    {
        // Un frame di attesa: così il Canvas ha già le sue dimensioni.
        yield return null;

        List<MemoryPhoto> validPhotos = photos.FindAll(p => p != null && p.photo != null);
        if (validPhotos.Count == 0)
        {
            Debug.LogWarning("GrandpaMemories: no photos assigned in the Inspector.", this);
            yield return Ending(fast: true);
            yield break;
        }

        if (audioSource != null)
            audioSource.Play();

        int index = 0;
        for (int i = 0; i < validPhotos.Count; i++)
        {
            MemoryPhoto current = validPhotos[i];
            float duration = current.duration > 0f ? current.duration : photoDuration;
            string caption = current.caption ?? string.Empty;

            Layer next = layers[index];
            Layer previous = layers[1 - index];

            // Lo zoom dura anche durante le dissolvenze di entrata e di uscita.
            PrepareLayer(next, current.photo, duration + fadeDuration * 2.5f, zoomIn: i % 2 == 0);

            if (i == 0)
            {
                // Apertura: dal nero compaiono foto, titolo e didascalia.
                SetAlpha(next.image, 1f);
                captionLabel.text = caption;

                yield return Animate(fadeDuration * 1.5f, v =>
                {
                    SetAlpha(blackScreen, 1f - v);
                    SetAlpha(titleLabel, v);
                    SetAlpha(captionLabel, v);
                    SetAlpha(skipLabel, v * 0.5f);
                    SetVolume(musicVolume * v);
                });
            }
            else
            {
                // Dissolvenza incrociata: la nuova foto compare sopra la vecchia,
                // la didascalia sfuma e cambia a metà.
                yield return Animate(fadeDuration, v =>
                {
                    SetAlpha(next.image, v);

                    if (v < 0.5f)
                    {
                        SetAlpha(captionLabel, 1f - v * 2f);
                    }
                    else
                    {
                        if (captionLabel.text != caption)
                            captionLabel.text = caption;

                        SetAlpha(captionLabel, (v - 0.5f) * 2f);
                    }
                });

                SetAlpha(previous.image, 0f);
            }

            yield return new WaitForSecondsRealtime(duration);
            index = 1 - index;
        }

        yield return Ending(fast: false);
    }

    private IEnumerator Ending(bool fast)
    {
        isEnding = true;

        // END is the terminal slideshow. Do not change any intermediate memory scene.
        bool finalScene = gameObject.scene.name == "END" && string.IsNullOrWhiteSpace(nextSceneName);
        bool hasEndText = finalScene || (!fast && !string.IsNullOrWhiteSpace(endText));
        bool hasCredits = finalScene && showCredits && !string.IsNullOrWhiteSpace(creditsText);
        float startAlpha = blackScreen.color.a;
        float startVolume = audioSource != null ? audioSource.volume : 0f;
        float duration = fast ? 0.6f : fadeDuration * 1.5f;

        // Tutto sfuma nel nero. La musica sfuma qui solo se non c'è il testo finale.
        yield return Animate(duration, v =>
        {
            SetAlpha(blackScreen, Mathf.Lerp(startAlpha, 1f, v));

            if (!hasEndText)
                SetVolume(startVolume * (1f - v));
        });

        // Credits come first. The final title is shown only once, afterwards.
        if (hasCredits)
        {
            if (audioSource != null)
            {
                if (!audioSource.isPlaying)
                    audioSource.Play();
                yield return Animate(fadeDuration, v => SetVolume(Mathf.Lerp(startVolume, musicVolume, v)));
            }
            yield return RollFinalCredits();
        }

        if (hasEndText)
        {
            if (finalScene)
            {
                endLabel.text = string.IsNullOrWhiteSpace(endText) ? "The End" : endText;
                endLabel.fontStyle = FontStyles.Normal;
                endLabel.fontSizeMax = 100f;
                endLabel.fontSize = 100f;
                endLabel.characterSpacing = 3f;
            }
            else
            {
                endLabel.text = endText;
            }

            yield return Animate(fadeDuration, v => SetAlpha(endLabel, v));
            yield return new WaitForSecondsRealtime(endTextDuration);

            // END is terminal: leave the single final title visible.
            if (finalScene)
            {
                float finalVolume = audioSource != null ? audioSource.volume : 0f;
                yield return Animate(fadeDuration, v => SetVolume(finalVolume * (1f - v)));
                if (audioSource != null)
                    audioSource.Stop();
                yield break;
            }

            yield return Animate(fadeDuration, v =>
            {
                SetAlpha(endLabel, 1f - v);
                SetVolume(startVolume * (1f - v));
            });
        }

        LoadNextScene();
    }

    private IEnumerator RollFinalCredits()
    {
        // Use the existing scaled Canvas, above the opaque black fade screen.
        RectTransform canvasRoot = (RectTransform)endLabel.rectTransform.parent;
        string body = creditsText.Trim();
        string content = string.IsNullOrWhiteSpace(creditsHeading)
            ? body
            : "<size=70%><color=#C7AE83>" + creditsHeading.Trim() + "</color></size>\n\n" + body;

        TextMeshProUGUI label = CreateText("Final Credits", canvasRoot, content, creditsFontSize);
        label.enableAutoSizing = false;
        label.fontStyle = FontStyles.Normal;
        label.fontSize = creditsFontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.lineSpacing = 18f;
        label.characterSpacing = 1f;
        label.outlineWidth = 0f;
        label.overflowMode = TextOverflowModes.Overflow;

        Canvas.ForceUpdateCanvases();
        RectTransform rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        float width = Mathf.Max(1f, canvasRoot.rect.width * 0.84f);
        float height = Mathf.Max(creditsFontSize * 2f,
            label.GetPreferredValues(content, width, Mathf.Infinity).y + creditsFontSize * 2f);
        rect.sizeDelta = new Vector2(width, height);
        float travel = (canvasRoot.rect.height + height) * 0.5f + 20f;
        rect.anchoredPosition = new Vector2(0f, -travel);

        // Roll at a readable pace and allow a fresh skip press during the roll.
        float seconds = Mathf.Max(1f, creditsDuration, travel * 2f / 110f);
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            if (allowSkip && SkipPressed()) break;
            rect.anchoredPosition = new Vector2(0f, Mathf.Lerp(-travel, travel, t / seconds));
            yield return null;
        }
        label.gameObject.SetActive(false);
        Destroy(label.gameObject);
    }

    private void PrepareLayer(Layer layer, Sprite sprite, float visibleDuration, bool zoomIn)
    {
        layer.image.sprite = sprite;
        layer.image.color = new Color(photoTint.r, photoTint.g, photoTint.b, 0f);
        layer.fitter.aspectRatio = sprite.rect.width / sprite.rect.height;

        // Lo strato nuovo va sopra quello vecchio.
        layer.root.SetAsLastSibling();

        if (layer.animation != null)
            StopCoroutine(layer.animation);

        layer.animation = StartCoroutine(AnimateZoom(layer.root, visibleDuration, zoomIn));
    }

    // Zoom e spostamento lenti (effetto "Ken Burns"), alternando avanti e indietro.
    private IEnumerator AnimateZoom(RectTransform root, float duration, bool zoomIn)
    {
        root.localScale = Vector3.one;
        root.anchoredPosition = Vector2.zero;

        if (!slowZoom)
            yield break;

        Vector2 direction = new(Random.Range(-1f, 1f), Random.Range(-1f, 1f));
        float startScale = zoomIn ? 1f : maxZoom;
        float endScale = zoomIn ? maxZoom : 1f;

        for (float t = 0f; ; t += Time.unscaledDeltaTime)
        {
            float progress = duration > 0f ? Mathf.Clamp01(t / duration) : 1f;
            float scale = Mathf.Lerp(startScale, endScale, progress);
            root.localScale = new Vector3(scale, scale, 1f);

            // Lo spostamento resta dentro il margine creato dallo zoom,
            // così i bordi della foto non si vedono mai.
            Vector2 margin = photoContainer.rect.size * ((scale - 1f) * 0.5f);
            root.anchoredPosition = Vector2.Scale(direction, margin);

            if (progress >= 1f)
                yield break;

            yield return null;
        }
    }

    // ------------------------------------------------------------------
    // Cambio scena e input
    // ------------------------------------------------------------------

    private void LoadNextScene()
    {
        if (isLoading)
            return;

        if (string.IsNullOrWhiteSpace(nextSceneName))
        {
            Debug.LogError("GrandpaMemories: set the Next Scene Name in the Inspector.", this);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError(
                $"GrandpaMemories: the scene '{nextSceneName}' can't be loaded. " +
                "Check the name and the Scene List in the Build Profile.",
                this
            );
            return;
        }

        isLoading = true;
        SceneManager.LoadSceneAsync(nextSceneName);
    }

    private static bool SkipPressed()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null &&
            (keyboard.spaceKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
        {
            return true;
        }

        Gamepad gamepad = Gamepad.current;
        return gamepad != null && gamepad.startButton.wasPressedThisFrame;
    }

    // ------------------------------------------------------------------
    // Costruzione dell'interfaccia (tutto da codice)
    // ------------------------------------------------------------------

    private void BuildInterface()
    {
        var canvasObject = new GameObject("Memories Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);

        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var canvasRoot = (RectTransform)canvasObject.transform;

        // L'ordine di creazione è l'ordine di disegno: ciò che viene dopo sta sopra.

        // 1. Sfondo nero
        CreateImage("Background", canvasRoot, Color.black);

        // 2. Foto (due strati per la dissolvenza incrociata)
        photoContainer = CreateRect("Photos", canvasRoot);
        for (int i = 0; i < layers.Length; i++)
        {
            RectTransform root = CreateRect($"Layer {i + 1}", photoContainer);
            Image image = CreateImage("Image", root, new Color(1f, 1f, 1f, 0f));

            var fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = fillScreen
                ? AspectRatioFitter.AspectMode.EnvelopeParent
                : AspectRatioFitter.AspectMode.FitInParent;

            layers[i] = new Layer { root = root, image = image, fitter = fitter };
        }

        // 3. Vignettatura
        if (vignette > 0f)
        {
            vignetteImage = CreateImage("Vignette", canvasRoot, new Color(0f, 0f, 0f, vignette));
            vignetteImage.sprite = CreateVignetteSprite();
        }

        // 4. Bande nere da film
        if (letterbox && letterboxHeight > 0f)
        {
            Image topBar = CreateImage("Top Bar", canvasRoot, Color.black);
            SetAnchors(topBar.rectTransform, new Vector2(0f, 1f - letterboxHeight), Vector2.one);

            Image bottomBar = CreateImage("Bottom Bar", canvasRoot, Color.black);
            SetAnchors(bottomBar.rectTransform, Vector2.zero, new Vector2(1f, letterboxHeight));
        }

        // Zone dei testi: dentro le bande nere se ci sono, altrimenti sopra la foto.
        float zone = letterbox && letterboxHeight > 0f ? Mathf.Max(letterboxHeight, 0.08f) : 0.14f;

        // 5. Titolo fisso in alto
        titleLabel = CreateText("Title", canvasRoot, title, titleSize);
        SetAnchors(titleLabel.rectTransform, new Vector2(0.18f, 1f - zone), new Vector2(0.82f, 1f));
        titleLabel.fontStyle = FontStyles.SmallCaps;
        titleLabel.characterSpacing = 6f;

        // 6. Didascalia in basso
        captionLabel = CreateText("Caption", canvasRoot, string.Empty, captionSize);
        SetAnchors(captionLabel.rectTransform, new Vector2(0.12f, 0f), new Vector2(0.88f, zone));
        captionLabel.fontStyle = FontStyles.Italic;

        // 7. Suggerimento per saltare, piccolo in alto a destra
        skipLabel = CreateText("Skip Hint", canvasRoot, allowSkip ? skipText : string.Empty, 20f);
        SetAnchors(skipLabel.rectTransform, new Vector2(0.82f, 1f - zone), new Vector2(0.985f, 1f));
        skipLabel.alignment = TextAlignmentOptions.Right;

        // 8. Schermo nero per le dissolvenze di inizio e fine
        blackScreen = CreateImage("Black Screen", canvasRoot, Color.black);

        // 9. Testo finale (sopra lo schermo nero)
        endLabel = CreateText("End Text", canvasRoot, string.Empty, captionSize * 1.2f);
        SetAnchors(endLabel.rectTransform, new Vector2(0.15f, 0.3f), new Vector2(0.85f, 0.7f));

        // All'inizio i testi sono invisibili.
        SetAlpha(titleLabel, 0f);
        SetAlpha(captionLabel, 0f);
        SetAlpha(skipLabel, 0f);
        SetAlpha(endLabel, 0f);

        // Musica
        if (music != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.clip = music;
            audioSource.loop = true;
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = 0f;
        }
    }

    private Sprite CreateVignetteSprite()
    {
        const int size = 256;

        vignetteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        var pixels = new Color32[size * size];
        Vector2 center = new((size - 1) * 0.5f, (size - 1) * 0.5f);
        float maxDistance = center.magnitude;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / maxDistance;
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1f, distance));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        vignetteTexture.SetPixels32(pixels);
        vignetteTexture.Apply();

        vignetteSprite = Sprite.Create(
            vignetteTexture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f)
        );
        return vignetteSprite;
    }

    private TextMeshProUGUI CreateText(string objectName, Transform parent, string content, float fontSize)
    {
        RectTransform rect = CreateRect(objectName, parent);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();

        if (font != null)
            label.font = font;

        label.text = content ?? string.Empty;
        label.fontSize = fontSize;
        label.enableAutoSizing = true;
        label.fontSizeMin = 14f;
        label.fontSizeMax = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = textColor;
        label.raycastTarget = false;

        if (label.font != null)
        {
            // Contorno scuro: il testo si legge anche sopra le foto chiare.
            label.outlineWidth = 0.15f;
            label.outlineColor = new Color32(0, 0, 0, 200);
        }
        else if (!fontWarningShown)
        {
            fontWarningShown = true;
            Debug.LogWarning(
                "GrandpaMemories: no TextMeshPro font found. " +
                "Use Window > TextMeshPro > Import TMP Essential Resources or assign a font in the Inspector.",
                this
            );
        }

        return label;
    }

    private static RectTransform CreateRect(string objectName, Transform parent)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        SetAnchors(rect, Vector2.zero, Vector2.one);
        return rect;
    }

    private static Image CreateImage(string objectName, Transform parent, Color color)
    {
        RectTransform rect = CreateRect(objectName, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // ------------------------------------------------------------------
    // Utilità
    // ------------------------------------------------------------------

    private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        if (graphic == null)
            return;

        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }

    private void SetVolume(float volume)
    {
        if (audioSource != null)
            audioSource.volume = volume;
    }

    // Esegue "update" ogni frame con un valore che va da 0 a 1 in "duration" secondi.
    private static IEnumerator Animate(float duration, System.Action<float> update)
    {
        if (duration > 0f)
        {
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                update(t / duration);
                yield return null;
            }
        }

        update(1f);
    }
}
