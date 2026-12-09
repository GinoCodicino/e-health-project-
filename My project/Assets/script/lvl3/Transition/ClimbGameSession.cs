using UnityEngine.SceneManagement;

/// <summary>
/// Transition between the mountain (Level3_grandpa) and the climbing mini-game (Level3_ClimbGame).
/// Both scenes must be in the Build Settings.
/// </summary>
public static class ClimbGameSession
{
    public const string MountainScene = "Level3_grandpa";
    public const string ClimbScene = "Level3_ClimbGame";

    /// <summary>Where the player appears when coming back to the mountain.</summary>
    public enum Arrival { None, Foot, Summit }

    private static Arrival pending = Arrival.None;

    /// <summary>
    /// True while the mountain scene is being loaded back from the mini-game (until the arrival point
    /// reads it in Start): the level keeps its state (quest, Ethan gone...) instead of starting over.
    /// </summary>
    public static bool ComingBack => pending != Arrival.None;

    /// <summary>The player won the mini-game and is (or was) on the summit.</summary>
    public static bool SummitReached { get; private set; }

    /// <summary>The level starts over (not coming back from the mini-game). Called by Level3Progress.Reset.</summary>
    public static void ResetLevel() => SummitReached = false;

    public static void LoadClimbGame()
    {
        pending = Arrival.None;
        SceneManager.LoadScene(ClimbScene);
    }

    /// <summary>Mini-game abandoned: back to the foot of the route.</summary>
    public static void ReturnToMountain()
    {
        pending = Arrival.Foot;
        SceneManager.LoadScene(MountainScene);
    }

    /// <summary>Mini-game won: the player arrives on the summit.</summary>
    public static void GoToSummit()
    {
        pending = Arrival.Summit;
        SummitReached = true;
        SceneManager.LoadScene(MountainScene);
    }

    /// <summary>
    /// True only once, if the player is arriving at this place
    /// (read by MountainReturnPoint and SummitArrivalPoint).
    /// </summary>
    public static bool ConsumeArrival(Arrival place)
    {
        if (pending != place) return false;
        pending = Arrival.None;
        return true;
    }
}
