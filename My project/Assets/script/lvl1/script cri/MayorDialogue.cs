using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MayorDialogue : MonoBehaviour
{
    public TextAsset treeFile;
    public GameObject panel;
    public TMP_Text mayorText;
    public Button[] choiceButtons;

    JObject root;
    CursorLockMode previousLock;
    bool previousVisible;

    void Awake()
    {
        root = (JObject)JObject.Parse(treeFile.text)["tree"];
        panel.SetActive(false);
    }

    public void StartDialogue()
    {
        if (panel.activeSelf) return;

        previousLock = Cursor.lockState;
        previousVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        panel.SetActive(true);
        mayorText.text = "";
        HideButtons();
        SetButton(0, (string)root["player"], () => ShowReply(root));
    }

    void ShowReply(JObject node)
    {
        mayorText.text = (string)node["persona"];
        HideButtons();

        JArray children = (JArray)node["children"];
        if (children.Count == 0)
        {
            SetButton(0, "Goodbye", EndDialogue);
            return;
        }

        for (int i = 0; i < children.Count && i < choiceButtons.Length; i++)
        {
            JObject child = (JObject)children[i];
            string label = (string)child["label"] ?? (string)child["player"];
            SetButton(i, label, () => ShowReply(child));
        }
    }

    void HideButtons()
    {
        foreach (Button b in choiceButtons)
        {
            b.onClick.RemoveAllListeners();
            b.gameObject.SetActive(false);
        }
    }

    void SetButton(int i, string label, UnityAction action)
    {
        choiceButtons[i].gameObject.SetActive(true);
        choiceButtons[i].GetComponentInChildren<TMP_Text>().text = label;
        choiceButtons[i].onClick.AddListener(action);
    }

    void EndDialogue()
    {
        panel.SetActive(false);
        Cursor.lockState = previousLock;
        Cursor.visible = previousVisible;
    }

}