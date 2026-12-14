using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Level02.BridgeMission;

namespace Level02.DeerRescue
{
    // Attach to main_character in scene2 for persistent Inspector settings.
    // The existing playercontroller installs a default instance in scene2 if
    // none is attached. No change to movement in the other levels.
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class Level02PlayerSwimming : MonoBehaviour
    {
        [Header("Swimming")]
        [SerializeField] bool enableSwimming = true;
        [SerializeField] Terrain riverTerrain;
        [SerializeField] Transform riverWaterRoot;
        [Min(.05f)] [SerializeField] float minimumDepth = .55f;
        [Min(.2f)] [SerializeField] float swimSpeed = 2.2f;
        [Range(.05f, .8f)] [SerializeField] float headAboveWater = .24f;
        [Min(.3f)] [SerializeField] float verticalSpeed = 4f;
        [Range(0f, .1f)] [SerializeField] float bobAmplitude = .035f;
        [Range(.1f, 1.5f)] [SerializeField] float maximumBankRise = .8f;
        [Tooltip("Facoltativo: correzione della direzione visiva del modello.")]
        [SerializeField] float modelYaw;

        [Header("Swimming camera")]
        [SerializeField] bool useSwimCamera = true;
        [Min(.7f)] [SerializeField] float cameraDistance = 3.2f;
        [Min(.1f)] [SerializeField] float cameraHeight = 1.25f;
        [SerializeField] float cameraSideOffset = .45f;
        [Min(.1f)] [SerializeField] float cameraTransitionSpeed = 7f;
        [Min(.05f)] [SerializeField] float cameraCollisionRadius = .18f;
        [SerializeField] Camera playerCamera;

        playercontroller control;
        CharacterController capsule;
        MiaWaterTraversal water;
        MiaMotion motion;
        bool warned, cameraOwned, visualsOwned, locomotionOwned;
        float swimWater, currentSpeed;
        Vector3 homePosition;
        Quaternion homeRotation, swimRotation;
        CharacterWalkAnimation[] walks;
        PlayerFootsteps[] footsteps;
        Animator[] animators;
        readonly List<Behaviour> paused = new List<Behaviour>();
        readonly List<Renderer> visibleBody = new List<Renderer>();
        readonly RaycastHit[] cameraHits = new RaycastHit[32];

        public bool IsSwimming { get; private set; }

        Vector3 Forward
        {
            get
            {
                Vector3 v = Quaternion.Euler(0f, -modelYaw, 0f) * transform.forward;
                v.y = 0f;
                return v.sqrMagnitude > .0001f ? v.normalized : Vector3.forward;
            }
        }

        bool PresentationAllowed => control && control.isActiveAndEnabled && control.canMove &&
            !control.IsGameplayBlocked && capsule && capsule.enabled &&
            !InquadraturaDialogo.HasActiveFraming;

        void Awake()
        {
            control = GetComponent<playercontroller>();
            capsule = GetComponent<CharacterController>();
        }

        void Update()
        {
            // Previous procedural offsets never accumulate or rotate the controller.
            motion?.ClearFrame();
            if (!PresentationAllowed || !enableSwimming)
                SuspendPresentation();
        }

        bool EnsureWater()
        {
            if (water == null)
            {
                BridgeCondition bridge = null;
                foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                {
                    bridge = root.GetComponentInChildren<BridgeCondition>(true);
                    if (bridge) break;
                }
                water = new MiaWaterTraversal(gameObject.scene, riverTerrain, riverWaterRoot,
                    bridge ? bridge.intactBridge : null);
            }
            if (!water.Ready && !warned)
            {
                warned = true;
                Debug.LogWarning("[Player swim] Assegna Terrain e Environment/Water nell'Inspector.", this);
            }
            return water.Ready;
        }

        void EnsureMotion()
        {
            // Reuse Mia's actual swimming pose and protect the gameplay root.
            if (motion == null) motion = new MiaMotion(transform, Forward, true);
            if (walks == null) walks = GetComponentsInChildren<CharacterWalkAnimation>(true);
            if (footsteps == null) footsteps = GetComponentsInChildren<PlayerFootsteps>(true);
            if (animators == null) animators = GetComponentsInChildren<Animator>(true);
        }

        float HeadOffset => motion != null ? motion.SwimHeadOffset :
            Mathf.Max(.65f, capsule ? capsule.bounds.max.y - transform.position.y - .15f : 1.4f);

        // Owned movement is still CharacterController.Move: colliders are never
        // switched off, and no Rigidbody/teleport competes with the player.
        public bool TryMove(Vector3 movement, bool blocked, ref float verticalVelocity)
        {
            if (!isActiveAndEnabled || !enableSwimming || !capsule || !capsule.enabled ||
                !EnsureWater() ||
                !water.TryOpenWater(transform.position, minimumDepth, out float surface, out float ground) ||
                (!IsSwimming && capsule.bounds.min.y > surface + .12f))
            {
                EndMovement(ref verticalVelocity);
                return false;
            }

            EnsureMotion();
            if (!IsSwimming) verticalVelocity = 0f;
            IsSwimming = true;
            swimWater = surface;
            float dt = Time.deltaTime;
            if (dt <= 0f) return true;
            Vector3 start = transform.position;
            float bottomOffset = start.y - capsule.bounds.min.y;
            float target = Mathf.Max(ground + bottomOffset, surface + headAboveWater - HeadOffset
                + bobAmplitude * Mathf.Sin(Time.time * 5.5f));

            Vector3 direction = blocked ? Vector3.zero : Vector3.ClampMagnitude(movement, 1f);
            // Give the capsule limited upward help on shallow exit slopes,
            // without lifting it up tall cliffs or over solid level obstacles.
            if (direction.sqrMagnitude > .001f)
            {
                Vector3 probe = start + direction.normalized * (.3f + capsule.radius * .8f);
                if (water.TryTerrainHeight(probe, out float ahead) &&
                    ahead <= surface + maximumBankRise &&
                    ahead > surface - minimumDepth)
                    target = Mathf.Max(target, ahead + bottomOffset + .03f);
                if (water.TryBridgeDeck(probe, out float deck) && deck <= surface + maximumBankRise)
                    target = Mathf.Max(target, deck + bottomOffset + .03f);
            }

            float rise = Mathf.Clamp((target - start.y) * 7f, -verticalSpeed, verticalSpeed);
            capsule.Move((direction * Mathf.Max(.2f, swimSpeed) + Vector3.up * rise) * dt);
            Vector3 moved = transform.position - start;
            moved.y = 0f;
            currentSpeed = moved.magnitude / dt;
            // Do not carry accumulated falling velocity into/out of water.
            verticalVelocity = 0f;
            return true;
        }

        void EndMovement(ref float verticalVelocity)
        {
            if (!IsSwimming) return;
            IsSwimming = false;
            currentSpeed = 0f;
            verticalVelocity = 0f;
            motion?.Rest();
            RestoreLocomotion();
        }

        void PauseBehaviour(Behaviour behaviour)
        {
            if (!behaviour || !behaviour.enabled) return;
            paused.Add(behaviour);
            behaviour.enabled = false;
        }

        void PauseLocomotion()
        {
            if (locomotionOwned) return;
            EnsureMotion();
            locomotionOwned = true;
            foreach (CharacterWalkAnimation walk in walks) PauseBehaviour(walk);
            foreach (PlayerFootsteps foot in footsteps) PauseBehaviour(foot);
            // Leave the Animator active (idle), but don't layer a running cycle
            // under the swimming pose.
            foreach (Animator animator in animators)
            {
                if (!animator || !animator.isActiveAndEnabled || !animator.runtimeAnimatorController) continue;
                foreach (AnimatorControllerParameter p in animator.parameters)
                    if (p.name == "isWalking" && p.type == AnimatorControllerParameterType.Bool)
                    { animator.SetBool(p.nameHash, false); break; }
            }
        }

        void RestoreLocomotion()
        {
            foreach (Behaviour b in paused)
                if (b) b.enabled = true;
            paused.Clear();
            locomotionOwned = false;
        }

        void ShowBody()
        {
            if (visualsOwned) return;
            visualsOwned = true;
            // Same visibility convention as the existing MiaEscortShot.
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
            {
                if (!(part is MeshRenderer || part is SkinnedMeshRenderer) ||
                    part.forceRenderingOff || !part.enabled ||
                    part.shadowCastingMode != ShadowCastingMode.ShadowsOnly) continue;
                visibleBody.Add(part);
                part.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        void RestoreBody()
        {
            foreach (Renderer part in visibleBody)
                if (part && part.shadowCastingMode == ShadowCastingMode.On)
                    part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            visibleBody.Clear();
            visualsOwned = false;
        }

        void AcquireCamera()
        {
            if (cameraOwned) return;
            if (!playerCamera || !playerCamera.transform.IsChildOf(transform) || !playerCamera.isActiveAndEnabled)
            {
                playerCamera = null;
                if (Camera.main && Camera.main.transform.IsChildOf(transform)) playerCamera = Camera.main;
                if (!playerCamera)
                    foreach (Camera candidate in GetComponentsInChildren<Camera>(true))
                        if (candidate.isActiveAndEnabled) { playerCamera = candidate; break; }
            }
            if (!playerCamera || !playerCamera.isActiveAndEnabled) return;
            Transform cameraTransform = playerCamera.transform;
            homePosition = cameraTransform.localPosition;
            homeRotation = cameraTransform.localRotation;
            swimRotation = cameraTransform.rotation;
            cameraOwned = true;
            ShowBody();
        }

        Vector3 SafeCameraPosition(Vector3 focus, Vector3 desired)
        {
            Vector3 direction = desired - focus;
            float distance = direction.magnitude;
            if (distance < .01f) return desired;
            direction /= distance;
            int count = Physics.SphereCastNonAlloc(focus, cameraCollisionRadius, direction, cameraHits,
                distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = distance;
            for (int i = 0; i < count; ++i)
            {
                RaycastHit hit = cameraHits[i];
                if (!hit.collider || hit.collider.transform.IsChildOf(transform) || hit.distance <= .001f) continue;
                best = Mathf.Min(best, hit.distance);
            }
            if (best >= distance) return desired;
            return focus + direction * Mathf.Max(.025f, best - .12f);
        }

        void SwimCamera()
        {
            AcquireCamera();
            if (!cameraOwned || !playerCamera) return;
            Transform cam = playerCamera.transform;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < .001f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            // Focus slightly in front of the head, not on the bottom of the river.
            float eye = Mathf.Max(transform.position.y + HeadOffset, swimWater + .18f);
            Vector3 focus = new Vector3(transform.position.x, eye, transform.position.z) + forward * .35f;
            Vector3 desired = focus - forward * cameraDistance +
                Vector3.up * cameraHeight + right * cameraSideOffset;
            desired = SafeCameraPosition(focus, desired);
            Quaternion rotation = Quaternion.LookRotation(focus - desired, Vector3.up);
            float blend = 1f - Mathf.Exp(-Mathf.Max(.1f, cameraTransitionSpeed) * Time.unscaledDeltaTime);
            Vector3 pos = Vector3.Lerp(cam.position, desired, blend);
            // Check the interpolated position too, as the camera travels through
            // a corner when the player turns.
            swimRotation = Quaternion.Slerp(swimRotation, rotation, blend);
            cam.SetPositionAndRotation(SafeCameraPosition(focus, pos), swimRotation);
        }

        void ReturnCamera()
        {
            if (!cameraOwned || !playerCamera) { cameraOwned = false; RestoreBody(); return; }
            Transform cam = playerCamera.transform;
            Quaternion rotation = control.SwimHomeRotation(cam, homeRotation);
            float blend = 1f - Mathf.Exp(-Mathf.Max(.1f, cameraTransitionSpeed) * Time.unscaledDeltaTime);
            cam.localPosition = Vector3.Lerp(cam.localPosition, homePosition, blend);
            cam.localRotation = Quaternion.Slerp(cam.localRotation, rotation, blend);
            if (Vector3.Distance(cam.localPosition, homePosition) < .015f &&
                Quaternion.Angle(cam.localRotation, rotation) < .6f)
                RestoreCameraNow();
        }

        void RestoreCameraNow()
        {
            if (cameraOwned && playerCamera)
            {
                Transform cam = playerCamera.transform;
                Quaternion rotation = control ? control.SwimHomeRotation(cam, homeRotation) : homeRotation;
                cam.SetLocalPositionAndRotation(homePosition, rotation);
            }
            cameraOwned = false;
            RestoreBody();
        }

        // Called synchronously BEFORE the other camera captures its original pose.
        public void SuspendPresentation()
        {
            motion?.ClearFrame();
            RestoreCameraNow();
            RestoreLocomotion();
        }

        void LateUpdate()
        {
            if (!PresentationAllowed || !enableSwimming)
            {
                SuspendPresentation();
                return;
            }
            if (IsSwimming)
            {
                PauseLocomotion();
                motion?.Swim(Forward, Time.deltaTime, currentSpeed, swimWater);
                if (useSwimCamera) SwimCamera();
                else RestoreCameraNow();
            }
            else
            {
                RestoreLocomotion();
                ReturnCamera();
            }
        }

        void OnDisable()
        {
            IsSwimming = false;
            SuspendPresentation();
        }
    }
}
