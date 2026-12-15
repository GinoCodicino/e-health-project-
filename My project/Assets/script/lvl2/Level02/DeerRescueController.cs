using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Level02.BridgeMission;

namespace Level02.DeerRescue
{
    // Esegue le nuove interazioni prima dei vecchi NPC; SetUiMode impedisce aperture doppie.
    [DefaultExecutionOrder(-150)]
    public sealed class DeerRescueController : MonoBehaviour
    {
        [Header("Missioni precedenti")]
        public playercontroller player;
        public ForestQuest mushroomQuest;
        public BridgeQuestController bridgeQuest;
        public BridgeCondition bridgeCondition;
        [Header("Punti del terzo gioco")]
        public Transform encounterPoint;
        public Transform ranger;

        [Header("Fine del livello")]
        public Transform endPoint;


        [Header("Test")]
        [Tooltip("Salta ponte e missioni precedenti: Mia si avvicina subito all'avvio, con rete e kit già dati.")]
        public bool testStartFromMiaEncounter;

        public Transform deerPoint;
        public DeerRescueView deerView;

        [Header("Incontro con Mia")]
        [Min(1f)] public float dialogueDistance = 1.9f;
        [Tooltip("Correzione Y se il modello importato guarda di lato.")]
        public float miaModelYaw;
        // MIA_BRIDGE_ROUTE_V1
        [Header("Mia - percorso sul ponte")]
        [SerializeField] bool miaUseBridgeRoute = true;
        [Tooltip("Sponda lato Noah. Se vuoto, usa il punto di interazione del ponte.")]
        [SerializeField] Transform miaBridgeBankNoah;
        [Tooltip("Sponda lato cervo. Se vuoto, usa Encounter_POINT_AFTER_BRIDGE.")]
        [SerializeField] Transform miaBridgeBankDeer;
        [Tooltip("Distanza massima dall'asse del ponte per seguire la corsia centrale.")]
        [Min(.05f)][SerializeField] float miaBridgeLaneTolerance = .35f;
        [Tooltip("Larghezza a ciascun lato dell'asse entro cui attendere che il giocatore esca dal ponte per parlare.")]
        [Min(.25f)][SerializeField] float miaBridgeDialogueWidth = 2f;
        bool miaBridgeWarning;

        // MIA_RIVER_LIMIT_V1
        [Header("Mia - limite del fiume")]
        [Tooltip("Mia resta sul lato del cervo: non attraversa il ponte e non entra nel fiume.")]
        [SerializeField] bool miaStayBeforeRiver = true;
        [Tooltip("Punto massimo che Mia puo' raggiungere prima del fiume. Se vuoto usa 'Sponda lato cervo', poi Encounter Point.")]
        [SerializeField] Transform miaRiverLimitPoint;
        [Tooltip("Metri prima del punto limite in cui Mia aspetta, per lasciare libera l'uscita dal ponte. 0 = esattamente sul punto.")]
        [Min(0f)][SerializeField] float miaRiverStopBack = 1f;
        [Tooltip("All'inizio Mia va incontro al giocatore da qualsiasi distanza. Se poi il giocatore si allontana da lei oltre questa distanza, smette di seguirlo e si ferma.")]
        [Min(1f)][SerializeField] float miaChaseRadius = 4f;
        bool miaRiverWarning, miaRiverSideWarning;
        bool miaChaseStopped;
        float miaChaseClosest = float.PositiveInfinity;

        // MIA_SWIMMING_V1
        [Header("Mia - nuoto")]
        [SerializeField] bool miaCanSwim = true;
        [Tooltip("Facoltativo: Terrain della valle. Se vuoto, ricerca automatica.")]
        [SerializeField] Terrain miaWaterTerrain;
        [Tooltip("Facoltativo: Environment/Water. Se vuoto, ricerca automatica.")]
        [SerializeField] Transform miaWaterRoot;
        [Min(.05f)][SerializeField] float miaSwimMinDepth = .45f;
        [Min(.2f)][SerializeField] float miaSwimSpeed = 1.65f;
        [Tooltip("Altezza del riferimento della testa rispetto alla superficie.")]
        [Range(.05f, .8f)][SerializeField] float miaSwimHeadAboveWater = .24f;
        [Min(.3f)][SerializeField] float miaSwimVerticalSpeed = 3.5f;
        [Range(0f, .12f)][SerializeField] float miaSwimBob = .035f;
        [SerializeField] bool miaSwimming;
        MiaWaterTraversal miaWater;
        bool miaWaterWarned, miaSwimRecovering, miaDirectSwim;
        float miaWaterLevel, miaNextRouteProbe;
        int miaSwimFrame = -1;
        Vector3 miaRouteProbePosition, miaRouteProbeTarget;

        [Header("Camminata fino al cervo")]
        [Tooltip("Opzionale. Se vuoto, Mia segue le cinque parti del sentiero già presenti in scene2.")]
        public Transform[] escortWaypoints;
        [Min(1f)] public float followDistance = 2.1f;
        [Tooltip("Secondi di campo largo fra i due raccordi di camera.")]
        [Min(0f)] public float wideShotSeconds = 2f;

        [Header("Gioco delle funi davanti al cervo")]
        [Tooltip("OPZIONALE. Dove si mette il giocatore davanti al cervo. Se vuoto viene calcolato in automatico.")]
        public Transform playerStandPoint;
        [Tooltip("OPZIONALE. Dove si mette Mia davanti al cervo. Se vuoto viene calcolato in automatico.")]
        public Transform rangerStandPoint;
        [Tooltip("Distanza dal cervo (automatico).")]
        public float standDistance = 2.2f;
        [Tooltip("Distanza laterale tra giocatore e Mia (automatico).")]
        public float sideOffset = .9f;
        [Tooltip("Velocità con cui il giocatore viene portato davanti al cervo.")]
        public float gatherPlayerSpeed = 3.5f;

        // MIA_AMBIENT_V1
        [Header("Mia - animazioni espressive")]
        [SerializeField] bool miaExpressiveAnimations = true;
        // MIA_DIALOGUE_GESTURES_V1
        [Tooltip("Gesti di mani e testa durante le battute di Mia, indipendenti dalle animazioni ambientali.")]
        [SerializeField] bool miaDialogueGestures = true;
        [Range(0f, 1.5f)][SerializeField] float miaDialogueGestureIntensity = 1f;
        [Tooltip("Prima di completare il ponte, Mia attende accanto al cervo. Dopo il ponte riprende l'incontro originale.")]
        [SerializeField] bool miaWaitByDeer = true;
        [Tooltip("Opzionale: un punto libero vicino al cervo. Se vuoto viene calcolato automaticamente.")]
        [SerializeField] Transform miaDeerRestPoint;
        // MIA_AMBIENT_V2
        [Min(1.2f)][SerializeField] float miaDeerDistance = 3.4f;
        [Range(-80f, 80f)][SerializeField] float miaDeerSideAngle = -25f;
        [Tooltip("Ripete la breve esultanza dopo alcuni secondi di calma.")]
        [SerializeField] bool miaRepeatCelebration = true;
        [Min(.5f)][SerializeField] float miaReturnSpeed = 2.2f;
        [Range(0, 6)][SerializeField] int miaHappyHops = 3;
        [Range(.03f, .45f)][SerializeField] float miaHopHeight = .30f;

