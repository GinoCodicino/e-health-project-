using UnityEngine;

/// <summary>
/// The journal icon in the top right corner: one little shake, and a red dot until the player opens the
/// journal. Only three times in the level, once per chapter of the journal (Ethan, Leo, the summit);
/// the other steps are told by the objective on screen (QuestObjectiveHud).
/// Hidden during dialogues and cutscenes.
/// </summary>
public class Level3JournalNotifications : MonoBehaviour
{
    private static readonly string[] NotifiedSteps = { "l3_ethan_met", "l3_leo_pages", "l3_summit" };

    [SerializeField] private JournalBookController_lvl2 journal;
    [SerializeField] private Canvas canvas;
    [SerializeField] private RectTransform icon;
    [SerializeField] private GameObject badge;

    [Header("Shake")]
    [SerializeField, Range(1f, 15f)] private float shakeAngle = 8f;
    [SerializeField, Range(0.2f, 1f)] private float shakeDuration = 0.55f;

    /// <summary>From a notification until the player has opened the journal and closed it again.</summary>
    public static bool Waiting { get; private set; }

    /// <summary>How many notifications there were so far.</summary>
    public static int Count { get; private set; }

    private int stepsDone;
    private bool unread;
    private float shakeStart = -10f;

    private void OnEnable() => DiarioProgressi.Cambiato += OnJournalChanged;
    private void OnDisable()
    {
        DiarioProgressi.Cambiato -= OnJournalChanged;
        Waiting = false;
    }

    // steps done before this scene was loaded aren't news
    private void Start() => stepsDone = CountSteps();

    private void OnJournalChanged()
    {
        int count = CountSteps();
        if (count > stepsDone)
        {
            unread = true;
            Waiting = true;
            Count++;
            shakeStart = Time.unscaledTime;
        }
        stepsDone = count;
    }

    private static int CountSteps()
    {
        int count = 0;
        foreach (string step in NotifiedSteps)
            if (DiarioProgressi.IsCompletata(step)) count++;
        return count;
    }

    private void LateUpdate()
    {
        if (journal.IsOpen) unread = false;
        else if (!unread) Waiting = false;

        canvas.enabled = !PlayerControl.IsLocked && !DialogueRunner.IsBusy;
        if (!canvas.enabled) shakeStart = Time.unscaledTime; // shake once the icon is back
        if (badge.activeSelf != unread) badge.SetActive(unread);

        float t = (Time.unscaledTime - shakeStart) / shakeDuration;
        float angle = unread && t < 1f ? Mathf.Sin(t * Mathf.PI * 6f) * Mathf.Sin(t * Mathf.PI) * shakeAngle : 0f;
        icon.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}
