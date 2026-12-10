using UnityEngine;

/// <summary>
/// Fills in the journal of level 3 as the quests advance: reads the level's progress and completes
/// the matching steps of the journal page (same ids as in DiarioPaginaDestra, in the scene).
/// Also keeps the journal closed during dialogues and cutscenes.
/// </summary>
public class Level3Journal : MonoBehaviour
{
    public static readonly string[] Steps =
    {
        "l3_ethan_met", "l3_ethan_gone", "l3_leo_pages", "l3_summit", "l3_summit_clean", "l3_guestbook"
    };

    [SerializeField] private JournalBookController_lvl2 journal;
    [SerializeField] private Guestbook guestbook;

    private void Awake() => Level3Progress.OnSceneStart(gameObject.scene);

    // A new start of the level forgets its steps. Not DiarioProgressi.Azzera(): it would also erase level 2.
    private void Start()
    {
        foreach (string step in Steps)
            if (!IsDone(step)) DiarioProgressi.Annulla(step);
    }

    private void Update()
    {
        foreach (string step in Steps)
            if (IsDone(step)) DiarioProgressi.Completa(step);

        if (journal == null) return;
        bool held = PlayerControl.IsLocked || DialogueRunner.IsBusy;
        if (held && journal.IsOpen) journal.ToggleJournal();
        journal.enabled = !held; // no B key; a closing animation still finishes
    }

    private bool IsDone(string step)
    {
        switch (step)
        {
            case "l3_ethan_met": return LeoSheetQuest.EthanMet;
            case "l3_ethan_gone": return EthanLeaves.Gone;
            case "l3_leo_pages": return LeoSheetQuest.Done;
            case "l3_summit": return Level3Progress.SummitReached;
            case "l3_summit_clean": return Level3Progress.SummitClean;
            case "l3_guestbook": return guestbook != null && guestbook.IsOpen;
            default: return false;
        }
    }
}
