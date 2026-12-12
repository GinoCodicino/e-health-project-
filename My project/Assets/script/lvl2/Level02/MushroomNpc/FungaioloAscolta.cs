using UnityEngine;

// Il fungaiolo resta FERMO. Se il giocatore è nel raggio si gira verso di lui e ascolta (annuisce, si sporge, respira).
// Quando PARLA gesticola: le mani ripetono a ciclo 3 pose lente, mai più larghe della posa di riposo.
// Mettilo sulla radice dell'NPC (NPC_funghi).
public class FungaioloAscolta : MonoBehaviour
{
    [SerializeField] private InquadraturaDialogo vistaDialogo;

    [Header("Giocatore")]
    [Tooltip("Se vuoto lo cerca da solo (Tag 'Player' o il playercontroller della camera)")] public Transform player;
    [Tooltip("Entro questa distanza si gira e ascolta")] public float raggio = 4f;

    [Header("Rotazione verso il giocatore")]
    public float velocitaRotazione = 4f;
    [Tooltip("Correzione se il modello guarda di lato o indietro (es. 90, -90, 180)")] public float orientamentoModello = 0f;
    [Tooltip("Compensa la rotazione del rig rispetto alla radice SOLO mentre Peter guarda il giocatore. Non modifica Vista_Peter.")]
    public bool correggiAsseRigInEsplorazione = true;
    [Tooltip("Correzione manuale residua, in gradi, solo fuori dai dialoghi.")] public float correzioneEsplorazione = 0f;
    [Tooltip("Quando te ne vai torna a guardare dove guardava all'inizio")] public bool tornaAllaRotazioneIniziale = true;

    [Header("Testa")]
    public float angoloAnnuire = 9f;
    [Tooltip("Ogni quanti secondi annuisce (min-max, scelto a caso)")] public Vector2 pausaTraAnnuiti = new Vector2(1.5f, 4f);
    [Tooltip("Asse locale della testa per annuire. Se si muove storta prova (0,0,1) o (-1,0,0)")] public Vector3 asseAnnuire = new Vector3(1, 0, 0);
    public float angoloInclinazione = 7f;
    [Tooltip("Asse locale della testa per inclinarla di lato. Se sbaglia prova (1,0,0)")] public Vector3 asseInclinazione = new Vector3(0, 0, 1);

    [Header("Corpo")]
    [Tooltip("Quanto si sporge in avanti verso di te mentre ascolta")] public float angoloSporgersi = 5f;
    [Tooltip("Asse locale del busto per sporgersi in avanti. Se va all'indietro metti (-1,0,0)")] public Vector3 asseSporgersi = new Vector3(1, 0, 0);
    public float angoloRespiro = 1.5f;
    [Tooltip("Spostamento lento del peso da un piede all'altro")] public float angoloOndeggiamentoPeso = 2f;
    [Tooltip("Asse locale del busto per lo spostamento di peso laterale")] public Vector3 asseOndeggiamento = new Vector3(0, 0, 1);
    [Tooltip("Piccolo movimento delle braccia col respiro (0 = ferme)")] public float angoloBraccia = 2f;
    public Vector3 asseBraccia = new Vector3(1, 0, 0);

    [Header("Gesti mentre parla")]
    [Tooltip("Gesticola per tutto il dialogo. Se il dialogo chiama Parla() / SmettiDiParlare() decide lui quando.")] public bool gesticolaInDialogo = true;
    [Tooltip("Spuntalo in Play Mode per provare i gesti senza aprire il dialogo")] public bool provaGesti = false;
    [Tooltip("Ampiezza dei gesti (0 = fermo, 1 = normale)")][Range(0f, 1.5f)] public float intensitaGesti = 1f;
    [Tooltip("Secondi per ogni posa del ciclo")] public float durataPosa = 2f;
    [Tooltip("Velocità con cui le mani vanno da una posa all'altra (più basso = più lento)")] public float velocitaGesti = 2f;
    [Tooltip("Se una mano è più vicina di così al centro (1 = mani a riposo) deve stare davanti al corpo")] public float larghezzaCorpo = 0.5f;
    [Tooltip("Quanto le mani stanno davanti al corpo quando sono al centro. Alzalo se entrano nel gilet")] public float profonditaCorpo = 0.45f;

