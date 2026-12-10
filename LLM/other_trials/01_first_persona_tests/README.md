# 01: First persona tests

**When:** 23 October – 6 November 2026. **Model:** Qwen3-0.6B.

**What we tried.** We gave the model Ethan's persona and one free prompt: small talk, his opinion on climate change, the "final boss" scene, then a long prompt asking for arguments, side quests and an ending all at once.

**Example.** Asked for a scene, Ethan says:
> I think it's both. But I don't believe the science says that human activity is the main cause. It's like saying the moon is made of cheese, but I think it's part of the universe.

**What did not work**
- Ethan leaves his role: he talks about "the power of collective effort", or greets the player like an assistant.
- The output mixes lines, stage directions and design notes, so it cannot go into the game.
- With the long prompt, it copies our example (the glacier marker) although we asked it not to.

**What we learned.** Ask for one thing at a time.

**Files:** `output_Qwen_Qwen3-0.6B_1.txt` (first day), then `output_Qwen_Qwen3-0.6B.txt`.
