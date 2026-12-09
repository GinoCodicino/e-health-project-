using System;
using UnityEngine;
using Level02.BridgeMission;

// Add only to Rowan in scene2. The interactive BeamCuttingGame axe is not used.
[DisallowMultipleComponent]
[DefaultExecutionOrder(600)]
public sealed class RowanWoodcutMotion : MonoBehaviour
{
    [Header("Collegamenti (automatici se vuoti)")]
    public Transform axe;
    public Transform hand;
    public BridgeQuestController bridgeQuest;

    [Tooltip("Opzionale: Empty figlio di Axe, da posizionare nel centro del manico dove Rowan lo impugna.")]
    public Transform gripPoint;
    [Tooltip("Correzione del punto di presa, negli assi locali dell'ascia. Evita di spostare Axe durante Play.")]
    public Vector3 gripOffsetLocal = Vector3.zero;
    [Tooltip("Sposta il centro della presa rispetto al pivot della mano, negli assi di Rowan. Normalmente zero.")]
    public Vector3 handGripOffset = Vector3.zero;
    [Tooltip("Altezza indicativa della presa, dal fondo alla cima dell'ascia, se non è assegnato Grip Point.")]
    [Range(.1f,.85f)] public float gripHeight = .48f;

    [Header("Animazione")]
    [Min(.6f)] public float cycleSeconds = 2.8f;
    [Range(0f,1.2f)] public float liftHeight = .55f;
    [Range(0f,1f)] public float forwardReach = .38f;
    [Range(0f,100f)] public float swingAngle = 72f;
    [Range(0f,60f)] public float liftAngle = 35f;
    [Tooltip("Lascia l'ascia nella mano, ma interrompe l'animazione parlando con Rowan o durante il minigioco.")]
    public bool pauseForDialogueAndGame = true;

    [Header("Movimenti durante il dialogo")]
    public bool dialogueGestures = true;
    [Range(0f,.35f)] public float freeHandGesture = .17f;
    [Range(0f,15f)] public float headNodDegrees = 7f;

    Transform freeHand, head;
    Quaternion restHeadRotation;
    float dialogueWeight, dialogueClock, freeHandSide = 1f;
    Vector3 restHandPosition, restFreePosition, originalAxePosition;
    Quaternion restHandRotation, restFreeRotation, originalAxeRotation;
    Quaternion axeRotationInActor;
    Vector3 automaticGrip;
    float clock, weight = 1f;
    bool ready;

    void OnEnable()
    {
        if (!axe) axe = transform.Find("Axe");
        if (!bridgeQuest) bridgeQuest = FindFirstObjectByType<BridgeQuestController>();
        if (!axe || !axe.IsChildOf(transform))
        {
            Debug.LogWarning("Rowan: assegna la sua Axe (figlia di Rowan), non quella del minigioco.", this);
            return;
        }

        // Find the two hand pivots of the existing cubic-human rig.
        Transform left = FindBone("Arm_L");
        Transform right = FindBone("Arm_R");
        if (!gripPoint) gripPoint = axe.Find("Rowan_Grip");
        automaticGrip = EstimateGrip();
        Vector3 gripWorld = axe.TransformPoint(GripLocal());
        if (!hand)
        {
            if (left && right)
                hand = Vector3.Distance(left.position, gripWorld) <= Vector3.Distance(right.position, gripWorld) ? left : right;
            else hand = left ? left : right;
        }
        if (!hand || !hand.IsChildOf(transform) || hand == axe ||
            hand.IsChildOf(axe) || axe.IsChildOf(hand))
        {
            Debug.LogWarning("Rowan: assegna Arm_L o Arm_R del suo Main_Rig. Axe deve restare figlia di Rowan.", this);
            return;
        }

        freeHand = hand == left ? right : (hand == right ? left : null);
        restHandPosition = hand.localPosition;
        restHandRotation = hand.localRotation;
        if (freeHand)
        {
            restFreePosition = freeHand.localPosition;
            restFreeRotation = freeHand.localRotation;
        }
        head = FindBone("Head");
        if (head) restHeadRotation = head.localRotation;
        if (freeHand)
            freeHandSide = Mathf.Sign(transform.InverseTransformPoint(freeHand.position).x);
        if (Mathf.Abs(freeHandSide) < .01f) freeHandSide = 1f;
        dialogueClock = dialogueWeight = 0f;
        originalAxePosition = axe.localPosition;
        originalAxeRotation = axe.localRotation;
        axeRotationInActor = Quaternion.Inverse(transform.rotation) * axe.rotation;
        clock = 0f;
        weight = 1f;
        ready = true;
        ApplyPose(Vector3.zero, 0f, 0f);
    }

