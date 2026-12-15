# e-health project  : The whisper of the mountain

A 3D narrative game made with Unity. The player goes through three levels (a village, a valley, a mountain), meets characters with different views on climate change and helps them through quests and minigames. Between the levels, the grandfather's memories show how the place has changed.

The dialogues of some characters were written with a local LLM playing three personas (an advocate, a pragmatist and a skeptic), then checked by us. The LLM does not run during the game.

## Repository

| Folder | Content |
|---|---|
| [`My project/`](My%20project/README.md) | The Unity project (scenes, scripts, assets). |
| [`LLM/`](LLM/README.md) | The Python code for the personas: interviews, requirements, dialogue trees and RAG on the IPCC report. |

## Play

- **Build:** the executables are in the `Game/` folder of the submission zip (`.exe` for Windows, `.dmg` for macOS), no installation needed. They are not in this repository because of their size.
- **From Unity:** open `My project/` with Unity **6000.6.7f1**, open `Assets/Scenes/MainMenu.unity` and press Play. See [`My project/README.md`](My%20project/README.md).

## LLM part

Everything is explained in [`LLM/README.md`](LLM/README.md), and [`LLM/demo/`](LLM/demo/README.md) has one command to test each part (Python 3.10+, the RAG part needs no model).
