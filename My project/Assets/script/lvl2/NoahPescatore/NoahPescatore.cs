using System;
using Level02.BridgeMission;
using TMPro;
using UnityEngine;

namespace Valle.Noah
{
    [DefaultExecutionOrder(610), DisallowMultipleComponent]
    public sealed class NoahPescatore : MonoBehaviour
    {
        [SerializeField, HideInInspector] private BridgeQuestController missione;
        [SerializeField, HideInInspector] private Transform busto, mano, bastone;
        [SerializeField, HideInInspector] private Quaternion posaBusto;
        [SerializeField, HideInInspector] private Vector3 manoLocale, appoggioLocale, avantiLocale;
        [SerializeField, HideInInspector] private float altezzaLocale;

        // NOAH_DIALOGUE_GESTURES_V1
        [Header("Noah - gesti durante la conversazione")]
        [SerializeField] private bool dialogueGestures = true;
        [Range(0f, 1.5f)] [SerializeField] private float gestureIntensity = 1f;

        // NOAH_BRIDGE_IDLE_V1
        [Header("Noah - animazione davanti al ponte")]
        [SerializeField] private bool idleBridgeAnimation = true;
        [Min(7f)] [SerializeField] private float idleCycleSeconds = 12f;
        [Range(0f, 1.5f)] [SerializeField] private float idleIntensity = 1f;
        private float orologioAttesa, pesoAttesa, sguardoAttesa, tristezzaAttesa;
        private float puntaAttesa, scuoteAttesa, yawBustoAttuale;

        // NOAH_BRIDGE_HAPPY_V1
        [Header("Noah - dopo la riparazione")]
        [SerializeField] private bool happyBridgeAnimation = true;
        [SerializeField] private bool repeatHappyIdle = true;
        [Range(0f, 1.5f)] [SerializeField] private float happyIntensity = 1f;
        private float orologioFelice, pesoFelice, raddrizza, cennoFelice, manoFelice, ondaFelice;

        private Transform manoLibera, testa;
        private readonly OffsetOsso posaManoLibera = new OffsetOsso();
        private readonly OffsetOsso posaTesta = new OffsetOsso();
        private bool rigCercato, conversazioneNoah, testoInScrittura;
        private float pesoGesti, faseGesti;

        private Transform canvas;
        private TMP_Text nome, battuta;
        private string ultimaBattuta;
        private bool indicare;
        private float inizioGesto, apertura, parola;

        public void Configura(BridgeQuestController quest, Transform spine, Transform arm,
                              Transform cane, Vector3 terreno, Vector3 avanti, float altezza)
        {
            missione = quest;
            busto = spine;
            mano = arm;
            bastone = cane;
            posaBusto = busto.localRotation;
            manoLocale = transform.InverseTransformPoint(mano.position);
            appoggioLocale = transform.InverseTransformPoint(terreno);
            avantiLocale = transform.InverseTransformDirection(avanti).normalized;
            altezzaLocale = transform.InverseTransformVector(transform.up * altezza).magnitude;
        }

        // Le pagine della missione espongono il nome e la battuta come primi due figli.
        // Il testo completo è disponibile anche durante l'effetto macchina da scrivere.
        private string BattutaDiNoah()
        {
            conversazioneNoah = testoInScrittura = false;
            if (!missione || !missione.isActiveAndEnabled || !missione.IsOpen)
                return null;

            if (!battuta || !battuta.gameObject.activeInHierarchy)
            {
                nome = null;
                battuta = null;
                if (!canvas)
                {
                    GameObject ui = GameObject.Find("BridgeQuest_UI");
                    if (ui) canvas = ui.transform;
                }
                if (!canvas) return null;
                for (int i = canvas.childCount - 1; i >= 0; --i)
                {
                    Transform pagina = canvas.GetChild(i);
                    if (!pagina.gameObject.activeInHierarchy || pagina.name != "Page" || pagina.childCount < 2)
                        continue;
                    nome = pagina.GetChild(0).GetComponent<TMP_Text>();
                    battuta = pagina.GetChild(1).GetComponent<TMP_Text>();
                    break;
                }
            }
            if (!nome || !battuta || !string.Equals(nome.text, missione.fisherName, StringComparison.OrdinalIgnoreCase))
                return null;
            conversazioneNoah = true;
            testoInScrittura = battuta.maxVisibleCharacters < battuta.textInfo.characterCount;
            string frase = battuta.text;
            if (string.IsNullOrEmpty(frase) || frase.StartsWith("You:", StringComparison.OrdinalIgnoreCase)
                                            || frase.StartsWith("Tu:", StringComparison.OrdinalIgnoreCase))
                return null;
            return frase;
        }

