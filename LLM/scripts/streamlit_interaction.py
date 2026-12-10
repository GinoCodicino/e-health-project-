"""Streamlit interface to build a conversation tree with a persona (same tree as scripts.interact).
  streamlit run scripts/streamlit_interaction.py      (from the LLM folder)"""
import json
import sys
from pathlib import Path

import streamlit as st

# streamlit only puts scripts/ in the path, the imports start from the LLM folder
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from config import check_not_protected
from core.LLM import AnswerStore, LLMGeneration, LLMLoader, PersonaLoader
from core.interaction import (
    DIALOGUE_CONTEXT_FILE,
    MAX_TURNS,
    STANCES,
    add_reply,
    branch_history,
    find_node,
    interact,
    load_dialogue_persona,
)
from scripts.interact import TEMPERATURE, TREE_FILE
from scripts.options import DEFAULT_MODEL, output_folder

STANCE_LABELS = {1: "1 - agrees", 2: "2 - disagrees, respectful", 3: "3 - disagrees, angry"}
STANCE_NUMBERS = {name: number for number, name in STANCES.items()}


@st.cache_resource(show_spinner="Loading the model...")
def load_model(model_name):
    # streamlit reruns the whole script at each click: the model is only loaded once
    return LLMLoader().load(model_name)


def load_generation(model_name, persona_number, folder):
    (folder / "log").mkdir(parents=True, exist_ok=True)
    persona = load_dialogue_persona(PersonaLoader().load(persona_number), folder)
    return LLMGeneration(load_model(model_name), persona, AnswerStore(folder / "log/interaction.txt"))


def load_tree(tree_file):
    if not tree_file.exists():
        return None, None
    with open(tree_file) as f:
        saved = json.load(f)
    return saved["run"], saved["tree"]


def save_tree(tree_file, run, tree):
    tree_file.parent.mkdir(parents=True, exist_ok=True)
    with open(tree_file, "w") as f:
        json.dump({"run": run, "tree": tree}, f, indent=2, ensure_ascii=False)


def parent_id(node_id):
    return node_id.rsplit(".", 1)[0]


def regenerate(generation, tree, node):
    """New answer of the persona to the same player line, with the same history."""
    history = branch_history(tree, parent_id(node["id"])) if node["id"] != "0" else None
    node["persona"] = interact(generation, node["player"], temperature=TEMPERATURE, history=history)


def delete(tree, node):
    parent = find_node(tree, parent_id(node["id"]))
    parent["children"] = [child for child in parent["children"] if child["id"] != node["id"]]


def render_node(node, tree, run, tree_file, get_generation):
    stance = f" · {STANCE_LABELS[STANCE_NUMBERS[node['stance']]]}" if node["stance"] else ""
    with st.container(border=True):
        st.caption(f"[{node['id']}]{stance}")
        st.markdown(f"**Player:** {node['player']}")
        st.markdown(f"**Persona:** {node['persona']}")

        used = {child["stance"] for child in node["children"]}
        free = [number for number, name in STANCES.items() if name not in used]
        columns = st.columns(3)

        if free and len(node["id"].split(".")) < MAX_TURNS:
            with columns[0].popover("Reply"):
                with st.form(f"reply_{node['id']}", clear_on_submit=True):
                    stance_number = st.radio("Stance", free, format_func=STANCE_LABELS.get, key=f"stance_{node['id']}")
                    player_text = st.text_area("Player", key=f"player_{node['id']}")
                    if st.form_submit_button("Send") and player_text.strip():
                        with st.spinner("The persona answers..."):
                            add_reply(get_generation(), tree, node["id"], stance_number, player_text.strip(),
                                      temperature=TEMPERATURE)
                        save_tree(tree_file, run, tree)
                        st.rerun()

        # the children were generated after this answer: only a leaf can be regenerated
        if not node["children"] and columns[1].button("Regenerate", key=f"regenerate_{node['id']}"):
            with st.spinner("The persona answers..."):
                regenerate(get_generation(), tree, node)
            save_tree(tree_file, run, tree)
            st.rerun()

        if node["id"] != "0" and columns[2].button("Delete branch", key=f"delete_{node['id']}"):
            delete(tree, node)
            save_tree(tree_file, run, tree)
            st.rerun()

        for child in node["children"]:
            render_node(child, tree, run, tree_file, get_generation)


st.set_page_config(page_title="Conversation tree", layout="wide")
st.title("Conversation tree")

with st.sidebar:
    personas = sorted(int(file.stem.split("_")[1]) for file in Path("personas").glob("persona_*.json"))
    persona_number = st.selectbox("Persona", personas)
    folder = Path(st.text_input("Folder", str(output_folder(persona_number))))
    model_name = st.text_input("Model (new tree)", DEFAULT_MODEL)

try:
    check_not_protected(folder)
except ValueError as error:
    st.error(str(error))
    st.stop()

tree_file = folder / TREE_FILE
run, tree = load_tree(tree_file)

with st.sidebar:
    st.divider()
    if tree:
        st.caption(f"{tree_file} · model {run['model']} · persona {run['persona']}")
    with st.form("start"):
        first_line = st.text_area("First line of a new tree")
        if tree:
            st.warning("Starting a new tree replaces the one in this folder.")
        if st.form_submit_button("Start") and first_line.strip():
            run = {"model": model_name, "persona": persona_number}
            context_file = folder / DIALOGUE_CONTEXT_FILE
            if context_file.exists():
                run["dialogue_context"] = str(context_file)
            with st.spinner("The persona answers..."):
                answer = interact(load_generation(model_name, persona_number, folder), first_line.strip(),
                                  temperature=TEMPERATURE)
            tree = {"id": "0", "stance": None, "player": first_line.strip(), "persona": answer, "children": []}
            save_tree(tree_file, run, tree)
            st.rerun()

if tree:
    render_node(tree, tree, run, tree_file, lambda: load_generation(run["model"], run["persona"], folder))
else:
    st.info(f"No tree in {tree_file}: write the first line in the sidebar.")
