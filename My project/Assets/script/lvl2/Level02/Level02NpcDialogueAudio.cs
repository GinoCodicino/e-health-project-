using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Original stylised, syllabic voices for the existing Level 2 typewriter dialogues.
/// Reads the runtime UI only; does not change quest, text, buttons or NPC animation.
/// Attach once to a scene object, not to each character.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(200)]
public sealed class Level02NpcDialogueAudio : MonoBehaviour
{
    private static readonly string[] CanvasNames =
        { "ForestQuest_UI", "BridgeQuest_UI", "DeerRescue_UI" };

    [Header("Suono dei dialoghi")]
    [SerializeField, Range(0f, .6f)] private float volume = .25f;
    [SerializeField, Range(.04f, .35f)] private float intervallo = .12f;
    [Tooltip("Moltiplicatore del ritmo delle voci sintetiche. 2 = circa una sillaba ogni 0.06 s con Intervallo 0.12.")]
    [SerializeField, Range(.7f, 3f)] private float velocitaParlato = 2f;
    [Tooltip("Variazione melodica delle sillabe.")]
    [SerializeField, Range(0f, .30f)] private float espressivita = .16f;

    [Header("Clip opzionali (vuote = voci generate automaticamente)")]
    [SerializeField] private AudioClip peterClip;
    [SerializeField] private AudioClip noahClip;
    [SerializeField] private AudioClip rowanClip;
    [SerializeField] private AudioClip miaClip;

    [Header("Tonalita dei personaggi")]
    [SerializeField, Range(.55f, 1.65f)] private float peterPitch = 1.08f;
    [SerializeField, Range(.55f, 1.65f)] private float noahPitch = .90f;
    [SerializeField, Range(.55f, 1.65f)] private float rowanPitch = .78f;
    [SerializeField, Range(.55f, 1.65f)] private float miaPitch = 1.30f;

    private readonly GameObject[] roots = new GameObject[CanvasNames.Length];
    private readonly System.Random random = new System.Random();
    private const int Vowels = 5, Attacks = 4;
    private readonly AudioClip[] syllables = new AudioClip[Vowels * Attacks];
    private int syllableNumber;
    private AudioSource voice;
    private bool playingGenerated;
    private TMP_Text currentSpeech;
    private string lastLine;
    private int lastVisible;
    private float nextSearch, nextSound;

    private void Awake()
    {
        // Dedicated source: never takes over ambience, wind or music.
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.loop = false;
        voice.spatialBlend = 0f;
        voice.ignoreListenerPause = true;
        voice.priority = 64;
        voice.dopplerLevel = 0f;
        voice.reverbZoneMix = 0f;
        voice.bypassEffects = true;
        voice.bypassReverbZones = true;
        for (int i = 0; i < syllables.Length; i++)
            syllables[i] = GenerateSyllable(i / Attacks, i % Attacks);
    }