        private static readonly string[] RichiamiAlPonte = {
            "flood", "three gaps", "repair the bridge", "bridge repair point", "boards away",
            "broken bridge", "damaged", "ponte rotto", "riparare il ponte", "alluvione", "piena"
        };

        private static bool DescriveIlDanno(string frase)
        {
            if (frase == null) return false;
            foreach (string parolaChiave in RichiamiAlPonte)
                if (frase.IndexOf(parolaChiave, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private void LateUpdate()
        {
            // Rimuove solo le pose additive applicate da questo componente.
            // Non accumula rotazioni e non sovrascrive una nuova posa dell'Animator.
            posaManoLibera.Pulisci();
            posaTesta.Pulisci();
            if (!RiferimentiPronti) return;
            string frase = BattutaDiNoah();
            float ora = Time.unscaledTime;
            if (!string.Equals(ultimaBattuta, frase, StringComparison.Ordinal))
            {
                ultimaBattuta = frase;
                indicare = DescriveIlDanno(frase);
                inizioGesto = ora;
            }
            float dt = Time.unscaledDeltaTime;
            AggiornaAttesa(dt);
            AggiornaSoddisfazione(dt);
            bool alza = indicare && missione && missione.bridgeInteraction && ora - inizioGesto < 1.65f;
            // Usa la stessa mano e lo stesso puntamento del dialogo: il bastone
            // resta impugnato, anche in caso di interruzione a meta gesto.
            float obiettivoBastone = alza ? 1f : puntaAttesa;
            apertura = Mathf.MoveTowards(apertura, obiettivoBastone, dt * (obiettivoBastone > apertura ? 1.7f : 1.45f));
            parola = Mathf.MoveTowards(parola, frase != null ? 1f : 0f, dt * 3f);
            float puntamento = Mathf.SmoothStep(0f, 1f, apertura);
            Posa(puntamento, parola, ora);
            // La mano del bastone resta sotto il controllo esclusivo di Posa.
            // In ascolto e fra le frasi il gesto continua a intensita ridotta.
            float obiettivo = dialogueGestures && conversazioneNoah ?
                (frase == null ? .26f : (testoInScrittura ? 1f : .65f)) : 0f;
            pesoGesti = Mathf.MoveTowards(pesoGesti, obiettivo, dt * 3.5f);
            if (pesoGesti > .001f || pesoAttesa > .001f || pesoFelice > .001f)
            {
                CercaOssa();
                faseGesti = Mathf.Repeat(faseGesti + dt * Mathf.Lerp(.55f, 1f, pesoGesti), 24f);
                Gesticola(puntamento);
            }
        }

        private static float Rampa(float a, float b, float t)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        }

        private void AggiornaAttesa(float dt)
        {
            bool attivo = idleBridgeAnimation && missione && missione.isActiveAndEnabled &&
                missione.bridgeInteraction && missione.bridge && !missione.bridge.IsRepaired &&
                !missione.IsOpen;
            // Nessun reset brusco della postura quando arriva il giocatore.
            pesoAttesa = Mathf.MoveTowards(pesoAttesa, attivo ? 1f : 0f, dt * 3f);
            float ciclo = Mathf.Max(7f, idleCycleSeconds);
            if (attivo)
                orologioAttesa = Mathf.Repeat(orologioAttesa + Time.deltaTime, ciclo);
            else if (pesoAttesa <= .001f)
                orologioAttesa = 0f;

            // 12 secondi di default: guarda, indica, abbassa il bastone,
            // scuote la testa con sconforto, poi resta qualche secondo in quiete.
            float t = orologioAttesa / ciclo * 12f;
            float peso = pesoAttesa * Mathf.Clamp01(idleIntensity);
            sguardoAttesa = Rampa(.55f, 1.8f, t) * (1f - Rampa(5.5f, 7.3f, t)) * peso;
            puntaAttesa = Rampa(1.9f, 2.85f, t) * (1f - Rampa(3.9f, 4.85f, t)) * peso;
            float triste = Rampa(4.6f, 5.2f, t) * (1f - Rampa(6.6f, 7.3f, t));
            tristezzaAttesa = triste * pesoAttesa * Mathf.Clamp(idleIntensity, 0f, 1.5f);
            scuoteAttesa = Mathf.Sin((t - 4.6f) * Mathf.PI * 2f / .85f) * tristezzaAttesa;
        }

        private void AggiornaSoddisfazione(float dt)
        {
            bool riparato = happyBridgeAnimation && missione && missione.isActiveAndEnabled &&
                missione.bridge && missione.bridge.IsRepaired && missione.bridgeInteraction;
            bool attivo = riparato && !missione.IsOpen;
            // Durante il dialogo sfuma il gesto e tiene in pausa l'orologio.
            // La postura piu eretta permane finche il ponte e riparato.
            raddrizza = Mathf.MoveTowards(raddrizza, riparato ? 1f : 0f, dt * 1.4f);
            pesoFelice = Mathf.MoveTowards(pesoFelice, attivo ? 1f : 0f, dt * 3f);
            const float durataPrima = 7.5f, durataRipetizione = 15f;
            if (attivo)
            {
                orologioFelice += Time.deltaTime;
                if (orologioFelice >= durataPrima + durataRipetizione)
                    orologioFelice = durataPrima + Mathf.Repeat(orologioFelice - durataPrima, durataRipetizione);
                if (!repeatHappyIdle && orologioFelice >= durataPrima)
                    orologioFelice = durataPrima;
            }
            else if (!riparato && pesoFelice <= .001f)
                orologioFelice = 0f;

            // Una sola esultanza completa, poi gesti molto piu tranquilli.
            bool prima = orologioFelice < durataPrima;
            float t = prima ? orologioFelice : orologioFelice - durataPrima;
            float sguardo, annuire, saluto;
            if (prima)
            {
                sguardo = Rampa(.15f, 1.15f, t) * (1f - Rampa(5.8f, 7.35f, t));
                annuire = Rampa(1.25f, 1.7f, t) * (1f - Rampa(3f, 3.45f, t));
                saluto = Rampa(3.2f, 3.95f, t) * (1f - Rampa(4.95f, 5.85f, t));
            }
            else
            {
                sguardo = .85f * Rampa(3f, 4.2f, t) * (1f - Rampa(9.4f, 11f, t));
                annuire = .55f * Rampa(5f, 5.4f, t) * (1f - Rampa(6.6f, 7.1f, t));
                saluto = .28f * Rampa(7f, 7.7f, t) * (1f - Rampa(8.35f, 9.2f, t));
                if (!repeatHappyIdle) sguardo = annuire = saluto = 0f;
            }
            float intensita = Mathf.Clamp(happyIntensity, 0f, 1.5f);
            float peso = pesoFelice * intensita;
            sguardoAttesa = Mathf.Max(sguardoAttesa, Mathf.Clamp01(sguardo * peso));
            cennoFelice = annuire * (.5f - .5f * Mathf.Cos(t * Mathf.PI * 2f / .92f)) * peso;
            manoFelice = saluto * peso;
            ondaFelice = Mathf.Sin(t * Mathf.PI * 2f / .95f) * manoFelice;
        }

        private bool RiferimentiPronti => busto && mano && bastone && busto.parent;

        private void Posa(float gesto, float voce, float tempo)
        {
            Vector3 su = transform.up;
            Vector3 avanti = transform.TransformDirection(avantiLocale);
            Vector3 appoggio = transform.TransformPoint(appoggioLocale);
            Vector3 manoFerma = transform.TransformPoint(manoLocale);
            float h = transform.TransformVector(Vector3.up * altezzaLocale).magnitude;
            Transform ponte = missione ? missione.bridgeInteraction : null;
            Vector3 bersaglio = ponte ? ponte.position + su * (.38f * h) : manoFerma + avanti;
            Vector3 verso = Vector3.ProjectOnPlane(bersaglio - manoFerma, su);
            verso = verso.sqrMagnitude > .000001f ? verso.normalized : avanti;

            float gira = Mathf.Clamp(Vector3.SignedAngle(avanti, verso, su), -38f, 38f) * gesto;
            gira += 1.5f * Mathf.Sin(tempo * 2.3f) * voce * (1f - gesto);
            // Il busto segue il ponte anche prima di sollevare il bastone.
            // Non ruotiamo la radice: le posizioni della quest e della camera restano fisse.
            if (ponte && sguardoAttesa > .001f)
            {
                Vector3 direzionePonte = Vector3.ProjectOnPlane(ponte.position - transform.position, su);
                float angolo = Vector3.SignedAngle(avanti, direzionePonte, su);
                gira = Mathf.Lerp(gira, Mathf.Clamp(angolo, -55f, 55f), sguardoAttesa);
            }
            yawBustoAttuale = gira;
            Vector3 destraBusto = Vector3.Cross(su, Quaternion.AngleAxis(gira, su) * avanti).normalized;
            busto.localRotation = Quaternion.AngleAxis(5f * tristezzaAttesa -
                7f * raddrizza * Mathf.Clamp01(happyIntensity),
                busto.parent.InverseTransformDirection(destraBusto))
                * Quaternion.AngleAxis(gira, busto.parent.InverseTransformDirection(su)) * posaBusto;
            mano.position = manoFerma + (su * .15f + verso * .12f) * (h * gesto);

            Vector3 giu = (appoggio - bastone.position).normalized;
            Vector3 indica = (bersaglio - bastone.position).normalized;
            Quaternion basePersonaggio = Quaternion.LookRotation(avanti, su);
            Quaternion riposo = Quaternion.FromToRotation(-su, giu) * basePersonaggio;
            Quaternion punta = Quaternion.FromToRotation(-su, indica) * basePersonaggio;
            bastone.rotation = Quaternion.Slerp(riposo, punta, gesto);
        }

        private void CercaOssa()
        {
            if (rigCercato) return;
            rigCercato = true;
            // Come per il malgaro: Spine00, Head, Arm_L e Arm_R.
            // Cerca per prime le ossa realmente usate dalla mesh di Noah.
            foreach (var pelle in transform.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Transform[] ossa = pelle.bones;
                if (Array.IndexOf(ossa, busto) < 0 || Array.IndexOf(ossa, mano) < 0) continue;
                foreach (Transform osso in ossa) RiconosciOsso(osso);
            }
            if (!manoLibera || !testa)
                foreach (Transform osso in transform.GetComponentsInChildren<Transform>(true))
                    RiconosciOsso(osso);
        }

        private void RiconosciOsso(Transform osso)
        {
            if (!osso || osso == mano || osso == bastone || osso.IsChildOf(bastone)) return;
            if (!testa && string.Equals(osso.name, "Head", StringComparison.OrdinalIgnoreCase))
                testa = osso;
            if (!manoLibera &&
                (string.Equals(osso.name, "Arm_L", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(osso.name, "Arm_R", StringComparison.OrdinalIgnoreCase)) &&
                !bastone.IsChildOf(osso) && !mano.IsChildOf(osso))
                manoLibera = osso;
        }

        private void Gesticola(float puntamento)
        {
            float peso = pesoGesti * Mathf.Clamp(gestureIntensity, 0f, 1.5f);
            if (peso <= .001f && pesoAttesa <= .001f && pesoFelice <= .001f) return;
            Vector3 su = transform.up;
            Vector3 avanti = Vector3.ProjectOnPlane(transform.TransformDirection(avantiLocale), su).normalized;
            if (avanti.sqrMagnitude < .001f) return;
            Vector3 destra = Vector3.Cross(su, avanti).normalized;
            float h = transform.TransformVector(Vector3.up * altezzaLocale).magnitude;
            const float tau = Mathf.PI * 2f;
            float t = faseGesti;
            // Riprende ritmi e accenti del malgaro, senza lo sconforto continuo.
            float frase = .5f + .5f * Mathf.Sin(t * tau / 3f);
            float accento = Mathf.Pow(.5f + .5f * Mathf.Cos(t * tau / 1.2f), 3f);
            float riflessione = Mathf.Pow(.5f + .5f * Mathf.Sin((t - .5f) * tau / 8f), 3f);
            float manoPeso = peso * (1f - .5f * puntamento);
            float blend = Mathf.Clamp01(manoPeso * 1.35f);

            if (manoLibera && (peso > .001f || manoFelice > .001f))
            {
                float laterale = Vector3.Dot(manoLibera.position - busto.position, destra);
                float lato = laterale < 0f ? -1f : 1f;
                float distanza = Mathf.Abs(laterale);
                float raccolta = Mathf.Max(.14f * h, distanza * (.52f - .10f * frase));
                float versoCentro = Mathf.Max(0f, distanza - raccolta) * blend;
                float alzata = (.025f + .075f * frase + .045f * accento) * h * blend;
                float avantiMano = (.11f + .055f * frase + .07f * accento) * h * blend;
                Vector3 offset = -destra * lato * versoCentro + su * alzata + avanti * avantiMano;
                Quaternion ruota = Quaternion.AngleAxis(-lato * (10f + 15f * frase) * manoPeso, su)
                    * Quaternion.AngleAxis(lato * (12f + 16f * frase) * manoPeso, avanti)
                    * Quaternion.AngleAxis((-8f - 18f * accento - 9f * frase) * manoPeso, destra);
                // La mano libera si solleva in un saluto di approvazione;
                // mai spostare la mano che impugna il bastone.
                float saluto = Mathf.Clamp01(manoFelice);
                if (saluto > .001f)
                {
                    float raccoltaFelice = Mathf.Max(0f, distanza - Mathf.Max(.19f * h, distanza * .60f));
                    Vector3 offsetFelice = -destra * lato * raccoltaFelice * saluto
                        + su * (.24f * h * saluto)
                        + avanti * (.13f * h * saluto)
                        + destra * lato * (.035f * h * ondaFelice);
                    offset = Vector3.Lerp(offset, offsetFelice / saluto, saluto);
                    Quaternion ruotaFelice = Quaternion.AngleAxis(lato * (16f * saluto + 13f * ondaFelice), avanti)
                        * Quaternion.AngleAxis(-16f * saluto, destra);
                    ruota = ruotaFelice * ruota;
                }
                posaManoLibera.Applica(manoLibera, ruota, offset);
            }

            if (testa)
            {
                float cenno = (2.5f + 4f * accento) * peso;
                float scuote = Mathf.Sin(t * tau / 1.6f) * riflessione * 4.5f * peso;
                float guardaPonte = 0f;
                float yawEreditata = testa.IsChildOf(busto) ? yawBustoAttuale : 0f;
                if (missione && missione.bridgeInteraction && sguardoAttesa > .001f)
                {
                    Vector3 direzione = Vector3.ProjectOnPlane(missione.bridgeInteraction.position - testa.position, su);
                    float bersaglio = Vector3.SignedAngle(avanti, direzione, su);
                    guardaPonte = Mathf.Clamp(Mathf.DeltaAngle(yawEreditata, bersaglio),
                        -65f, 65f) * sguardoAttesa;
                }
                // Mantiene identica la gestualita del dialogo; sovrappone solo
                // il movimento di attesa, che sfuma quando il dialogo si apre.
                Quaternion ruota = Quaternion.AngleAxis(scuote * (1f - .75f * puntamento), su)
                    * Quaternion.AngleAxis(2.5f * Mathf.Sin(t * tau / 4f) * peso, avanti)
                    * Quaternion.AngleAxis(cenno, destra);
                float yawAttesa = guardaPonte + 12f * scuoteAttesa;
                Vector3 avantiTesta = Quaternion.AngleAxis(yawEreditata + yawAttesa, su) * avanti;
                Vector3 destraTesta = Vector3.Cross(su, avantiTesta).normalized;
                // Annuire = movimento verticale, distinto dal "no" triste.
                ruota = Quaternion.AngleAxis(3f * sguardoAttesa + 11f * tristezzaAttesa +
                    10f * cennoFelice, destraTesta)
                    * Quaternion.AngleAxis(yawAttesa, su) * ruota;
                posaTesta.Applica(testa, ruota, Vector3.zero);
            }
        }

        private sealed class OffsetOsso
        {
            private Transform osso;
            private Vector3 posizione, applicata;
            private Quaternion rotazione, applicataRot;
            private bool attivo;

            public void Applica(Transform t, Quaternion ruota, Vector3 offset)
            {
                if (!t) return;
                osso = t;
                posizione = t.localPosition;
                rotazione = t.localRotation;
                Transform p = t.parent;
                Quaternion pr = p ? p.rotation : Quaternion.identity;
                applicataRot = Quaternion.Inverse(pr) * ruota * pr * rotazione;
                applicata = posizione + (p ? p.InverseTransformVector(offset) : offset);
                t.SetLocalPositionAndRotation(applicata, applicataRot);
                attivo = true;
            }

            public void Pulisci()
            {
                if (attivo && osso)
                {
                    if (Quaternion.Angle(osso.localRotation, applicataRot) < .03f)
                        osso.localRotation = rotazione;
                    if ((osso.localPosition - applicata).sqrMagnitude < 1e-9f)
                        osso.localPosition = posizione;
                }
                attivo = false;
            }
        }

        private void OnDisable()
        {
            posaManoLibera.Pulisci();
            posaTesta.Pulisci();
            pesoGesti = faseGesti = 0f;
            orologioAttesa = pesoAttesa = sguardoAttesa = tristezzaAttesa = 0f;
            puntaAttesa = scuoteAttesa = yawBustoAttuale = 0f;
            orologioFelice = pesoFelice = raddrizza = cennoFelice = manoFelice = ondaFelice = 0f;
            conversazioneNoah = testoInScrittura = false;
            if (Application.isPlaying && RiferimentiPronti) Posa(0f, 0f, 0f);
            apertura = parola = 0f;
            ultimaBattuta = null;
            indicare = false;
        }
    }
}