        public ScrewRescueGame releaseGame;
        public BacteriaBattleGame careGame;
        public string rangerName = "Mia";
        public float interactionDistance = 3;
        public float encounterRadius = 4;
        public float rangerSpeed = 3;
        [Range(0, .1f)] public float typingSpeed = .025f;
        public RescueStage CurrentStage { get { return progress.Stage; } }
        public bool IsOpen { get { return uiRoot != null && uiRoot.activeSelf; } }
        readonly RescueProgress progress = new RescueProgress();
        QuestEquipmentHud equipment;
        BridgeQuestMarker marker;
        Camera view;
        bool encounterStarted, encounterArrived;
        bool gathering, framingMia, escortPending, escortFinished;
        MiaMotion miaMotion;
        Vector3 miaEncounterHome, miaHappyGoal, miaJoyFacing;
        Quaternion miaEncounterRotation;
        bool miaAtDeerBeforeQuest, miaHappyGoalReady, miaHappyArrived;
        float miaHappyTime;
        int miaAmbientFrame = -1;
        bool miaAmbientHappy;
        MiaEscortShot escortShot;
        Vector3 lastPlayerPosition, shotHeading;
        bool trackingPlayer;
        float miaSpeed, shotBlend, dialoguePitch;
        // Figli diretti e univoci di Path in scene2. Se il gruppo sposta il sentiero,
        // si leggono le posizioni correnti dei pezzi, senza salvare coordinate assolute.
        static readonly string[] Scene2PathPieces = {
            "Path Piece_7 (25)", "Path Piece_9 (29)", "Path Piece_8 (54)",
            "Path Piece_9 (34)", "Path Piece_16 (37)"
        };
        readonly RaycastHit[] groundHits = new RaycastHit[24];
        CharacterController gatherController;
        Rigidbody gatherBody;
        bool controllerWasEnabled, bodyWasKinematic;

        GameObject uiRoot, page;
        RectTransform canvas;
        TMP_Text speech;
        int lineIndex, closedFrame = -1;
        string[] lines;
        Action afterLines;
        Coroutine typing;
        bool isTyping;
        bool miaSpeakingPage;

        void Awake()
        {
            if (player == null) player = FindFirstObjectByType<playercontroller>();
            if (bridgeQuest == null) bridgeQuest = FindFirstObjectByType<BridgeQuestController>();
            if (bridgeCondition == null && bridgeQuest != null) bridgeCondition = bridgeQuest.bridge;
            if (mushroomQuest == null && bridgeQuest != null) mushroomQuest = bridgeQuest.mushroomQuest;
            if (mushroomQuest == null) mushroomQuest = FindFirstObjectByType<ForestQuest>();

            if (releaseGame == null) releaseGame = GetComponent<ScrewRescueGame>();
            if (releaseGame == null) releaseGame = gameObject.AddComponent<ScrewRescueGame>();
            if (careGame == null) careGame = GetComponent<BacteriaBattleGame>();
            if (careGame == null) careGame = gameObject.AddComponent<BacteriaBattleGame>();
            equipment = gameObject.AddComponent<QuestEquipmentHud>();
            if (bridgeQuest != null) bridgeQuest.showLegacyInventory = false;
            marker = gameObject.AddComponent<BridgeQuestMarker>();
            view = Camera.main;
            if (player && (!view || !view.transform.IsChildOf(player.transform)))
            {
                Camera playerView = player.GetComponentInChildren<Camera>();
                if (playerView) view = playerView;
            }
            if (ranger)
            {
                miaEncounterHome = ranger.position;
                miaEncounterRotation = ranger.rotation;
            }
            if (testStartFromMiaEncounter) encounterStarted = true;
        }
        bool PreviousComplete { get { return testStartFromMiaEncounter || (bridgeCondition != null && bridgeCondition.IsRepaired && bridgeQuest != null && bridgeQuest.CurrentStage == BridgeStage.Complete); } }
        float Distance(Transform t) { return t == null || player == null ? float.PositiveInfinity : Vector3.Distance(t.position, player.transform.position); }
        bool Near(Transform t) { return Distance(t) <= interactionDistance; }
        Transform RescueMarker => escortFinished && playerStandPoint ? playerStandPoint : deerPoint;
        bool AtRescue => Near(deerPoint) || (escortFinished && Near(RescueMarker));
        void Update()
        {
            miaMotion?.ClearFrame();
            miaSpeed = 0f;
            if (player == null) return;

            progress.GrantPeterGifts(testStartFromMiaEncounter || (mushroomQuest != null));

            if (bridgeQuest != null) bridgeQuest.showLegacyInventory = false;


            if (IsOpen)
            {
                marker.Hide();
                if (playerinputcontroller.ConsumeEscape()) { Close(); return; }
                if (isTyping && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ShowAll();
                return;
            }
            if (gathering) { marker.Hide(); return; }
            if (player.IsGameplayBlocked || releaseGame.IsOpen || careGame.IsOpen || closedFrame == Time.frameCount) { marker.Hide(); return; }
            if (escortPending && progress.Stage == RescueStage.FreeDeer) { StartRelease(); return; }
            if (progress.Stage == RescueStage.WaitingForCrossing)
            {
                marker.Hide();
                if (!PreviousComplete)
                {
                    UpdateMiaWaiting();
                    return;
                }
                ResumeMiaEncounter();
                if (!encounterStarted && Distance(encounterPoint) <= encounterRadius) encounterStarted = true;
                if (encounterStarted && !encounterArrived)
                {
                    if (ranger == null) { encounterArrived = true; Intro(); return; }
                    if (ApproachPlayer()) { encounterArrived = true; Intro(); }
                    return;
                }
                if (encounterArrived && Near(ranger) && MiaCanTalkHere() && PressE()) Intro();
                return;
            }
            if (progress.Stage == RescueStage.Complete)
                UpdateMiaCelebration();
            UpdateMarker();
            if (!PressE()) return;
            switch (progress.Stage)
            {

                case RescueStage.FreeDeer:
                    if (AtRescue) StartRelease(); break;

                case RescueStage.TreatDeer:
                    if (AtRescue) OpenTreatment(); break;
                case RescueStage.Complete:
                    if (AtRescue) Speak(rangerName, new[] { "The deer can rest here now. Thank you for helping!" }, Close); break;
            }
        }
        // Prende temporaneamente in carico le interazioni, mantenendo intatti gli script precedenti.


        bool PressE() { return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame; }
        void UpdateMarker()
        {
            Transform target = null;
            string text = "";

            switch (progress.Stage)
            {
                case RescueStage.FreeDeer:
                    target = RescueMarker;
                    text = "Free the trapped deer";
                    break;

                case RescueStage.TreatDeer:
                    target = RescueMarker;
                    text = "Help the injured deer";
                    break;

                case RescueStage.Complete:
                    target = endPoint;
                    text = "Reach the end of the valley";
                    break;
            }

            marker.Show(target, text, view);
        }
        void Page(bool full)
        {
            miaSpeakingPage = false;
            if (uiRoot == null) { canvas = MushroomUI.Canvas("DeerRescue_UI"); uiRoot = canvas.gameObject; uiRoot.SetActive(false); }
            if (!uiRoot.activeSelf) { player.SetUiMode(this, true); uiRoot.SetActive(true); }
            if (typing != null) StopCoroutine(typing); typing = null; isTyping = false;
            if (page != null) { page.SetActive(false); Destroy(page); }
            Image image = MushroomUI.Image("Page", canvas, new Color(.045f, .10f, .07f, full ? 1 : .82f)); page = image.gameObject;
            if (full) MushroomUI.Place(image.rectTransform, 0, 0, 1200, 680);
            else
            {
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f, 0);
                image.rectTransform.pivot = new Vector2(.5f, 0); image.rectTransform.anchoredPosition = new Vector2(0, 20);
                image.rectTransform.sizeDelta = new Vector2(1200, 300);
            }
        }
        TMP_Text Label(string text, float x, float y, float w, float h, int size = 24)
        {
            var t = MushroomUI.Text("Text", page.transform, text, size, Color.white);
            t.rectTransform.pivot = new Vector2(0, .5f); MushroomUI.Place(t.rectTransform, x, y, w, h);
            t.alignment = TextAlignmentOptions.MidlineLeft; t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Truncate; return t;
        }
        Button Button(string caption, float x, float y, float w, float h, Action action)
        {
            TMP_Text t; var b = MushroomUI.Button("Button", page.transform, caption, new Color(.23f, .40f, .28f), out t);
            t.color = Color.white; t.fontSize = 21; MushroomUI.Place((RectTransform)b.transform, x, y, w, h);
            Navigation n = b.navigation; n.mode = Navigation.Mode.None; b.navigation = n;
            b.onClick.AddListener(() => { if (!isTyping) action(); }); return b;
        }
        RescueArtwork Art(Transform parent, RescueArtwork.Picture type, float x, float y, float w, float h)
        {
            var a = MushroomUI.Rect(type.ToString(), parent).gameObject.AddComponent<RescueArtwork>();
            a.picture = type; a.raycastTarget = false; MushroomUI.Place(a.rectTransform, x, y, w, h); a.SetVerticesDirty();
            return a;
        }
        void Speak(string name, string[] text, Action finish)
        {
            Page(false); lines = text; lineIndex = 0; afterLines = finish;
            miaSpeakingPage = string.Equals(name, rangerName, StringComparison.Ordinal);
            if (miaSpeakingPage && miaDialogueGestures) EnsureMiaMotion();
            Label(name, -550, 116, 1000, 32, 22); speech = Label("", -550, 25, 1100, 116, 25);
            Button("Close", -390, -104, 300, 46, Close);
            Button next = Button("Next / Show all", 270, -104, 520, 46, Next);
            next.onClick.RemoveAllListeners(); next.onClick.AddListener(Next); TypeLine();
        }
        void TypeLine()
        { speech.text = lines[lineIndex]; speech.maxVisibleCharacters = 0; speech.ForceMeshUpdate(); typing = StartCoroutine(Type(speech.textInfo.characterCount)); }
        IEnumerator Type(int length)
        {
            isTyping = true;
            for (int i = 0; i <= length; i++) { speech.maxVisibleCharacters = i; if (typingSpeed > 0) yield return new WaitForSecondsRealtime(typingSpeed); }
            isTyping = false; typing = null;
        }
        void ShowAll() { if (typing != null) StopCoroutine(typing); typing = null; isTyping = false; if (speech != null) speech.maxVisibleCharacters = int.MaxValue; }
        void Next() { if (isTyping) { ShowAll(); return; } if (++lineIndex < lines.Length) TypeLine(); else afterLines?.Invoke(); }

