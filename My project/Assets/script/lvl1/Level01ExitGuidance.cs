using UnityEngine;

// Attach exclusively to EndOfTheLevel in Scene_lvl1.
// This component displays guidance; the existing PassaggioLivello still owns
// the trigger, input and scene loading. No quest state is changed here.
[DisallowMultipleComponent]
[RequireComponent(typeof(QuestMarker))]
public sealed class Level01ExitGuidance : MonoBehaviour
{
    [Header("References (scene instances)")]
    [SerializeField] private playercontroller player;
    [Tooltip("Optional point on the accessible path inside the exit trigger. If empty, use EndOfTheLevel's position.")]
    [SerializeField] private Transform markerPoint;
    [SerializeField] private JournalBookController_lvl2 journal;

    [Header("Exit indication")]
    [SerializeField, Min(.5f)] private float ringRadius = 3f;
    [SerializeField, Min(.5f)] private float labelHeight = 3.5f;
    [SerializeField] private string objectiveText = "OBJECTIVE: Reach the end of the level";
    [SerializeField] private string markerText = "NEXT LEVEL";
    [SerializeField] private bool showObjective = true;

    private QuestMarker marker;
    private BoxCollider exitZone;
    private Transform destination;
    private bool visible;
    private GUIStyle labelStyle;

    private T FindUnique<T>() where T : Component
    {
        T match = null;
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            foreach (T candidate in root.GetComponentsInChildren<T>(true))
            {
                if (match != null) return null;
                match = candidate;
            }
        return match;
    }

    private void Awake()
    {
        marker = GetComponent<QuestMarker>();
        marker.Hide();
        marker.showLabel = false; // The screen-space label is clear even far away.
        exitZone = GetComponent<BoxCollider>();
        if (!player) player = FindUnique<playercontroller>();
        if (!journal) journal = FindUnique<JournalBookController_lvl2>();
        if (player) marker.player = player.transform;
    }

    private void Start()
    {
        if (!player)
            Debug.LogWarning("[Level 1 exit] Assign the scene player in Level01ExitGuidance.", this);
        if (!exitZone || !exitZone.isTrigger)
            Debug.LogWarning("[Level 1 exit] Check the existing exit Box Collider (Is Trigger).", this);
    }

    private static bool AllMissionsDone()
    {
        return DiarioProgressi.IsCompletata(Level01JournalProgress.VegetableGardenDone) &&
               DiarioProgressi.IsCompletata(Level01JournalProgress.GreenPasturesDone) &&
               DiarioProgressi.IsCompletata(Level01JournalProgress.WoodlandWalkDone);
    }

    private bool CanShow()
    {
        return player && player.canMove && (!journal || !journal.IsOpen) && AllMissionsDone();
    }

    private void LateUpdate()
    {
        if (!CanShow()) { Hide(); return; }
        destination = markerPoint ? markerPoint : transform;
        if (!visible || marker.target != destination)
            marker.SetTarget(destination, ringRadius, markerText);
        visible = true;
    }

    private void Hide()
    {
        visible = false;
        if (marker) marker.Hide();
    }

    private bool InsideExit()
    {
        if (!exitZone || !exitZone.enabled || !player) return false;
        // Evaluate the oriented trigger rather than its world-aligned bounds.
        Vector3 p = exitZone.transform.InverseTransformPoint(player.transform.position) - exitZone.center;
        Vector3 h = exitZone.size * .5f;
        return Mathf.Abs(p.x) <= h.x && Mathf.Abs(p.z) <= h.z && Mathf.Abs(p.y) <= h.y;
    }

    private void OnGUI()
    {
        if (!visible || !destination || !CanShow()) return;
        if (showObjective) Level01ObjectiveHUD.Draw(this, objectiveText);
        // Let the existing "Press E to continue" prompt take over in the zone.
        if (InsideExit()) return;
        Camera cam = Camera.main;
        if (!cam) return;
        Vector3 delta = destination.position - player.transform.position;
        int metres = Mathf.CeilToInt(delta.magnitude);
        if (metres <= ringRadius) return;

        Vector3 screen = cam.WorldToScreenPoint(destination.position + Vector3.up * labelHeight);
        bool behind = screen.z <= 0f;
        float sw = Screen.width, sh = Screen.height;
        float w = Mathf.Min(behind ? 292f : 236f, Mathf.Max(1f, sw - 20f));
        const float h = 40f;
        float x = Mathf.Clamp(behind ? (sw - w) * .5f : screen.x - w * .5f, 10f, Mathf.Max(10f, sw - w - 10f));
        float y = Mathf.Clamp(behind ? 90f : sh - screen.y - h * .5f, 90f, Mathf.Max(90f, sh - 120f - h));
        string prefix = behind ? "Turn around - " : screen.x < 0f ? "< " : screen.x > sw ? "> " : "";
        if (labelStyle == null)
            labelStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = 14 };
        GUI.Box(new Rect(x, y, w, h), prefix + markerText + " - " + metres + " m", labelStyle);
    }

    private void OnDisable() { Hide(); }
}
