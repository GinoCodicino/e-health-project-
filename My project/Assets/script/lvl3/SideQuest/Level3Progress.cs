using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The player's progress in level 3, in one place: when it is reset, and the rules built on it.
/// The state itself stays where it lives (LeoSheetQuest, EthanLeaves.Gone, SummitTrashCounter.AllCollected,
/// ClimbGameSession.SummitReached); this class is the only one that resets it.
/// </summary>
public static class Level3Progress
{
    // the loaded mountain scene whose start was already handled
    private static Scene handledScene;

    /// <summary>Leo has his pages back and Ethan has left.</summary>
    public static bool SideQuestsDone => LeoSheetQuest.Done && EthanLeaves.Gone;

    /// <summary>The climbing mini-game can be started (the side quests are done).</summary>
    public static bool ClimbUnlocked => SideQuestsDone;

    /// <summary>The player won the mini-game and is (or was) on the summit.</summary>
    public static bool SummitReached => ClimbGameSession.SummitReached;

    /// <summary>All the litter on the summit was picked up (the guestbook can be signed).</summary>
    public static bool SummitClean => SummitTrashCounter.AllCollected;

    /// <summary>The level starts over: everything goes back to zero.</summary>
    public static void Reset()
    {
        LeoSheetQuest.Reset();
        EthanLeaves.ResetGone();
        SummitTrashCounter.ResetCollected();
        ClimbGameSession.ResetLevel();
    }

    /// <summary>
    /// Called in Awake by the level's objects that hold its state; only the first call for a scene load counts.
    /// A new start of the level resets everything; coming back from the climb keeps the progress.
    /// The summit litter is always back (the scene is reloaded), so its counter always starts over.
    /// </summary>
    public static void OnSceneStart(Scene scene)
    {
        if (scene == handledScene) return;
        handledScene = scene;

        if (ClimbGameSession.ComingBack) SummitTrashCounter.ResetCollected();
        else Reset();
    }

    // forget the handled scene when Play starts (statics survive without a domain reload)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearOnPlay() => handledScene = default;
}
