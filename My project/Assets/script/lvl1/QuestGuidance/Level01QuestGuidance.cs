using UnityEngine;

// Visual-only guidance for Scene_lvl1. One independent marker per mission.
// NPC dialogue, quest logic, minigames and the original objective HUD are untouched.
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
    [SerializeField] private Transform cabinLadyReturnPoint;
    [SerializeField] private Transform herdsmanReturnPoint;
    [SerializeField] private Transform inventorPoint;

    [Header("Marker")]
    [Min(.5f)] [SerializeField] private float searchRadius = 3f;
    [Min(.5f)] [SerializeField] private float npcRadius = 2f;
    [Min(.5f)] [SerializeField] private float labelHeight = 3.5f;
    [Tooltip("Optional list of active markers. The existing NPC objective HUD is untouched.")]
    [SerializeField] private bool showObjectivePanel = false;

    private sealed class Guide
    {
        public QuestMarker marker;
        public Transform destination;
        public string label;
        public float radius;
    }

    private readonly Guide[] guides = new Guide[3];
    private readonly Rect[] drawnRects = new Rect[3];
    private bool inventorStarted;
    private bool inventorCompleted;
    private Inventore subscribedInventor;
    private GUIStyle box;

    private void Awake()
    {
        QuestMarker original = GetComponent<QuestMarker>();
        original.Hide();
        original.showLabel = false;

        guides[0] = new Guide { marker = original };
        guides[1] = CreateGuide(original, "WaterMarker_Runtime");
        guides[2] = CreateGuide(original, "InventorMarker_Runtime");
        ResolveReferences();
        SubscribeInventor();
    }

    private Guide CreateGuide(QuestMarker template, string objectName)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        QuestMarker marker = go.AddComponent<QuestMarker>();
        marker.height = template.height;
        marker.color = template.color;
        marker.lineWidth = template.lineWidth;
        marker.ringSegments = template.ringSegments;
        marker.ringHeight = template.ringHeight;
        marker.fontSize = template.fontSize;
        marker.insideText = template.insideText;
        marker.showLabel = false;
        marker.Hide();
        return new Guide { marker = marker };
    }

    private void Start()
    {
        ResolveReferences();
        SubscribeInventor();
    }

    private T FindInThisScene<T>() where T : Component
    {
        T result = null;
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            foreach (T candidate in root.GetComponentsInChildren<T>(true))
            {
                if (result != null) return null;
                result = candidate;
            }
        }
        return result;
    }

    private void ResolveReferences()
    {
        if (!player) player = FindInThisScene<playercontroller>();
        if (!herdsman) herdsman = FindInThisScene<Malgaro>();
        if (!cabinLady) cabinLady = FindInThisScene<Anziana>();
        if (!inventor) inventor = FindInThisScene<Inventore>();
        if (player)
            foreach (Guide g in guides)
                if (g != null && g.marker) g.marker.player = player.transform;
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
        if (!player) { HideAll(); return; }
        PuntoMinigioco calf = herdsman ? herdsman.punto : null;
        PuntoTorrente water = cabinLady ? cabinLady.punto : null;
        VitellinoRaccoglibile calfAnimal = herdsman ? herdsman.vitellino : null;
        if (!calfAnimal && calf && calf.minigioco) calfAnimal = calf.minigioco.vitellino;

        bool calfActive = calf && calf.abilitato &&
                          (!calf.completato || (calfAnimal && !calfAnimal.consegnato));
        bool waterActive = water && (water.abilitato || water.completato) &&
                           !cabinLady.AcquaConsegnata;
        bool inventorActive = inventor && inventorStarted && !inventorCompleted;

        bool minigameOpen =
            (calf && calf.minigioco && calf.minigioco.InCorso) ||
            (water && water.minigioco && water.minigioco.InCorso) ||
            (inventor && inventor.minigioco && inventor.minigioco.InCorso);

        // Temporarily hide visuals while gameplay controls are disabled.
        // Active quests are NOT cleared and return when free movement resumes.
        if (!player.canMove || minigameOpen) { HideAll(); return; }

        if (calfActive)
        {
            if (!calf.completato)
                Show(guides[0], calfSearchPoint ? calfSearchPoint : calf.transform,
                     "CALF SEARCH", searchRadius);
            else
                Show(guides[0], herdsmanReturnPoint ? herdsmanReturnPoint : herdsman.transform,
                     "HERDSMAN", npcRadius);
        }
        else Hide(guides[0]);

        if (waterActive)
        {
            if (!water.completato)
                Show(guides[1], waterPoint ? waterPoint : water.transform,
                     "WATER COLLECTION", searchRadius);
            else
                Show(guides[1], cabinLadyReturnPoint ? cabinLadyReturnPoint : cabinLady.transform,
                     "OLD LADY", npcRadius);
        }
        else Hide(guides[1]);

        if (inventorActive)
            Show(guides[2], inventorPoint ? inventorPoint : inventor.transform,
                 "INVENTOR", npcRadius);
        else Hide(guides[2]);
    }

    private static void Show(Guide guide, Transform target, string label, float ringRadius)
    {
        guide.destination = target;
        guide.label = label;
        guide.radius = ringRadius;
        guide.marker.SetTarget(target, ringRadius, label);
    }

    private static void Hide(Guide guide)
    {
        if (guide == null) return;
        guide.destination = null;
        if (guide.marker) guide.marker.Hide();
    }

    private void HideAll()
    {
        foreach (Guide g in guides) Hide(g);
    }

    private int Metres(Guide g)
    {
        return Mathf.CeilToInt(Vector3.Distance(player.transform.position, g.destination.position));
    }

    private void OnGUI()
    {
        if (!player || !player.canMove) return;
        Camera cam = Camera.main;
        if (!cam) return;

        int active = 0;
        foreach (Guide g in guides)
            if (g != null && g.destination) active++;
        if (active == 0) return;

        if (box == null)
            box = new GUIStyle(GUI.skin.box) {
                alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = 18
            };

        float sw = Screen.width, sh = Screen.height;
        float minY = 90f;

        // Optional compact list (not a second objective panel).
        if (showObjectivePanel)
        {
            float panelWidth = Mathf.Min(340f, Mathf.Max(1f, sw - 20f));
            float panelHeight = 32f + 28f * active;
            Rect panel = new Rect((sw - panelWidth) * .5f, 20f, panelWidth, panelHeight);
            string list = "ACTIVE MARKERS";
            foreach (Guide g in guides)
                if (g != null && g.destination)
                    list += "\n" + g.label + " - " + Metres(g) + " m";
            GUI.Box(panel, list, box);
            minY = Mathf.Max(minY, panel.yMax + 8f);
        }

        int drawn = 0;
        foreach (Guide g in guides)
        {
            if (g == null || !g.destination) continue;
            int metres = Metres(g);
            // The ring and existing interaction prompt are enough when close.
            if (metres <= g.radius) continue;

            Vector3 screen = cam.WorldToScreenPoint(g.destination.position + Vector3.up * labelHeight);
            bool behind = screen.z <= 0f;
            float w = Mathf.Min(behind ? 380f : 310f, Mathf.Max(1f, sw - 20f));
            float h = 52f;
            float x = Mathf.Clamp(behind ? (sw - w) * .5f : screen.x - w * .5f,
                                  10f, sw - w - 10f);
            float maxY = Mathf.Max(minY, sh - 120f - h);
            float y = Mathf.Clamp(behind ? minY : sh - screen.y - h * .5f, minY, maxY);

            string prefix = behind ? "Turn around - " :
                            screen.x < 0f ? "< " : screen.x > sw ? "> " : "";
            Rect rect = AvoidOverlap(new Rect(x, y, w, h), minY, maxY, drawn);
            drawnRects[drawn++] = rect;
            GUI.Box(rect, prefix + g.label + " - " + metres + " m", box);
        }
    }

    private Rect AvoidOverlap(Rect rect, float minY, float maxY, int drawn)
    {
        if (IsFree(rect, drawn)) return rect;
        float originalY = rect.y;
        for (int step = 1; step <= drawn + 1; step++)
        {
            float delta = (rect.height + 6f) * step;
            rect.y = Mathf.Clamp(originalY + delta, minY, maxY);
            if (IsFree(rect, drawn)) return rect;
            rect.y = Mathf.Clamp(originalY - delta, minY, maxY);
            if (IsFree(rect, drawn)) return rect;
        }
        // Tiny game views may not have enough vertical space for all labels.
        rect.y = originalY;
        return rect;
    }

    private bool IsFree(Rect rect, int drawn)
    {
        for (int i = 0; i < drawn; i++)
            if (rect.Overlaps(drawnRects[i])) return false;
        return true;
    }

    private void OnDisable() { HideAll(); }

    private void OnDestroy()
    {
        UnsubscribeInventor();
        HideAll();
        for (int i = 1; i < guides.Length; i++)
            if (guides[i] != null && guides[i].marker)
                Destroy(guides[i].marker.gameObject);
    }
}
