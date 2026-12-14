using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Demo shortcut on the mountain (Level3_grandpa): L completes the current side quest step,
/// one step per press: Leo's pages, then Ethan's departure, then (on the summit) the litter.
/// Uses MinigameDebugSettings (enableSkip + level3SideQuests), so only in the Editor or a Development Build.
/// Created by itself when the mountain scene loads: nothing to add to the scene.
/// </summary>
public class Level3QuestSkip : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        if (!Debug.isDebugBuild) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != ClimbGameSession.MountainScene || FindAnyObjectByType<Level3QuestSkip>() != null) return;
        var go = new GameObject(nameof(Level3QuestSkip));
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<Level3QuestSkip>();
    }

    private void Update()
    {
        // not in the middle of a dialogue or a cutscene, and only when there is something to skip
        if (PlayerControl.IsLocked || DialogueRunner.IsOpen || !HasStepLeft()) return;
        if (!MinigameDebugSettings.TryConsume(MinigameDebugSettings.Level3SideQuests, this)) return;

        if (!LeoSheetQuest.Done) SkipLeo();
        else if (!EthanLeaves.Gone) SkipEthan();
        else SkipLitter();
    }

    private static bool HasStepLeft() =>
        !LeoSheetQuest.Done || !EthanLeaves.Gone || (Level3Progress.SummitReached && !SummitTrashCounter.AllCollected);

    // Ethan met, Leo asked, the 3 pages found and given back (without Leo's song).
    private static void SkipLeo()
    {
        LeoSheetQuest.MeetEthan();
        LeoSheetQuest.Start();
        foreach (var page in FindObjectsByType<SheetMusicPage>(FindObjectsInactive.Include))
        {
            LeoSheetQuest.FindPage(page.name);
            page.gameObject.SetActive(false);
        }
        LeoSheetQuest.Finish();
        Debug.Log("[Minigame Debug] L: Leo's pages given back");
    }

    private static void SkipEthan()
    {
        var ethan = FindAnyObjectByType<EthanLeaves>();
        if (ethan != null) ethan.LeaveNow();
        Debug.Log("[Minigame Debug] L: Ethan has left");
    }

    private static void SkipLitter()
    {
        foreach (var trash in FindObjectsByType<TrashPickup>(FindObjectsInactive.Exclude))
            if (!trash.PickedUp) trash.Interact(null);
        Debug.Log("[Minigame Debug] L: summit litter picked up");
    }
}
