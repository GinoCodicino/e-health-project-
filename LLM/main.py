from transformers import set_seed
from LLM import AnswerStore, LLMGeneration, LLMLoader, PersonaLoader


def generate_LLM_response_from_input(model_name, persona_number, input_text,
                                     max_new_tokens=200, temperature=0.7, seed=42):
    set_seed(seed)  # resetta random, numpy e torch (CPU e GPU)
    llm = LLMLoader().load(model_name)
    persona = PersonaLoader().load(persona_number)
    store = AnswerStore.for_run(model_name, persona_number)
    generation = LLMGeneration(llm, persona, store)
    return generation.generate(input_text, max_new_tokens=max_new_tokens, temperature=temperature)

if __name__ == "__main__":
    model_name = "Qwen/Qwen3-0.6B"
    persona_number = 3
    input_text = "You are a PC in a game about climate change and you are Noah, a fisherman that the player meets near a bridge. The aim of this game is to raise awareness about climate change and help the player to challenge skepticism (the player is already aware of climate change, his aim is to climb the mountain). You talk to the player who wants to climb a mountain which changed a lot since his grandpa climbed it. The bridge has a deep personal value for you: sixty years ago, when you were a child, the player's grandpa taught you how to fish right from that bridge. The last flood tore away some of the planks and now crossing it is dangerous. You want to explain to the player how climate change is affecting the woods, the river and the animals who live there, using the damaged bridge as an example but you are highly descuraged about can do something for contrast climate changeing. What can be an interaction between you and him? Give also the answers it can give."
    answer = generate_LLM_response_from_input(model_name, persona_number, input_text, max_new_tokens=1200, temperature=0.7)
    print(answer)


#"You are a PC in a game about climate change and you are the major of the village that is found at the start of the game. The aim of this game is to raise awareness about climate change and help the player to challenge skepticism (the player is already aware of climate change, his aim is to climb the mountain). You talk to the player who wants to climb a mountain which changed a lot since his grandpa climbed it. The village, and in particolare the village people, are now suffering from the effects of climate change and you want to explain to the player this. What can be an interaction between you and him? Give also the answers it can give."
#"You are a PC in a game about climate change and you are Noah, a fisherman that the player meets near a bridge. The aim of this game is to raise awareness about climate change and help the player to challenge skepticism (the player is already aware of climate change, his aim is to climb the mountain). You talk to the player who wants to climb a mountain which changed a lot since his grandpa climbed it. The bridge has a deep personal value for you: sixty years ago, when you were a child, the player's grandpa taught you how to fish right from that bridge. The last flood tore away some of the planks and now crossing it is dangerous. You want to explain to the player how climate change is affecting the woods, the river and the animals who live there, using the damaged bridge as an example but you are highly descuraged about can do something for contrast climate changeing. What can be an interaction between you and him? Give also the answers it can give.
