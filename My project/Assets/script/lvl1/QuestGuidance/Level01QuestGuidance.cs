using UnityEngine;

// Visual-only guidance for Scene_lvl1. Reuses the existing QuestMarker.
// No changes to NPC dialogue, quest logic, minigames or player controls.
[DisallowMultipleComponent]
[RequireComponent(typeof(QuestMarker))]
public sealed class Level01QuestGuidance : MonoBehaviour
{
    [Header("References (automatic if empty)")]
    [SerializeField] private playercontroller player;
    [SerializeField] private Malgaro herdsman;
    [SerializeField] private Anziana cabinLady;
    [SerializeField] private Inventore inventor;

    [Header("Optional visual positions (does not move the real interactables)")]
    [SerializeField] private Transform calfSearchPoint;
    [SerializeField] private Transform waterPoint;
    [SerializeField] private Transform herdsmanReturnPoint;
    [SerializeField] private Transform inventorPoint;

    [Header("Marker")]
    [Min(.5f)] [SerializeField] private float searchRadius = 3f;
    [Min(.5f)] [SerializeField] private float npcRadius = 2f;
    [Min(.5f)] [SerializeField] private float labelHeight = 3.5f;
    [SerializeField] private bool showObjectivePanel = true;

    private QuestMarker marker;
    private Transform destination;
    private string objective;
    private string shortLabel;
    private float radius;

    private bool inventorStarted;
    private bool inventorCompleted;
    private bool lastCalfActive, lastWaterActive, lastInventorActive;
    private int sequence, calfOrder, waterOrder, inventorOrder;
    private Inventore subscribedInventor;
    private GUIStyle box;

    private void Awake()
    {
        marker = GetComponent<QuestMarker>();
        marker.Hide(); // The pre-existing ring must not be visible before a quest starts.
        marker.showLabel = false; // Use the screen-space box instead of a duplicate 3D label.
        ResolveReferences();
    }

    private void Start()
    {
        ResolveReferences();
        SubscribeInventor();
    }

    private void ResolveReferences()
    {
        if (!player) player = FindAnyObjectByType<playercontroller>();
        if (!herdsman) herdsman = FindAnyObjectByType<Malgaro>();
        if (!cabinLady) cabinLady = FindAnyObjectByType<Anziana>();
        if (!inventor) inventor = FindAnyObjectByType<Inventore>();
        if (marker && player) marker.player = player.transform;
    }

    private void SubscribeInventor()
    {
        if (!inventor || subscribedInventor == inventor) return;
        UnsubscribeInventor();
        subscribedInventor = inventor;
        subscribedInventor.onMissioneIniziata?.AddListener(OnInventorStarted);
        subscribedInventor.onMissioneCompletata?.AddListener(OnInventorCompleted);
    }

    private void UnsubscribeInventor()
    {
        if (subscribedInventor)
        {
            subscribedInventor.onMissioneIniziata?.RemoveListener(OnInventorStarted);
            subscribedInventor.onMissioneCompletata?.RemoveListener(OnInventorCompleted);
        }
        subscribedInventor = null;
    }

    private void OnInventorStarted() { inventorStarted = true; }
    private void OnInventorCompleted() { inventorCompleted = true; }

