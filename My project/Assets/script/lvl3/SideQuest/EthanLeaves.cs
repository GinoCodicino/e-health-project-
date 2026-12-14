using System.Collections;
using UnityEngine;

/// <summary>
/// Once Leo's pages are back, the player can face Ethan with the IPCC facts written on them.
/// Ethan gets annoyed, cuts the talk short and leaves: he walks to his helicopter and gets in,
/// the rotors speed up, the helicopter takes off, tilts forward and flies away, then disappears.
/// Put it on Ethan, next to his Npc.
/// </summary>
[RequireComponent(typeof(Npc))]
public class EthanLeaves : MonoBehaviour
{
    [Tooltip("What Ethan says once the player has Leo's pages.")]
    [SerializeField] private DialogueData confrontation;
    [Tooltip("The whole helicopter (moved when it takes off).")]
    [SerializeField] private Transform helicopter;
    [SerializeField] private HelicopterRotor rotor;
    [Tooltip("Where Ethan gets in (next to the cabin door).")]
    [SerializeField] private Transform boardingPoint;
    [Tooltip("A point at the helicopter's nose (the model's own axes are rotated).")]
    [SerializeField] private Transform nose;
    [Tooltip("Its forward = where the helicopter flies away to (away from the mountain).")]
    [SerializeField] private Transform flyDirection;

    [Header("Leaving")]
    [SerializeField] private float walkSpeed = 2.2f;
    [SerializeField] private float rotorTargetSpeed = 1400f;
    [SerializeField] private float spinUpTime = 2.5f;
    [SerializeField] private float liftHeight = 12f;
    [SerializeField] private float liftTime = 3f;
    [SerializeField] private float flyDistance = 250f;
    [SerializeField] private float flyTime = 7f;

    private Npc npc;
    private bool leaving;

    /// <summary>Ethan has flown away (kept when coming back from the climbing mini-game).</summary>
    public static bool Gone { get; private set; }

    /// <summary>Only called by Level3Progress when the level starts over.</summary>
    public static void ResetGone() => Gone = false;

    /// <summary>Debug skip: Ethan and his helicopter are gone at once, without the take-off.</summary>
    public void LeaveNow()
    {
        StopAllCoroutines();
        Gone = true;
        if (helicopter != null) helicopter.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }

    private void Awake()
    {
        npc = GetComponent<Npc>();
        Level3Progress.OnSceneStart(gameObject.scene);
        // he already left before the player went climbing
        if (Gone)
        {
            if (helicopter != null) helicopter.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        LeoSheetQuest.Changed += Refresh;
        npc.DialogueEnded += OnDialogueEnded;
        Refresh();
    }

    private void OnDisable()
    {
        LeoSheetQuest.Changed -= Refresh;
        npc.DialogueEnded -= OnDialogueEnded;
    }

    private void Refresh()
    {
        if (LeoSheetQuest.Done && confrontation != null && !leaving) npc.SetDialogue(confrontation);
    }

    private void OnDialogueEnded()
    {
        if (LeoSheetQuest.Done && !leaving) StartCoroutine(Leave());
    }

    private IEnumerator Leave()
    {
        leaving = true;
        npc.enabled = false; // can't talk to him anymore

        // walks to the helicopter
        if (boardingPoint != null)
        {
            Vector3 target = boardingPoint.position;
            target.y = transform.position.y;
            Vector3 dir = target - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
            while ((transform.position - target).sqrMagnitude > 0.04f)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);
                yield return null;
            }
        }
        // gets in
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;

        if (helicopter == null) { gameObject.SetActive(false); yield break; }
        if (rotor != null) rotor.SpinUp(rotorTargetSpeed, spinUpTime);
        yield return new WaitForSeconds(spinUpTime);

        // takes off, turning its nose toward where it will fly (around its own centre)
        Vector3 center = HelicopterCenter();
        Vector3 startPos = helicopter.position;
        Quaternion startRot = helicopter.rotation;
        Vector3 noseDir = nose != null ? nose.position - center : helicopter.forward;
        noseDir.y = 0f;
        Vector3 flyDir = flyDirection != null ? flyDirection.forward : noseDir;
        flyDir.y = 0f;
        flyDir.Normalize();
        float turn = Vector3.SignedAngle(noseDir, flyDir, Vector3.up);
        for (float t = 0f; t < liftTime; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / liftTime);
            Quaternion yaw = Quaternion.AngleAxis(turn * k, Vector3.up);
            helicopter.SetPositionAndRotation(
                center + yaw * (startPos - center) + Vector3.up * (liftHeight * k + Mathf.Sin(t * 3f) * 0.05f),
                yaw * startRot);
            yield return null;
        }

        // tilts its nose down and flies away, climbing
        Quaternion turned = helicopter.rotation;
        Vector3 from = helicopter.position;
        Vector3 side = Vector3.Cross(Vector3.up, flyDir);
        for (float t = 0f; t < flyTime; t += Time.deltaTime)
        {
            float k = t / flyTime;
            helicopter.position = from + flyDir * flyDistance * k * k + Vector3.up * liftHeight * 2f * k;
            helicopter.rotation = Quaternion.AngleAxis(Mathf.Min(1f, k * 4f) * 15f, side) * turned;
            yield return null;
        }

        Gone = true;
        helicopter.gameObject.SetActive(false);
        gameObject.SetActive(false); // stops this coroutine: keep it last
    }

    private Vector3 HelicopterCenter()
    {
        Bounds bounds = default;
        bool first = true;
        foreach (var r in helicopter.GetComponentsInChildren<Renderer>())
        {
            if (first) { bounds = r.bounds; first = false; }
            else bounds.Encapsulate(r.bounds);
        }
        return first ? helicopter.position : bounds.center;
    }
}
