using System.Collections;
using UnityEngine;

/// <summary>
/// One of Leo's pages of sheet music, blown away by the storm: an old IPCC report page with his
/// song written on the back. Hidden until Leo asks for his pages, then it flutters in the wind
/// near the ground (stronger in gusts). Press E nearby to pick it up.
/// </summary>
public class SheetMusicPage : MonoBehaviour, IInteractable
{
    [Tooltip("The IPCC fact printed on this page (shown when it is picked up).")]
    [TextArea(2, 6)] public string fact;
    [Tooltip("Where the fact comes from, e.g. \"IPCC AR6 Synthesis Report, SPM A.1.2, p.10\".")]
    public string source;

    [Header("Flutter")]
    [SerializeField] private float hoverHeight = 0.35f;
    [SerializeField] private float bobAmplitude = 0.12f;
    [SerializeField] private float swayAmplitude = 0.25f;
    [SerializeField] private float pickupDuration = 0.3f;
    [SerializeField] private AudioClip pickupSound;
    [Range(0f, 1f)] [SerializeField] private float pickupVolume = 0.8f;

    /// <summary>A page was picked up (its fact is shown at the bottom of the screen).</summary>
    public static event System.Action<SheetMusicPage> PickedUp;

    private Vector3 home;
    private float phase;
    private bool pickedUp;
    private Renderer[] renderers;

    public string Prompt => "Press E to pick up the page";
    public Transform Point => transform;
    public bool CanInteract => isActiveAndEnabled && LeoSheetQuest.Started && !pickedUp;

    private void Awake()
    {
        home = transform.position;
        phase = Random.value * 10f;
        renderers = GetComponentsInChildren<Renderer>();
    }

    // In Start, once the quest was reset or kept (LeoQuestGiver.Awake): already picked up before going climbing?
    private void Start()
    {
        if (LeoSheetQuest.IsPicked(name)) { pickedUp = true; gameObject.SetActive(false); }
    }

    private void OnEnable()
    {
        PlayerInteractor.Register(this);
        LeoSheetQuest.Changed += UpdateVisible;
        UpdateVisible();
    }

    private void OnDisable()
    {
        PlayerInteractor.Unregister(this);
        LeoSheetQuest.Changed -= UpdateVisible;
    }

    private void UpdateVisible()
    {
        bool visible = LeoSheetQuest.Started && !pickedUp;
        foreach (var r in renderers) r.enabled = visible;
    }

    private void Update()
    {
        if (pickedUp || !LeoSheetQuest.Started) return;
        var wind = WindSystem.Instance;
        Vector3 dir = wind != null ? wind.Direction : Vector3.forward;
        float gust = wind != null ? wind.Gust01 : 0f;
        float t = Time.time + phase;

        float bob = Mathf.Sin(t * 2.1f) * bobAmplitude * (1f + gust);
        float sway = Mathf.Sin(t * 1.3f) * swayAmplitude * (0.5f + gust);
        transform.position = home + Vector3.up * (hoverHeight + bob) + dir * sway;
        // tumbles a little, flaps harder in gusts
        transform.rotation = Quaternion.Euler(
            -30f + Mathf.Sin(t * 3.0f) * (15f + 25f * gust),
            t * 40f,
            Mathf.Sin(t * 2.4f) * (10f + 30f * gust));
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (!CanInteract) return;
        pickedUp = true;
        LeoSheetQuest.FindPage(name);
        PickedUp?.Invoke(this);
        TrashPickup.PlayPickupSound(pickupSound, pickupVolume);
        StartCoroutine(FlyToPlayer(interactor.transform));
    }

    private IEnumerator FlyToPlayer(Transform player)
    {
        Vector3 start = transform.position, scale = transform.localScale;
        for (float t = 0f; t < pickupDuration; t += Time.deltaTime)
        {
            float k = t / pickupDuration;
            transform.position = Vector3.Lerp(start, player.position + Vector3.up * 1.2f, k);
            transform.localScale = Vector3.Lerp(scale, Vector3.zero, k);
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
