"""Print the texts saved in an answers/*.json file (interview, requirements or ideas).
  python -m scripts.show_answers selected_trial/Ethan/answers/interview.json"""
import argparse

from pipeline.Interview import RecordStore

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("file")
    args = parser.parse_args()
    _, records = RecordStore().load(args.file)
    for record in records:
        print(f"[{record.id}] {record.text}\n")
