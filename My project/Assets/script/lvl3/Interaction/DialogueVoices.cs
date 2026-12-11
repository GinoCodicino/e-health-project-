using TMPro;
using UnityEngine;

/// <summary>
/// Voices of the level 3 dialogues: short synthetic syllables that follow the text as it is typed,
/// one tone per character, the player included. Same sound as Level02NpcDialogueAudio (copied from it,
/// since that one only knows the level 2 dialogues). Put it once in the scene.
/// </summary>
public class DialogueVoices : MonoBehaviour
{
    [SerializeField, Range(0f, 0.6f)] private float volume = 0.25f;
    [Tooltip("Seconds between two syllables.")]
    [SerializeField, Range(0.035f, 0.2f)] private float interval = 0.06f;
    [Tooltip("How much the melody of the voice varies.")]
    [SerializeField, Range(0f, 0.3f)] private float expressiveness = 0.16f;

    [Header("Tone (low = deep voice)")]
    [SerializeField, Range(0.55f, 1.65f)] private float playerPitch = 1.2f;
    [SerializeField, Range(0.55f, 1.65f)] private float ethanPitch = 0.8f;
    [SerializeField, Range(0.55f, 1.65f)] private float leoPitch = 1f;

    private const int Vowels = 5, Attacks = 4;
    private readonly AudioClip[] syllables = new AudioClip[Vowels * Attacks];
    private AudioSource voice;
    private float pitch = 1f, nextSound;
    private int lastVisible, syllableNumber;

    private void Awake()
    {
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 0f;
        voice.priority = 64;
        voice.bypassEffects = true;
        voice.bypassReverbZones = true;
        for (int i = 0; i < syllables.Length; i++)
            syllables[i] = GenerateSyllable(i / Attacks, i % Attacks);
    }

    private void Start()
    {
        // the player prefab, shared with the other levels, has its own voices: don't hear both
        var shared = FindAnyObjectByType<NpcDialogueAudio>();
        if (shared != null) shared.enabled = false;
    }

    private void OnEnable() => DialogueRunner.LineShown += OnLineShown;
    private void OnDisable() => DialogueRunner.LineShown -= OnLineShown;

    private void OnDestroy()
    {
        foreach (var clip in syllables) Destroy(clip);
    }

    private void OnLineShown(DialogueLine line, bool npcSpeaking)
    {
        pitch = !npcSpeaking ? playerPitch : DialogueRunner.NpcName.StartsWith("Ethan") ? ethanPitch : leoPitch;
        lastVisible = 0;
        syllableNumber = 0;
        nextSound = 0f;
    }

    private void LateUpdate()
    {
        TMP_Text speech = DialogueRunner.Speech;
        if (speech == null) return;
        int count = speech.textInfo.characterCount;
        int visible = Mathf.Clamp(speech.maxVisibleCharacters, 0, count);
        if (visible >= count) { lastVisible = visible; return; } // fully written

        // the letters typed since the last frame; punctuation leaves a pause
        float now = Time.unscaledTime;
        char letter = '\0', previous = '\0';
        float pause = 0f;
        for (int i = lastVisible; i < visible; i++)
        {
            char c = char.ToLowerInvariant(speech.textInfo.characterInfo[i].character);
            if (char.IsLetterOrDigit(c))
            {
                letter = c;
                if (i > 0) previous = char.ToLowerInvariant(speech.textInfo.characterInfo[i - 1].character);
            }
            else if (".!?;:".IndexOf(c) >= 0) pause = 0.145f;
            else if (c == ',') pause = Mathf.Max(pause, 0.075f);
        }
        lastVisible = visible;

        if (pause > 0f) { nextSound = Mathf.Max(nextSound, now + pause); return; }
        if (letter == '\0' || now < nextSound || voice.isPlaying) return; // never cuts a syllable
        nextSound = now + interval * Random.Range(0.88f, 1.12f);

        float melody = Mathf.Sin(syllableNumber * 0.76f) * 0.52f
                     + Mathf.Sin(syllableNumber * 1.83f) * 0.18f
                     + Random.Range(-0.42f, 0.42f);
        syllableNumber++;
        voice.clip = syllables[ChooseVowel(letter, visible) * Attacks + ChooseAttack(letter, previous)];
        voice.volume = volume * Random.Range(0.86f, 1f);
        voice.pitch = pitch * (1f + expressiveness * melody);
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

    // ---------------- sound synthesis ----------------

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

        AudioClip clip = AudioClip.Create("Level3 Voice " + vowel + "-" + attack, length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
