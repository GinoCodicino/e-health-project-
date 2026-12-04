using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

/// <summary>
/// Turns a conversation tree written by the LLM (LLM/scripts/interact.py) into dialogue lines.
/// JSON: {"run": {...}, "tree": {"id", "stance", "player", "persona", "children": [...]}}.
/// The root is the player's first line and the NPC's answer; each child is an answer the player can pick,
/// followed by the NPC's reply and the child's own children.
/// The button shows the child's "label" (a short description of the answer, added by hand in the Unity copy),
/// or the player's line itself when there is none.
/// </summary>
public static class ConversationTree
{
    const string PlayerName = "You";

    // stance -> how much it convinces the NPC; answers are listed in this order (keys 1, 2, 3)
    static readonly (string stance, int convince)[] Stances =
    {
        ("agree", 1),
        ("respectful_disagreement", 2),
        ("angry_disagreement", 0),
    };

    public static DialogueLine[] Lines(string json)
    {
        JObject root = (JObject)JObject.Parse(json)["tree"];
        return new[]
        {
            new DialogueLine { speaker = PlayerName, text = (string)root["player"] },
            new DialogueLine { text = (string)root["persona"], choices = Choices(root) },
        };
    }

    private static DialogueChoice[] Choices(JObject node)
    {
        var children = node["children"] as JArray;
        if (children == null || children.Count == 0) return null;
        return children.Cast<JObject>()
            .OrderBy(child => StanceIndex((string)child["stance"]))
            .Select(Choice)
            .ToArray();
    }

    private static DialogueChoice Choice(JObject node)
    {
        int stance = StanceIndex((string)node["stance"]);
        string playerLine = (string)node["player"];
        return new DialogueChoice
        {
            label = (string)node["label"] ?? playerLine,
            playerLine = playerLine,
            reaction = (string)node["persona"],
            convince = stance < Stances.Length ? Stances[stance].convince : 0,
            next = Choices(node),
        };
    }

    private static int StanceIndex(string stance)
    {
        for (int i = 0; i < Stances.Length; i++)
            if (Stances[i].stance == stance) return i;
        return Stances.Length;
    }
}
