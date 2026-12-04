using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Picks what Leo says, depending on Leo's side quest:
/// before the player has met Ethan, his usual talk (the storm, climbing advice);
/// then he asks for his sheet music, waits for it, and thanks the player when the 3 pages are found.
/// Put it on Leo, next to his Npc.
/// </summary>
[RequireComponent(typeof(Npc))]
public class LeoQuestGiver : MonoBehaviour
{
    [SerializeField] private Npc ethan;

    [Header("Leo's dialogues")]
    [Tooltip("Before the player has met Ethan.")]
    [SerializeField] private DialogueData beforeEthan;
    [SerializeField] private DialogueData askForPages;
    [SerializeField] private DialogueData waitingForPages;
    [SerializeField] private DialogueData thanks;
    [Tooltip("After the pages were given back.")]
    [SerializeField] private DialogueData afterQuest;

    [Tooltip("Called when the player has given the pages back (Leo starts to play).")]
    public UnityEvent onPagesGivenBack;

    private Npc leo;
    private DialogueData current;

    private void Awake()
    {
        leo = GetComponent<Npc>();
        // a new start of the level resets the quest; coming back from the climb keeps it
        if (!ClimbGameSession.ComingBack)
        {
            LeoSheetQuest.Reset();
            ClimbGameSession.ResetLevel();
        }
    }

    private void OnEnable()
    {
        LeoSheetQuest.Changed += Refresh;
        leo.DialogueEnded += OnLeoDialogueEnded;
        if (ethan != null) ethan.DialogueEnded += LeoSheetQuest.MeetEthan;
        Refresh();
    }

    private void OnDisable()
    {
        LeoSheetQuest.Changed -= Refresh;
        leo.DialogueEnded -= OnLeoDialogueEnded;
        if (ethan != null) ethan.DialogueEnded -= LeoSheetQuest.MeetEthan;
    }

    private void OnLeoDialogueEnded()
    {
        if (current == askForPages) LeoSheetQuest.Start();
        else if (current == thanks)
        {
            LeoSheetQuest.Finish();
            onPagesGivenBack.Invoke();
        }
    }

    private void Refresh()
    {
        if (!LeoSheetQuest.EthanMet) current = beforeEthan;
        else if (!LeoSheetQuest.Started) current = askForPages;
        else if (!LeoSheetQuest.AllPagesFound) current = waitingForPages;
        else if (!LeoSheetQuest.Done) current = thanks;
        else current = afterQuest != null ? afterQuest : beforeEthan;
        leo.SetDialogue(current);
    }
}
