# 06: Mia's dialogue (level 2)

**When:** 25 November 2026. **Model:** Qwen3-0.6B. From the `LLMlevel2` branch.

**What we tried.** The scene where Mia asks the player to help a trapped deer. Each turn has an instruction, required and forbidden words, and a limit of 25 words. If the model fails four times, a line written by us is used.

**Example**
> **Player:** Okay, I'll help. Where is Mia?
> **Mia:** Take the other end of the rope and pull with me to move the log!

**What did not work**
- Two of the three runs are identical.
- Some lines make no sense: the player is talking to Mia and asks where she is, and the log is "only a little bit heavy".
- The rules are so strict that the model mostly rewrites our instructions.

**What we learned.** Strict rules keep the scene on track, but leave little use for a language model.

**Files:** `results/` the three runs, `code/` the scripts and the scene.
