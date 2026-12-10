"""Build the fact base of the RAG from the PDF of the IPCC report. No model is needed.
  python -m scripts.build_fact_base"""
import argparse

from config import FACT_FILE, PDF_FILE
from core.RAG import FactBase


def build_fact_base(pdf_file=PDF_FILE, output_file=FACT_FILE):
    fact_base = FactBase.from_pdf(pdf_file)
    fact_base.save(output_file)
    return fact_base


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--pdf", default=PDF_FILE, help=f"Report to read (default: {PDF_FILE})")
    parser.add_argument("--output", default=FACT_FILE, help=f"Fact base to write (default: {FACT_FILE})")
    args = parser.parse_args()
    fact_base = build_fact_base(args.pdf, args.output)
    print(f"{len(fact_base.statements)} statements saved in {args.output}")
