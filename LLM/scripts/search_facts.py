"""Find the IPCC facts closest to a sentence. No model is needed.
  python -m scripts.search_facts "The glacier has disappeared"
  python -m scripts.search_facts --file sentences.txt      (one sentence per line)"""
import argparse

from config import FACT_FILE, FACTS_PER_LINE
from core.RAG import FactBase, Retriever


def search_facts(sentences, fact_file=FACT_FILE, count=FACTS_PER_LINE):
    retriever = Retriever(FactBase.load(fact_file).statements)
    for sentence in sentences:
        print(f'\n"{sentence}"')
        found = retriever.search(sentence, count=count)
        if not found:
            print("  No fact found: no word in common with the report.")
        for statement, score in found:
            print(f"  [{statement.id}] page {statement.page}, score {score:.1f}: {statement.text[:200]}...")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("sentence", nargs="*", help="The sentence to look for")
    parser.add_argument("--file", help="Text file with one sentence per line")
    parser.add_argument("--facts", default=FACT_FILE, help=f"Fact base (default: {FACT_FILE})")
    args = parser.parse_args()

    sentences = [" ".join(args.sentence)] if args.sentence else []
    if args.file:
        with open(args.file, encoding="utf-8") as f:
            sentences += [line.strip() for line in f if line.strip()]
    if not sentences:
        parser.error("give a sentence or a --file")
    search_facts(sentences, args.facts)
