using System.Collections;
using UnityEngine;

/// <summary>
/// A piece of litter on the summit: press E nearby to pick it up.
/// It shrinks away (with the pickup sound) and tells the SummitTrashCounter.
/// </summary>
public class TrashPickup : MonoBehaviour, IInteractable
{
    [SerializeField] private string displayName = "can";
    [SerializeField] private float pickupDuration = 0.25f;
    [SerializeField] private AudioClip pickupSound;
    [Range(0f, 1f)] [SerializeField] private float pickupVolume = 0.8f;

    private bool pickedUp;

    public string Prompt => $"Press E to pick up the {displayName}";
    public Transform Point => transform;
    public bool CanInteract => isActiveAndEnabled && !pickedUp;
    public bool PickedUp => pickedUp;

    private void OnEnable()
    {
        PlayerInteractor.Register(this);
        SummitTrashCounter.Register(this);
    }

    private void OnDisable() => PlayerInteractor.Unregister(this);

    public void Interact(PlayerInteractor interactor)
    {
        if (pickedUp) return;
        pickedUp = true;
        SummitTrashCounter.NotifyPickedUp(this);
        PlayPickupSound(pickupSound, pickupVolume);
        StartCoroutine(Vanish());
    }

    /// <summary>Plays a pickup sound at the listener (full volume, not 3D).</summary>
    public static void PlayPickupSound(AudioClip clip, float volume)
    {
        if (clip == null) return;
        var listener = FindAnyObjectByType<AudioListener>();
        Vector3 at = listener != null ? listener.transform.position : Vector3.zero;
        AudioSource.PlayClipAtPoint(clip, at, volume);
    }

    private IEnumerator Vanish()
    {
        Vector3 start = transform.localScale;
        for (float t = 0f; t < pickupDuration; t += Time.deltaTime)
        {
            transform.localScale = Vector3.Lerp(start, Vector3.zero, t / pickupDuration);
            transform.position += Vector3.up * Time.deltaTime;
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
