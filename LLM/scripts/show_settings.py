"""Show the model, its parameters and the prompts used for a task, without loading the model.
  python -m scripts.show_settings interview --persona 1"""
import config
from core.LLM import LLMGeneration, PersonaLoader
from core.interaction import chat_instructions, load_dialogue_persona
from pipeline.prompts import ANALYST, NO_THINK, interview_prompt, requirements_prompt
from scripts.options import argument_parser, output_folder


def show_settings(task, model_name, persona_number=1, folder=None, seed=config.SEED):
    persona = PersonaLoader().load(persona_number)
    if task == "interview":
        temperature, max_tokens = config.INTERVIEW_TEMPERATURE, config.INTERVIEW_MAX_TOKENS
        system_prompt = persona.system_prompt()
        example = interview_prompt("<a question of the interview>") + NO_THINK
    elif task == "requirements":
        temperature, max_tokens = config.REQUIREMENTS_TEMPERATURE, config.REQUIREMENTS_MAX_TOKENS
        system_prompt = ANALYST.system_prompt()
        player = f"{persona.data['name']} ({persona.data.get('archetype', 'target player')})"
        example = requirements_prompt("<a question>", "<the answer of the persona>", player) + NO_THINK
    else:
        temperature, max_tokens = config.DIALOGUE_TEMPERATURE, config.DIALOGUE_MAX_TOKENS
        persona = load_dialogue_persona(persona, output_folder(persona_number, folder, read_only=True))
        system_prompt = persona.system_prompt() + chat_instructions(LLMGeneration(llm=None, persona=persona))
        example = "<the line of the player>"

    print(f"Model:          {model_name}")
    print(f"Temperature:    {temperature}")
    print(f"top_p / top_k:  {config.TOP_P} / {config.TOP_K}")
    print(f"Max new tokens: {max_tokens}")
    print(f"Seed:           {seed}")
    print(f"\n--- System prompt ---\n{system_prompt.strip()}")
    print(f"\n--- Prompt ---\n{example}\n")


if __name__ == "__main__":
    parser = argument_parser(__doc__)
    parser.add_argument("task", choices=["interview", "requirements", "dialogue"])
    args = parser.parse_args()
    try:
        show_settings(**vars(args))
    except (FileNotFoundError, ValueError) as error:
        parser.exit(1, f"{error}\n")
