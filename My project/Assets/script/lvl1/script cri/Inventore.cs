using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class Inventore : MonoBehaviour
{
    [Header("Riferimenti")]
    public playercontroller player;
    public RaccoltaLegnetti minigioco;
    public InventoreAnimation inventoreAnimation;
    public GameObject rifugioFinale;   // catasta 3D nascosta all'inizio (facoltativa)

    [Header("Interazione")]
    public string nome = "The inventor";
    public KeyCode interactKey = KeyCode.E;
    public float interactDistance = 3f;

    [Header("Dialoghi")]
    [TextArea(2, 4)]
    public string[] dialogoIniziale = new string[]
    {
        "Hey, you! Do you have two free hands? Perfect, I need a hand.",
        "They call me the inventor of the forest, but as a child I was just someone who spent his afternoons here counting species: squirrels, woodpeckers, dormice... every week I discovered a new one.",
        "Then the trees started drying out or disappearing because of the heat and logging. And the animals moved higher, farther away.",
        "So I invented the branch shaker: it makes dry branches fall, the ones the trees no longer need. I use them to build small shelters: wood piles that provide shade and a den.",
        "You collect the sticks with the basket. Watch out for pinecones, though: they are hard and not useful. With twelve sticks, the shelter will stand."
    };

    [TextArea(2, 4)]
    public string[] dialogoPromemoria = new string[]
    {
        "Move the basket with the arrow keys, collect the sticks and leave the pinecones alone. Twelve and the shelter is ready."
    };

    [TextArea(2, 4)]
    public string[] dialogoFinale = new string[]
    {
        "Twelve sticks! Look, the shelter is standing.",
        "Down here they will find shade during the hot hours and a den for winter: hedgehogs, dormice, maybe a few birds.",
        "One shelter is not enough to save a forest, but every wood pile is a place where wildlife can return.",
        "You know, you remind me of someone: a hiker with a huge backpack whom I met as a child. He told me never to stop looking. He was right."
    };

    [TextArea(2, 4)]
    public string[] dialogoPostMissione = new string[]
    {
        "Thank you again. Now I will look for more branches: shelters do not build themselves."
    };

    [Header("Eventi")]
    public UnityEvent onMissioneIniziata;
    public UnityEvent onMissioneCompletata;

    enum Stato { NonIniziata, InCorso, Completata }
    Stato stato = Stato.NonIniziata;

    string[] righeAttuali;
    int indice;
    bool parlando;
    int frameAperturaDialogo = -1;
    bool saltoRichiesto;
    System.Action allaFine;
    playerinputcontroller inputController;

    void Start()
    {
        if (inventoreAnimation == null)
            inventoreAnimation = GetComponent<InventoreAnimation>();

        if (rifugioFinale != null) rifugioFinale.SetActive(false);
        if (minigioco != null) minigioco.onVittoria.AddListener(AlMinigiocoVinto);

        if (player == null && Camera.main != null)
            player = Camera.main.GetComponentInParent<playercontroller>();

        if (player != null)
            inputController = player.GetComponent<playerinputcontroller>();
    }

    void AlMinigiocoVinto()
    {
        if (rifugioFinale != null) rifugioFinale.SetActive(true);

        Dialogo(dialogoFinale, () =>
        {
            stato = Stato.Completata;
            if (onMissioneCompletata != null) onMissioneCompletata.Invoke();
        });
    }

    void Update()
    {
        if (player == null) return;
        if (minigioco != null && minigioco.InCorso) return;

        if (parlando)
        {
            // Se non c'è lo script InventoreAnimation, ruota manualmente verso il player
            if (inventoreAnimation == null)
            {
                Vector3 dir = player.transform.position - transform.position;
                dir.y = 0;
                if (dir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 4f);
            }

            // La E che apre il dialogo non deve anche saltarlo.
            if (Time.frameCount == frameAperturaDialogo) return;

            bool salta = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            bool spazio = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
            bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            bool interazione = inputController != null && inputController.ConsumeInteractRequest();

            // Evita che SPACE lasci una richiesta di salto fisico al giocatore.
            if (inputController != null) inputController.ConsumeJumpRequest();

            if (salta)
            {
                // Completa il dialogo dopo gli Update degli altri oggetti.
                saltoRichiesto = true;
            }
            else if (spazio || click || interazione)
            {
                Avanti();
            }
            return;
        }

        if (player.canMove && InRange() && InterazionePremuta()) Interagisci();
    }

    void LateUpdate()
    {
        if (!saltoRichiesto) return;
        saltoRichiesto = false;
        if (!parlando || righeAttuali == null || righeAttuali.Length == 0) return;

        // Usa la stessa chiusura dell'ultima battuta: mantiene missioni,
        // animazioni, minigiochi e notifiche/eventi già esistenti.
        indice = righeAttuali.Length - 1;
        Avanti();
    }

    bool InterazionePremuta()
    {
        bool actionPressed = inputController != null && inputController.ConsumeInteractRequest();
        bool keyboardPressed = Keyboard.current != null &&
                               Keyboard.current.eKey.wasPressedThisFrame;
        return actionPressed || keyboardPressed;
    }

    void Interagisci()
    {
        switch (stato)
        {
            case Stato.NonIniziata:
                Dialogo(dialogoIniziale, () =>
                {
                    stato = Stato.InCorso;
                    if (onMissioneIniziata != null) onMissioneIniziata.Invoke();
                    if (minigioco != null) minigioco.Avvia();
                });
                break;

            case Stato.InCorso:
                Dialogo(dialogoPromemoria, () => { if (minigioco != null) minigioco.Avvia(); });
                break;

            case Stato.Completata:
                Dialogo(dialogoPostMissione, null);
                break;
        }
    }

    void Dialogo(string[] righe, System.Action fine)
    {
        if (righe == null || righe.Length == 0) return;
        righeAttuali = righe;
        indice = 0;
        allaFine = fine;
        parlando = true;
        frameAperturaDialogo = Time.frameCount;
        saltoRichiesto = false;
        player.canMove = false;
        AggiornaAnimazioneRiga();
    }

    void Avanti()
    {
        indice++;
        if (indice >= righeAttuali.Length)
        {
            parlando = false;
            if (inventoreAnimation != null) inventoreAnimation.ResumeWorking();
            player.canMove = true;
            System.Action fine = allaFine;
            allaFine = null;
            fine?.Invoke();
        }
        else
        {
            AggiornaAnimazioneRiga();
        }
    }

    void AggiornaAnimazioneRiga()
    {
        if (inventoreAnimation == null) return;

        if (righeAttuali[indice].Contains("basket"))
        {
            inventoreAnimation.PointAtBasket();
        }
        else
        {
            inventoreAnimation.StartTalking();
        }
    }

    bool InRange()
    {
        Camera cam = Camera.main;
        if (cam == null) return false;

        Vector3 verso = (transform.position + Vector3.up * 0.8f) - cam.transform.position;
        if (verso.magnitude > interactDistance) return false;
        return Vector3.Dot(cam.transform.forward, verso.normalized) > 0.5f;
    }

    void OnGUI()
    {
        if (player == null) return;
        if (minigioco != null && minigioco.InCorso) return;

        if (parlando)
        {
            float w = Screen.width * 0.7f, h = 140f;
            float x = (Screen.width - w) / 2f, y = Screen.height - h - 40f;
            GUI.Box(new Rect(x, y, w, h), "");

            GUIStyle n = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            n.normal.textColor = new Color(1f, 0.85f, 0.4f);
            GUI.Label(new Rect(x + 20, y + 10, w - 40, 30), nome, n);

            GUIStyle t = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
            t.normal.textColor = Color.white;
            GUI.Label(new Rect(x + 20, y + 45, w - 40, h - 70), righeAttuali[indice], t);

            GUIStyle hint = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.LowerRight };
            hint.normal.textColor = new Color(1, 1, 1, 0.6f);
            GUI.Label(new Rect(x, y, w - 15, h - 8), "[SPACE / Click] Continue    |    [E] Skip dialogue", hint);
        }
        else if (player.canMove && InRange())
        {
            GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            s.normal.textColor = Color.white;
            GUI.Label(new Rect(0, Screen.height * 0.75f, Screen.width, 40),
                      "[" + interactKey + "] Talk to " + nome, s);
        }

        if (parlando) return;

        if (stato == Stato.InCorso)
        {
            GUI.Box(new Rect(20, 20, 420, 58), "OBJECTIVE: Help the inventor collect the sticks");
        }
    }
}