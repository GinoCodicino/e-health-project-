using TMPro;
using UnityEngine;

/// <summary>
/// Tells the player what to do next in level 3, like a mission objective (GTA style):
/// when the objective changes it shows big at the bottom of the screen for a few seconds,
/// then stays small in the top left corner. Hidden during dialogues and cutscenes.
/// The objective follows Leo's side quest (LeoSheetQuest) and Ethan leaving (EthanLeaves).
/// </summary>
public class QuestObjectiveHud : MonoBehaviour
{
    [Header("Objectives")]
    [SerializeField] private string meetEthan = "Talk to the man by the helicopter";
    [SerializeField] private string meetLeo = "Leo, by the campfire, has something to ask you";
    [SerializeField] private string findPages = "Find Leo's sheet music, blown away by the storm";
    [SerializeField] private string bringPages = "Bring the pages back to Leo";
    [SerializeField] private string faceEthan = "Show Ethan what is written on the back of the pages";
    [SerializeField] private string climb = "It's your time to climb this mountain";
    [SerializeField] private string cleanSummit = "Pick up the litter left on the summit";
    [SerializeField] private string signGuestbook = "Write in the summit guestbook";

    [Header("Display")]
    [SerializeField] private float bigDuration = 5f;
    [Tooltip("Wait after a dialogue closes before showing a new objective.")]
    [SerializeField] private float delayAfterDialogue = 0.6f;

    static readonly Color Gold = new Color(1f, 0.85f, 0.4f);

    private GameObject root;
    private TMP_Text big, small;
    private string current, pending;
    private float showAt, bigUntil;

    private Guestbook guestbook;

    // null = nothing left to do (no objective shown)
    private string Objective()
    {
        if (ClimbGameSession.SummitReached)
        {
            if (!SummitTrashCounter.AllCollected) return cleanSummit;
            if (guestbook == null) guestbook = FindAnyObjectByType<Guestbook>();
            return guestbook != null && guestbook.IsOpen ? null : signGuestbook;
        }
        if (!LeoSheetQuest.EthanMet) return meetEthan;
        if (!LeoSheetQuest.Started) return meetLeo;
        if (!LeoSheetQuest.AllPagesFound) return findPages;
        if (!LeoSheetQuest.Done) return bringPages;
        if (!EthanLeaves.Gone) return faceEthan;
        return climb;
    }

    private void Update()
    {
        if (root == null) Build();
        // nothing over a dialogue, a cutscene or the fact of a page being read
        bool busy = DialogueRunner.IsOpen || PlayerInteractor.Blocked || SheetQuestHud.ShowingFact;

        string objective = Objective();
        if (objective == null)
        {
            current = pending = null;
            big.gameObject.SetActive(false);
            small.gameObject.SetActive(false);
            return;
        }
        if (objective == current) pending = null;          // changed back before being shown
        else if (objective != pending)
        {
            pending = objective;
            showAt = Time.time + (busy ? 0f : delayAfterDialogue);
        }
        if (busy && pending != null) showAt = Time.time + delayAfterDialogue; // wait until it's over
        if (pending != null && !busy && Time.time >= showAt)
        {
            current = pending;
            pending = null;
            big.text = current;
            small.text = current;
            bigUntil = Time.time + bigDuration;
        }

        // while a new objective waits, the old one isn't shown any more
        bool visible = !busy && current != null && pending == null;
        big.gameObject.SetActive(visible && Time.time < bigUntil);
        small.gameObject.SetActive(visible && Time.time >= bigUntil);
    }

    private void Build()
    {
        RectTransform canvas = MushroomUI.Canvas("Objective_UI");
        canvas.SetParent(transform, false);
        root = canvas.gameObject;

        // big, bottom centre, above the dialogue / fact panels
        big = MushroomUI.Text("Objective_Big", canvas, "", 30f, Color.white);
        big.fontStyle = FontStyles.Bold;
        big.alignment = TextAlignmentOptions.Center;
        big.textWrappingMode = TextWrappingModes.Normal;
        big.outlineWidth = 0.22f;
        big.outlineColor = new Color32(0, 0, 0, 200);
        RectTransform b = big.rectTransform;
        b.anchorMin = b.anchorMax = b.pivot = new Vector2(0.5f, 0f);
        b.anchoredPosition = new Vector2(0f, 220f);
        b.sizeDelta = new Vector2(1000f, 80f);

        // small reminder, top left
        small = MushroomUI.Text("Objective_Small", canvas, "", 19f, Gold);
        small.fontStyle = FontStyles.Bold;
        small.alignment = TextAlignmentOptions.TopLeft;
        small.textWrappingMode = TextWrappingModes.Normal;
        small.outlineWidth = 0.2f;
        small.outlineColor = new Color32(0, 0, 0, 180);
        RectTransform s = small.rectTransform;
        s.anchorMin = s.anchorMax = s.pivot = new Vector2(0f, 1f);
        s.anchoredPosition = new Vector2(24f, -20f);
        s.sizeDelta = new Vector2(460f, 60f);

        big.gameObject.SetActive(false);
        small.gameObject.SetActive(false);
    }
}
