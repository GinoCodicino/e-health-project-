using UnityEngine;

/// <summary>
/// Decorative flock following an elliptical flight path. Assign the already
/// animated flock prefab from the asset package. Optional spatial bird sounds.
/// No quest/player dependencies.
/// The component is attached to an empty object marking the centre of the route.
/// </summary>
[DisallowMultipleComponent]
public sealed class SkyBirdFlock : MonoBehaviour
{
    [Header("Animated birds")]
    [SerializeField] private GameObject birdPrefab;
    [Min(.05f)] [SerializeField] private float sizeMultiplier = 1f;
    [Tooltip("Set 180 if the birds fly backwards, or +/-90 if sideways.")]
    [SerializeField] private float modelYaw = 0f;
    [Tooltip("Prevent an Animator's root motion from competing with the flight path.")]
    [SerializeField] private bool disableRootMotion = true;

    [Header("Flight path (world metres, relative to this object's position)")]
    [Min(2f)] [SerializeField] private float radiusX = 45f;
    [Min(2f)] [SerializeField] private float radiusZ = 65f;
    [SerializeField] private float height = 32f;
    [Min(0f)] [SerializeField] private float heightVariation = 3f;
    [Min(.1f)] [SerializeField] private float flightSpeed = 8f;
    [Range(0f,360f)] [SerializeField] private float startAngle = 0f;
    [SerializeField] private bool clockwise = true;
    [Range(0f,25f)] [SerializeField] private float bankDegrees = 8f;

    [Header("Bird sounds (optional)")]
    [SerializeField] private bool enableBirdSounds = true;
    [SerializeField] private AudioClip[] birdSounds;
    [Range(0f, 1f)] [SerializeField] private float soundVolume = .18f;
    [Min(.1f)] [SerializeField] private float soundMinDistance = 10f;
    [Min(1f)] [SerializeField] private float soundMaxDistance = 50f;
    [Min(.1f)] [SerializeField] private float minChirpPause = .35f;
    [Min(.1f)] [SerializeField] private float maxChirpPause = 1f;

    [Tooltip("Maximum number of simultaneous chirps per flock.")]
    [Range(1, 4)] [SerializeField] private int maxSimultaneousChirps = 3;
    [Tooltip("Probability of a quick answering chirp before the previous one ends.")]
    [Range(0f, 1f)] [SerializeField] private float overlapChance = .35f;

    private AudioSource[] birdVoices;
    private const int VoicePoolSize = 4;
    private bool quickAnswerPending;
    private AudioListener listener;
    private float nextListenerSearch;
    private float nextChirpTime;
    private bool listenerWasNear;

    private Transform flightRoot;
    private float angle;

    private void Start()
    {
        if (!birdPrefab)
        {
            Debug.LogWarning("SkyBirdFlock: assign the animated bird/flock prefab in the Inspector.", this);
            return;
        }
        // Keep the flight transform separate from the model's actual animation.
        flightRoot = new GameObject("Birds - flight route").transform;
        flightRoot.SetParent(transform, true);
        GameObject birds = Instantiate(birdPrefab, flightRoot, false);
        birds.name = birdPrefab.name;
        birds.transform.localPosition = Vector3.zero;
        birds.transform.localScale *= Mathf.Max(.05f, sizeMultiplier);

        if (disableRootMotion)
        {
            var animators = birds.GetComponentsInChildren<Animator>(true);
            foreach (Animator animator in animators)
                if (animator) animator.applyRootMotion = false;
        }
        angle = startAngle * Mathf.Deg2Rad;
        Pose();
    }

    private Vector3 ForwardAxis()
    {
        Vector3 flat = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        return flat.sqrMagnitude > .0001f ? flat.normalized : Vector3.forward;
    }

    private Vector3 Route(float a)
    {
        Vector3 forward = ForwardAxis();
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        return transform.position
            + right * (Mathf.Max(2f, radiusX) * Mathf.Cos(a))
            + forward * (Mathf.Max(2f, radiusZ) * Mathf.Sin(a))
            + Vector3.up * (height + heightVariation * Mathf.Sin(2f * a + .6f));
    }

    private void Update()
    {
        if (!flightRoot) return;
        float rx = Mathf.Max(2f, radiusX), rz = Mathf.Max(2f, radiusZ);
        float dx = -rx * Mathf.Sin(angle), dz = rz * Mathf.Cos(angle);
        // Follow a roughly constant horizontal speed even on a long, narrow ellipse.
        float metresPerRadian = Mathf.Sqrt(dx * dx + dz * dz);
        float direction = clockwise ? 1f : -1f;
        angle = Mathf.Repeat(angle + direction * Mathf.Max(.1f, flightSpeed)
                / Mathf.Max(.1f, metresPerRadian) * Time.deltaTime, 2f * Mathf.PI);
        Pose();
        UpdateBirdSounds();
    }

