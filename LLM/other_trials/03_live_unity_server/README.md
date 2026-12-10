# 03: Live server for Unity

**When:** 4 – 20 November 2026. **Model:** Qwen3-0.6B. Recovered from the Git history.

**What we tried.** A local server (`/ask`) that Unity calls during the game: the player types a question and the model answers live. `unity_server.py` is the later version, for the mushroom quest of level 2: it remembers the last three turns and removes the model's reasoning.

**Limits of this approach**
- The player's computer must run Python and the model next to the game.
- Nobody can check an answer before the player reads it, which is a risk in a game about scientific facts.

We have no saved conversations from this trial. Today the dialogues are generated before the game and stored in files.

**Files:** `server.py` (first version), `unity_server.py`, and their requirements.
