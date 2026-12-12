using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Una sola macchina a stati decide quali azioni sono consentite.
// Lo stato dura per la sessione corrente: non viene salvato su disco.
public partial class ForestQuest : MonoBehaviour
{
    public enum Stage { Introduction, FindMushrooms, ReportMushrooms, FindRoofPieces, RepairRoof, RoofRepaired }

    [Header("Collegamenti")]
    public playercontroller player;
    [Tooltip("Centro dell'area dove si nascondono i pezzi di tetto: davanti alla casa, dal lato opposto del path. Si crea con Tools > Level 02 > Create roof search area and repair point.")]
    public Transform roofSearchArea;
    [Tooltip("Punto davanti alla casa dove si ripara il tetto (si trova da solo se esiste Quest_RedHouse_...).")]
    public Transform housePoint;
    // Campi della vecchia missione dell'acqua: non più usati, restano nascosti solo per non rompere altri script.
    [HideInInspector] public Transform riverPoint;
    [HideInInspector] public Transform gardenPoint;
    [Header("Personalizzazione")]
    public string speakerName = "Peter";
    public InquadraturaDialogo vistaPeter;
    public float interactionDistance = 3f;
    [Range(0f, 0.1f)] public float typingSpeed = 0.025f;
    [Range(0.2f, 0.95f)] public float dialogueOpacity = 0.72f;
    [Range(3, 8)] public int minimumMushrooms = 3;
    [Range(3, 8)] public int maximumMushrooms = 5;
    public Sprite forestBackground;
    [Header("Trova i funghi - scena")]
    [Tooltip("Sprite del fungo da trovare (opzionale). Se vuoto usa il fungo generato da codice. Lo sfondo si imposta in Forest Background.")]
    public Sprite mushroomSprite;
    [Tooltip("Sprite di alberi, cespugli, sassi, case... sparsi a caso nella scena. Se vuoto usa foglie e sassi generati da codice.")]
    public Sprite[] clutterSprites;
    [Tooltip("Quante volte la scena è più grande del riquadro (si sposta col mouse e si ingrandisce con la rotellina).")]
    [Range(1f, 3f)] public float sceneScale = 2f;
    [Header("Trova i funghi - difficoltà")]
    [Tooltip("Dimensione media dei funghi in pixel (più piccoli = più difficile).")]
    [Range(30f, 110f)] public float mushroomSize = 62f;
    [Tooltip("0 = colori vivaci, 1 = colori spenti e simili alle foglie.")]
    [Range(0f, 1f)] public float camouflage = 0.55f;
    [Tooltip("Foglie e sassi extra sparsi sopra lo sfondo (se lo sfondo è già molto ricco ne bastano pochi).")]
    [Range(0, 600)] public int decorations = 120;
    [Tooltip("Una foglia o un sasso copre in parte ogni fungo.")]
    public bool coverMushrooms = true;
    [Header("Pezzi di tetto")]
    [Tooltip("Quanti pezzi di tetto sono nascosti.")]
    [Range(1, 6)] public int piecesToFind = 3;
    [Tooltip("Raggio dell'area di ricerca intorno a Roof Search Area (in metri).")]
    [Range(3f, 20f)] public float searchRadius = 8f;
    [Tooltip("Quanti cespugli vengono creati nell'area (3 nascondono un pezzo, gli altri sono vuoti).")]
    [Range(5, 20)] public int bushCount = 10;
    [Tooltip("Opzionale: cespugli già presenti nella scena. Se ne assegni almeno 4 usa quelli invece di crearne di nuovi.")]
    public Transform[] existingBushes;
    [Tooltip("A che distanza il cespuglio giusto trema e brilla.")]
    [Range(3f, 15f)] public float hintDistance = 7f;
    [Tooltip("Quante pressioni di Spazio servono per scostare i rami.")]
    [Range(4, 20)] public int pushesNeeded = 10;
    [Header("Segnale della missione")]
    public bool showMarker = true;
    public Color markerColor = new Color(1f, 0.72f, 0.2f);
    [Range(0.3f, 3f)] public float markerRadius = 1.5f;
    [Range(1f, 8f)] public float markerHeight = 4f;
    public Stage CurrentStage { get; private set; }
    // Premi disponibili soltanto dopo funghi E riparazione del tetto.

    public bool IsOpen { get { return uiRoot != null && uiRoot.activeSelf; } }
    public int FoundCount { get { return found; } }

