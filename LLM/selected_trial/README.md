# Selected trial

The version we kept: **dialogue trees written with the LLM before the game**. We write the player's lines (agree, disagree politely, disagree angrily) and the model answers as the character. The trials that led here are in [`other_trials/`](../other_trials/README.md).

## Why this one

- **The text is checked before the player reads it**: we can regenerate an answer or delete a branch.
- **The character remembers its own branch**, so the conversation follows on.
- **No model runs during the game**: the dialogue is a file.

## Characters

| Folder | Character | Model | Size |
|---|---|---|---|
| `Ethan/` | Climate skeptic at the base camp (level 3) | Qwen3-4B | 24 exchanges |
| `Mayor/` | Mayor of a village losing its water | Qwen3-1.7B | 40 exchanges |
| `Fisher/` | Fisher beside a bridge destroyed by a flood | Qwen3-1.7B | 40 exchanges |

The mayor and the fisher each have a `dialogue_context.json`: their role and scene, added to a persona from `personas/`.

## Ethan, step by step

1. `answers/interview.json`: 12 questions asked to the persona (Qwen3-1.7B).
2. `answers/requirements.json`: the functional requirements drawn from it.
3. `answers/ethan_dialogue_in_game.json`: the dialogue tree. **This is the one in the game**, where we added short labels for the buttons.
4. `answers/ethan_dialogue_for_rag.json`: a second, shorter conversation.
5. `answers/rag_analysis.json`: the closest IPCC facts for the lines of this second conversation.
6. `answers/fact_integration.json`: ideas to bring one of these facts into the game.

`log/` keeps the raw outputs, including the tries before the final dialogue.

## Remaining limits

- The characters sometimes turn around the same idea, and Ethan sometimes agrees too quickly.
- The answers can contain claims we did not write: they need a human check.
