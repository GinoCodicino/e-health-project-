# LLM

This folder uses a local LLM (Qwen3, through Hugging Face `transformers`) to play a **persona**, a target player of the game, and to help design the game around it:

1. **Interview** the persona with your questions, then turn the answers into **functional requirements**.
2. **Write a dialogue** with the persona, in a scene of the game.
3. **Find the IPCC facts** the dialogue talks about, and get ideas to bring them into the game.


---

## Setup

```bash
cd LLM
python -m venv venv
source venv/bin/activate
pip install -r requirements.txt
pip install streamlit          # only for the dialogue interface, not in requirements.txt
```

- **Always run the commands from the `LLM/` folder**, as modules: `python -m scripts.<name>`.
- The first run downloads the model from Hugging Face (a few GB for `Qwen3-4B`).

Every script takes the same options:

| Option | Default | What it does |
|---|---|---|
| `--persona N` | `1` | Uses `personas/persona_N.json` (1 Ethan, 2 Chloe, 3 Rachel) |
| `--folder F` | `Ethan/` for persona 1, `output_N/` otherwise | Where the answers and logs are written |
| `--model M` | `Qwen/Qwen3-1.7B` (`Qwen/Qwen3-4B` for `analyse_rag`) | Any Hugging Face model name |
| `--seed S` | `42` |  |
| `--questions Q` | `Ethan/questions/interview.json` | Interview questions (only `run_interview` and `generate_requirements`) |

---

## Step 1: Choose a persona

The three personas are already in `personas/`. Pick one with `--persona N`:

| `--persona` | File | Persona |
|---|---|---|
| `1` | `personas/persona_1.json` | Ethan Brooks, 43, sales manager: the confident climate skeptic |
| `2` | `personas/persona_2.json` | Chloe Bennett, 29, UX designer: the highly engaged climate advocate |
| `3` | `personas/persona_3.json` | Rachel Morgan, 47, accountant: the concerned but powerless pragmatist |

Results go to `Ethan/` for persona 1 and `output_N/` for the others, unless you pass `--folder`.


---

## Step 2: prepare the interiew of a persona

The questions are a JSON list. The ids must be `Q1`, `Q2`… because the requirements get ids like `Q1-A1-FR1`, and `analyse_rag` reads them back with that pattern.

```json
[
  {"id": "Q1", "topic": "attitude", "text": "When you hear \"climate change\", what comes to your mind?"},
  {"id": "Q2", "topic": "trust",    "text": "Which sources do you trust about the climate?"}
]
```

Save your file anywhere (the path is relative to `LLM/`) and give it to the interview with `--questions`:

```bash
python -m scripts.run_interview --persona 2 --questions questions/my_interview.json
```

- Without `--questions`, the interview uses `Ethan/questions/interview.json` (`QUESTIONS_FILE` in `scripts/options.py`).
- The questions file is saved in the `run` block of `interview.json`, so the requirements step finds the same questions by itself: no need to repeat `--questions` there.



---

## Step 3: Run the interview and generate the requirements

```bash
python -m scripts.run_interview --persona 2 --questions questions/my_interview.json
python -m scripts.generate_requirements --persona 2
```

| Command | Reads | Writes |
|---|---|---|
| `run_interview` | persona + questions | `output_2/answers/interview.json`, `output_2/log/interview.txt` |
| `generate_requirements` | the saved interview | `output_2/answers/requirements.json`, `output_2/log/requirements.txt` |

- Use the **same `--persona` and `--folder`** for both. If the interview is missing or belongs to another persona, `generate_requirements` stops and prints the command to run first.
- In the requirements step the model is not the persona: it plays an **analyst** (`ANALYST` in `pipeline/prompts.py`) that reads each answer and writes one or two lines starting with "The system shall…".

**Reading the results.** Each `answers/*.json` file has:
- a `run` block: model, temperature, seed, prompt version, date, persona, to know how it was made;
- `items`: one per answer or requirement (`id`, `source`, `text`, `prompt`), plus fields for your review: `status` (`to_review`, `kept`, `edited`, `rejected`), `edited_text`, `note`.

The `log/*.txt` files keep the full prompts and raw model outputs: look there when a result is strange.

**What to change, and where:**

| You want to change | Edit |
|---|---|
| How the persona is asked to answer (length, tone…) | `interview_prompt` in `pipeline/prompts.py` |
| The goal of the game given to the analyst | `GAME_GOAL` in `pipeline/prompts.py` |
| The analyst's rules, the requirement format | `ANALYST` and `requirements_prompt` in `pipeline/prompts.py` |
| Creativity (temperature) or answer length | `PersonaInterview` (0.8, 600 tokens) and `RequirementWriter` (0.3, 400 tokens) in `pipeline/Interview.py` |
| Several answers per question | `answers_per_question` in `PersonaInterview` |
| The model | `--model Qwen/Qwen3-4B` |

