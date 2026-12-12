using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// UI e dialoghi di Peter.
public partial class ForestQuest
{
    void OpenUI()
    {
        if (uiRoot == null)
        {
            canvas = MushroomUI.Canvas("ForestQuest_UI");
            uiRoot = canvas.gameObject;
            uiRoot.SetActive(false);
        }
        if (!uiRoot.activeSelf)
        {
            oldCursorLock = Cursor.lockState; oldCursorVisible = Cursor.visible;
            player.SetUiMode(this, true);
            uiRoot.SetActive(true);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
    }
    void ClearPage(bool fullScreen)
    {
        OpenUI();
        world = null; view = null; dragging = false;
        bushOpen = false;
        if (typing != null) StopCoroutine(typing);
        typing = null; isTyping = false;
        if (page != null) { page.SetActive(false); Destroy(page); }
        Image panel = MushroomUI.Image("Page", canvas, new Color(0.025f, 0.065f, 0.04f, fullScreen ? 1f : dialogueOpacity));
        page = panel.gameObject;
        if (fullScreen) MushroomUI.Place(panel.rectTransform, 0, 0, 1200, 680);
        else
        {
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(.5f, 0);
            panel.rectTransform.pivot = new Vector2(.5f, 0);
            panel.rectTransform.anchoredPosition = new Vector2(0, 20);
            panel.rectTransform.sizeDelta = new Vector2(1200, 300);
        }
    }
    TMP_Text Label(string text, float x, float y, float w, float h, float size = 24)
    {
        TMP_Text t = MushroomUI.Text("Text", page.transform, text, size, Color.white);
        // x indica il bordo SINISTRO del testo, rispetto al centro del pannello.
        // Con pivot centrale il testo iniziava mezza larghezza troppo a sinistra.
        t.rectTransform.pivot = new Vector2(0f, 0.5f);
        MushroomUI.Place(t.rectTransform, x, y, w, h);
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Truncate;
        return t;
    }
    Button Choice(string text, float x, float y, float width, Action action)
    {
        TMP_Text caption;
        Button b = MushroomUI.Button("Choice", page.transform, text, new Color(.20f, .35f, .23f), out caption);
        caption.color = Color.white; caption.fontSize = 20;
        MushroomUI.Place((RectTransform)b.transform, x, y, width, 46);
        b.onClick.AddListener(() => { if (!isTyping) action(); });
        return b;
    }
    public void OpenDialogue(playercontroller who)
    {
        if (who != null) player = who;
        if (player == null || IsOpen) return;
        int pieces = Mathf.Clamp(piecesToFind, 1, 6);
        switch (CurrentStage)
        {
            case Stage.Introduction:
                if (introHeard)
                    Speak(new[] { "You came back! The last mushrooms are still out there, hidden where the soil keeps a little moisture." }, QuestOffer);
                else Greeting();
                break;
            case Stage.FindMushrooms:
                Speak(new[] { "The last mushrooms are hiding where the ground is still a little damp. Ready to look for them?" }, SearchOffer); break;
            case Stage.ReportMushrooms:
                Speak(new[] { "You found them! Your grandfather had sharp eyes too.",
                    "Thank you. But I need your help with one more thing... my roof.",
                    "You: Your roof? What happened?",
                    "Last week a terrible storm hit the mountain. The wind tore off part of the roof and carried the wooden beams away.",
                    "Storms like that used to be rare up here. Now they come every year, and they are stronger than before.",
                    "The beams landed among the bushes in front of the house, on the other side of the path.",
                    "If I don't fix the roof before the next heavy rain, the water will pour straight into my house.",
                    "Follow the marker. When you get close, the right bush trembles and sparkles. Press E to push the branches aside.",
                    "Please bring back all " + pieces + " beams, so we can repair the roof together." },
                    () => { CurrentStage = Stage.FindRoofPieces; SetupBushes(); CloseDialogue(); }); break;
            case Stage.FindRoofPieces:
                Speak(new[] { "Beams found: " + piecesFound + " of " + pieces + ".",
                    "Look for the bushes that tremble and sparkle, in front of the house on the other side of the path." }, CloseDialogue); break;
            case Stage.RepairRoof:
                Speak(new[] { "You found all the beams! Bring them to the front of the house.",
                    "Press E there and we will put the roof back together." }, CloseDialogue); break;
            default:
                Speak(new[] { "Thank you for your help. Keep following your grandfather's path!" }, CloseDialogue); break;
        }
    }
    // Un unico discorso: Peter riconosce il nipote, racconta dei funghi e della siccità, poi chiede aiuto.
    // Le righe che iniziano con "You:" sono dette dal nipote: Level02DialogueStyle mostra il suo nome e toglie il prefisso.
    void Greeting()
    {
        Speak(new[] {
            "Good morning! Not many people walk up this trail anymore...",
            "Wait a moment, let me look at you. You have the same eyes as an old friend of mine.",
            "You: I'm his grandson. I'm following the path my grandfather walked when he was young.",
            "I knew it! My name is Peter. Your grandfather and I picked mushrooms together in these woods for years.",
            "Every autumn we came home with baskets so full we could hardly carry them.",
            "You: Really? I haven't seen a single mushroom on my way up.",
            "That's the problem. Now I search all day and find almost nothing.",
            "The summers have become longer and drier. The drought has baked the ground until it is as hard as stone.",
            "When the heavy rains finally come, the water can't soak into the soil. It just sits in puddles or runs down the slope.",
            "So the ground underneath stays dry. Without water there are no nutrients, and without nutrients the mushrooms can't grow.",
            "You: So there are no mushrooms left at all?",
            "A few still grow, hidden in the spots where the soil keeps a little moisture. But my eyes are not as good as they used to be..."
        }, () => { introHeard = true; QuestOffer(); });
    }
    Button nextButton, closeButton;
    void QuestOffer()
    {
        ClearPage(false);
        Label(speakerName, -550, 116, 1000, 30, 22);
        Label("Will you help me find them, like your grandfather used to?", -550, 35, 1100, 80);
        Choice("Yes, I will help!", -285, -100, 530, () => { CurrentStage = Stage.FindMushrooms; BeginMushroomGame(); });
        Choice("I will come back later.", 285, -100, 530, CloseDialogue);
    }
    void SearchOffer()
    {
        ClearPage(false);
        Label(speakerName, -550, 116, 1000, 30, 22);
        Label("Ready to continue your search?", -550, 35, 1100, 80);
        Choice("Find mushrooms", -285, -100, 530, BeginMushroomGame);
        Choice("Later", 285, -100, 530, CloseDialogue);
    }
    void Speak(string[] text, Action done)
    {
        ClearPage(false);
        if (vistaPeter) vistaPeter.Apri(player);
        lines = text; lineIndex = 0; afterLines = done;
        Label(speakerName, -550, 116, 1000, 30, 22);
        speech = Label("", -550, 30, 1100, 110, 25);
        nextButton = Choice("Next / Show all", 270, -103, 520, Next);
        // Questo pulsante deve funzionare anche durante l'effetto di scrittura.
        nextButton.onClick.RemoveAllListeners(); nextButton.onClick.AddListener(Next);
        closeButton = Choice("Close", -390, -103, 300, CloseDialogue);
        TypeLine();
    }
    void TypeLine()
    {
        // Il testo resta con "You:": è Level02DialogueStyle che lo riconosce, cambia il nome e toglie il prefisso.
        // Se lo togliessimo qui, lo stile non capirebbe più chi parla e rimetterebbe "Peter".
        speech.text = lines[lineIndex];
        speech.maxVisibleCharacters = 0;
        speech.ForceMeshUpdate();
        typing = StartCoroutine(TypeText(speech.textInfo.characterCount));
    }
    IEnumerator TypeText(int length)
    {
        isTyping = true;
        for (int i = 0; i <= length; i++)
        {
            speech.maxVisibleCharacters = i;
            if (typingSpeed > 0) yield return new WaitForSecondsRealtime(typingSpeed);
        }
        isTyping = false; typing = null;
    }
    public void ShowAll()
    {
        if (typing != null) StopCoroutine(typing);
        typing = null; isTyping = false;
        if (speech != null) speech.maxVisibleCharacters = int.MaxValue;
    }
    void Next()
    {
        if (isTyping) { ShowAll(); return; }
        if (++lineIndex < lines.Length) TypeLine(); else afterLines?.Invoke();
    }
    public void CloseDialogue()
    {
        if (vistaPeter != null) vistaPeter.Chiudi();
        bushOpen = false;
        if (typing != null) StopCoroutine(typing);
        typing = null; isTyping = false;
        replaying = false;
        if (!IsOpen) return;
        uiRoot.SetActive(false);
        if (player != null) player.SetUiMode(this, false);
        Cursor.lockState = oldCursorLock; Cursor.visible = oldCursorVisible;
    }
}