    private void Pose()
    {
        float direction = clockwise ? 1f : -1f;
        Vector3 tangent = Route(angle + direction * .002f) - Route(angle);
        if (tangent.sqrMagnitude < .0000001f) tangent = ForwardAxis();
        Quaternion heading = Quaternion.LookRotation(tangent.normalized, Vector3.up);
        Quaternion bank = Quaternion.AngleAxis(direction * bankDegrees, Vector3.forward);
        flightRoot.SetPositionAndRotation(Route(angle), heading * bank *
            Quaternion.Euler(0f, modelYaw, 0f));
    }

    private void UpdateBirdSounds()
    {
        if (!enableBirdSounds || birdSounds == null || birdSounds.Length == 0)
        {
            SilenceBirds();
            return;
        }

        // The active AudioListener usually lives on Main Camera, under the player.
        // Retry at most once per second if the camera changes or is not ready yet.
        if (!listener || !listener.isActiveAndEnabled)
        {
            listener = null;
            if (Time.unscaledTime >= nextListenerSearch)
            {
                nextListenerSearch = Time.unscaledTime + 1f;
                AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
                foreach (AudioListener candidate in listeners)
                {
                    if (candidate.isActiveAndEnabled)
                    {
                        listener = candidate;
                        break;
                    }
                }
            }
        }

        float nearDistance = Mathf.Max(.1f, soundMinDistance);
        float farDistance = Mathf.Max(nearDistance + .1f, soundMaxDistance);
        if (!listener || (listener.transform.position - flightRoot.position).sqrMagnitude >= farDistance * farDistance)
        {
            SilenceBirds();
            return;
        }

        // A small fixed pool, shared by all birds in this moving flock.
        EnsureBirdVoices();
        int voiceLimit = Mathf.Clamp(maxSimultaneousChirps, 1, VoicePoolSize);
        AudioSource freeVoice = null;
        int playingCount = 0;
        foreach (AudioSource voice in birdVoices)
        {
            if (!voice) continue;
            voice.minDistance = nearDistance;
            voice.maxDistance = farDistance;
            voice.volume = Mathf.Clamp01(soundVolume);
            if (voice.isPlaying) playingCount++;
            else if (!freeVoice) freeVoice = voice;
        }

        if (!listenerWasNear)
        {
            nextChirpTime = Time.time + Random.Range(.1f, .5f);
            listenerWasNear = true;
        }

        if (AudioListener.pause || Time.timeScale <= 0f || Time.time < nextChirpTime)
            return;

        if (playingCount >= voiceLimit || !freeVoice)
        {
            // Do not interrupt a chirp; wait briefly for a free voice.
            nextChirpTime = Time.time + .08f;
            return;
        }

        AudioClip clip = PickBirdSound();
        if (!clip)
        {
            nextChirpTime = Time.time + 1f;
            quickAnswerPending = false;
            return;
        }

        freeVoice.pitch = Random.Range(.93f, 1.07f);
        freeVoice.clip = clip;
        freeVoice.Play();
        float duration = clip.length / freeVoice.pitch;
        float pauseMin = Mathf.Max(.1f, minChirpPause);
        float pauseMax = Mathf.Max(pauseMin, maxChirpPause);

        // Start new chirps independently of previous clip duration. Occasionally
        // a second bird answers almost immediately, creating a brief overlap.
        bool scheduleAnswer = voiceLimit > playingCount + 1
            && !quickAnswerPending && duration > .06f
            && Random.value < Mathf.Clamp01(overlapChance);
        quickAnswerPending = scheduleAnswer;
        float gap = scheduleAnswer
            ? Mathf.Clamp(duration * .35f, .025f, .15f)
            : Random.Range(pauseMin, pauseMax);
        nextChirpTime = Time.time + gap;
    }

    private void EnsureBirdVoices()
    {
        if (birdVoices != null) return;
        birdVoices = new AudioSource[VoicePoolSize];
        for (int i = 0; i < VoicePoolSize; i++)
        {
            AudioSource voice = flightRoot.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.loop = false;
            voice.spatialBlend = 1f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.dopplerLevel = 0f;
            birdVoices[i] = voice;
        }
    }

    private AudioClip PickBirdSound()
    {
        // Ignore empty Inspector slots and choose uniformly among assigned clips.
        int count = 0;
        AudioClip selected = null;
        foreach (AudioClip clip in birdSounds)
        {
            if (!clip) continue;
            count++;
            if (Random.Range(0, count) == 0) selected = clip;
        }
        return selected;
    }

    private void SilenceBirds()
    {
        if (listenerWasNear && birdVoices != null)
            foreach (AudioSource voice in birdVoices)
                if (voice) voice.Stop();
        listenerWasNear = false;
        quickAnswerPending = false;
    }

    private void OnEnable()
    {
        if (flightRoot) flightRoot.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        SilenceBirds();
        if (flightRoot) flightRoot.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (flightRoot) Destroy(flightRoot.gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(.15f,.78f,1f,.9f);
        Vector3 previous = Route(0f);
        const int steps = 80;
        for (int i = 1; i <= steps; i++)
        {
            Vector3 next = Route(i * 2f * Mathf.PI / steps);
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * height);
        Gizmos.DrawWireSphere(Route(startAngle * Mathf.Deg2Rad), 1f);
    }
}