    GameObject uiRoot, page;
    RectTransform canvas;
    TMP_Text speech, counter, hint, centerMsg;
    GameObject marker;
    LineRenderer markerRing, markerBeam;
    TextMeshPro markerLabel;
    Material markerMaterial;
    int piecesFound, activeBush = -1;
    bool bushOpen;
    float bushProgress, bushKick, bushLockUntil;
    RectTransform bushFill;
    string toast;
    float toastUntil;
    Coroutine typing;
    bool isTyping, oldCursorVisible;
    CursorLockMode oldCursorLock;
    int found, target, lineIndex;
    string[] lines;
    Action afterLines;
    // Il racconto iniziale si ascolta una volta sola: se il giocatore risponde "Later", al ritorno Peter va dritto alla domanda.
    bool introHeard;
    readonly HashSet<int> collected = new HashSet<int>();
    readonly List<Vector2> slots = new List<Vector2>();
    int roundSeed, misses;
    bool replaying;
    RectTransform view, world;
    float zoom = 1f, dragDist;
    bool dragging, dragMoved;
    Vector2 dragLast;

    protected virtual void Awake()
    {
        // Disattiva la vecchia raccolta e il quiz; non elimina asset condivisi.
        foreach (MonoBehaviour component in GetComponents<MonoBehaviour>())
            if (component != null && (component.GetType().Name == "FindMushroomsGame" || component.GetType().Name == "MushroomLearningQuest"))
                component.enabled = false;
        if (player == null) player = FindFirstObjectByType<playercontroller>();
        minimumMushrooms = Mathf.Clamp(minimumMushrooms, 3, 8);
        maximumMushrooms = Mathf.Clamp(maximumMushrooms, minimumMushrooms, 8);
        if (housePoint == null) housePoint = FindHousePoint();
        if (roofSearchArea == null) roofSearchArea = FallbackSearchArea();
    }

    protected virtual void Update()
    {
        UpdateMarker();
        UpdateBushes();
        UpdateMushroomView();
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || player == null) return;
        if (IsOpen)
        {
            if (keyboard.escapeKey.wasPressedThisFrame) { CloseDialogue(); return; }
            if (bushOpen && CurrentStage == Stage.FindRoofPieces && activeBush >= 0 &&
                activeBush < bushes.Count && MinigameDebugSettings.TryConsume(2, this))
            {
                // Complete the active bush challenge, then the remaining beams by
                // the same collection path. Still requires returning to the house.
                FinishBush();
                for (int i = 0; i < bushes.Count && CurrentStage == Stage.FindRoofPieces; i++)
                {
                    if (bushes[i].done || !bushes[i].hasPiece || bushes[i].t == null) continue;
                    activeBush = i;
                    FinishBush();
                }
                return;
            }
            if (!bushOpen && view != null && view.gameObject.activeInHierarchy &&
                target > 0 && found < target && MinigameDebugSettings.TryConsume(2, this))
            {
                for (int i = 0; i < target; i++) collected.Add(i);
                found = target;
                RefreshCounter();
                FinishSearch();
                CloseDialogue();
                return;
            }
            if (bushOpen) { UpdateBushGame(keyboard); return; }
            // Spazio completa la riga; non attiva anche un pulsante selezionato.
            if (isTyping && keyboard.spaceKey.wasPressedThisFrame) ShowAll();
            return;
        }
        Mouse mouse = Mouse.current;
        bool eKey = keyboard.eKey.wasPressedThisFrame;
        bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
        // E o clic vicino a un cespuglio: scosta i rami.
        if (CurrentStage == Stage.FindRoofPieces && (eKey || click) && Time.unscaledTime >= bushLockUntil)
        {
            int bush = NearestBush();
            if (bush >= 0) { OpenBush(bush); return; }
        }
        if (!eKey) return;
        if (CurrentStage == Stage.RepairRoof && Near(housePoint))
        {
            CurrentStage = Stage.RoofRepaired;
            DiarioProgressi.Completa(DiarioProgressi.Tetto);    // ← AGGIUNGI QUESTA
            Speak(new[] {
                "There we go! The roof is whole again, and the rain will stay outside where it belongs.",
                "You: It looks as good as new.",
                "Thank you, my boy. Your grandfather would be proud of you.",
                "Go on, keep following his path. There is still a lot to see up the mountain."
            }, CloseDialogue);
        }
        else if (Near(transform)) OpenDialogue(player);
    }

    bool Near(Transform point) { return point != null && Vector3.Distance(player.transform.position, point.position) <= interactionDistance; }
    protected virtual void OnDisable()
    {
        CloseDialogue();
        if (marker != null) marker.SetActive(false);
    }
    protected virtual void OnDestroy()
    {
        ClearBushes();
        if (uiRoot != null) Destroy(uiRoot);
        if (marker != null) Destroy(marker);
        if (markerMaterial != null) Destroy(markerMaterial);
        foreach (Material m in runtimeMaterials) if (m != null) Destroy(m);
    }
}
