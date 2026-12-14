using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Attach to an individual bench, not to the player. Works in any level with playercontroller.
// Quest interactions run first: the bench only acquires input if the player is still free.
[DefaultExecutionOrder(400)]
[DisallowMultipleComponent]
public sealed class PlayerBenchSeat : MonoBehaviour
{
    [Header("Bench")]
    [Tooltip("Optional: an empty at the top of the seat, blue Z arrow towards the front. Auto-detects a child named Seat if empty.")]
    [SerializeField] Transform seatPoint;
    [SerializeField] playercontroller player;
    [Min(.5f)] [SerializeField] float interactionDistance = 1.8f;
    [SerializeField] bool mustLookAtBench = true;
    [SerializeField] bool frontOnly = true;
    [Range(.2f, 1.5f)] [SerializeField] float transitionSeconds = .55f;

    [Header("Seated pose (world metres)")]
    [Tooltip("Height of Spine00 above the top of the seat. Decrease if Ethan floats; increase if he clips into the seat.")]
    [SerializeField] float spineAboveSeat = .23f;
    [SerializeField] float bodyForwardOffset = .10f;
    [Min(.1f)] [SerializeField] float feetForwardOffset = .60f;
    [Min(.05f)] [SerializeField] float feetHalfSpread = .19f;
    [SerializeField] float handsForwardOffset = .38f;
    [SerializeField] float handsAboveSeat = .30f;
    [Min(.05f)] [SerializeField] float handsHalfSpread = .20f;
    [Range(-15f, 30f)] [SerializeField] float bodyLean = 8f;
    [Range(0f, 5f)] [SerializeField] float idleHeadMotion = 2f;

    [Header("Camera")]
    [SerializeField] bool showSeatedPlayer = true;
    [Min(.8f)] [SerializeField] float cameraDistance = 2.8f;
    [SerializeField] float cameraSide = 1.45f;
    [Min(.4f)] [SerializeField] float cameraHeight = 1.3f;
    [SerializeField] bool showPrompt = true;

    [Header("Seated camera orbit")]
    [SerializeField] bool allowCameraOrbit = true;
    [Tooltip("Enable to orbit only while holding the right mouse button, with the cursor free.")]
    [SerializeField] bool orbitRequiresRightMouse = false;
    [Range(.03f, .8f)] [SerializeField] float orbitSensitivity = .18f;
    [Range(-20f, 30f)] [SerializeField] float minimumOrbitElevation = 5f;
    [Range(30f, 85f)] [SerializeField] float maximumOrbitElevation = 70f;

    [Header("Rig (optional manual overrides)")]
    [SerializeField] Transform spine, head, handLeft, handRight, footLeft, footRight;

    static readonly List<PlayerBenchSeat> benches = new List<PlayerBenchSeat>();
    static PlayerBenchSeat active;

    enum Phase { Free, SittingDown, Seated, StandingUp }
    Phase phase;
    CharacterController capsule;
    Camera view;
    bool previousCapsuleEnabled, lockOwned, cameraOwned, warned;
    Vector3 originalPosition, seatPosition, sittingPosition, facing, right;
    Quaternion originalRotation, sittingRotation;
    Vector3 cameraHomePosition, cameraWorldPosition;
    Quaternion cameraHomeRotation, cameraWorldRotation;
    int cameraHomeMask;
    float elapsed, poseAmount, floorY, leftFootY, rightFootY;
    float orbitYaw, orbitElevation;
    int ignoreOrbitUntilFrame;
    readonly RaycastHit[] hits = new RaycastHit[48];
    readonly List<Behaviour> paused = new List<Behaviour>();
    readonly List<Renderer> shadowBodies = new List<Renderer>();
    Bone[] bones;
    GUIStyle promptStyle;