        void Intro()
        {
            if (ranger)
            {
                EnsureMiaMotion();
                framingMia = true;
                dialoguePitch = view ? -Mathf.Asin(Mathf.Clamp(view.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg : 0f;
            }
            Speak(rangerName, new[]
            {
                "Please, can you help? A deer is trapped under a fallen tree!",
                "The heavy rain brought down the old pine. The deer cannot get out.",
                "We can move the trunk together with this rope.",
                "I have a first-aid kit with me. Once the deer is free, we can treat its injured leg."
            },
            () =>
            {
                Page(false);

                Label(rangerName, -550, 116, 1000, 32, 22);
                Label(
                    "Will you help me pull the trunk away?",
                    -550, 30, 1100, 90
                );

                Button(
                    "Let's pull together!",
                    -280, -104, 520, 46,
                    () =>
                    {
                        if (!progress.AcceptRescue())
                            return;

                        escortPending = true;
                        Close();
                        StartRelease();
                    }
                );

                Button(
                    "I will come back.",
                    280, -104, 520, 46,
                    Close
                );
            });
        }

        // Il punto del cervo e' gia' nella scena. La direzione della postazione
        // originale ci tiene sul lato da cui arrivano Mia e il giocatore.
        Vector3 MiaRestGoal(Vector3 reference)
        {
            if (miaDeerRestPoint) return miaDeerRestPoint.position;
            Vector3 away = Flat(reference - deerPoint.position);
            if (away.sqrMagnitude < .01f && encounterPoint)
                away = Flat(encounterPoint.position - deerPoint.position);
            if (away.sqrMagnitude < .01f) away = Vector3.back;
            return deerPoint.position + Quaternion.AngleAxis(miaDeerSideAngle, Vector3.up) * away.normalized * miaDeerDistance;
        }

        void UpdateMiaWaiting()
        {
            if (!ranger || !deerPoint || testStartFromMiaEncounter || encounterStarted) return;
            if (!miaExpressiveAnimations || !miaWaitByDeer)
            {
                if (miaAtDeerBeforeQuest) RestoreMiaEncounterHome();
                return;
            }
            EnsureMiaMotion();
            if (!miaAtDeerBeforeQuest)
            {
                // Il primo posizionamento avviene a inizio livello, non durante un dialogo.
                Vector3 reference = rangerStandPoint ? rangerStandPoint.position : miaEncounterHome;
                Vector3 goal = MiaRestGoal(reference);
                ranger.position = goal;
                miaAtDeerBeforeQuest = true;
            }
            // Adatta i piedi al terreno, anche se il livello ha un leggero pendio.
            ranger.position = OnGround(ranger.position, ranger.position.y);
            // Si china verso l'animale e, periodicamente, guarda verso il sentiero.
            Vector3 toward = Flat(deerPoint.position - ranger.position);
            float call = MiaMotion.HelpCall(Time.time);
            Vector3 trail = encounterPoint ? encounterPoint.position - ranger.position : -toward;
            // Solo una piccola rotazione verso il sentiero: niente giravolte.
            float yaw = Mathf.Clamp(Vector3.SignedAngle(toward, Flat(trail), Vector3.up), -65f, 65f);
            Turn(ranger, Quaternion.AngleAxis(yaw * call, Vector3.up) * toward, 130f * Time.deltaTime);
            miaAmbientFrame = Time.frameCount;
            miaAmbientHappy = false;
        }

        void RestoreMiaEncounterHome()
        {
            miaMotion?.Rest();
            ranger.SetPositionAndRotation(miaEncounterHome, miaEncounterRotation);
            miaAtDeerBeforeQuest = false;
        }

        void ResumeMiaEncounter()
        {
            if (!miaAtDeerBeforeQuest || !ranger) return;
            // Normalmente il giocatore e' ancora presso Noah: Mia riprende
            // il punto precedente prima che il giocatore arrivi all'incontro.
            // Se il giocatore e' gia' accanto al cervo, niente teletrasporto a vista:
            // Mia lo incontra li', usando comunque l'Intro e l'escort originali.
            if (Flat(player.transform.position - ranger.position).sqrMagnitude <= 18f * 18f)
            {
                miaAtDeerBeforeQuest = false;
                encounterStarted = true;
                miaMotion?.Rest();
                return;
            }
            RestoreMiaEncounterHome();
        }

        void UpdateMiaCelebration()
        {
            if (!miaExpressiveAnimations || !ranger || !deerPoint) return;
            EnsureMiaMotion();
            if (!miaHappyGoalReady)
            {
                miaHappyGoal = MiaRestGoal(rangerStandPoint ? rangerStandPoint.position : ranger.position);
                miaHappyGoalReady = true;
            }
            if (!miaHappyArrived)
            {
                // Non blocca il giocatore o la camera: Mia cammina da sola.
                miaHappyArrived = WalkTo(ranger, miaHappyGoal, miaReturnSpeed * Time.deltaTime);
                if (!miaHappyArrived) return;
                miaMotion.Rest();
                miaJoyFacing = Flat(player.transform.position - ranger.position);
                if (miaJoyFacing.sqrMagnitude < .01f) miaJoyFacing = MiaForward;
            }
            // Prima ringrazia il giocatore, poi torna a guardare il cervo.
            float duration = .85f + miaHappyHops * .78f;
            float cycle = miaRepeatCelebration ? Mathf.Repeat(miaHappyTime, duration + 5.2f) : miaHappyTime;
            bool celebrating = miaHappyHops > 0 && cycle < duration;
            Vector3 focus = celebrating ? miaJoyFacing : deerPoint.position - ranger.position;
            Turn(ranger, focus, 220f * Time.deltaTime);
            miaAmbientFrame = Time.frameCount;
            miaAmbientHappy = true;
            miaHappyTime += Time.deltaTime;
        }

        void EnsureMiaMotion()
        {
            if (miaMotion == null && ranger) miaMotion = new MiaMotion(ranger, MiaForward);
        }

        Vector3 MiaForward => Flat(Quaternion.Euler(0f, -miaModelYaw, 0f) * ranger.forward).normalized;
        static Vector3 Flat(Vector3 direction) => MiaTrail.Flat(direction);

        void Turn(Transform actor, Vector3 towards, float degrees)
        {
            Vector3 dir = Flat(towards);
            if (dir.sqrMagnitude < .000001f) return;
            Quaternion target = Quaternion.LookRotation(dir);
            if (actor == ranger) target *= Quaternion.Euler(0f, miaModelYaw, 0f);
            actor.rotation = Quaternion.RotateTowards(actor.rotation, target, degrees);
        }

        // MIA_BRIDGE_SUPPORT_V2
        bool MiaBridgeWalkingHeight(Vector3 point, out float height)
        {
            height = 0f;
            if (!bridgeCondition || !bridgeCondition.IsRepaired) return false;
            // Prepare geometry even if swimming is disabled in the Inspector.
            EnsureMiaWater();
            if (miaWater == null || !miaWater.TryBridgeDeck(point, out height)) return false;
            // At the two ends of the bridge, the real bank may be higher.
            if (miaWater.TryTerrainHeight(point, out float ground)) height = Mathf.Max(height, ground);
            return true;
        }

        Vector3 OnGround(Vector3 candidate, float currentY)
        {
            // A repaired bridge takes precedence over the riverbed and the
            // generic nearest-height raycast, including for the escorted player.
            if (MiaBridgeWalkingHeight(candidate, out float bridgeY))
            {
                candidate.y = bridgeY;
                return candidate;
            }
            // Un raggio corto segue suolo, passerelle e pendii senza salire sulle chiome.
            Vector3 origin = new Vector3(candidate.x, currentY + .85f, candidate.z);
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, 2.8f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.PositiveInfinity;
            float y = candidate.y;
            for (int i = 0; i < count; ++i)
            {
                var hit = groundHits[i];
                Transform t = hit.collider.transform;
                if (hit.normal.y < .62f || t.IsChildOf(ranger) || t.IsChildOf(player.transform)
                    || (deerView && t.IsChildOf(deerView.transform))) continue;
                float change = Mathf.Abs(hit.point.y - currentY);
                if (change >= best) continue;
                best = change;
                y = hit.point.y;
            }
            candidate.y = Mathf.MoveTowards(currentY, y, 5f * Time.deltaTime);
            return candidate;
        }

        bool EnsureMiaWater()
        {
            if (miaWater == null)
                miaWater = new MiaWaterTraversal(gameObject.scene, miaWaterTerrain, miaWaterRoot,
                    bridgeCondition ? bridgeCondition.intactBridge : null);
            if (bridgeCondition && bridgeCondition.IsRepaired &&
                TryMiaBridgeBanks(out Vector3 bankA, out Vector3 bankB))
                miaWater.ConfigureBridgeLane(bankA, bankB);
            if (miaCanSwim && !miaWater.Ready && !miaWaterWarned)
            {
                miaWaterWarned = true;
                Debug.LogWarning("[Mia] Nuoto: assegna Terrain e Environment/Water nell'Inspector.", this);
            }
            return miaCanSwim && miaWater.Ready;
        }

        bool MiaOpenWater(Vector3 point, out float water, out float ground)
        {
            water = ground = 0f;
            return EnsureMiaWater() && miaWater.TryOpenWater(point, miaSwimMinDepth, out water, out ground);
        }

        // If a straight land approach to either bridge bank is wet, the bridge
        // does not offer a completely dry route in this simple navigator.
        // Check periodically, and finish a crossing already under way.
        bool MiaSwimInsteadOfBridge(Vector3 from, Vector3 target, Vector3 a, Vector3 b)
        {
            if (!EnsureMiaWater() || MiaInsideBridgeLane(from, a, b) ||
                MiaBridgeWalkingHeight(from, out _)) return false;
            if (MiaOpenWater(from, out _, out _)) return true;
            bool sameSide = MiaNoahSide(from, a, b) == MiaNoahSide(target, a, b);
            if (sameSide) return false;
            if (Time.time >= miaNextRouteProbe ||
                Flat(from - miaRouteProbePosition).sqrMagnitude > 4f ||
                Flat(target - miaRouteProbeTarget).sqrMagnitude > 4f)
            {
                miaNextRouteProbe = Time.time + .4f;
                miaRouteProbePosition = from;
                miaRouteProbeTarget = target;
                Vector3 entry = MiaNoahSide(from, a, b) ? a : b;
                Vector3 exit = MiaNoahSide(target, a, b) ? a : b;
                miaDirectSwim = !miaWater.SegmentDry(from, entry, miaSwimMinDepth) ||
                                !miaWater.SegmentDry(exit, target, miaSwimMinDepth);
            }
            return miaDirectSwim;
        }

        // The default OnGround still drives walking on dry land. Swim height is
        // referenced to the real water surface and the rig's measured head offset.
        Vector3 MiaWaterHeight(Vector3 next, float oldY)
        {
            // Use the physical deck before considering swimming. This also
            // recovers Mia immediately if she was previously below the planks.
            if (MiaBridgeWalkingHeight(next, out float bridgeY))
            {
                miaSwimming = false;
                miaSwimRecovering = false;
                miaSwimFrame = -1;
                next.y = bridgeY;
                return next;
            }
            if (MiaOpenWater(next, out float water, out float ground))
            {
                EnsureMiaMotion();
                miaSwimming = true;
                miaSwimRecovering = true;
                miaWaterLevel = water;
                miaSwimFrame = Time.frameCount;
                float head = miaMotion != null ? miaMotion.SwimHeadOffset : 1.3f;
                float bob = miaSwimBob * Mathf.Sin(Time.time * 5.5f);
                float desired = Mathf.Max(ground, water + miaSwimHeadAboveWater - head + bob);
                // Raise the head immediately if it would otherwise be submerged;
                // lowering from the shore remains smooth.
                float smooth = Mathf.MoveTowards(oldY, desired, Mathf.Max(.3f, miaSwimVerticalSpeed) * Time.deltaTime);
                next.y = Mathf.Max(smooth, water + .035f - head, ground);
                return next;
            }

            miaSwimming = false;
            if (miaSwimRecovering && EnsureMiaWater() && miaWater.TryTerrainHeight(next, out float dryGround))
            {
                if (miaWater.TryBridgeDeck(next, out float deck)) dryGround = Mathf.Max(dryGround, deck);
                next.y = Mathf.MoveTowards(oldY, dryGround, 5f * Time.deltaTime);
                // A steep river bank can rise faster than the usual short ray's origin.
                // Never let Mia's root remain below the dry terrain on exit.
                next.y = Mathf.Max(next.y, dryGround);
                miaSwimRecovering = Mathf.Abs(next.y - dryGround) > .02f;
                return next;
            }
            miaSwimRecovering = false;
            return OnGround(next, oldY);
        }

        bool MiaWaterAllowsDialogue()
        {
            if (!EnsureMiaWater()) return true;
            return !MiaOpenWater(ranger.position, out _, out _) &&
                   !MiaOpenWater(player.transform.position, out _, out _) &&
                   miaWater.SegmentDry(ranger.position, player.transform.position, miaSwimMinDepth);
        }

        bool WalkTo(Transform actor, Vector3 goal, float maxStep)
        {
            Vector3 start = actor.position;
            Vector3 delta = Flat(goal - start);
            float distance = delta.magnitude;
            bool waterActor = actor == ranger && miaCanSwim;
            if (distance < .003f)
            {
                if (waterActor && (miaSwimming || miaSwimRecovering || MiaOpenWater(start, out _, out _) ||
                    MiaBridgeWalkingHeight(start, out _)))
                    actor.position = MiaWaterHeight(start, start.y);
                else if (MiaBridgeWalkingHeight(start, out float deckY))
                    actor.position = new Vector3(start.x, deckY, start.z);
                return true;
            }
            float step = Mathf.Min(maxStep, distance);
            Vector3 next = Vector3.Lerp(start, goal, step / distance);
            if (waterActor && (MiaOpenWater(start, out _, out _) || MiaOpenWater(next, out _, out _)))
            {
                step = Mathf.Min(step, Mathf.Max(.2f, miaSwimSpeed) * Time.deltaTime);
                next = Vector3.Lerp(start, goal, step / distance);
            }
            actor.position = waterActor ? MiaWaterHeight(next, start.y) : OnGround(next, start.y);
            Turn(actor, delta, 350f * Time.deltaTime);
            if (actor == ranger && Time.deltaTime > 0f) miaSpeed = step / Time.deltaTime;
            return step >= distance;
        }

        // Il ponte di scene2 collega due sponde ben definite. Riutilizza i
        // punti esistenti (oppure due Transform impostati nell'Inspector).
        // Non impone una direzione assoluta X/Z, e non usa il pivot verticale
        // del prefab del ponte, che si trova sotto la superficie calpestabile.
        bool MiaBridgeRouteEnabled => miaUseBridgeRoute &&
            !(testStartFromMiaEncounter && (bridgeCondition == null || !bridgeCondition.IsRepaired));

        bool TryMiaBridgeBanks(out Vector3 noah, out Vector3 deer)
        {
            Transform a = miaBridgeBankNoah ? miaBridgeBankNoah :
                (bridgeQuest ? bridgeQuest.bridgeInteraction : null);
            Transform b = miaBridgeBankDeer ? miaBridgeBankDeer : encounterPoint;
            noah = a ? a.position : Vector3.zero;
            deer = b ? b.position : Vector3.zero;
            bool valid = a && b && Flat(deer - noah).sqrMagnitude > 1f
                && bridgeCondition && bridgeCondition.IsRepaired;
            if (!valid && !miaBridgeWarning)
            {
                miaBridgeWarning = true;
                Debug.LogWarning("[Mia] Percorso ponte non disponibile. Controlla le due sponde e il ponte riparato.", this);
            }
            return valid;
        }

        static float MiaBridgeT(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 axis = Flat(b - a);
            return Vector3.Dot(Flat(p - a), axis) / axis.sqrMagnitude;
        }

        static float MiaBridgeLateral(Vector3 p, Vector3 a, Vector3 b)
        {
            return Flat(p - Vector3.LerpUnclamped(a, b, MiaBridgeT(p, a, b))).magnitude;
        }

        static bool MiaNoahSide(Vector3 p, Vector3 a, Vector3 b)
        {
            return MiaBridgeT(p, a, b) < .5f;
        }

        bool MiaInsideBridgeLane(Vector3 p, Vector3 a, Vector3 b)
        {
            float t = MiaBridgeT(p, a, b);
            return t > .0001f && t < .9999f &&
                MiaBridgeLateral(p, a, b) <= miaBridgeLaneTolerance;
        }

        bool MiaPlayerOnBridge(Vector3 p, Vector3 a, Vector3 b)
        {
            float t = MiaBridgeT(p, a, b);
            // Durante il passaggio sul ponte niente dialogo/camera forzati.
            return t > .0001f && t < .9999f &&
                MiaBridgeLateral(p, a, b) <= miaBridgeDialogueWidth;
        }

        // Stesso lato: approccio normale. Lati opposti: prima ingresso,
        // poi uscita. Se Mia e' gia' sulla corsia continua sulla corsia
        // anche quando il giocatore cambia lato durante l'avvicinamento.
        bool MiaBridgeNext(Vector3 from, Vector3 target, Vector3 a, Vector3 b,
            out Vector3 waypoint)
        {
            bool fromNoah = MiaNoahSide(from, a, b);
            bool targetNoah = MiaNoahSide(target, a, b);
            Vector3 entry = fromNoah ? a : b;
            Vector3 exit = targetNoah ? a : b;
            waypoint = target;
            if (MiaInsideBridgeLane(from, a, b))
            {
                waypoint = exit;
                return true;
            }
            if (fromNoah == targetNoah) return false;
            waypoint = Flat(from - entry).sqrMagnitude <= .035f * .035f ? exit : entry;
            return true;
        }

        bool MiaCanTalkHere()
        {
            if (!ranger || !player) return true;
            if (EnsureMiaWater())
            {
                if (!MiaWaterAllowsDialogue()) return false;
                if (MiaBridgeRouteEnabled && TryMiaBridgeBanks(out Vector3 wetA, out Vector3 wetB))
                    return !MiaPlayerOnBridge(player.transform.position, wetA, wetB)
                        && !MiaInsideBridgeLane(ranger.position, wetA, wetB);
                return true;
            }
            if (!MiaBridgeRouteEnabled) return true;
            if (!TryMiaBridgeBanks(out Vector3 a, out Vector3 b)) return false;
            return !MiaPlayerOnBridge(player.transform.position, a, b)
                && !MiaInsideBridgeLane(ranger.position, a, b)
                && MiaNoahSide(player.transform.position, a, b) == MiaNoahSide(ranger.position, a, b);
        }

        // Il ritorno verso il cervo deve ripassare dal ponte se l'incontro
        // e' avvenuto sul lato di Noah. Evita che From(start) accorci la
        // traiettoria saltando direttamente all'altro lato del fiume.
        bool MiaAddBridgeToEscort(MiaTrail path, Vector3 start)
        {
            if (!MiaBridgeRouteEnabled || !TryMiaBridgeBanks(out Vector3 a, out Vector3 b))
                return false;
            bool onLane = MiaInsideBridgeLane(start, a, b);
            if (!MiaNoahSide(start, a, b) && !onLane) return false;
            path.Add(start);
            if (!onLane) path.Add(a);
            path.Add(b);
            return true;
        }

        // MIA_RIVER_LIMIT_V1
        // Linea della sponda: passa per il punto limite ed e' perpendicolare al ponte.
        // 'inward' punta dal fiume verso il lato del cervo.
        bool MiaRiverLimit(out Vector3 limit, out Vector3 inward)
        {
            Transform point = miaRiverLimitPoint ? miaRiverLimitPoint
                : (miaBridgeBankDeer ? miaBridgeBankDeer : encounterPoint);
            Transform across = miaBridgeBankNoah ? miaBridgeBankNoah
                : (bridgeQuest ? bridgeQuest.bridgeInteraction : null);
            limit = point ? point.position : Vector3.zero;
            inward = Vector3.zero;
            if (point && across) inward = Flat(limit - across.position);
            if (point && inward.sqrMagnitude < .01f && deerPoint) inward = Flat(deerPoint.position - limit);
            if (inward.sqrMagnitude < .01f)
            {
                if (!miaRiverWarning)
                {
                    miaRiverWarning = true;
                    Debug.LogWarning("[Mia] Limite del fiume non disponibile: assegna 'Mia River Limit Point' oppure le due sponde del ponte.", this);
                }
                return false;
            }
            inward.Normalize();
            return true;
        }

        static bool MiaBeyondRiver(Vector3 p, Vector3 limit, Vector3 inward)
        {
            return Vector3.Dot(Flat(p - limit), inward) < 0f;
        }

        // Acqua profonda, anche se il nuoto e' disattivato nell'Inspector.
        bool MiaRiverWater(Vector3 p)
        {
            EnsureMiaWater();
            return miaWater != null && miaWater.Ready && miaWater.TryOpenWater(p, miaSwimMinDepth, out _, out _);
        }

        bool MiaSpotForbidden(Vector3 p)
        {
            if (!miaStayBeforeRiver) return MiaOpenWater(p, out _, out _);
            if (MiaRiverWater(p)) return true;
            return MiaRiverLimit(out Vector3 limit, out Vector3 inward) && MiaBeyondRiver(p, limit, inward);
        }

        // Controlla poco davanti a Mia: si ferma sulla riva invece di entrare in acqua.
        bool MiaRiverStepFree(Vector3 goal)
        {
            Vector3 delta = Flat(goal - ranger.position);
            float distance = delta.magnitude;
            if (distance < .01f) return true;
            Vector3 probe = ranger.position + delta / distance * Mathf.Min(distance, .6f);
            return !MiaSpotForbidden(probe);
        }

        // Mia resta sul lato del cervo: arriva al massimo al punto prima del fiume,
        // non usa il ponte e non nuota. Oltre miaChaseRadius non insegue piu'.
        bool ApproachPlayerBeforeRiver()
        {
            EnsureMiaMotion();
            trackingPlayer = false;
            Vector3 target = player.transform.position;
            Vector3 toPlayer = Flat(target - ranger.position);
            float distance = toPlayer.magnitude;

            // All'inizio Mia va incontro al giocatore anche se e' lontano.
            // Se invece il giocatore si allontana da lei (almeno 1 m piu' lontano
            // del punto piu' vicino raggiunto) ed e' oltre il raggio, si ferma.
            // Riprende quando il giocatore torna entro il raggio.
            if (miaChaseStopped)
            {
                if (distance > miaChaseRadius)
                {
                    Turn(ranger, toPlayer, 90f * Time.deltaTime);
                    return false;
                }
                miaChaseStopped = false;
                miaChaseClosest = distance;
            }
            miaChaseClosest = Mathf.Min(miaChaseClosest, distance);
            if (distance > miaChaseRadius && distance > miaChaseClosest + 1f)
            {
                miaChaseStopped = true;
                Turn(ranger, toPlayer, 90f * Time.deltaTime);
                return false;
            }

            float pace = Mathf.Max(.6f, rangerSpeed);
            bool hasLimit = MiaRiverLimit(out Vector3 limit, out Vector3 inward);
            if (hasLimit && !miaRiverSideWarning && MiaBeyondRiver(ranger.position, limit, inward))
            {
                miaRiverSideWarning = true;
                Debug.LogWarning("[Mia] Mia parte oltre il limite del fiume: sposta il suo punto iniziale sul lato del cervo.", this);
            }

            // Giocatore sul ponte o sull'altra sponda: Mia va al massimo fino al punto limite e aspetta.
            if (hasLimit && MiaBeyondRiver(target, limit, inward))
            {
                Vector3 wait = limit + inward * miaRiverStopBack;
                if (MiaRiverStepFree(wait)) WalkTo(ranger, wait, pace * Time.deltaTime);
                if (miaSpeed <= .01f) Turn(ranger, toPlayer, 220f * Time.deltaTime);
                return false;
            }

            float stop = Mathf.Max(1f, dialogueDistance);
            if (distance > stop + .04f)
            {
                // Passo normale, senza scatto contro lo sprint: il giocatore puo' allontanarsi.
                float speed = pace * Mathf.Lerp(.8f, 1f, Mathf.InverseLerp(stop, stop + 3f, distance));
                Vector3 goal = target - toPlayer / distance * stop;
                if (MiaRiverStepFree(goal)) WalkTo(ranger, goal, speed * Time.deltaTime);
                else Turn(ranger, toPlayer, 220f * Time.deltaTime);
                distance = Flat(target - ranger.position).magnitude;
            }
            else Turn(ranger, toPlayer, 220f * Time.deltaTime);
            return distance <= stop + .04f && !MiaRiverWater(target);
        }

        bool ApproachPlayer()
        {
            if (miaStayBeforeRiver) return ApproachPlayerBeforeRiver();
            EnsureMiaMotion();
            Vector3 target = player.transform.position;

            if (MiaBridgeRouteEnabled)
            {
                if (TryMiaBridgeBanks(out Vector3 a, out Vector3 b))
                {
                    Vector3 goal = target;
                    bool playerOnBridge = MiaPlayerOnBridge(target, a, b) &&
                        !MiaOpenWater(target, out _, out _);
                    if (playerOnBridge)
                        goal = MiaNoahSide(target, a, b) ? a : b;
                    bool detour = MiaBridgeNext(ranger.position, goal, a, b, out Vector3 waypoint);
                    if (detour && !playerOnBridge && MiaSwimInsteadOfBridge(ranger.position, target, a, b))
                        detour = false;
                    if (detour || playerOnBridge)
                    {
                        lastPlayerPosition = target;
                        trackingPlayer = false;
                        WalkTo(ranger, waypoint, Mathf.Max(.6f, rangerSpeed) * 1.25f * Time.deltaTime);
                        return false;
                    }
                }
                else if (!EnsureMiaWater())
                    return false;
                // With swimming available, an unavailable or wet bridge
                // approach can fall back to the existing direct approach.
            }

            Vector3 delta = Flat(target - ranger.position);
            float distance = delta.magnitude;
            float stop = Mathf.Max(1f, dialogueDistance);
            if (distance <= stop + .04f)
            {
                if (MiaCanTalkHere()) return true;
                // If Mia is still in the river, keep swimming to the bank
                // instead of starting the camera shot with her underwater.
                if (EnsureMiaWater())
                {
                    bool playerInWater = MiaOpenWater(target, out _, out _);
                    Vector3 shoreGoal = playerInWater ? ranger.position : target;
                    WalkTo(ranger, shoreGoal, Mathf.Max(.6f, rangerSpeed) * Time.deltaTime);
                }
                return false;
            }

            // Se il giocatore scappa, Mia guadagna terreno anche contro lo sprint.
            float dt = Time.deltaTime;
            float escapingSpeed = 0f;
            if (trackingPlayer && dt > 0f)
                escapingSpeed = Mathf.Clamp(Vector3.Dot(Flat(target - lastPlayerPosition), delta / distance) / dt, 0f, 12f);
            lastPlayerPosition = target;
            trackingPlayer = true;
            float pace = Mathf.Max(.6f, rangerSpeed);
            float speed = Mathf.Max(pace * Mathf.Lerp(.8f, 1.7f, Mathf.InverseLerp(stop, stop + 6f, distance)), escapingSpeed + pace);
            WalkTo(ranger, target - delta / distance * stop, speed * dt);
            return Flat(target - ranger.position).sqrMagnitude <= (stop + .04f) * (stop + .04f)
                && MiaCanTalkHere();
        }

        void LateUpdate()
        {
            if (!player || !ranger || miaMotion == null) return;
            if (framingMia)
            {
                float dt = Time.unscaledDeltaTime;
                Vector3 toMia = Flat(ranger.position - player.transform.position);
                // Anche riaprendo il dialogo con E a distanza zero, il volto entra in campo.
                float minimum = Mathf.Max(1f, dialogueDistance) * .92f;
                if (toMia.magnitude < minimum - .01f)
                {
                    Vector3 outwards = toMia.sqrMagnitude > .01f ? toMia.normalized : player.transform.forward;
                    Vector3 stand = player.transform.position + outwards * minimum;
                    // Do not push Mia back into the river just to frame her face.
                    if (MiaSpotForbidden(stand))
                    {
                        Vector3 other = player.transform.position +
                            Quaternion.AngleAxis(90f, Vector3.up) * outwards * minimum;
                        Vector3 alternate = player.transform.position +
                            Quaternion.AngleAxis(-90f, Vector3.up) * outwards * minimum;
                        if (!MiaSpotForbidden(other)) stand = other;
                        else if (!MiaSpotForbidden(alternate)) stand = alternate;
                        else stand = ranger.position;
                    }
                    WalkTo(ranger, stand, 3.5f * dt);
                    toMia = Flat(ranger.position - player.transform.position);
                }
                Turn(ranger, -toMia, 460f * dt);
                if (view)
                {
                    Vector3 aim = miaMotion.DialogueTarget - view.transform.position;
                    Vector3 lensForward = Flat(view.transform.forward);
                    if (lensForward.sqrMagnitude > .0001f && Flat(aim).sqrMagnitude > .0001f)
                    {
                        float yaw = Vector3.SignedAngle(lensForward, Flat(aim), Vector3.up);
                        player.transform.rotation = Quaternion.AngleAxis(Mathf.Clamp(yaw, -460f * dt, 460f * dt),
                            Vector3.up) * player.transform.rotation;
                    }
                    float pitch = -Mathf.Atan2(aim.y, Mathf.Max(.01f, Flat(aim).magnitude)) * Mathf.Rad2Deg;
                    dialoguePitch = Mathf.MoveTowardsAngle(dialoguePitch, pitch, 260f * dt);
                    player.SetPitch(dialoguePitch);
                }
                else Turn(player.transform, toMia, 460f * dt);
            }

            // Una sola posa per fotogramma. Dialoghi e camminata hanno priorita'.
            // MIA_DIALOGUE_GESTURES_V2
            // Mantiene la gestualita anche nella domanda con le due risposte.
            if (miaCanSwim && miaSwimming && miaSwimFrame == Time.frameCount && !IsOpen)
            {
                miaMotion.Swim(MiaForward, Time.deltaTime, miaSpeed, miaWaterLevel);
            }
            else if (miaDialogueGestures && (miaSpeakingPage || framingMia) && IsOpen && !gathering && miaSpeed <= .1f)
            {
                miaMotion.DialogueGesture(isTyping, MiaForward, Time.unscaledDeltaTime,
                    miaDialogueGestureIntensity);
            }
            else if (framingMia || gathering || (encounterStarted && !encounterArrived) ||
                (miaSpeed > .01f && miaAmbientFrame != Time.frameCount))
            {
                miaMotion.Animate(miaSpeed, framingMia, isTyping, MiaForward,
                    framingMia ? Time.unscaledDeltaTime : Time.deltaTime);
            }
            else if (!IsOpen && !gathering && miaAmbientFrame == Time.frameCount)
            {
                if (miaAmbientHappy)
                    miaMotion.Happy(MiaForward, miaHappyTime, miaHappyHops, miaHopHeight, miaRepeatCelebration);
                else
                    miaMotion.Worried(MiaForward, Time.time);
            }
            if (gathering && escortShot != null) escortShot.Frame(shotBlend, shotHeading);
        }

        void StartRelease()
        {
            if (gathering || releaseGame.IsOpen) return;
            if (escortFinished || !deerPoint || !ranger || !player)
            {
                escortPending = false;
                OpenRelease();
                return;
            }
            escortPending = true;
            StartCoroutine(GatherInFrontOfDeer());
        }

        MiaTrail MakeTrail(out Vector3 playerGoal)
        {
            Vector3 start = player.transform.position;
            var path = new MiaTrail();
            bool crossingBridge = MiaAddBridgeToEscort(path, start);
            Vector3 entry = crossingBridge && encounterPoint ? encounterPoint.position : start;
            Transform[] waypoints = escortWaypoints;
            if (waypoints == null || !Array.Exists(waypoints, point => point != null))
            {
                var trailObject = GameObject.Find("Path");
                if (trailObject) waypoints = Array.ConvertAll(Scene2PathPieces, name => trailObject.transform.Find(name));
            }
            if (waypoints != null && Array.Exists(waypoints, point => point != null))
            {
                path.Add(encounterPoint ? encounterPoint.position : start);
                foreach (Transform waypoint in waypoints)
                    if (waypoint) { entry = waypoint.position; path.Add(entry); }
            }
            bool shared = playerStandPoint && rangerStandPoint && playerStandPoint == rangerStandPoint;
            Vector3 away = shared ? Flat(playerStandPoint.position - RescueLookPoint).normalized
                                  : Flat(entry - deerPoint.position).normalized;
            if (away.sqrMagnitude < .01f) away = -Flat(deerPoint.forward).normalized;
            if (away.sqrMagnitude < .01f) away = Vector3.back;
            Vector3 side = Vector3.Cross(Vector3.up, away);
            Vector3 center = shared ? playerStandPoint.position : deerPoint.position + away * Mathf.Max(.8f, standDistance);
            float spacing = Mathf.Max(.7f, sideOffset);
            // Nella scena ricevuta la stessa roccia indica il centro della postazione.
            playerGoal = playerStandPoint && !shared ? playerStandPoint.position : center + side * spacing;
            Vector3 rangerGoal = rangerStandPoint && !shared ? rangerStandPoint.position : center - side * spacing;
            if (Flat(playerGoal - rangerGoal).sqrMagnitude < 1f) playerGoal = rangerGoal + side * (2f * spacing);
            path.Add(rangerGoal);
            return crossingBridge ? path : path.From(start);
        }

        Vector3 RescueLookPoint => releaseGame && releaseGame.ropeOnTree
            ? releaseGame.ropeOnTree.position : deerPoint.position + Vector3.up * .65f;

        IEnumerator GatherInFrontOfDeer()
        {
            gathering = true;
            EnsureMiaMotion();
            marker.Hide();
            player.SetUiMode(this, true);
            gatherController = player.GetComponent<CharacterController>();
            gatherBody = player.GetComponent<Rigidbody>();
            if (gatherBody) { bodyWasKinematic = gatherBody.isKinematic; gatherBody.isKinematic = true; }
            if (gatherController) { controllerWasEnabled = gatherController.enabled; gatherController.enabled = false; }

            MiaTrail path = MakeTrail(out Vector3 playerGoal);
            float gap = Mathf.Min(Mathf.Max(1f, followDistance), path.Length);
            float walkSpeed = Mathf.Max(.55f, Mathf.Min(rangerSpeed, gatherPlayerSpeed));
            Vector3 firstLead = path.At(gap);
            Vector3 heading = Flat(firstLead - player.transform.position).normalized;
            if (heading.sqrMagnitude < .01f) heading = player.transform.forward;
            shotHeading = heading;
            shotBlend = 0f;
            if (view && view.transform != player.transform)
                escortShot = new MiaEscortShot(view, player.transform, ranger);

            // Mia passa di fianco al giocatore se, per mettersi alla guida, dovrebbe attraversarlo.
            Vector3 crossing = Flat(firstLead - ranger.position);
            if (crossing.sqrMagnitude > .05f)
            {
                float along = Vector3.Dot(Flat(player.transform.position - ranger.position), crossing) / crossing.sqrMagnitude;
                if (along > 0f && along < 1f && Flat(ranger.position + crossing * along - player.transform.position).sqrMagnitude < .95f)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, heading);
                    if (Vector3.Dot(ranger.position - player.transform.position, side) < 0f) side = -side;
                    Vector3 around = player.transform.position + side * 1.4f;
                    while (Flat(around - ranger.position).sqrMagnitude > .00001f)
                    {
                        WalkTo(ranger, around, walkSpeed * Time.deltaTime);
                        FaceGuide();
                        yield return null;
                    }
                }
            }
            while (Flat(firstLead - ranger.position).sqrMagnitude > .00001f)
            {
                WalkTo(ranger, firstLead, walkSpeed * Time.deltaTime);
                FaceGuide();
                yield return null;
            }

            float lead = gap, elapsed = 0f;
            const float blendTime = .55f;
            while (lead < path.Length)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                float frameWalkSpeed = walkSpeed;
                if (miaCanSwim && (MiaOpenWater(ranger.position, out _, out _) ||
                    MiaOpenWater(path.At(Mathf.Min(path.Length, lead + walkSpeed * dt)), out _, out _)))
                    frameWalkSpeed = Mathf.Min(walkSpeed, Mathf.Max(.2f, miaSwimSpeed));
                lead = Mathf.MoveTowards(lead, path.Length, frameWalkSpeed * dt);
                Vector3 guide = path.At(lead);
                Vector3 follower = path.At(lead - gap);
                // Due distanze sulla stessa polilinea: il giocatore segue anche nelle curve.
                WalkTo(ranger, guide, frameWalkSpeed * dt);
                WalkTo(player.transform, follower, frameWalkSpeed * dt);
                Vector3 direction = Flat(ranger.position - player.transform.position);
                if (direction.sqrMagnitude > .01f) shotHeading = direction.normalized;
                dialoguePitch = Mathf.MoveTowardsAngle(dialoguePitch, 2f, 160f * dt);
                player.SetPitch(dialoguePitch);

                float fadeOut = Mathf.Min(wideShotSeconds + 2f * blendTime - elapsed, (path.Length - lead) / walkSpeed);
                shotBlend = wideShotSeconds <= 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Min(elapsed, fadeOut) / blendTime);
                yield return null;
            }
            shotBlend = 0f;
            escortShot?.Restore();
            while (!WalkTo(player.transform, playerGoal, walkSpeed * Time.deltaTime))
            {
                Turn(ranger, RescueLookPoint - ranger.position, 320f * Time.deltaTime);
                yield return null;
            }

