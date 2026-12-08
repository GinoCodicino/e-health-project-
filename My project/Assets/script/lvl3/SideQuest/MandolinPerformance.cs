using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// Leo plays his song once the player gave his pages back.
/// The mandolin rests next to him on the bench from the start. A short fade to black, then a
/// cinematic camera frames Leo, the mandolin is in his hands and the music plays; the player can't
/// move. Space skips (like a cutscene). At the end, fade, the mandolin goes back on the bench and the
/// player gets control back. Called by LeoQuestGiver.onPagesGivenBack.
/// </summary>
public class MandolinPerformance : MonoBehaviour
{
    [SerializeField] private ClimberRestAnimator leo;
    [Tooltip("The mandolin, held pose: child of Leo's body (its pose in the scene is the one in his hands).")]
    [SerializeField] private GameObject mandolin;
    [Tooltip("Where the mandolin rests when he doesn't play (on the bench next to him).")]
    [SerializeField] private Transform restSpot;
    [SerializeField] private Transform neckHold;
    [SerializeField] private Transform strumPoint;
    [Tooltip("Cinematic camera framing Leo while he plays (disabled in the scene).")]
    [SerializeField] private Camera performanceCamera;
    [SerializeField] private AudioClip music;
    [Range(0f, 1f)] [SerializeField] private float volume = 0.8f;
    [Tooltip("How long Leo plays (s), 0 = the whole song. The flashback video starts 3 s into the song and lasts 15 s.")]
    [SerializeField] private float songDuration = 19.5f;
    [Tooltip("The music fades out over its last seconds.")]
    [SerializeField] private float musicFadeOut = 2.5f;
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private string skipHint = "Space: skip";

    [Tooltip("Called when the music starts (e.g. to start the flashback).")]
    public UnityEvent onMusicStarted;
    [Tooltip("Called as soon as the music ends or is skipped, before the fade (e.g. to stop the flashback).")]
    public UnityEvent onMusicStopping;
    [Tooltip("Called when the music is over or skipped and the player has control again.")]
    public UnityEvent onMusicFinished;

    private AudioSource source;
    private Transform heldParent;
    private Vector3 heldPos, heldScale;
    private Quaternion heldRot;
    private bool skipped;
    private GameObject hint;
    private Behaviour[] lockedPlayer;

    public bool IsPlaying { get; private set; }

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // the song is the moment's soundtrack
        if (performanceCamera != null) performanceCamera.enabled = false;

        if (mandolin != null)
        {
            // remember the pose in his hands, then put it on the bench
            heldParent = mandolin.transform.parent;
            heldPos = mandolin.transform.localPosition;
            heldRot = mandolin.transform.localRotation;
            heldScale = mandolin.transform.localScale;
            mandolin.SetActive(true);
            PutOnBench();
        }
    }

    public void Play()
    {
        if (!IsPlaying) StartCoroutine(Perform());
    }

    private void PutOnBench()
    {
        if (restSpot == null) return;
        Vector3 scale = mandolin.transform.lossyScale;
        mandolin.transform.SetParent(restSpot, false);
        mandolin.transform.localPosition = Vector3.zero;
        mandolin.transform.localRotation = Quaternion.identity;
        Vector3 parentScale = restSpot.lossyScale;
        mandolin.transform.localScale = new Vector3(scale.x / parentScale.x, scale.y / parentScale.y, scale.z / parentScale.z);
    }

    private void TakeInHands()
    {
        mandolin.transform.SetParent(heldParent, false);
        mandolin.transform.localPosition = heldPos;
        mandolin.transform.localRotation = heldRot;
        mandolin.transform.localScale = heldScale;
    }

    private IEnumerator Perform()
    {
        IsPlaying = true;
        skipped = false;
        PlayerInteractor.Blocked = true; // no "Press E to talk" during the cutscene
        LockPlayer(true);
        var fader = FindAnyObjectByType<ScreenFader>();
        if (fader != null) yield return fader.FadeTo(1f, fadeDuration);

        if (mandolin != null) TakeInHands();
        if (leo != null)
        {
            leo.SetInstrument(neckHold, strumPoint);
            leo.PlayingMusic = true;
        }
        if (performanceCamera != null) performanceCamera.enabled = true;
        ShowHint(true);
        if (fader != null) yield return fader.FadeTo(0f, fadeDuration);

        if (music != null)
        {
            source.clip = music;
            source.volume = volume;
            source.Play();
        }
        onMusicStarted.Invoke();

        float length = music != null ? music.length : 5f;
        if (songDuration > 0f) length = Mathf.Min(length, songDuration);
        float end = Time.time + length;
        while (Time.time < end && !skipped)
        {
            var kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame) skipped = true;
            // the song fades out instead of being cut
            float left = end - Time.time;
            source.volume = volume * (musicFadeOut > 0f ? Mathf.Clamp01(left / musicFadeOut) : 1f);
            yield return null;
        }

        ShowHint(false);
        onMusicStopping.Invoke();
        // skipped: the music fades out with the screen
        StartCoroutine(FadeVolume(fadeDuration));
        if (fader != null) yield return fader.FadeTo(1f, fadeDuration);
        source.Stop();
        if (leo != null) leo.PlayingMusic = false;
        if (mandolin != null) PutOnBench();
        if (performanceCamera != null) performanceCamera.enabled = false;
        if (fader != null) yield return fader.FadeTo(0f, fadeDuration);

        LockPlayer(false);
        PlayerInteractor.Blocked = false;
        IsPlaying = false;
        onMusicFinished.Invoke();
    }

    private IEnumerator FadeVolume(float duration)
    {
        float from = source.volume;
        for (float t = 0f; t < duration && source.isPlaying; t += Time.deltaTime)
        {
            source.volume = Mathf.Lerp(from, 0f, t / duration);
            yield return null;
        }
        source.volume = 0f;
    }

    // The player can't move or look around during the song.
    private void LockPlayer(bool locked)
    {
        if (lockedPlayer == null)
        {
            var controller = FindAnyObjectByType<playercontroller>();
            if (controller == null) return;
            lockedPlayer = new Behaviour[] { controller, controller.GetComponent<playerinputcontroller>() };
        }
        foreach (var b in lockedPlayer)
            if (b != null) b.enabled = !locked;
    }

    // "Space: skip" in the bottom right corner, like a cutscene.
    private void ShowHint(bool show)
    {
        if (show && hint == null)
        {
            RectTransform canvas = MushroomUI.Canvas("SkipHint_UI");
            canvas.SetParent(transform, false);
            hint = canvas.gameObject;
            TMP_Text text = MushroomUI.Text("Hint", canvas, skipHint, 20f, new Color(1f, 1f, 1f, 0.75f));
            text.alignment = TextAlignmentOptions.BottomRight;
            RectTransform r = text.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(1f, 0f);
            r.anchoredPosition = new Vector2(-30f, 24f);
            r.sizeDelta = new Vector2(300f, 30f);
        }
        if (hint != null) hint.SetActive(show);
    }
}