    Transform FindBone(string boneName)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (string.Equals(t.name, boneName, StringComparison.OrdinalIgnoreCase)) return t;
        return null;
    }

    Vector3 EstimateGrip()
    {
        Renderer[] parts = axe.GetComponentsInChildren<Renderer>(true);
        if (parts.Length == 0) return Vector3.zero;
        Bounds bounds = parts[0].bounds;
        for (int i = 1; i < parts.Length; ++i) bounds.Encapsulate(parts[i].bounds);
        Vector3 point = bounds.center;
        point.y = Mathf.Lerp(bounds.min.y, bounds.max.y, gripHeight);

        // Intersect the shaft mesh with a horizontal plane at the selected height.
        // This avoids the blade shifting the centre of the overall renderer bounds.
        bool found = false;
        Vector3 low = Vector3.zero, high = Vector3.zero;
        foreach (MeshFilter filter in axe.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = filter.sharedMesh;
            if (!mesh || (Application.isPlaying && !mesh.isReadable)) continue;
            try
            {
                Vector3[] verts = mesh.vertices;
                int[] triangles = mesh.triangles;
                for (int i = 0; i + 2 < triangles.Length; i += 3)
                {
                    for (int edge = 0; edge < 3; ++edge)
                    {
                        Vector3 a = filter.transform.TransformPoint(verts[triangles[i + edge]]);
                        Vector3 b = filter.transform.TransformPoint(verts[triangles[i + (edge + 1) % 3]]);
                        float da = a.y - point.y, db = b.y - point.y;
                        if (Mathf.Abs(da - db) < .000001f || da * db > 0f) continue;
                        Vector3 q = Vector3.Lerp(a, b, da / (da - db));
                        if (!found) { low = high = q; found = true; }
                        else { low = Vector3.Min(low, q); high = Vector3.Max(high, q); }
                    }
                }
            }
            catch (Exception) { /* Manual grip marker remains available. */ }
        }
        if (found) point = (low + high) * .5f;
        return axe.InverseTransformPoint(point);
    }

    Vector3 GripLocal()
    {
        // A marker placed on the actual handle is more precise than its estimated bounds.
        return (gripPoint && gripPoint.IsChildOf(axe)
            ? axe.InverseTransformPoint(gripPoint.position)
            : automaticGrip) + gripOffsetLocal;
    }

    void LateUpdate()
    {
        if (!ready || !hand || !axe) return;
        bool talking = bridgeQuest && bridgeQuest.vistaRowan && bridgeQuest.vistaRowan.Attiva;
        bool playing = bridgeQuest && bridgeQuest.beamGame && bridgeQuest.beamGame.IsPlaying;
        bool paused = (talking && dialogueGestures) || (pauseForDialogueAndGame && (talking || playing));

        float dt = (talking || dialogueWeight > .001f) ? Time.unscaledDeltaTime : Time.deltaTime;
        weight = Mathf.MoveTowards(weight, paused ? 0f : 1f, 6f * dt);
        dialogueWeight = Mathf.MoveTowards(dialogueWeight, talking && !playing && dialogueGestures ? 1f : 0f, 4f * dt);
        if (dialogueWeight > .001f) dialogueClock += dt;
        else dialogueClock = 0f;
        if (!paused) clock += dt / Mathf.Max(.6f, cycleSeconds);
        else if (weight <= .001f) clock = 0f;

        float phase = Mathf.Repeat(clock, 1f);
        Vector3 lifted = new Vector3(0f, liftHeight, -.13f);
        Vector3 hit = new Vector3(0f, -.12f, forwardReach);
        Vector3 offset;
        float angle;
        // Rest -> raise the axe slowly -> quick downstroke -> recover -> brief rest.
        if (phase < .40f)
        {
            float t = Ease(phase / .40f);
            offset = Vector3.Lerp(Vector3.zero, lifted, t);
            angle = Mathf.Lerp(0f, -liftAngle, t);
        }
        else if (phase < .54f)
        {
            float t = Mathf.Pow((phase - .40f) / .14f, 1.45f);
            offset = Vector3.Lerp(lifted, hit, t);
            angle = Mathf.Lerp(-liftAngle, swingAngle, t);
        }
        else if (phase < .84f)
        {
            float t = Ease((phase - .54f) / .30f);
            offset = Vector3.Lerp(hit, Vector3.zero, t);
            angle = Mathf.Lerp(swingAngle, 0f, t);
        }
        else
        {
            offset = Vector3.zero;
            angle = 0f;
        }
        float breath = Mathf.Sin(dialogueClock * 2f);
        Vector3 smallAxeMotion = new Vector3(0f, .012f * breath, .009f * breath);
        ApplyPose(offset * weight + smallAxeMotion * dialogueWeight,
            angle * weight + 2f * breath * dialogueWeight, dialogueWeight);
    }

    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

    void ApplyPose(Vector3 actorOffset, float angle, float speechWeight)
    {
        Transform parent = hand.parent;
        Vector3 worldOffset = transform.TransformVector(actorOffset);
        hand.localPosition = restHandPosition +
            (parent ? parent.InverseTransformVector(worldOffset) : worldOffset);
        Quaternion worldTurn = Quaternion.AngleAxis(angle, transform.right);
        Quaternion parentRotation = parent ? parent.rotation : Quaternion.identity;
        hand.localRotation = Quaternion.Inverse(parentRotation) * worldTurn * parentRotation * restHandRotation;

        // Small counter-motion of the other hand, without moving the NPC/camp root.
        if (freeHand)
        {
            Transform fp = freeHand.parent;
            // Irregular gentle waves with a resting interval, rather than a continuous shake.
            float wave = Mathf.Sin(dialogueClock * 2.8f) * .65f +
                         Mathf.Sin(dialogueClock * 4.7f + .8f) * .35f;
            float gesture = Mathf.Max(0f, wave) * speechWeight;
            Vector3 talk = new Vector3(freeHandSide * .35f, 1f, .75f) * freeHandGesture * gesture;
            Vector3 counter = transform.TransformVector(
                new Vector3(0f, actorOffset.y * .15f, actorOffset.z * .2f) + talk);
            freeHand.localPosition = restFreePosition + (fp ? fp.InverseTransformVector(counter) : counter);
            Quaternion freeTurn = Quaternion.AngleAxis(-18f * gesture, transform.right) *
                                  Quaternion.AngleAxis(7f * gesture * freeHandSide, transform.forward);
            Quaternion fpr = fp ? fp.rotation : Quaternion.identity;
            freeHand.localRotation = Quaternion.Inverse(fpr) * freeTurn * fpr * restFreeRotation;
        }

        if (head)
        {
            float nod = Mathf.Sin(dialogueClock * 3.4f) * headNodDegrees * speechWeight;
            float glance = Mathf.Sin(dialogueClock * 1.3f + .5f) * 3f * speechWeight;
            Quaternion turn = Quaternion.AngleAxis(nod, transform.right) *
                              Quaternion.AngleAxis(glance, transform.up);
            Quaternion hr = head.parent ? head.parent.rotation : Quaternion.identity;
            head.localRotation = Quaternion.Inverse(hr) * turn * hr * restHeadRotation;
        }

        // Rotate around the correct grip point, not around the import pivot.
        // Axe stays under Rowan; position is constrained to the animated hand.
        axe.rotation = worldTurn * transform.rotation * axeRotationInActor;
        Vector3 target = hand.position + transform.TransformVector(handGripOffset);
        axe.position += target - axe.TransformPoint(GripLocal());
    }

    void OnDisable()
    {
        if (!ready) return;
        if (hand)
        {
            hand.localPosition = restHandPosition;
            hand.localRotation = restHandRotation;
        }
        if (freeHand)
        {
            freeHand.localPosition = restFreePosition;
            freeHand.localRotation = restFreeRotation;
        }
        if (head) head.localRotation = restHeadRotation;
        if (axe)
        {
            axe.localPosition = originalAxePosition;
            axe.localRotation = originalAxeRotation;
        }
        ready = false;
    }