    struct Bone
    {
        public Transform transform;
        public Vector3 localPosition;
        public Quaternion localRotation;
        public Bone(Transform t)
        {
            transform = t;
            localPosition = t.localPosition;
            localRotation = t.localRotation;
        }
        public void Restore()
        {
            if (transform) transform.SetLocalPositionAndRotation(localPosition, localRotation);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { benches.Clear(); active = null; }

    void OnEnable() { if (!benches.Contains(this)) benches.Add(this); }
    void OnDisable()
    {
        benches.Remove(this);
        if (phase != Phase.Free || lockOwned) FinishStanding();
        if (active == this) active = null;
    }

    void ResolvePlayer()
    {
        if (player && player.gameObject.scene == gameObject.scene) return;
        player = null;
        foreach (var p in FindObjectsByType<playercontroller>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (p.gameObject.scene == gameObject.scene) { player = p; break; }
    }

    Camera PlayerCamera()
    {
        if (!player) return null;
        Camera main = Camera.main;
        if (main && main.isActiveAndEnabled && main.transform.IsChildOf(player.transform)) return main;
        foreach (Camera c in player.GetComponentsInChildren<Camera>())
            if (c.isActiveAndEnabled) return c;
        return null;
    }

    bool SeatGeometry(out Vector3 top, out Vector3 forward)
    {
        top = default;
        forward = seatPoint ? seatPoint.forward : transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < .01f) return false;
        forward.Normalize();
        if (seatPoint) { top = seatPoint.position; return true; }
        Transform seat = transform.Find("Seat");
        if (!seat)
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (string.Equals(t.name, "Seat", StringComparison.OrdinalIgnoreCase)) { seat = t; break; }
        if (!seat) return false;
        Renderer surface = seat.GetComponent<Renderer>();
        if (!surface) return false;
        top = surface.bounds.center;
        top.y = surface.bounds.max.y;
        return true;
    }

    float AvailableDistance()
    {
        if (!isActiveAndEnabled || !player || !player.isActiveAndEnabled || !player.canMove || player.IsGameplayBlocked)
            return float.PositiveInfinity;
        CharacterController cc = player.GetComponent<CharacterController>();
        if (!cc || !cc.enabled || !cc.isGrounded || !SeatGeometry(out Vector3 top, out Vector3 f)) return float.PositiveInfinity;
        Vector3 delta = player.transform.position - top;
        if (Mathf.Abs(delta.y) > 1.7f) return float.PositiveInfinity;
        delta.y = 0f;
        if (frontOnly && Vector3.Dot(delta, f) < -.05f) return float.PositiveInfinity;
        float distance = delta.magnitude;
        if (distance > interactionDistance) return float.PositiveInfinity;
        if (mustLookAtBench)
        {
            Camera c = PlayerCamera();
            if (!c) return float.PositiveInfinity;
            Vector3 look = top + Vector3.up * .32f - c.transform.position;
            if (look.sqrMagnitude > .04f && Vector3.Dot(c.transform.forward, look.normalized) < .35f)
                return float.PositiveInfinity;
        }
        return distance;
    }

    static PlayerBenchSeat BestBench()
    {
        if (active) return null;
        PlayerBenchSeat best = null;
        float distance = float.PositiveInfinity;
        foreach (PlayerBenchSeat bench in benches)
        {
            if (!bench) continue;
            float d = bench.AvailableDistance();
            if (d < distance) { distance = d; best = bench; }
        }
        return best;
    }

    void Update()
    {
        if (active == this)
        {
            if (!player || !player.isActiveAndEnabled || !player.canMove || !capsule)
            { FinishStanding(); return; }
            Keyboard k = Keyboard.current;
            if (phase == Phase.Seated && k != null && (k.eKey.wasPressedThisFrame || playerinputcontroller.ConsumeEscape()))
            { phase = Phase.StandingUp; elapsed = 0f; }
            if (phase == Phase.Seated) UpdateOrbitInput();
            return;
        }
        if (!player) ResolvePlayer();
        if (active || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;
        if (BestBench() == this) BeginSitting();
    }

    Transform ResolveBone(Transform assigned, string name)
    {
        if (assigned && assigned != player.transform && assigned.IsChildOf(player.transform)) return assigned;
        foreach (SkinnedMeshRenderer skin in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            foreach (Transform t in skin.bones)
                if (t && t != player.transform && t.IsChildOf(player.transform) && string.Equals(t.name, name, StringComparison.OrdinalIgnoreCase)) return t;
        foreach (Transform t in player.GetComponentsInChildren<Transform>(true))
            if (t != player.transform && string.Equals(t.name, name, StringComparison.OrdinalIgnoreCase)) return t;
        return null;
    }

    bool ResolveRig()
    {
        spine = ResolveBone(spine, "Spine00"); head = ResolveBone(head, "Head");
        handLeft = ResolveBone(handLeft, "Arm_L"); handRight = ResolveBone(handRight, "Arm_R");
        footLeft = ResolveBone(footLeft, "Foot_L"); footRight = ResolveBone(footRight, "Foot_R");
        var unique = new HashSet<Transform> { spine, head, handLeft, handRight, footLeft, footRight };
        if (unique.Contains(null) || unique.Count != 6)
        {
            if (!warned) Debug.LogWarning("[Bench] Assign Spine00, Head, Arm_L/R and Foot_L/R on Ethan in the Rig fields.", this);
            warned = true;
            return false;
        }
        return true;
    }

    void Pause(Behaviour b)
    {
        if (!b || !b.enabled) return;
        paused.Add(b);
        b.enabled = false;
    }

    bool IsPlayerCollider(Collider c) => c && player && (c.transform == player.transform || c.transform.IsChildOf(player.transform));

    float GroundBelow(Vector3 point, float fallback)
    {
        Vector3 origin = point + Vector3.up * 1.7f;
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float y = float.NegativeInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (!hit.collider || IsPlayerCollider(hit.collider) || hit.collider.transform.IsChildOf(transform) ||
                hit.normal.y < .5f || hit.point.y > seatPosition.y + .05f) continue;
            y = Mathf.Max(y, hit.point.y);
        }
        return float.IsNegativeInfinity(y) ? fallback : y;
    }

    void BeginSitting()
    {
        if (active || !SeatGeometry(out seatPosition, out facing) || !ResolveRig()) return;
        capsule = player.GetComponent<CharacterController>();
        if (!capsule || !capsule.enabled) return;
        view = PlayerCamera();
        if (showSeatedPlayer && !view) return;
        active = this;
        phase = Phase.SittingDown;
        elapsed = poseAmount = 0f;
        orbitYaw = orbitElevation = 0f;
        // Request the same lock used by quests. In the swimming-enabled controller this
        // also restores the first-person camera before we capture it.
        player.SetUiMode(this, true);
        lockOwned = true;
        if (view)
        {
            cameraHomePosition = view.transform.localPosition;
            cameraHomeRotation = view.transform.localRotation;
            cameraHomeMask = view.cullingMask;
            cameraWorldPosition = view.transform.position;
            cameraWorldRotation = view.transform.rotation;
        }
        Transform root = player.transform;
        originalPosition = root.position;
        originalRotation = root.rotation;
        floorY = capsule.bounds.min.y;
        previousCapsuleEnabled = capsule.enabled;
        foreach (CharacterWalkAnimation walk in player.GetComponentsInChildren<CharacterWalkAnimation>(true)) Pause(walk);
        foreach (PlayerFootsteps foot in player.GetComponentsInChildren<PlayerFootsteps>(true)) Pause(foot);
        foreach (Animator animator in player.GetComponentsInChildren<Animator>(true)) Pause(animator);
        // Store the actual local pose; restore exactly rather than accumulating offsets.
        bones = new[] { new Bone(spine), new Bone(head), new Bone(handLeft), new Bone(handRight), new Bone(footLeft), new Bone(footRight) };
        leftFootY = Mathf.Clamp(footLeft.position.y - floorY, .015f, .4f);
        rightFootY = Mathf.Clamp(footRight.position.y - floorY, .015f, .4f);
        sittingRotation = Quaternion.LookRotation(facing, Vector3.up);
        right = Vector3.Cross(Vector3.up, facing).normalized;
        Vector3 spineRelative = Quaternion.Inverse(originalRotation) * (spine.position - originalPosition);
        sittingPosition = seatPosition + Vector3.up * spineAboveSeat + facing * bodyForwardOffset - sittingRotation * spineRelative;
        capsule.enabled = false;
        if (showSeatedPlayer) ShowBody();
    }

    void ShowBody()
    {
        if (!view) return;
        cameraOwned = true;
        int extra = 0;
        foreach (Renderer part in player.GetComponentsInChildren<Renderer>(true))
        {
            if (!(part is MeshRenderer || part is SkinnedMeshRenderer) || !part.enabled || part.forceRenderingOff || part.transform.IsChildOf(view.transform)) continue;
            extra |= 1 << part.gameObject.layer;
            if (part.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
            { shadowBodies.Add(part); part.shadowCastingMode = ShadowCastingMode.On; }
        }
        view.cullingMask = cameraHomeMask | extra;
    }

    void RestoreBones()
    {
        if (bones != null) foreach (Bone bone in bones) bone.Restore();
    }

    void PoseFoot(Transform foot, float side, float shoeY, float amount)
    {
        Vector3 target = seatPosition + facing * feetForwardOffset + right * feetHalfSpread * side;
        target.y = GroundBelow(target, floorY) + shoeY;
        foot.position = Vector3.Lerp(foot.position, target, amount);
    }

    void PoseHand(Transform hand, float side, float amount)
    {
        Vector3 target = seatPosition + facing * handsForwardOffset + right * handsHalfSpread * side + Vector3.up * handsAboveSeat;
        hand.position = Vector3.Lerp(hand.position, target, amount);
    }

    void ApplyPose(float amount)
    {
        RestoreBones();
        Transform root = player.transform;
        root.SetPositionAndRotation(Vector3.Lerp(originalPosition, sittingPosition, amount), Quaternion.Slerp(originalRotation, sittingRotation, amount));
        float idle = Mathf.Sin(Time.time * 2.1f) * .8f;
        spine.rotation = Quaternion.AngleAxis((bodyLean + idle) * amount, right) * spine.rotation;
        head.rotation = Quaternion.AngleAxis((-bodyLean * .5f + Mathf.Sin(Time.time * .7f) * idleHeadMotion) * amount, right) * head.rotation;
        PoseFoot(footLeft, -1f, leftFootY, amount);
        PoseFoot(footRight, 1f, rightFootY, amount);
        PoseHand(handLeft, -1f, amount);
        PoseHand(handRight, 1f, amount);
    }

    Vector3 CameraClearance(Vector3 focus, Vector3 desired)
    {
        Vector3 delta = desired - focus;
        float length = delta.magnitude;
        if (length < .01f) return desired;
        int count = Physics.SphereCastNonAlloc(focus, .16f, delta / length, hits, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float limit = length;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (!hit.collider || IsPlayerCollider(hit.collider) || hit.distance < .001f) continue;
            limit = Mathf.Min(limit, Mathf.Max(.025f, hit.distance - .12f));
        }
        return focus + delta.normalized * limit;
    }

    bool OrbitEnabled => allowCameraOrbit && showSeatedPlayer && cameraOwned;

    void CaptureOrbitCursor()
    {
        if (!OrbitEnabled || orbitRequiresRightMouse || !Application.isFocused) return;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        // Ignore the synthetic delta caused by moving the pointer to the centre.
        ignoreOrbitUntilFrame = Time.frameCount + 1;
    }

    void UpdateOrbitInput()
    {
        Mouse mouse = Mouse.current;
        if (!OrbitEnabled || mouse == null || !Application.isFocused) return;
        if (orbitRequiresRightMouse)
        {
            if (!mouse.rightButton.isPressed) return;
        }
        else if (Cursor.lockState != CursorLockMode.Locked)
        {
            // Focus loss or another UI may have released the pointer. Do not
            // override that UI automatically: a right click restores orbit.
            if (mouse.rightButton.wasPressedThisFrame) CaptureOrbitCursor();
            return;
        }
        if (Time.frameCount <= ignoreOrbitUntilFrame) return;
        Vector2 delta = mouse.delta.ReadValue();
        orbitYaw = Mathf.Repeat(orbitYaw + delta.x * orbitSensitivity + 180f, 360f) - 180f;
        orbitElevation += delta.y * orbitSensitivity;
    }

    Vector3 OrbitPosition(Vector3 defaultPosition, Vector3 focus)
    {
        if (!OrbitEnabled) return defaultPosition;
        Vector3 offset = defaultPosition - focus;
        Vector3 flat = new Vector3(offset.x, 0f, offset.z);
        if (flat.sqrMagnitude < .0001f) return defaultPosition;
        float radius = offset.magnitude;
        float initialElevation = Mathf.Atan2(offset.y, flat.magnitude) * Mathf.Rad2Deg;
        // Keep the original framing at zero input, even with custom heights.
        float low = Mathf.Min(initialElevation, minimumOrbitElevation);
        float high = Mathf.Max(initialElevation, maximumOrbitElevation);
        float elevation = Mathf.Clamp(initialElevation + orbitElevation, low, high);
        orbitElevation = elevation - initialElevation;
        Vector3 radial = Quaternion.AngleAxis(orbitYaw, Vector3.up) * flat.normalized;
        float radians = elevation * Mathf.Deg2Rad;
        return focus + radius * (radial * Mathf.Cos(radians) + Vector3.up * Mathf.Sin(radians));
    }

    void ApplyCamera(float amount)
    {
        if (!view || !cameraOwned) return;
        Transform mount = view.transform.parent;
        Vector3 firstPerson = mount ? mount.TransformPoint(cameraHomePosition) : cameraHomePosition;
        Quaternion firstPersonRotation = mount ? mount.rotation * cameraHomeRotation : cameraHomeRotation;
        Vector3 focus = Vector3.Lerp(spine.position, head.position, .55f);
        Vector3 desired = seatPosition + facing * cameraDistance + right * cameraSide + Vector3.up * cameraHeight;
        desired = OrbitPosition(desired, focus);
        desired = CameraClearance(focus, desired);
        Vector3 target = Vector3.Lerp(firstPerson, desired, amount);
        Quaternion wide = (focus - desired).sqrMagnitude > .001f ? Quaternion.LookRotation(focus - desired, Vector3.up) : firstPersonRotation;
        Quaternion targetRotation = Quaternion.Slerp(firstPersonRotation, wide, amount);
        float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
        cameraWorldPosition = Vector3.Lerp(cameraWorldPosition, target, k);
        cameraWorldRotation = Quaternion.Slerp(cameraWorldRotation, targetRotation, k);
        view.transform.SetPositionAndRotation(CameraClearance(focus, cameraWorldPosition), cameraWorldRotation);
    }

    void LateUpdate()
    {
        if (active != this || !player || phase == Phase.Free) return;
        elapsed += Time.deltaTime;
        float duration = Mathf.Max(.2f, transitionSeconds);
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
        if (phase == Phase.SittingDown)
        {
            poseAmount = t;
            if (elapsed >= duration)
            {
                phase = Phase.Seated;
                CaptureOrbitCursor();
            }
        }
        else if (phase == Phase.StandingUp) poseAmount = 1f - t;
        else poseAmount = 1f;
        ApplyPose(poseAmount);
        ApplyCamera(poseAmount);
        if (phase == Phase.StandingUp && elapsed >= duration) FinishStanding();
    }

    void FinishStanding()
    {
        // Return to the exact approach position; never enable the capsule inside the bench.
        RestoreBones();
        if (player)
        {
            player.transform.SetPositionAndRotation(originalPosition, originalRotation);
            if (cameraOwned && view)
            {
                view.transform.SetLocalPositionAndRotation(cameraHomePosition, cameraHomeRotation);
                view.cullingMask = cameraHomeMask;
            }
        }
        foreach (Renderer r in shadowBodies)
            if (r && r.shadowCastingMode == ShadowCastingMode.On) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        shadowBodies.Clear();
        cameraOwned = false;
        if (capsule) capsule.enabled = previousCapsuleEnabled;
        // Animator first, then walking/audio components; OnEnable sees the restored root.
        for (int i = paused.Count - 1; i >= 0; i--) if (paused[i]) paused[i].enabled = true;
        paused.Clear();
        if (lockOwned && player) player.SetUiMode(this, false);
        lockOwned = false;
        bones = null;
        phase = Phase.Free;
        if (active == this) active = null;
    }

    void OnGUI()
    {
        if (!showPrompt) return;
        bool mine = active == this;
        if (!mine && BestBench() != this) return;
        if (mine && phase != Phase.Seated) return;
        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            promptStyle.normal.textColor = Color.white;
        }
        float scale = Mathf.Clamp(Screen.height / 1080f, .75f, 2f);
        promptStyle.fontSize = Mathf.RoundToInt(24f * scale);
        bool orbitHint = mine && OrbitEnabled;
        float width = (orbitHint ? 380f : 300f) * scale, height = (orbitHint ? 70f : 50f) * scale;
        Rect rect = new Rect((Screen.width - width) * .5f, Screen.height * .83f, width, height);
        Color previous = GUI.color;
        GUI.color = new Color(.07f, .11f, .06f, .82f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
        string prompt = mine ? "[E] Stand up" : "[E] Sit down";
        if (orbitHint) prompt += orbitRequiresRightMouse ? "\nHold RMB to look around" : "\nMove mouse to look around";
        GUI.Label(rect, prompt, promptStyle);
        GUI.color = previous;
    }

    void OnDrawGizmosSelected()
    {
        if (!SeatGeometry(out Vector3 top, out Vector3 f)) return;
        Gizmos.color = new Color(.3f, 1f, .45f, 1f);
        Gizmos.DrawSphere(top, .06f);
        Gizmos.DrawLine(top, top + f * .8f);
        Gizmos.DrawWireSphere(top + f * feetForwardOffset, .11f);
    }
}
