# Unity project

## Open the project

1. Install Unity **6000.6.7f1** (Unity 6, via Unity Hub). The project uses URP, the Input System and AI Navigation; the packages are restored by Unity on the first opening.
2. In Unity Hub: **Add → Add project from disk**, choose this folder (`My project/`). The first opening takes a few minutes (Unity rebuilds `Library/`).
3. Open `Assets/Scenes/MainMenu.unity` and press **Play**.

## Scenes (in the order of the game)

| Scene | Content |
|---|---|
| `MainMenu` | Main menu. |
| `INTRO` | Introduction. |
| `Scene_lvl1` | **Level 1 – The village**: the mayor, the flood, the water, the cows and the inventor, with minigames. |
| `LVL1INTO2` | Grandfather's memories between levels 1 and 2. |
| `scene2` | **Level 2 – The valley**: Peter's house, Noah's bridge and Mia's deer (see [`Assets/script/lvl2/Level02.md`](Assets/script/lvl2/Level02.md)). |
| `LVL2INTO3` | Grandfather's memories between levels 2 and 3. |
| `Level3_grandpa` | **Level 3 – The mountain**: Ethan by the helicopter, Leo's sheet music, the summit (litter, guestbook). |
| `Level3_ClimbGame` | Level 3 climbing minigame. |
| `END` | Ending. |

These scenes are the ones in **File → Build Profiles**. The other scenes in `Assets/Scenes/` are tests or copies used for screenshots, not part of the game.

## Controls

| Key | Action |
|---|---|
| W A S D + mouse | Move and look around |
| Shift | Run |
| E | Interact / talk / skip a dialogue |
| Space | Next line of dialogue |
| B | Open the journal |
| C | Climb (level 3) |
| Esc | Close a minigame / free the cursor |

Each minigame shows its own controls on screen.

## Code

All our scripts are in `Assets/script/`:

- `lvl1/`, `lvl2/`, `lvl3/`: the scripts of each level (quests, minigames, NPCs, journal);
- the scripts at the root are shared by all levels (main menu, grandfather's memories, level transitions, dialogue audio).

The NPC dialogues generated with the LLM (see [`../LLM/`](../LLM/README.md)) are `.json` files read by Unity, e.g. `Assets/Dialogues/EthanBrooks_Conversation.json` and `Assets/script/lvl1/script cri/conversation_tree.json`.

The other folders in `Assets/` are mostly third-party assets (models, sounds, skies, terrains).

## Build

**File → Build Profiles**, keep the scene list as it is, then **Build**. In the Editor or a Development Build, the `MinigameDebugSettings` asset can enable **L** to skip the current minigame (for demos); it does nothing in a normal build.
