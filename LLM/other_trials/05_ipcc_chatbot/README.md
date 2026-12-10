# 05: Chatbot with IPCC facts

**When:** 24 November 2026. **Model:** Qwen3-4B for the second version; not recorded for the first.

**What we tried.** A free conversation with Ethan. At each turn, the program searches the IPCC report and adds the closest facts to the prompt.

**Example.** Ethan gives this answer, almost unchanged, to several different questions:
> I still don't see how one flight or a few decades of emissions can change the planet's course. You're right—this glacier's gone [...]

**What did not work**
- Ethan repeats himself almost word for word, even when the player says something else.
- In the first version, the skeptic speaks like the report: "The IPCC's warnings [...] are terrifying".
- The same facts came back at each turn.

**What we tried to fix it.** Give only facts that were not used yet, and turn off the model's reasoning. The last two answers of the log are more varied.

**What we learned.** Let the persona talk without the facts, and look for the IPCC facts in the finished dialogue.

**Files:** `chat_first_version/`, then `chat_Qwen3-4B/`.
