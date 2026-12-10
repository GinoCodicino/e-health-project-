# Demo

Run every command from the `LLM/` folder. Results go to `demo/output/` and `demo/mayor/`.

## Setup (Python 3.10+)

```bash
python -m venv venv
source venv/bin/activate        # Windows: venv\Scripts\activate
pip install -r requirements.txt
```

## Without a model

**1. Build the IPCC facts from the PDF.** Expected: 101 statements.

```bash
python -m scripts.build_fact_base --output demo/output/facts.json
```

**2. RAG: find the facts closest to a sentence.** Expected: A.2.3, B.7.2 and B.4.2.

```bash
python -m scripts.search_facts "The glacier has disappeared"
```

## With the model

The first command downloads Qwen3-1.7B (a few GB). Answers can vary from one computer to another.

**3. Interview Ethan, the climate skeptic.** Expected: 2 answers.

```bash
python -m scripts.run_interview --persona 1 --questions demo/inputs/questions.json --folder demo/output/ethan
python -m scripts.show_answers demo/output/ethan/answers/interview.json
```

**4. Turn the interview (step 3) into requirements.** Expected: sentences starting with "The system shall".

```bash
python -m scripts.generate_requirements --persona 1 --folder demo/output/ethan
python -m scripts.show_answers demo/output/ethan/answers/requirements.json
```

**5. Talk with the mayor.** Expected: one answer, then two branches, where the player agrees `[0.1]` or disagrees politely `[0.2]`.

```bash
python -m scripts.interact start "My grandfather told me there used to be a glacier above the village. What has changed here?" --persona 2 --folder demo/mayor
python -m scripts.interact add demo/inputs/replies.json --persona 2 --folder demo/mayor
```

Ethan's dialogue in the game was written with the bigger Qwen3-4B: with 1.7B, he forgets that he is a skeptic.

## Model, parameters and system prompt

```bash
python -m scripts.show_settings dialogue --persona 2 --folder demo/mayor
```

Replace `dialogue` with `interview` or `requirements` to see the other tasks.
