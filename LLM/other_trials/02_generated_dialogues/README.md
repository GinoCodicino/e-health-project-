# 02: Generated beliefs and dialogues

**When:** 14 – 15 November 2026. **Model:** Qwen3-0.6B. Recovered from the Git history.

**What we tried.** A chain of steps: interview Ethan, write requirements and side quest ideas, generate his beliefs, then for each belief generate a player's line based on IPCC facts and Ethan's reaction. The team reviewed the beliefs and dialogue variants (`kept`, `edited` or `rejected`).

**Results of our review**

| | Generated | Kept | Edited | Rejected |
|---|---|---|---|---|
| Beliefs | 18 | 5 | 3 | 10 |
| Dialogue, prompt version 2 | 81 | 2 | 7 | 72 |
| Dialogue, prompt version 3 | 81 | 0 | 15 | 66 |

Several variants were generated for each line, so many dialogue rejections only mean that another variant was chosen. The beliefs were rejected because they were out of character.

**Example** of a rejected belief (Ethan is supposed to be a skeptic):
> I believe that human activities are playing a bigger role than previously thought.

**What did not work**
- The small model often makes Ethan sound convinced.
- Some answers describe the scene instead of playing it: "Ethan Brooks did not agree with the climate change fact."
- The fact search sometimes returned IPCC statements that did not answer Ethan's claim.
- The endings were out of character and were rewritten by the team.

**What we learned.** Writing separate lines does not give a natural conversation.

**Files:** `answers/` all the variants with our review, `final/` the selection, `log/` the raw outputs, `code/` the scripts and prompts.