#if UNITY_EDITOR
    [ContextMenu("Crea punto presa sul manico")]
    void CreateGripMarker()
    {
        if (Application.isPlaying) return;
        if (!axe) axe = transform.Find("Axe");
        if (!axe || !axe.IsChildOf(transform))
        {
            Debug.LogWarning("Assegna prima Axe, figlia di Rowan.", this);
            return;
        }
        UnityEditor.Undo.RecordObject(this, "Rowan grip");
        Transform existing = axe.Find("Rowan_Grip");
        if (gripPoint && gripPoint.IsChildOf(axe)) existing = gripPoint;
        if (!existing)
        {
            Vector3 local = EstimateGrip();
            GameObject marker = new GameObject("Rowan_Grip");
            UnityEditor.Undo.RegisterCreatedObjectUndo(marker, "Rowan grip");
            UnityEditor.Undo.SetTransformParent(marker.transform, axe, "Rowan grip");
            marker.transform.localPosition = local;
            marker.transform.localRotation = Quaternion.identity;
            marker.transform.localScale = Vector3.one;
            existing = marker.transform;
        }
        gripPoint = existing;
        gripOffsetLocal = Vector3.zero;
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        UnityEditor.Selection.activeGameObject = existing.gameObject;
    }
#endif

    void OnDrawGizmosSelected()
    {
        Transform a = axe ? axe : transform.Find("Axe");
        if (!a) return;
        Gizmos.color = new Color(1f,.7f,.15f,1f);
        Vector3 point;
        if (gripPoint && gripPoint.IsChildOf(a))
            point = gripPoint.position + a.TransformVector(gripOffsetLocal);
        else if (Application.isPlaying && ready)
            point = a.TransformPoint(automaticGrip + gripOffsetLocal);
        else
            return;
        Gizmos.DrawWireSphere(point, .035f);
        if (hand) Gizmos.DrawLine(point, hand.position + transform.TransformVector(handGripOffset));
    }
}
