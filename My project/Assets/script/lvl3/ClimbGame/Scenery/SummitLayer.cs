using System;
using UnityEngine;

/// <summary>The top of the wall (kept empty: reaching it fades to the summit scene).</summary>
[Serializable]
public class SummitLayer : SceneryLayer
{
    public Material flagPoleMaterial;
    public Material flagClothMaterial;

    // No ledge or flag any more: when the climber reaches the top, the game fades straight to the
    // summit of the mountain scene (ClimbGameManager.GoToSummitRoutine), so nothing is drawn here.
    public override void Build(Transform root, float summitHeight) { }
}