When you change a prompt, increase `PROMPT_VERSION` in `pipeline/prompts.py`: it is saved in the `run` block, so you can tell old results from new ones.

---

## Step 4: Write a dialogue with the persona

A dialogue is a **tree**: the player says a line, the persona answers, then the player can reply in up to 3 ways, one branch each:

| Stance | Meaning |
|---|---|
| 1 | agrees |
| 2 | disagrees, but respectfully |
| 3 | disagrees and is angry |

A branch has at most 5 turns, and each persona answer is at most 3 sentences.

### Change the scene

The default scene and shared conversation rules are in `core/interaction.py`. For a scene-specific character, put `dialogue_context.json` in that dialogue's output folder. It temporarily overrides the selected persona's role and scene while retaining its climate profile; the numbered persona file is not changed.

```python
SITUATION = "You are at the base camp of a mountain whose glacier has disappeared. You came here by helicopter."
```

| You want to change | Edit |
|---|---|
| Default dialogue scene | `SITUATION` in `core/interaction.py` |
| A scene-specific role and setting | `dialogue_context.json` in that dialogue's output folder |
| How the persona talks (stay in character, react to anger…) | `CHAT_RULES` in `core/interaction.py` |
| The stances | `STANCES` in `core/interaction.py` |
| Number of turns / sentences | `MAX_TURNS`, `MAX_SENTENCES` in `core/interaction.py` |
| Creativity of the persona | `TEMPERATURE` in `scripts/interact.py` (used by both interfaces) |

For the mayor, use persona 2 and the prepared context in `MAJOR/dialogo_sindaco/`. It keeps persona 2's climate profile but gives the character a mayor's role only for this dialogue.

### Option A: the interface (easiest and best for branching)

```bash
streamlit run scripts/streamlit_interaction.py
```

1. In the sidebar, choose the persona, the folder and the model (the dialogues so far used `Qwen/Qwen3-4B`).
2. Write the player's first line and click **Start**.
3. On each answer: **Reply** (choose a stance and write the player's line), **Regenerate** (new answer to the same line, only on the last answer of a branch) or **Delete branch**.

Everything is saved automatically in `<folder>/answers/conversation_tree.json`. **Starting a new tree replaces the one in that folder**: use another folder to keep both.

### Option B: the command line

```bash
python -m scripts.interact start "Seriously, you came up here by helicopter?" --persona 2
python -m scripts.interact add replies.json --persona 2
python -m scripts.interact show --persona 2
```

To start the mayor's dialogue without replacing the existing `MAJOR/answers/conversation_tree.json`, choose the prepared folder:

```bash
python -m scripts.interact start "I'm following the trail my grandfather walked years ago. He told me there used to be a glacier above the village. What has changed here?" --persona 2 --folder MAJOR/dialogo_sindaco
```

`replies.json` lists the player's replies; `parent` is the id of the node to answer (shown in brackets by `show`):

```json
[
  {"parent": "0", "stance": 1, "player": "Fair enough, it's faster."},
  {"parent": "0", "stance": 3, "player": "You're part of the problem!"}
]
```

---

## Step 5: Find the IPCC facts in your dialogue

1. When the tree is finished, **copy it to `<folder>/answers/final_conversation.json`** (that's the one you keep; you can clean it by hand), or pass any file with `--conversation`.
2. Run:

```bash
python -m scripts.analyse_rag --persona 2 --facts-only   # quick: only finds the facts, no LLM
python -m scripts.analyse_rag --persona 2                # + 2 to 3 ideas for the main fact
```

| Output | Content |
|---|---|
| `answers/rag_analysis.json` | The 3 closest IPCC statements for each line, and the 5 that come back most often |
| `answers/fact_integration.json` | Ideas to bring the main fact into the game, each linked to requirement ids |

The ideas step needs `answers/requirements.json` from step 3 in the same folder.
Options: `--facts-per-line` (3), `--top` (5), `--conversation <file>`.

**Using another report.** The facts come from `facts/ipcc_ar6_syr_spm.json`, built once from `../data/raw/IPCC_AR6_SYR_SPM.pdf` with `python -m scripts.build_fact_base`. To use another PDF, change `pdf_file` and `output_file` at the bottom of `scripts/build_fact_base.py`, then `FACT_FILE` in `scripts/options.py`.


## Folder layout

```
LLM/
├── scripts/      commands you run (python -m scripts.<name>)
├── pipeline/     prompts, interview / requirement / integration writers
├── core/         model loading and generation, dialogue rules, fact search (RAG)
├── personas/     one JSON per persona
├── facts/        IPCC statements extracted from the report
├── Ethan/        
└── output_*/     results of other personas and models
```
