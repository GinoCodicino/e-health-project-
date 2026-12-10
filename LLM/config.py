"""Settings of the project: models, generation parameters, files and folders."""
from pathlib import Path

# Models (Hugging Face)
DEFAULT_MODEL = "Qwen/Qwen3-1.7B"
LARGE_MODEL = "Qwen/Qwen3-4B"

# Generation
TOP_P = 0.95  # top_p and top_k: default values of Qwen3
TOP_K = 20
SEED = 42

INTERVIEW_TEMPERATURE = 0.8
INTERVIEW_MAX_TOKENS = 600
REQUIREMENTS_TEMPERATURE = 0.3
REQUIREMENTS_MAX_TOKENS = 400
INTEGRATION_TEMPERATURE = 0.3
INTEGRATION_MAX_TOKENS = 600
DIALOGUE_TEMPERATURE = 1
DIALOGUE_MAX_TOKENS = 128

# RAG
BM25_K1 = 1.5
BM25_B = 0.75
FACTS_PER_LINE = 3
TOP_FACTS = 5

# Files and folders, from the LLM folder
PDF_FILE = "data/IPCC_AR6_SYR_SPM.pdf"
FACT_FILE = "facts/ipcc_ar6_syr_spm.json"
QUESTIONS_FILE = "selected_trial/Ethan/questions/interview.json"
OUTPUT_FOLDER = "output"
PROTECTED_FOLDERS = ("selected_trial", "other_trials")


def check_not_protected(folder):
    folder = Path(folder).resolve()
    for name in PROTECTED_FOLDERS:
        protected = (Path(__file__).parent / name).resolve()
        if folder == protected or protected in folder.parents:
            raise ValueError(f"{name}/ holds the results we kept, nothing is written there. Choose another --folder.")
