using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Level02.BridgeMission;
using Level02.DeerRescue;

// Shared Resources asset, independent of MinigameDebugSettings.
// Intentionally active in normal release builds as well as in the Editor.
[CreateAssetMenu(fileName = "LevelTransitionSettings", menuName = "Game/Level Transition Settings")]
public sealed class LevelTransitionSettings : ScriptableObject
{
    [Header("Require all quests before leaving a level")]
    public bool requireAllQuests = true;
    public bool level1 = true;
    public bool level2 = true;
    public bool level3Ending = true;

    private static LevelTransitionSettings settings;
    private static bool loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { settings = null; loaded = false; }

    private static LevelTransitionSettings Get()
    {
        if (!loaded)
        {
            settings = Resources.Load<LevelTransitionSettings>("LevelTransitionSettings");
            loaded = true;
        }
        return settings;
    }

    // Without a settings asset, keep the game's original behavior.
    public static bool HasConfiguration => Get() != null;

    public static bool RequiresQuests(int level)
    {
        var s = Get();
        if (s == null || !s.requireAllQuests) return false;
        return level == 1 ? s.level1 : level == 2 ? s.level2 : level == 3 && s.level3Ending;
    }

    public static bool Level3Complete =>
        Level3Progress.SideQuestsDone && Level3Progress.SummitReached && Level3Progress.SummitClean;
}

// One instance per existing exit. No new quest state and no diary changes.
// The controllers already own the current session's real progress.
internal sealed class LevelExitQuestGate
{
    private readonly Scene scene;
    private readonly int level;
    private Anziana oldLady;
    private Malgaro herdsman;
    private Inventore inventor;
    private DeerRescueController deer;
    private BridgeQuestController bridge;
    private ForestQuest forest;

    public LevelExitQuestGate(Scene scene, string nextScene)
    {
        this.scene = scene;
        string n = scene.name;
        if (Same(n, "Scene_lvl1") || Same(n, "scene1") ||
            Same(nextScene, "LVL1INTO2") || Same(nextScene, "Grandpaphotos_lvl1")) level = 1;
        else if (Same(n, "scene2") || Same(n, "Scene_lvl2") ||
            Same(nextScene, "LVL2INTO3") || Same(nextScene, "Grandpaphotos_lvl2")) level = 2;
        else if (Same(n, "Level3_grandpa")) level = 3;
    }

    private static bool Same(string a, string b) =>
        string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private bool InScene(Component c) => c != null && c.gameObject.scene == scene;

    private T FindUnique<T>() where T : Component
    {
        if (!scene.isLoaded) return null;
        T match = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (T candidate in root.GetComponentsInChildren<T>(true))
            {
                if (candidate is Behaviour behaviour && !behaviour.isActiveAndEnabled) continue;
                if (match != null) return null; // Never guess if scene has duplicates.
                match = candidate;
            }
        return match;
    }

    public bool CanLeave(out string reason)
    {
        reason = "";
        if (!LevelTransitionSettings.RequiresQuests(level)) return true;

        var missing = new List<string>(3);
        if (level == 1)
        {
            if (!InScene(oldLady)) oldLady = FindUnique<Anziana>();
            if (!InScene(herdsman)) herdsman = FindUnique<Malgaro>();
            if (!InScene(inventor)) inventor = FindUnique<Inventore>();
            if (oldLady == null || oldLady.punto == null ||
                !oldLady.punto.completato || !oldLady.AcquaConsegnata)
                missing.Add("Return the water to the old lady");

            var point = herdsman != null ? herdsman.punto : null;
            var calf = herdsman != null ? herdsman.vitellino : null;
            if (calf == null && point != null && point.minigioco != null)
                calf = point.minigioco.vitellino;
            if (point == null || !point.completato || !InScene(calf) || !calf.consegnato)
                missing.Add("Return the calf to the shepherd");

            if (inventor == null || !inventor.MissionCompleted)
                missing.Add("Finish the woodland shelter quest");
        }
        else if (level == 2)
        {
            if (!InScene(deer)) deer = FindUnique<DeerRescueController>();
            if (!InScene(bridge))
                bridge = deer != null && InScene(deer.bridgeQuest)
                    ? deer.bridgeQuest : FindUnique<BridgeQuestController>();
            if (!InScene(forest))
                forest = bridge != null && InScene(bridge.mushroomQuest)
                    ? bridge.mushroomQuest : deer != null && InScene(deer.mushroomQuest)
                    ? deer.mushroomQuest : FindUnique<ForestQuest>();

            if (forest == null || forest.CurrentStage != ForestQuest.Stage.RoofRepaired)
                missing.Add("Finish Peter's mushroom and roof quest");
            if (bridge == null || bridge.CurrentStage != BridgeStage.Complete)
                missing.Add("Finish the bridge quest and report to Noah");
            if (deer == null || deer.CurrentStage != RescueStage.Complete || deer.IsOpen)
                missing.Add("Finish Mia's deer rescue quest");
        }
        else if (level == 3)
        {
            if (!Level3Progress.SideQuestsDone) missing.Add("Finish the side quests");
            if (!Level3Progress.SummitReached) missing.Add("Reach the summit");
            if (!Level3Progress.SummitClean) missing.Add("Clean up the summit");
        }

        if (missing.Count == 0) return true;
        reason = "Complete all quests before continuing:\n" + string.Join("\n", missing);
        return false;
    }
}
