"""Interview a persona and save its answers.
  python -m scripts.run_interview --persona 1"""
import torch

from core.LLM import AnswerStore, LLMGeneration, LLMLoader, PersonaLoader
from pipeline.Interview import PersonaInterview, QuestionLoader, RecordStore, run_info
from scripts.options import DEFAULT_MODEL, QUESTIONS_FILE, add_questions_option, argument_parser, output_folder
import logging

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s | %(levelname)s | %(message)s",
    datefmt="%H:%M:%S"
)


def run_interview(model_name=DEFAULT_MODEL, persona_number=1, folder=None, seed=42, questions_file=None):
    questions_file = questions_file or QUESTIONS_FILE
    logging.info(f"Running interview for persona {persona_number} using model {model_name} with seed {seed}")
    logging.info(f"Loading questions from {questions_file}")
    folder = output_folder(persona_number, folder)
    logging.info(f"Output folder set to {folder}")
    questions = QuestionLoader().load(questions_file)
    persona = PersonaLoader().load(persona_number)
    torch.manual_seed(seed)
    (folder / "log").mkdir(parents=True, exist_ok=True)

    model = LLMLoader().load(model_name)
    generation = LLMGeneration(model, persona, AnswerStore(folder / "log/interview.txt"))
    interview = PersonaInterview(generation)
    answers = interview.run(questions)

    info = {**run_info(generation, interview.temperature, seed), "persona": persona_number, "questions": str(questions_file)}
    destination = folder / "answers/interview.json"
    RecordStore().save(answers, destination, info)
    print(f"{len(answers)} interview answers saved in {destination}")
    return answers


if __name__ == "__main__":
    parser = add_questions_option(argument_parser(__doc__))
    args = parser.parse_args()
    try:
        run_interview(**vars(args))
    except (FileNotFoundError, ValueError) as error:
        parser.exit(1, f"{error}\n")