    [Header("Ossa (trovate in automatico se vuote)")]
    public Transform testa;
    public Transform busto;
    public Transform braccioSx, braccioDx;
    [Tooltip("Se vuote cerca Hand_L / Hand_R; se non le trova sposta direttamente le braccia")] public Transform manoSx, manoDx;

    // Pose del ciclo. x = distanza della mano dal centro (1 = come a riposo, MAI di più),
    // y = quanto sta in alto, z = quanto sta in avanti. In proporzione alla distanza mano-centro a riposo.
    static readonly Vector3[] Pose = {
        new Vector3(0.55f, 0.08f, 0.25f),   // mani verso il centro, vicine al petto
        new Vector3(0.90f, 0.10f, 0.25f),   // tornano verso l'esterno (non oltre il riposo)
        new Vector3(0.60f, 0.15f, 0.45f),   // a metà, un po' alzate verso chi ascolta
    };

    public bool StaAscoltando { get; private set; }
    public bool StaParlando { get; private set; }

    Quaternion _rotIniziale, _testaRest, _bustoRest, _bracSxRest, _bracDxRest;
    Vector3 _bracSxPos, _bracDxPos, _manoSxPos, _manoDxPos;
    Camera _cameraGiocatore;
    Transform _bersaglio;
    float _disallineamentoRig;
    float _blend, _blendParla;             // 0..1: quanto ascolta / quanto gesticola
    float _prossimoAnnuire, _inizioAnnuire = -10f;
    const float DurataAnnuire = 0.7f;
    float _orologio, _dt;                  // tempo delle animazioni: va avanti anche se il dialogo ferma il tempo
    int _posa = -1;                        // così la prima posa è "mani verso il centro"
    float _prossimaPosa, _parlaFinoA, _semiLarghezza = 0.3f, _latoDx = 1f;
    Vector3 _posaSx = Vector3.right, _posaDx = Vector3.right;   // (1,0,0) = mani a riposo
    bool _comandato, _eraInDialogo;

    /// Dal dialogo (facoltativo): Parla() / Parla(secondi) a inizio battuta di Peter, SmettiDiParlare() alla fine.
    public void Parla(float secondi = -1f) { _comandato = true; _parlaFinoA = secondi < 0f ? float.MaxValue : _orologio + secondi; }
    public void SmettiDiParlare() { _comandato = true; _parlaFinoA = 0f; }

    void Awake()
    {
        // Nella scena di Peter ci sono due componenti sulle stesse ossa: disattiva il duplicato senza camera.
        if (vistaDialogo == null && testa != null)
            foreach (var altro in GetComponentsInParent<FungaioloAscolta>(true))
                if (altro != this && altro.isActiveAndEnabled && altro.vistaDialogo != null && altro.testa == testa)
                { enabled = false; return; }
        _rotIniziale = transform.rotation;
        testa = testa ? testa : TrovaOsso("Head");
        busto = busto ? busto : TrovaOsso("Spine00");
        braccioSx = braccioSx ? braccioSx : TrovaOsso("Arm_L");
        braccioDx = braccioDx ? braccioDx : TrovaOsso("Arm_R");
        manoSx = manoSx ? manoSx : TrovaOsso("Hand_L", false);
        manoDx = manoDx ? manoDx : TrovaOsso("Hand_R", false);
        if (testa) _testaRest = testa.localRotation;
        if (busto) _bustoRest = busto.localRotation;
        if (braccioSx) { _bracSxRest = braccioSx.localRotation; _bracSxPos = braccioSx.localPosition; }
        if (braccioDx) { _bracDxRest = braccioDx.localRotation; _bracDxPos = braccioDx.localPosition; }
        if (manoSx) _manoSxPos = manoSx.localPosition;
        if (manoDx) _manoDxPos = manoDx.localPosition;
        // Un componente Animation vuoto sovrascrive le ossa e dà l'avviso "Default clip could not be found"
        var legacy = GetComponent<Animation>();
        if (legacy != null && legacy.clip == null) legacy.enabled = false;
        _prossimoAnnuire = Random.Range(pausaTraAnnuiti.x, pausaTraAnnuiti.y);
    }

