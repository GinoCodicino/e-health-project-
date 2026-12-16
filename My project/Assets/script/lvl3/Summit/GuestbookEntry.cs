using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Grandpa's entry in the summit guestbook. His words are already written on both pages when the book opens;
/// once it is open the camera zooms on them for the time to read, then the ending scene (END) starts.
/// Sits next to Guestbook and listens to its onOpening / onOpened.
/// </summary>
[RequireComponent(typeof(Guestbook))]
public class GuestbookEntry : MonoBehaviour
{
    [Header("Book")]
    [Tooltip("The book block (its pages are the right-hand page once open).")]
    [SerializeField] private Transform body;
    [Tooltip("The front cover (its inside is the left-hand page once open).")]
    [SerializeField] private Transform cover;
    [Tooltip("Index of the paper submesh in both book meshes.")]
    [SerializeField] private int pagesSubmesh = 1;

    [Header("Writing")]
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Color ink = new Color(0.17f, 0.11f, 0.07f);
    [TextArea(8, 20)]
    [SerializeField] private string firstPage =
        "Summer 1967\n\n" +
        "We reached the top this morning, roped together, after a whole day crossing the glacier.\n\n" +
        "I have never seen anything so beautiful. The ice is blue, deep blue, as if the sky had fallen into the valley and frozen there. At night we heard it crack and breathe under our tents, like an old giant asleep.\n\n" +
        "From up here it fills everything, all the way down to the pines.";
    [TextArea(8, 20)]
    [SerializeField] private string secondPage =
        "My child will be born soon. I don't know yet if you will be a boy or a girl, but I already know I will hold you in my two hands.\n\n" +
        "I hope that one day you will stand right here and see what I saw today: the snow, the blue ice, this silence.\n\n" +
        "If you are reading this, my child, I hope the climb was as beautiful for you as it was for me. Take care of this mountain.\n\n" +
        "Dad";

    [Header("Reading")]
    [SerializeField] private float cameraMoveDuration = 2f;
    [Tooltip("Seconds on the pages before the ending scene starts on its own.")]
    [SerializeField] private float readTime = 22f;
    [Tooltip("After this many seconds, E (or a click) skips the rest of the reading.")]
    [SerializeField] private float skipAfter = 4f;
    [SerializeField] private string skipPrompt = "Press E to continue";
    [SerializeField] private float fadeOutDuration = 1.5f;
    [SerializeField] private string nextScene = "END";

    private TextMeshPro bodyText, coverText;
    private Vector3 up;

    private void Awake()
    {
        var book = GetComponent<Guestbook>();
        book.onOpening.AddListener(WritePages);
        book.onOpened.AddListener(() => StartCoroutine(Read()));
    }

    // The words are already in the book: they are laid on the pages before the cover moves.
    private void WritePages()
    {
        // "Up" on the page points away from the player, so the text faces them.
        Camera cam = Camera.main;
        up = body.right;
        if (cam != null && Vector3.Dot(up, cam.transform.forward) < 0f) up = -up;
        Vector3 localUp = Vector3.Dot(up, body.right) > 0f ? Vector3.right : Vector3.left;

        // Reading order follows the screen: the page on the left gets the start of the entry.
        // The open cover lies on the hinge side of the book.
        Vector3 right = Vector3.Cross(up, -body.up);
        bool coverOnLeft = Vector3.Dot(cover.position - body.position, right) < 0f;

        Bounds bodyPage = SubmeshBounds(body);
        Bounds coverPage = SubmeshBounds(cover);
        bodyText = Write(body, bodyPage.center + Vector3.up * bodyPage.extents.y, Vector3.up, localUp, bodyPage,
            coverOnLeft ? secondPage : firstPage);
        coverText = Write(cover, coverPage.center - Vector3.up * coverPage.extents.y, Vector3.down, localUp, coverPage,
            coverOnLeft ? firstPage : secondPage);
    }

