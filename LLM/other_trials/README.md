# Other trials

Everything we tried and did not keep, in chronological order. Each folder has a short `README.md`. The version we kept is in [`selected_trial/`](../selected_trial/README.md).

| Folder | Date (2026) | Model | What we tried | Main problem |
|---|---|---|---|---|
| [01](01_first_persona_tests/) | 23 Oct – 6 Nov | Qwen3-0.6B | One free prompt to the persona | Out of character, output not usable in the game |
| [02](02_generated_dialogues/) | 14 – 15 Nov | Qwen3-0.6B | Generate beliefs, then dialogue lines with IPCC facts | 10 of 18 beliefs rejected, most lines rewritten by hand |
| [03](03_live_unity_server/) | 4 – 20 Nov | Qwen3-0.6B | The model answers live in Unity | Needs a model running next to the game, answers cannot be reviewed |
| [04](04_persona_interviews/) | 24 Nov | Qwen3-1.7B and 4B | Interview the three personas | Not a failure: material for the requirements and a model comparison |
| [05](05_ipcc_chatbot/) | 24 Nov | Qwen3-4B (second version) | Chatbot that receives IPCC facts at each turn | Repeats the same answer and the same facts |
| [06](06_mia_dialogue/) | 25 Nov | Qwen3-0.6B | Scripted scene for Mia (level 2) | Two of three runs identical, some lines make no sense |
| [07](07_mayor_fisher_single_prompt/) | 27 Nov | not recorded | Mayor and fisher, whole scene in one prompt | Lectures the player, mixes dialogue and design notes |

## What changed along the way

- **Model**: from Qwen3-0.6B to 1.7B and 4B.
- **Prompt**: from one long prompt to a persona and scene rules in the system prompt, with only the player's line at each turn.
- **IPCC facts**: from facts given to the model while it talks (02, 05) to facts searched in the finished dialogue.
- **Control**: from free text to a tree where we write the player's lines, regenerate answers and delete branches.

The raw files are kept as they were generated, so the paths written inside them are the old ones. Code in these folders is there to show the prompts; it no longer runs from here.
