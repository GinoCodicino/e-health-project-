using UnityEngine;

/// <summary>
/// Footstep sounds for the player, in every level: put it on the main_character prefab.
/// A step plays each time the player has walked stepLength metres on the ground,
/// so sprinting speeds the steps up and a locked player (dialogue, cutscene) makes none.
/// For now only grass; rock will come with a ground check under the player.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerFootsteps : MonoBehaviour
{
    [Header("Sounds")]
    [SerializeField] private AudioClip[] grassSteps;
    [SerializeField, Range(0f, 1f)] private float volume = 0.5f;
    [SerializeField] private Vector2 pitchRange = new Vector2(0.9f, 1.1f);
    [SerializeField] private Vector2 volumeVariation = new Vector2(0.85f, 1f);

    [Header("Rhythm")]
    [Tooltip("Metres walked between two steps.")]
    [SerializeField] private float stepLength = 1.2f;
    [Tooltip("A bigger move in one frame is a teleport, not a step.")]
    [SerializeField] private float teleportDistance = 1f;

    private CharacterController characterController;
    private AudioSource source;
    private Vector3 lastPosition;
    private float walked;
    private int lastClip = -1;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // it's us walking: no 3D
    }

    private void OnEnable()
    {
        lastPosition = transform.position;
        walked = 0f;
    }

    private void Update()
    {
        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        delta.y = 0f;
        float distance = delta.magnitude;

        if (distance > teleportDistance)
        {
            walked = 0f;
            return;
        }
        // isGrounded flickers on slopes: in the air we just don't count, without starting over
        if (!characterController.enabled || !characterController.isGrounded) return;

        walked += distance;
        if (walked < stepLength) return;

        walked = 0f;
        PlayStep(grassSteps);
    }

    private void PlayStep(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return;

        // never the same clip twice in a row
        int index = Random.Range(0, clips.Length);
        if (clips.Length > 1 && index == lastClip) index = (index + 1) % clips.Length;
        lastClip = index;
        if (clips[index] == null) return;

        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.PlayOneShot(clips[index], volume * Random.Range(volumeVariation.x, volumeVariation.y));
    }
}