    private void LateUpdate()
    {
        float now = Time.unscaledTime;
        bool search = now >= nextSearch;
        if (search) nextSearch = now + .15f;

        TMP_Text speaker = null, speech = null;
        for (int i = 0; i < roots.Length; i++)
        {
            if (search && (roots[i] == null || !roots[i].activeInHierarchy))
            {
                var candidate = GameObject.Find(CanvasNames[i]);
                if (candidate != null)
                    roots[i] = candidate;
            }
            GameObject root = roots[i];
            if (root == null || !root.activeInHierarchy) continue;
            if (FindDialogue(root.transform, out speaker, out speech))
                break;
        }

        if (speech == null || speaker == null)
        {
            ResetLine();
            return;
        }

        string line = speech.text ?? "";
        string name = speaker.text.Trim();
        int count = speech.textInfo.characterCount;
        int visible = Mathf.Clamp(speech.maxVisibleCharacters, 0, count);
        if (currentSpeech != speech || lastLine != line || visible < lastVisible)
        {
            ResetLine();
            currentSpeech = speech;
            lastLine = line;
            nextSound = now;
        }

        // Player lines, quest announcements and already-complete text are silent.
        if (line.TrimStart().StartsWith("You:", StringComparison.OrdinalIgnoreCase) ||
            !VoiceFor(name, out AudioClip clip, out float pitch) ||
            count == 0 || visible >= count)
        {
            // The short generated syllable already fades to zero. Let its
            // final milliseconds finish rather than cutting the waveform.
            StopCustomClip();
            lastVisible = visible;
            return;
        }

        // Follow the revealed text. Different characters produce vowel-like
        // sounds with different attacks; punctuation leaves breathing space.
        char letter = '\0';
        char previous = '\0';
        float pause = 0f;
        for (int i = lastVisible; i < visible; i++)
        {
            char c = char.ToLowerInvariant(speech.textInfo.characterInfo[i].character);
            if (char.IsLetterOrDigit(c))
            {
                letter = c;
                if (i > 0)
                    previous = char.ToLowerInvariant(speech.textInfo.characterInfo[i - 1].character);
            }
            else if (c == '.' || c == '!' || c == '?' || c == ';' || c == ':')
                pause = Mathf.Max(pause, .145f);
            else if (c == ',')
                pause = Mathf.Max(pause, .075f);
        }
        lastVisible = visible;

        if (pause > 0f)
        {
            nextSound = Mathf.Max(nextSound, now + pause);
            return;
        }
        if (letter == '\0' || now < nextSound || volume <= 0f) return;

        bool generated = clip == null;
        if (voice.isPlaying && (generated || playingGenerated)) return;
        // Do not interrupt a synthetic syllable mid-waveform.
        float speed = generated ? Mathf.Max(.7f, velocitaParlato) : 1f;
        float interval = Mathf.Max(.035f, intervallo / speed);
        nextSound = now + interval * (.88f + .24f * (float)random.NextDouble());

        if (generated)
            clip = syllables[ChooseVowel(letter, visible) * Attacks + ChooseAttack(letter, previous)];

        // Small melodic arcs, with a less predictable stress on each syllable.
        float curve = Mathf.Sin(syllableNumber * .76f) * .52f +
                      Mathf.Sin(syllableNumber * 1.83f) * .18f +
                      ((float)random.NextDouble() * 2f - 1f) * .42f;
        syllableNumber++;
        if (voice.isPlaying) voice.Stop(); // custom clips only
        voice.clip = clip;
        playingGenerated = generated;
        voice.volume = volume * (.86f + .14f * (float)random.NextDouble());
        voice.pitch = Mathf.Clamp(pitch * (1f + espressivita * curve), .45f, 2f);
        voice.Play();
    }

    private static int ChooseVowel(char letter, int index)
    {
        switch (letter)
        {
            case 'a': return 0;
            case 'e': return 1;
            case 'i': case 'y': return 2;
            case 'o': return 3;
            case 'u': return 4;
            default: return (letter + index * 3) % Vowels;
        }
    }

    private static int ChooseAttack(char letter, char previous)
    {
        char c = "aeiouy".IndexOf(letter) >= 0 ? previous : letter;
        if ("pbtdkgcq".IndexOf(c) >= 0) return 1;
        if ("sfzhxv".IndexOf(c) >= 0) return 2;
        if ("mnrlw".IndexOf(c) >= 0) return 3;
        return 0;
    }

    private static bool FindDialogue(Transform root, out TMP_Text speaker, out TMP_Text speech)
    {
        speaker = speech = null;
        foreach (Transform child in root)
        {
            if (child.name != "Page" || !child.gameObject.activeInHierarchy ||
                child.Find("PushTrack") != null) continue;
            var rect = child as RectTransform;
            // Fullscreen minigames are centred, dialogue pages are at the bottom.
            if (rect == null || Mathf.Abs(rect.anchorMin.y) > .01f ||
                Mathf.Abs(rect.anchorMax.y) > .01f || Mathf.Abs(rect.pivot.y) > .01f) continue;
            int labels = 0;
            foreach (Transform item in child)
            {
                if (!item.gameObject.activeInHierarchy) continue;
                var label = item.GetComponent<TMP_Text>();
                if (label == null) continue;
                if (labels == 0) speaker = label;
                if (labels == 1) speech = label;
                labels++;
            }
            if (labels == 2) return true;
            speaker = speech = null;
        }
        return false;
    }

    private bool VoiceFor(string name, out AudioClip clip, out float pitch)
    {
        switch (name.ToLowerInvariant())
        {
            case "peter": clip = peterClip; pitch = peterPitch; return true;
            case "noah": clip = noahClip; pitch = noahPitch; return true;
            case "rowan": clip = rowanClip; pitch = rowanPitch; return true;
            case "mia": clip = miaClip; pitch = miaPitch; return true;
            default: clip = null; pitch = 1f; return false;
        }
    }

