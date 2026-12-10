# LLM-based personas

We use a local LLM (Qwen3, from Hugging Face) to play **personas** with different views on climate change. It helped us to:

- interview players like them and write the **requirements** of the game;
- write **dialogues** for its characters, checked against **facts from the IPCC report**.

The LLM does not run during the game: the dialogues are generated before and saved as files.

## How it works

```
Persona + questions ──> Interview ──> Requirements ──┐
                                                     ├──> Ideas for the game
IPCC PDF ──> Facts ──> RAG on a dialogue ────────────┘

Persona + player's lines ──> Dialogue tree ──> Unity (Ethan)
```

In a dialogue tree, we write the player's lines (agree, disagree politely, disagree angrily) and the model answers as the character. The RAG compares words (BM25) and needs no model.

## Run it

See [`demo/`](demo/README.md): setup, and one command to test each part.

## Models and parameters

| Task | Model | Temperature | Max new tokens |
|---|---|---|---|
| Interview | `Qwen/Qwen3-1.7B` | 0.8 | 600 |
| Requirements | `Qwen/Qwen3-1.7B` | 0.3 | 400 |
| Dialogue | `Qwen/Qwen3-4B` (Ethan), `Qwen/Qwen3-1.7B` (mayor, fisher) | 1 | 128 |
| Ideas for the game | `Qwen/Qwen3-4B` | 0.3 | 600 |

For all: `top_p` 0.95, `top_k` 20. Everything can be changed in [`config.py`](config.py).

## Prompts

**System prompt of a dialogue** = persona + scene + rules:

| Part | Example | File |
|---|---|---|
| Persona | `"archetype": "The Confident Climate Skeptic", "quote": "The climate has always changed..."` | [`personas/`](personas/) |
| Scene | *You are at the base camp of a mountain whose glacier has disappeared.* | [`core/interaction.py`](core/interaction.py) |
| Rules | *Stay in character and keep your opinions. Never invent facts or sources.* | [`core/interaction.py`](core/interaction.py) |

The mayor and the fisher have their own role and scene, in a `dialogue_context.json` file.

**Example**

> **Prompt (player):** Seriously, you came up here by helicopter? This mountain used to be a glacier, and now look at it.
>
> **Ethan:** I came here by helicopter because it's the most efficient way to get here. The glacier's gone, but that doesn't mean the climate isn't changing. I just don't think we need to panic about it. [...]

The other prompts (interview, requirements, ideas) are in [`pipeline/prompts.py`](pipeline/prompts.py).

## Folders

| Folder | Content |
|---|---|
| [`selected_trial/`](selected_trial/README.md) | The results we kept |
| [`other_trials/`](other_trials/README.md) | What we tried before, and why we dropped it |
| `demo/` | Commands to test the code |
| `scripts/` | The programs to run |
| `pipeline/` | Interview, requirements, ideas |
| `core/` | Model, dialogue, RAG |
| `personas/` | The three personas |
| `data/`, `facts/` | The IPCC report and the facts extracted from it |
