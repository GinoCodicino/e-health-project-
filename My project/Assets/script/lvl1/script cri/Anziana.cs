using UnityEngine;
using UnityEngine.InputSystem;

public class Anziana : MonoBehaviour
{
    public playercontroller player;
    public PuntoTorrente punto;
    public OldLadyAnimation oldLadyAnimation;
    public string nome = "The cabin lady";
    public KeyCode interactKey = KeyCode.E;
    public float interactDistance = 3f;
    [SerializeField] float orientamentoModello = 180f;

    [TextArea(2, 4)]
    public string[] dialogoIniziale = new string[]
    {
        "Good morning, boy. You are not from around here, are you?",
        "See that stream down there? When I was young, it was a real river, wide and noisy. It came down from the glacier and never ran dry.",
        "Now the glacier has retreated uphill, and almost no water reaches us. I do not even have enough to cook.",
        "If you can fill this bucket for me, I will be grateful. But be careful on the rocks: they are slippery, and the water is scarce and muddy."
    };

    [TextArea(2, 4)]
    public string[] dialogoPromemoria = new string[]
    {
        "The stream is down there. Go down slowly and do not collect mud: it is not safe to drink."
    };

    [TextArea(2, 4)]
    public string[] dialogoFinale = new string[]
    {
        "Clean water... I have not seen water like this in a long time.",
        "Thank you, boy. Once, all you had to do was reach out a hand to drink as much as you wanted."
    };

    string[] righeAttuali;
    int indice;
    bool parlando;
    int frameAperturaDialogo = -1;
    bool saltoRichiesto;
    bool haParlato;
    System.Action allaFine;
    playerinputcontroller inputController;

    void Start()
    {
        if (oldLadyAnimation == null)
            oldLadyAnimation = GetComponent<OldLadyAnimation>();

        if (player == null && Camera.main != null)
            player = Camera.main.GetComponentInParent<playercontroller>();

        if (player != null)
            inputController = player.GetComponent<playerinputcontroller>();

        if (punto == null)
            punto = FindAnyObjectByType<PuntoTorrente>();
    }

    void Update()
    {
        if (player == null) return;

        if (parlando)
        {
            if (oldLadyAnimation == null)
            {
                Vector3 dir = player.transform.position - transform.position;
                dir.y = 0;
                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion rotazioneVersoPlayer =
                        Quaternion.LookRotation(dir) *
                        Quaternion.Euler(0f, orientamentoModello, 0f);

                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        rotazioneVersoPlayer,
                        Time.deltaTime * 4f);
                }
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

        if (player.canMove && InRange() && InterazionePremuta()) Inizia();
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

    void Inizia()
    {
        if (punto != null && punto.completato)
            Dialogo(dialogoFinale, null);
        else if (!haParlato)
            Dialogo(dialogoIniziale, () => { haParlato = true; if (punto != null) punto.abilitato = true; });
        else
            Dialogo(dialogoPromemoria, null);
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
            if (oldLadyAnimation != null) oldLadyAnimation.StopTalking();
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
        if (oldLadyAnimation == null) return;

        string frase = righeAttuali[indice];
        if (frase.Contains("stream down there") || frase.Contains("The stream is down there"))
        {
            oldLadyAnimation.PointAtRiver();
        }
        else
        {
            oldLadyAnimation.StartTalking();
        }
    }

    bool InRange()
    {
        Camera cam = Camera.main;
        if (cam == null) return false;

        Vector3 toNpc = (transform.position + Vector3.up * 0.8f) - cam.transform.position;
        if (toNpc.magnitude > interactDistance) return false;
        return Vector3.Dot(cam.transform.forward, toNpc.normalized) > 0.5f;
    }

    void OnGUI()
    {
        if (player == null) return;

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

        if (haParlato && punto != null && !punto.completato)
        {
            GUI.Box(new Rect(20, 20, 420, 58), "OBJECTIVE: Collect water from the stream");
        }
    }
}