    private void StopCustomClip()
    {
        // Generated clips normally finish in a fraction of a second,
        // so a tiny natural tail is enough to avoid pops at close/skip.
        if (voice != null && voice.isPlaying && !playingGenerated) voice.Stop();
    }

    private void ResetLine()
    {
        StopCustomClip();
        currentSpeech = null;
        lastLine = null;
        lastVisible = 0;
        syllableNumber = 0;
    }

    private void OnDisable()
    {
        ResetLine();
        if (voice != null) voice.Stop();
    }

    private void OnDestroy()
    {
        if (voice != null) { voice.Stop(); voice.clip = null; Destroy(voice); }
        foreach (var clip in syllables)
            if (clip != null) Destroy(clip);
    }

    // Original formant synthesizer. No recorded speech or game audio samples.
    // Formants approximate different vowels; four articulations change the onset.
    private static readonly float[] F1 = { 730f, 480f, 310f, 520f, 350f };
    private static readonly float[] F2 = { 1180f, 1900f, 2350f, 900f, 780f };
    private static readonly float[] F3 = { 2600f, 2750f, 3150f, 2550f, 2400f };

    private static float Resonance(float frequency, float centre, float width)
    {
        float d = (frequency - centre) / width;
        return Mathf.Exp(-.5f * d * d);
    }

    private static float HarmonicWeight(float frequency, int harmonic, float f1, float f2, float f3)
    {
        return (.045f + .95f * Resonance(frequency, f1, 145f) +
                .59f * Resonance(frequency, f2, 215f) +
                .12f * Resonance(frequency, f3, 285f)) / Mathf.Pow(harmonic, .80f);
    }

    private static AudioClip GenerateSyllable(int vowel, int attack)
    {
        const int rate = 48000, harmonics = 14;
        const float fundamental = 235f;
        float duration = .045f + (attack == 2 ? .009f : .004f);
        int length = Mathf.RoundToInt(rate * duration);
        var samples = new float[length];
        var startWeights = new float[harmonics];
        var vowelWeights = new float[harmonics];


        float onsetF1 = attack == 3 ? 280f : 380f;
        float onsetF2 = attack == 3 ? 960f : 1450f;
        for (int h = 1; h <= harmonics; h++)
        {
            float frequency = fundamental * h;
            startWeights[h - 1] = HarmonicWeight(frequency, h, onsetF1, onsetF2, 2300f);
            vowelWeights[h - 1] = HarmonicWeight(frequency, h, F1[vowel], F2[vowel], F3[vowel]);
        }

        float phase = 0f, peak = 0f, filtered = 0f;
        // Smooth away harsh high-frequency harmonics before playback/pitch shifting.
        float filter = 1f - Mathf.Exp(-2f * Mathf.PI * 2400f / rate);
        for (int i = 0; i < length; i++)
        {
            float t = i / (float)rate;
            float u = i / (float)(length - 1);
            float glideTime = attack == 0 ? .006f : .019f;
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / glideTime));
            // Quick, rounded pitch movement rather than a fixed electronic beep.
            float f = fundamental * (1f + .055f * Mathf.Sin(u * Mathf.PI) - .045f * u);
            phase += 2f * Mathf.PI * f / rate;

            float tone = 0f;
            for (int h = 1; h <= harmonics; h++)
                tone += Mathf.Sin(phase * h) *
                        Mathf.Lerp(startWeights[h - 1], vowelWeights[h - 1], open);

            // No noise component: consonants are now voiced formant changes only.
            float voiced = attack == 2 ? .56f + .44f * open :
                           attack == 1 ? .70f + .30f * open : 1f;
            filtered += filter * (tone * voiced - filtered);
            // Raised-cosine attack/release: smooth value and slope at both ends.
            float attackEnvelope = .5f - .5f * Mathf.Cos(Mathf.PI * Mathf.Clamp01(t / .009f));
            float releaseEnvelope = .5f - .5f * Mathf.Cos(Mathf.PI * Mathf.Clamp01((length - 1 - i) / (rate * .018f)));
            float sample = filtered * attackEnvelope * releaseEnvelope;
            if (i == 0 || i == length - 1) sample = 0f;
            samples[i] = sample;
            peak = Mathf.Max(peak, Mathf.Abs(sample));
        }
        if (peak > .0001f)
            for (int i = 0; i < length; i++) samples[i] *= .60f / peak;

        AudioClip clip = AudioClip.Create("Level02 Voice " + vowel + "-" + attack, length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