    void Start()
    {
        if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) player = p.transform; }
        if (player == null && Camera.main != null)
        { var pc = Camera.main.GetComponentInParent<playercontroller>(); if (pc != null) player = pc.transform; }
        if (player == null) Debug.LogWarning("[FungaioloAscolta] Giocatore non trovato: trascinalo nel campo 'Player'.", this);
        else _cameraGiocatore = player.GetComponentInChildren<Camera>(true);
        // Il Main_Rig è ruotato rispetto al GameObject: i due piedi indicano l'asse laterale effettivo.
        Transform piedeSx = TrovaOsso("Foot_L"), piedeDx = TrovaOsso("Foot_R");
        if (piedeSx && piedeDx)
        {
            Vector3 laterale = piedeDx.position - piedeSx.position; laterale.y = 0f;
            Vector3 avantiRadice = transform.forward; avantiRadice.y = 0f;
            if (laterale.sqrMagnitude > .0001f && avantiRadice.sqrMagnitude > .0001f)
            {
                Vector3 avantiRig = Vector3.Cross(laterale.normalized, Vector3.up);
                if (Vector3.Dot(avantiRig, avantiRadice) < 0f) avantiRig = -avantiRig;
                _disallineamentoRig = Vector3.SignedAngle(avantiRadice, avantiRig, Vector3.up);
            }
        }
        // Distanza di una mano dal centro a riposo: i gesti sono in proporzione a questa
        Vector3 d = PuntoMano(braccioDx, manoDx) - PuntoMano(braccioSx, manoSx); d.y = 0f;
        if ((braccioSx || manoSx) && (braccioDx || manoDx) && d.magnitude > 0.1f) _semiLarghezza = d.magnitude * 0.5f;
        Debug.Log($"[FungaioloAscolta] Gesti: SX {Nome(braccioSx)} / {Nome(manoSx)}  DX {Nome(braccioDx)} / {Nome(manoDx)}" +
                  $"  - mani a {_semiLarghezza:0.00} m dal centro", this);
    }

    void Update()
    {
        bool inDialogo = vistaDialogo != null && vistaDialogo.Attiva;
        _dt = inDialogo ? Time.unscaledDeltaTime : Time.deltaTime;
        _orologio += _dt;
        AggiornaGesti(inDialogo);
        if (player == null && !inDialogo) { _bersaglio = null; return; }
        // Il raggio continua ad essere misurato dal personaggio giocabile.
        Vector3 distanzaPlayer = player ? player.position - transform.position : Vector3.zero; distanzaPlayer.y = 0f;
        StaAscoltando = inDialogo || (player != null && distanzaPlayer.magnitude <= raggio);
        // In prima persona è più preciso guardare l'occhio (camera) che la radice del player.
        Transform bersaglio = inDialogo ? vistaDialogo.transform : player;
        if (!inDialogo && _cameraGiocatore && _cameraGiocatore.isActiveAndEnabled)
        {
            var pc = player.GetComponent<playercontroller>();
            if (pc == null || !pc.IsGameplayBlocked) bersaglio = _cameraGiocatore.transform;
        }
        _bersaglio = StaAscoltando ? bersaglio : null;
        // Si gira (resta fermo dov'è, ruota solo su Y)
        Vector3 versoPlayer = bersaglio.position - transform.position; versoPlayer.y = 0f;
        Quaternion target = _rotIniziale;
        if (StaAscoltando && versoPlayer.sqrMagnitude > 0.01f)
        {
            float yaw = orientamentoModello;
            if (!inDialogo) yaw += (correggiAsseRigInEsplorazione ? -_disallineamentoRig : 0f) + correzioneEsplorazione;
            target = Quaternion.LookRotation(versoPlayer.normalized) * Quaternion.Euler(0f, yaw, 0f);
        }
        if (inDialogo && versoPlayer.sqrMagnitude > 0.01f)
            transform.rotation = target;
        else if (StaAscoltando || tornaAllaRotazioneIniziale)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, target,
                1f - Mathf.Exp(-Mathf.Max(0f, velocitaRotazione) * Time.deltaTime));
            if (Quaternion.Angle(transform.rotation, target) < .6f) transform.rotation = target;
        }
        // Entra/esce piano dalla posa di ascolto
        _blend = Mathf.MoveTowards(_blend, StaAscoltando ? 1f : 0f, _dt * 2f);
        // Programma il prossimo "sì, sì" con la testa (solo quando ascolta, non mentre parla)
        if (StaAscoltando && !StaParlando && _orologio >= _prossimoAnnuire)
        {
            _inizioAnnuire = _orologio;
            _prossimoAnnuire = _orologio + DurataAnnuire + Random.Range(pausaTraAnnuiti.x, pausaTraAnnuiti.y);
        }
    }

    /// Decide se sta parlando e porta piano le mani verso la posa del ciclo.
    void AggiornaGesti(bool inDialogo)
    {
        if (_eraInDialogo && !inDialogo) _parlaFinoA = 0f;      // a fine dialogo smette
        _eraInDialogo = inDialogo;
        StaParlando = provaGesti || (_comandato ? _orologio < _parlaFinoA : gesticolaInDialogo && inDialogo);
        _blendParla = Mathf.MoveTowards(_blendParla, StaParlando ? 1f : 0f, _dt * 1.5f);
        if (StaParlando && _orologio >= _prossimaPosa)          // pose a ciclo: 0 → 1 → 2 → 0 ...
        {
            _posa = (_posa + 1) % Pose.Length;
            _prossimaPosa = _orologio + Mathf.Max(0.3f, durataPosa);
        }
        Vector3 target = StaParlando ? Pose[_posa] : Vector3.right;
        float s = 1f - Mathf.Exp(-Mathf.Max(0f, velocitaGesti) * _dt);
        _posaDx = Vector3.Lerp(_posaDx, target, s);
        _posaSx = Vector3.Lerp(_posaSx, target, s * 0.8f);    // la sinistra segue un po' in ritardo
    }

    // LateUpdate: applicato dopo eventuali Animator, così il movimento si vede
    void LateUpdate()
    {
        // ForestQuest può aprire il dialogo in Update dopo questo componente: riallinea qui,
        // prima di InquadraturaDialogo (execution order 500), così anche il primo frame è frontale.
        bool inDialogo = vistaDialogo != null && vistaDialogo.Attiva;
        Vector3 versoCamera = inDialogo ? vistaDialogo.transform.position - transform.position : Vector3.zero;
        versoCamera.y = 0f;
        if (versoCamera.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(versoCamera.normalized) * Quaternion.Euler(0f, orientamentoModello, 0f);
        float t = _orologio;
        float respiro = Mathf.Sin(t * 1.6f);   // sempre presente, anche quando non ascolta
        // ---- Busto: respira, si sporge verso di te, sposta il peso ----
        if (busto)
            busto.localRotation = _bustoRest
                * Quaternion.AngleAxis(angoloSporgersi * _blend + respiro * angoloRespiro, Asse(asseSporgersi, Vector3.right))
                * Quaternion.AngleAxis(Mathf.Sin(t * 0.45f) * angoloOndeggiamentoPeso * _blend, Asse(asseOndeggiamento, Vector3.forward));
        // ---- Testa: annuisce a scatti brevi + inclinazione curiosa; mentre parla accompagna le parole ----
        if (testa)
        {
            float fase = (t - _inizioAnnuire) / DurataAnnuire;     // due piccoli "sì" che si smorzano
            float annuire = fase >= 0f && fase <= 1f ? Mathf.Sin(fase * Mathf.PI * 4f) * (1f - fase) * angoloAnnuire : 0f;
            annuire += Mathf.Sin(t * 0.9f) * 1.2f;                // leggero movimento continuo
            float incl = (Mathf.PerlinNoise(t * 0.25f, 3.7f) - 0.3f) * 2f * angoloInclinazione;
            float accento = Mathf.Sin(t * 2.2f) * 1.5f * _blendParla;
            testa.localRotation = _testaRest
                * Quaternion.AngleAxis(annuire * _blend + accento, Asse(asseAnnuire, Vector3.right))
                * Quaternion.AngleAxis(incl * _blend, Asse(asseInclinazione, Vector3.forward));
        }
        // ---- Braccia: posa di riposo col respiro ----
        Vector3 aB = Asse(asseBraccia, Vector3.right);
        float respB = respiro * angoloBraccia * (1f - _blendParla);
        if (braccioSx) { braccioSx.localPosition = _bracSxPos; braccioSx.localRotation = _bracSxRest * Quaternion.AngleAxis(respB, aB); }
        if (braccioDx) { braccioDx.localPosition = _bracDxPos; braccioDx.localRotation = _bracDxRest * Quaternion.AngleAxis(-respB, aB); }
        if (manoSx) manoSx.localPosition = _manoSxPos;
        if (manoDx) manoDx.localPosition = _manoDxPos;
        // ---- ...e sopra, i gesti: le mani si spostano, mai più larghe del riposo ----
        float k = _blendParla * intensitaGesti;
        if (k <= 0.001f) return;
        Vector3 avanti = DirezioneAvanti(inDialogo);
        Vector3 destra = Vector3.Cross(Vector3.up, avanti);
        float lato = Vector3.Dot(PuntoMano(braccioDx, manoDx) - PuntoMano(braccioSx, manoSx), destra);
        if (Mathf.Abs(lato) > 0.0001f) _latoDx = Mathf.Sign(lato);   // i nomi L/R possono essere invertiti
        float onda = Mathf.Sin(t * 1.3f) * 0.04f;                    // piccolo su e giù mentre parla
        Gesticola(braccioDx, manoDx, _posaDx, _latoDx, avanti, destra, k, onda);
        Gesticola(braccioSx, manoSx, _posaSx, -_latoDx, avanti, destra, k, -onda);
    }

    /// Sposta una mano verso la posa. lato = +1 per la mano a destra del personaggio, -1 per quella a sinistra.
    void Gesticola(Transform braccio, Transform mano, Vector3 posa, float lato, Vector3 avanti, Vector3 destra, float k, float onda)
    {
        // se la mano è figlia del braccio si sposta il braccio (che la porta con sé), altrimenti la mano
        Transform osso = (mano && !(braccio && mano.IsChildOf(braccio))) ? mano : braccio;
        if (!osso) return;
        float x = Mathf.Clamp(1f + (posa.x - 1f) * k, 0.2f, 1f);   // mai più larga della posa di riposo
        float y = (posa.y + onda) * k;
        // vicino al centro la mano deve stare davanti al corpo, non dentro
        float z = Mathf.Max(posa.z * k, profonditaCorpo * Mathf.InverseLerp(larghezzaCorpo + 0.1f, larghezzaCorpo, x));
        osso.position += (destra * (lato * (x - 1f)) + avanti * z + Vector3.up * y) * _semiLarghezza;
    }

    /// Verso cui guarda il personaggio: chi lo ascolta (camera del dialogo o giocatore), altrimenti il suo davanti.
    Vector3 DirezioneAvanti(bool inDialogo)
    {
        Vector3 v = inDialogo ? vistaDialogo.transform.position - transform.position
                  : _bersaglio ? _bersaglio.position - transform.position
                  : transform.rotation * Quaternion.Euler(0f, -orientamentoModello, 0f) * Vector3.forward;
        v.y = 0f;
        return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward;
    }

    /// Posizione della mano: l'osso mano, oppure la punta del braccio.
    static Vector3 PuntoMano(Transform braccio, Transform mano)
    {
        Transform t = mano ? mano : braccio;
        while (!mano && t && t.childCount > 0) t = t.GetChild(0);
        return t ? t.position : Vector3.zero;
    }

    static Vector3 Asse(Vector3 a, Vector3 fallback) => a.sqrMagnitude > 0.0001f ? a.normalized : fallback;
    static string Nome(Transform t) => t ? t.name : "(non trovato)";

    /// Prende l'osso usato davvero dalla mesh (NPC_funghi ha due Main_Rig annidati).
    Transform TrovaOsso(string nome, bool avvisa = true)
    {
        foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            foreach (var b in smr.bones)
                if (b != null && b.name == nome) return b;
        Transform best = null; int bestDepth = -1;
        foreach (Transform t in GetComponentsInChildren<Transform>(true))   // altrimenti il più profondo con quel nome
        {
            int d = 0; for (var p = t; p != null; p = p.parent) d++;
            if (t.name == nome && d > bestDepth) { bestDepth = d; best = t; }
        }
        if (best == null && avvisa) Debug.LogWarning($"[FungaioloAscolta] Osso '{nome}' non trovato: assegnalo nell'Inspector.", this);
        return best;
    }

    void OnDrawGizmosSelected() { Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.8f); Gizmos.DrawWireSphere(transform.position, raggio); }
}