    private IEnumerator Read()
    {
        PlayerControl.Lock(this);

        Camera cam = Camera.main;
        if (cam != null && bodyText != null)
        {
            Bounds page = SubmeshBounds(body);
            Vector3 normal = body.up;
            Vector3 right = Vector3.Cross(up, -normal);
            Vector3 a = bodyText.transform.position, b = coverText.transform.position;
            float spread = Mathf.Abs(Vector3.Dot(b - a, right)) + page.size.z;
            float vHalf = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float hHalf = Mathf.Atan(Mathf.Tan(vHalf) * cam.aspect);
            float distance = 1.15f * Mathf.Max(page.size.x * 0.5f / Mathf.Tan(vHalf), spread * 0.5f / Mathf.Tan(hHalf));

            Vector3 startPos = cam.transform.position;
            Quaternion startRot = cam.transform.rotation;
            Vector3 endPos = (a + b) * 0.5f + normal * distance;
            Quaternion endRot = Quaternion.LookRotation(-normal, up);
            cam.nearClipPlane = Mathf.Min(cam.nearClipPlane, 0.02f);

            for (float t = 0f; t < 1f; t += Time.deltaTime / cameraMoveDuration)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                cam.transform.SetPositionAndRotation(Vector3.Lerp(startPos, endPos, k), Quaternion.Slerp(startRot, endRot, k));
                yield return null;
            }
            cam.transform.SetPositionAndRotation(endPos, endRot);
        }

        // Time to read, then the ending starts by itself (E skips once the reader had a moment).
        Image fade = ShowOverlay();
        for (float t = 0f; t < readTime; t += Time.deltaTime)
        {
            if (t >= skipAfter)
            {
                prompt.enabled = true;
                if (ContinuePressed()) break;
            }
            yield return null;
        }

        prompt.enabled = false;
        for (float t = 0f; t < 1f; t += Time.deltaTime / fadeOutDuration)
        {
            fade.color = new Color(0f, 0f, 0f, t);
            yield return null;
        }
        fade.color = Color.black;

        if (Application.CanStreamedLevelBeLoaded(nextScene)) SceneManager.LoadSceneAsync(nextScene);
        else Debug.LogError($"GuestbookEntry: the scene '{nextScene}' is not in the build settings.", this);
    }

    private Bounds SubmeshBounds(Transform part) =>
        part.GetComponent<MeshFilter>().sharedMesh.GetSubMesh(pagesSubmesh).bounds;

    // Text lying on a page (local space of the book part), a hair above the paper.
    // Page height runs along the mesh X axis, width along Z.
    private TextMeshPro Write(Transform page, Vector3 center, Vector3 normal, Vector3 up, Bounds paper, string text)
    {
        var go = new GameObject("GuestbookEntry_Text");
        go.transform.SetParent(page, false);
        go.transform.localPosition = center + normal * 0.0008f;
        go.transform.localRotation = Quaternion.LookRotation(-normal, up);

        var tmp = go.AddComponent<TextMeshPro>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontStyle = FontStyles.Italic;
        tmp.color = ink;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 0.02f;
        tmp.fontSizeMax = 0.2f;
        tmp.lineSpacing = -10f;
        tmp.rectTransform.sizeDelta = new Vector2(paper.size.z * 0.76f, paper.size.x * 0.80f);
        return tmp;
    }

    private TextMeshProUGUI prompt;

    // Screen overlay: the skip prompt (hidden at first) and a black image for the fade out.
    private Image ShowOverlay()
    {
        var canvasGo = new GameObject("GuestbookEntry_Overlay");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var fadeGo = new GameObject("Fade");
        fadeGo.transform.SetParent(canvasGo.transform, false);
        var fade = fadeGo.AddComponent<Image>();
        fade.color = Color.clear;
        fade.raycastTarget = false;
        fade.rectTransform.anchorMin = Vector2.zero;
        fade.rectTransform.anchorMax = Vector2.one;
        fade.rectTransform.sizeDelta = Vector2.zero;

        var textGo = new GameObject("Prompt");
        textGo.transform.SetParent(canvasGo.transform, false);
        prompt = textGo.AddComponent<TextMeshProUGUI>();
        prompt.text = skipPrompt;
        prompt.fontSize = 26;
        prompt.alignment = TextAlignmentOptions.Bottom;
        prompt.color = new Color(1f, 1f, 1f, 0.75f);
        prompt.enabled = false;
        var rect = prompt.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 40f);
        rect.sizeDelta = new Vector2(0f, 60f);
        return fade;
    }

    private static bool ContinuePressed() =>
        (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
        (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
}
