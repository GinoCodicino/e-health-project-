using UnityEngine;

/// <summary>
/// The bones of the cubic characters (Leo, Ethan, the talking NPCs), found by name in one pass:
/// Spine00, Head, Arm_L, Arm_R and, when the rig has them, Foot_L and Foot_R.
/// A bone that is missing stays null. Not the climbing mini-game's rig (ClimberAnimator).
/// </summary>
public readonly struct CubeRig
{
    public readonly Transform Spine, Head, HandLeft, HandRight, FootLeft, FootRight;

    private CubeRig(Transform spine, Transform head, Transform handLeft, Transform handRight, Transform footLeft, Transform footRight)
    {
        Spine = spine; Head = head; HandLeft = handLeft; HandRight = handRight; FootLeft = footLeft; FootRight = footRight;
    }

    /// <summary>Looks for the bones under root (root included, inactive children too); the first one of each name wins.</summary>
    public static CubeRig Find(Transform root)
    {
        Transform spine = null, head = null, handLeft = null, handRight = null, footLeft = null, footRight = null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            switch (t.name)
            {
                case "Spine00": if (spine == null) spine = t; break;
                case "Head": if (head == null) head = t; break;
                case "Arm_L": if (handLeft == null) handLeft = t; break;
                case "Arm_R": if (handRight == null) handRight = t; break;
                case "Foot_L": if (footLeft == null) footLeft = t; break;
                case "Foot_R": if (footRight == null) footRight = t; break;
            }
        }
        return new CubeRig(spine, head, handLeft, handRight, footLeft, footRight);
    }

    /// <summary>The bone assigned by hand in the Inspector if there is one, otherwise the one found by name.</summary>
    public static Transform Keep(Transform assigned, Transform found) => assigned != null ? assigned : found;
}
