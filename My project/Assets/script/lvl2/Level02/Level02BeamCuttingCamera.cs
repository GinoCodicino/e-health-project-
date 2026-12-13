using System.Collections.Generic;
using UnityEngine;
using Level02.BridgeMission;

/// <summary>
/// Automatic framing of the beam mini-game using the existing dialogue camera
/// system. Does not alter the quest, player position, HUD or debug skip.
/// Attach to the GameObject containing BeamCuttingGame.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(BeamCuttingGame))]
public sealed class Level02BeamCuttingCamera : MonoBehaviour
{
    [Header("Automatic beam framing")]
    [Min(.5f)] public float cameraDistance = 4.5f;
    [Min(.5f)] public float cameraHeight = 2.8f;
    [Tooltip("Aim above the beam surface so both the cursor and axe are visible.")]
    public float lookAboveBeam = .4f;
    [Tooltip("Use the opposite side of the beam if the view is obstructed.")]
    public bool oppositeSide = false;

    [Header("Optional custom framing")]
    [Tooltip("If assigned, use this Transform instead of automatic framing.")]
    public Transform customView;

    [Header("Player visibility")]
    [Tooltip("Hide only the player model while the beam mini-game is active.")]
    public bool hidePlayer = true;

    private BeamCuttingGame game;
    private InquadraturaDialogo framing;
    private playercontroller framedPlayer;
    private readonly List<Renderer> hiddenParts = new List<Renderer>();

    private void OnEnable()
    {
        game = GetComponent<BeamCuttingGame>();
        if (!game) return;
        game.Started += BeginFraming;
        game.Stopped += EndFraming;
        if (game.IsPlaying) BeginFraming();
    }

    private void BeginFraming()
    {
        if (!game || !game.IsPlaying) return;
        playercontroller player = game.player
            ? game.player
            : FindFirstObjectByType<playercontroller>();
        if (!player) return;

        if (!framing)
        {
            GameObject marker = new GameObject("Beam cutting view (runtime)");
            marker.transform.SetParent(transform, false);
            framing = marker.AddComponent<InquadraturaDialogo>();
        }

        UpdatePose();
        // This reuses the same camera ownership and restoration mechanism as
        // Vista_Rowan, Vista_Noah and Vista_Peter.
        framing.Apri(player);
        framedPlayer = player;
        if (framing.Attiva && hidePlayer) HidePlayerModel();
    }

    private void HidePlayerModel()
    {
        if (!framedPlayer || hiddenParts.Count > 0) return;
        foreach (Renderer part in framedPlayer.GetComponentsInChildren<Renderer>(true))
        {
            if (!(part is MeshRenderer || part is SkinnedMeshRenderer) ||
                part.forceRenderingOff) continue;
            // Do not disable GameObjects, the camera, controller or colliders.
            hiddenParts.Add(part);
            part.forceRenderingOff = true;
        }
    }

    private void RestorePlayerModel()
    {
        foreach (Renderer part in hiddenParts)
            if (part) part.forceRenderingOff = false;
        hiddenParts.Clear();
    }

    private void Update()
    {
        if (game && game.IsPlaying && framing && framing.Attiva)
        {
            UpdatePose();
            if (hidePlayer) HidePlayerModel();
            else RestorePlayerModel();
        }
        else if (hiddenParts.Count > 0)
            RestorePlayerModel();
    }

    private void UpdatePose()
    {
        if (!framing) return;
        if (customView)
        {
            framing.transform.SetPositionAndRotation(customView.position, customView.rotation);
            return;
        }

        // The beam runs along local X. Look at its centre from the Z side.
        float side = oppositeSide ? -1f : 1f;
        Vector3 position = transform.TransformPoint(
            new Vector3(0f, Mathf.Max(.5f, cameraHeight),
                        side * Mathf.Max(.5f, cameraDistance)));
        float surface = game.supportHeight + game.thickness;
        Vector3 target = transform.TransformPoint(
            new Vector3(0f, surface + lookAboveBeam, 0f));
        Vector3 direction = target - position;
        if (direction.sqrMagnitude < .0001f) return;
        framing.transform.SetPositionAndRotation(position,
            Quaternion.LookRotation(direction, transform.up));
    }

    private void EndFraming()
    {
        // BeamCuttingGame fires Stopped before Completed. Restore the camera
        // immediately, before the next dialogue with Rowan can open.
        RestorePlayerModel();
        framedPlayer = null;
        if (framing) framing.Chiudi();
    }

    private void OnDisable()
    {
        EndFraming();
        if (!game) return;
        game.Started -= BeginFraming;
        game.Stopped -= EndFraming;
    }

    private void OnDestroy()
    {
        EndFraming();
        if (framing) Destroy(framing.gameObject);
    }
}