    private void LateUpdate()
    {
        // NPCs resolve their own quest references in Start(). Read them afterwards.
        if (!player) { Hide(); return; }
        PuntoMinigioco calf = herdsman ? herdsman.punto : null;
        PuntoTorrente water = cabinLady ? cabinLady.punto : null;
        VitellinoRaccoglibile calfAnimal = herdsman ? herdsman.vitellino : null;
        if (!calfAnimal && calf && calf.minigioco) calfAnimal = calf.minigioco.vitellino;

        bool calfActive = calf && calf.abilitato &&
                          (!calf.completato || (calfAnimal && !calfAnimal.consegnato));
        bool waterActive = water && water.abilitato && !water.completato;
        bool inventorActive = inventor && inventorStarted && !inventorCompleted;

        if (calfActive && !lastCalfActive) calfOrder = ++sequence;
        if (waterActive && !lastWaterActive) waterOrder = ++sequence;
        if (inventorActive && !lastInventorActive) inventorOrder = ++sequence;
        lastCalfActive = calfActive;
        lastWaterActive = waterActive;
        lastInventorActive = inventorActive;

        bool minigameOpen =
            (calf && calf.minigioco && calf.minigioco.InCorso) ||
            (water && water.minigioco && water.minigioco.InCorso) ||
            (inventor && inventor.minigioco && inventor.minigioco.InCorso);

        // Do not change the player's input or the quest's state.
        if (!player.canMove || minigameOpen) { Hide(); return; }

        // If more than one quest is active, show only the most recently accepted.
        // When it ends, the next unfinished quest is automatically shown.
        int c = calfActive ? calfOrder : -1;
        int w = waterActive ? waterOrder : -1;
        int i = inventorActive ? inventorOrder : -1;

        if (c < 0 && w < 0 && i < 0) { Hide(); return; }

        if (c >= w && c >= i)
        {
            if (!calf.completato)
                Show(calfSearchPoint ? calfSearchPoint : calf.transform,
                     "Find the calf among the rocks", "CALF SEARCH", searchRadius);
            else
                Show(herdsmanReturnPoint ? herdsmanReturnPoint : herdsman.transform,
                     "Bring the calf back to the herdsman", "HERDSMAN", npcRadius);
        }
        else if (w >= i)
        {
            Show(waterPoint ? waterPoint : water.transform,
                 "Collect water from the stream", "WATER COLLECTION", searchRadius);
        }
        else
        {
            // The inventor starts his minigame immediately after dialogue.
            // This marker is useful if the player leaves the minigame before winning.
            Show(inventorPoint ? inventorPoint : inventor.transform,
                 "Help the inventor collect the sticks", "INVENTOR", npcRadius);
        }
    }

    private void Show(Transform target, string text, string label, float ringRadius)
    {
        destination = target;
        objective = text;
        shortLabel = label;
        radius = ringRadius;
        marker.SetTarget(target, ringRadius, label);
    }

    private void Hide()
    {
        destination = null;
        if (marker) marker.Hide();
    }

    private void OnGUI()
    {
        if (!destination || !player || !player.canMove) return;
        Camera cam = Camera.main;
        if (!cam) return;

        if (box == null)
            box = new GUIStyle(GUI.skin.box) {
                alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = 14
            };

        int metres = Mathf.CeilToInt(Vector3.Distance(player.transform.position, destination.position));
        string suffix = " - " + metres + " m";
        float screenW = Screen.width, screenH = Screen.height;

        // The original NPCs already draw objective boxes in the upper left.
        // Keep this navigation HUD in the upper centre to avoid covering those boxes.
        if (showObjectivePanel)
        {
            float panelWidth = Mathf.Min(420f, screenW - 20f);
            GUI.Box(new Rect((screenW - panelWidth) * .5f, 20f, panelWidth, 58f),
                    "OBJECTIVE: " + objective + "\nFollow the marker" + suffix, box);
        }

        // Near the target, the ground ring and the original interaction prompt suffice.
        if (metres <= radius) return;

        Vector3 screen = cam.WorldToScreenPoint(destination.position + Vector3.up * labelHeight);
        if (screen.z <= 0f)
        {
            float width = Mathf.Min(320f, screenW - 20f);
            GUI.Box(new Rect((screenW - width) * .5f, 90f, width, 40f),
                    "Turn around - " + shortLabel + suffix, box);
            return;
        }

        float w = Mathf.Min(236f, screenW - 20f);
        float h = 40f;
        float x = Mathf.Clamp(screen.x - w * .5f, 10f, screenW - w - 10f);
        float y = Mathf.Clamp(screenH - screen.y - h * .5f, 90f, Mathf.Max(90f, screenH - 120f - h));
        string arrow = screen.x < 0f ? "< " : screen.x > screenW ? "> " : "";
        GUI.Box(new Rect(x, y, w, h), arrow + shortLabel + suffix, box);
    }

    private void OnDisable() { Hide(); }
    private void OnDestroy() { UnsubscribeInventor(); }
}
