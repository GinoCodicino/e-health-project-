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
            bool alza = indicare && missione && missione.bridgeInteraction && ora - inizioGesto < 1.65f;
            apertura = Mathf.MoveTowards(apertura, alza ? 1f : 0f, dt * (alza ? 1.7f : 1.45f));
            parola = Mathf.MoveTowards(parola, frase != null ? 1f : 0f, dt * 3f);
            Posa(Mathf.SmoothStep(0f, 1f, apertura), parola, ora);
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
            busto.localRotation = Quaternion.AngleAxis(gira, busto.parent.InverseTransformDirection(su)) * posaBusto;
            mano.position = manoFerma + (su * .15f + verso * .12f) * (h * gesto);

            Vector3 giu = (appoggio - bastone.position).normalized;
            Vector3 indica = (bersaglio - bastone.position).normalized;
            Quaternion basePersonaggio = Quaternion.LookRotation(avanti, su);
            Quaternion riposo = Quaternion.FromToRotation(-su, giu) * basePersonaggio;
            Quaternion punta = Quaternion.FromToRotation(-su, indica) * basePersonaggio;
            bastone.rotation = Quaternion.Slerp(riposo, punta, gesto);
        }

        private void OnDisable()
        {
            if (Application.isPlaying && RiferimentiPronti) Posa(0f, 0f, 0f);
            apertura = parola = 0f;
            ultimaBattuta = null;
            indicare = false;
        }
    }
}