            Vector3 deer = RescueLookPoint;
            Turn(ranger, deer - ranger.position, 360f);
            Turn(player.transform, deer - player.transform.position, 360f);
            if (view)
            {
                Vector3 look = deer - view.transform.position;
                player.SetPitch(-Mathf.Atan2(look.y, Mathf.Max(.01f, Flat(look).magnitude)) * Mathf.Rad2Deg);
            }
            escortFinished = true;
            escortPending = false;
            EndEscort();
            OpenRelease();
        }

        void FaceGuide()
        {
            Turn(player.transform, ranger.position - player.transform.position, 310f * Time.deltaTime);
            dialoguePitch = Mathf.MoveTowardsAngle(dialoguePitch, 2f, 140f * Time.deltaTime);
            player.SetPitch(dialoguePitch);
        }

        void EndEscort()
        {
            if (!gathering) return;
            gathering = false;
            escortShot?.Restore();
            escortShot = null;
            shotBlend = 0f;
            miaMotion?.Rest();
            if (gatherBody)
            {
                gatherBody.position = player.transform.position;
                gatherBody.rotation = player.transform.rotation;
                gatherBody.isKinematic = bodyWasKinematic;
            }
            if (gatherController) gatherController.enabled = controllerWasEnabled;
            gatherController = null;
            gatherBody = null;
            if (player) player.SetUiMode(this, false);
        }

        void OpenRelease()
        {
            releaseGame.Open(player, won =>
            {
                closedFrame = Time.frameCount;
                if (!won || !progress.CompleteRelease()) return;
                if (deerView != null) deerView.Free();
                Speak(rangerName, new[]
                {
                    "The deer is free! Its leg is hurt.",
                    "Let's use my first-aid kit to help it."
                }, OpenTreatment);
            });
        }

        void OpenTreatment()
        {
            Close();

            careGame.Open(player, won =>
            {
                closedFrame = Time.frameCount;

                if (!won || !progress.CompleteCare()) return;

                if (deerView != null) deerView.Heal();

                DiarioProgressi.Completa(DiarioProgressi.Cervo);

                Speak(rangerName, new[]
                {
                    "The deer is free and its injured leg is dressed. I will stay here while it rests.",
                    "You brought everyone together to help. Your grandfather would have loved that."
                }, Close);
            });
        }
        // Il vecchio componente di trascinamento puo restare nel progetto senza riferimenti mancanti.
        public bool DropDressing(Vector2 position, Camera eventCamera) { return false; }
        public void Close()
        {
            framingMia = false;
            miaSpeakingPage = false;
            miaMotion?.Rest();
            if (typing != null) StopCoroutine(typing); typing = null; isTyping = false;
            if (IsOpen)
            {
                uiRoot.SetActive(false);
                if (player) player.SetUiMode(this, false);
            }
            closedFrame = Time.frameCount;
        }
        void OnGUI()
        {
            if (IsOpen || gathering || player == null || player.IsGameplayBlocked) return;
            string text = "";
            if (progress.Stage == RescueStage.WaitingForCrossing && encounterArrived && Near(ranger)) text = "E - Talk to " + rangerName;


            else if (progress.Stage == RescueStage.FreeDeer && AtRescue) text = "E - Free the deer";

            else if (progress.Stage == RescueStage.TreatDeer && AtRescue) text = "E - Help the injured deer";
            if (text != "")
                GUI.Box(new Rect(Screen.width * 0.5f - 170f, Screen.height - 85f, 340f, 42f), text);

        }
        void OnDisable()
        {
            StopAllCoroutines();
            typing = null;
            trackingPlayer = false;
            EndEscort();
            Close(); if (marker != null) marker.Hide(); if (equipment != null) equipment.Hide();
            if (bridgeQuest != null) bridgeQuest.showLegacyInventory = true;

            if (releaseGame != null && releaseGame.IsOpen) releaseGame.Close();
            if (careGame != null && careGame.IsOpen) careGame.Close();

        }
        void OnDestroy() { if (uiRoot != null) Destroy(uiRoot); }
    }
}