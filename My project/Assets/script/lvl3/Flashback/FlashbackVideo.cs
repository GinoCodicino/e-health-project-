using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Plays the flashback video full screen while Leo plays his song (the song is the soundtrack, the
/// video has no sound). Play() is called when the music starts: after startDelay the video fades in
/// over the cutscene, and it fades out when it ends, or right away when Stop() is called (music over
/// or skipped). Rebuild the video with Tools > Flashback > Rebuild video.
/// </summary>
public class FlashbackVideo : MonoBehaviour
{
    [SerializeField] private VideoClip clip;
    [Tooltip("Seconds after the start of the music before the video shows.")]
    [SerializeField] private float startDelay = 3f;
    [SerializeField] private float fadeDuration = 0.6f;

    private VideoPlayer player;
    private RenderTexture target;
    private RawImage screen;
    private GameObject root;
    private Coroutine running;

    public bool IsShowing => root != null && root.activeSelf;

    public void Play()
    {
        if (clip == null) return;
        Stop();
        running = StartCoroutine(Run());
    }

    public void Stop()
    {
        if (running != null) StopCoroutine(running);
        running = null;
        if (player != null) player.Stop();
        if (root != null) root.SetActive(false);
    }

    private void Build()
    {
        if (root != null) return;
        RectTransform canvas = MushroomUI.Canvas("Flashback_UI");
        canvas.SetParent(transform, false);
        // under the "skip" hint of the cutscene
        canvas.GetComponent<Canvas>().sortingOrder = 850;
        root = canvas.gameObject;

        Image black = MushroomUI.Image("Black", canvas, Color.black);
        MushroomUI.Fill(black.rectTransform);
        black.raycastTarget = false;
        root.AddComponent<CanvasGroup>();

        screen = MushroomUI.Rect("Video", canvas).gameObject.AddComponent<RawImage>();
        MushroomUI.Fill(screen.rectTransform);
        screen.raycastTarget = false;
        // keep 16:9 whatever the screen size
        var fitter = screen.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = clip.width / (float)Mathf.Max(1, (int)clip.height);

        target = new RenderTexture((int)clip.width, (int)clip.height, 0);
        screen.texture = target;

        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.isLooping = false;
        player.clip = clip;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = target;
        player.audioOutputMode = VideoAudioOutputMode.None;
        root.SetActive(false);
    }

    private IEnumerator Run()
    {
        Build();
        player.Prepare();
        float showAt = Time.time + startDelay;
        while (!player.isPrepared || Time.time < showAt) yield return null;

        root.SetActive(true);
        player.Play();
        yield return Fade(0f, 1f);

        float end = Time.time + (float)clip.length - fadeDuration;
        while (Time.time < end && player.isPlaying) yield return null;

        yield return Fade(1f, 0f);
        player.Stop();
        root.SetActive(false);
        running = null;
    }

    // fades the whole flashback (black backdrop and video) in or out
    private IEnumerator Fade(float from, float to)
    {
        var group = root.GetComponent<CanvasGroup>();
        for (float t = 0f; t < fadeDuration; t += Time.deltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / fadeDuration);
            yield return null;
        }
        group.alpha = to;
    }

    private void OnDestroy()
    {
        if (target != null) target.Release();
    }
}
