# Level 02 – The valley

Scene: `Assets/Scenes/scene2.unity`.

This document replaces the old installation notes for the mushroom/bucket, bridge and deer rescue quests. The scene is already configured: do not re-run the original setup generators just to play the level.

## Quest flow

| Quest | Gameplay | Main scripts |
| --- | --- | --- |
| Peter – The house | Find mushrooms, report to Peter, find roof pieces in bushes, repair the roof. | `ForestQuest.cs`, `NpcDialogue.cs` |
| Noah and Rowan – The bridge | Talk to Noah, obtain and prepare timber with Rowan, repair the bridge and report to Noah. | `BridgeQuestController.cs`, `BridgeQuestProgress.cs`, `BeamCuttingGame.cs`, `BridgePlankDrag.cs`, `BridgeCondition.cs` |
| Mia – The deer | Follow Mia, free the trapped deer, then treat the injured animal. | `DeerRescueController.cs`, `MiaEncounter.cs`, `RescueProgress.cs`, `ScrewRescueGame.cs`, `BacteriaBattleGame.cs` |

The previous water bucket quest, fishing quest and dressing-drag interface are no longer part of the Level 02 gameplay.

Normal completion states:
- Peter: `ForestQuest.Stage.RoofRepaired`.
- Noah: `BridgeStage.Complete`.
- Mia: `RescueStage.Complete` (after closing the final rescue UI for leaving the level).

The bridge quest normally depends on Peter's completion. Mia's encounter normally depends on the bridge being repaired and Noah's quest being complete.

## Shared gameplay and presentation

- `DiarioProgressi` and the journal components handle the diary updates; `Level02JournalNotifications` handles its notification.
- `Level02DialogueStyle`, `Level02DialogueSkip`, `InquadraturaDialogo` and the dialogue audio system support NPC interactions.
- `BridgeQuestMarker`, `QuestBeacon` and `QuestMarker` provide objective guidance.
- `Level02RiverAudio` and `Level02VegetationWind` manage environmental effects.
- `Assets/PeterAgeGenerated` contains the scene-referenced geometry/materials for Peter's updated appearance. Temporary Editor generation scripts are not required at runtime.

Gameplay controls: E for nearby interactions, Space to advance NPC dialogue, E to skip supported NPC dialogue, B to open the diary. Individual minigames display their own controls.

## End of level

- Scene object: `LevelEnd`, with the player reference, trigger collider and `PassaggioLivello` component (script `LevelEnd.cs`).
- Next Scene in the component: `LVL2INTO3`.
- In `LVL2INTO3`, `GrandpaMemories` must lead to `Level3_grandpa`.
- The enabled Build Profiles Scene List must include `scene2`, `LVL2INTO3` and `Level3_grandpa`.
- Retain the other scenes referenced by the project, including the first level's memories scene.

## Development settings

Two independent settings assets live in `Assets/Resources`:

- `MinigameDebugSettings`: enables the development shortcut L for supported minigames, according to the overall toggle and per-level settings.
- `LevelTransitionSettings`: controls whether all quests must be complete before leaving a level. The overall toggle and Level 2 checkbox determine whether the Level 02 quest gate is enforced. Disabling required quests does not automatically complete them or update their diary entries.

Before building, set both assets to the intended release configuration. Keep the required quest setting enabled for the normal quest-gated experience if that is the team's intended design.

## Regression checklist

- [ ] No compilation errors.
- [ ] Peter conversation, mushroom game, roof search and repair.
- [ ] Noah/Rowan conversation, timber minigame, bridge repair and report.
- [ ] Mia conversation, deer release and treatment minigames.
- [ ] Diary progress and notifications.
- [ ] End-zone prompt and transition to memories / Level 3 when quests are complete.
- [ ] With the requirement disabled, the end-zone transition can also occur before completing quests.
- [ ] Recheck the intended development/release settings.

Use Git commits for history and obsolete versions; preserve Unity .meta files when moving live assets or scripts. Keep general project documentation outside Assets where possible.
