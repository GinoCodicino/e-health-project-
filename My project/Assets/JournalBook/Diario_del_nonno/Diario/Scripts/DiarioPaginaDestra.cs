using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Pagina destra del diario: tre sezioni, una per luogo del percorso del nonno.
///
/// All'inizio ogni sezione mostra il RICORDO DEL NONNO (disegno a seppia + frase) e la
/// prossima meta del giocatore. Quando il nipote completa le tappe di una sezione, la riga
/// si riscrive: compare la foto/polaroid con lo scotch e la frase del nipote in inchiostro blu.
///
/// Mettilo su un oggetto UI dentro il canvas che il JournalBookController accende quando il
/// libro è aperto (FotoSulDiario) e trascina JournalBook nel campo "Libro": la pagina si
/// appoggia da sola sulle righe della pagina destra del modello 3D.
/// L'interfaccia (righe, immagini, testi) viene costruita da sola.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class DiarioPaginaDestra : MonoBehaviour
{
    [Serializable]
    public class Tappa
    {
        [Tooltip("Id usato dalle quest: funghi, tetto, ponte, cervo")]
        public string id;
        [Tooltip("Cosa scrive il nipote quando la tappa è fatta")]
        [TextArea(2, 3)] public string fatto;
        [Tooltip("Riga sbiadita finché la tappa non è fatta (si vede solo dopo che la sezione è iniziata). Vuoto = nascosta.")]
        public string daFare;
        [Tooltip("Immagine del nipote. Vuoto = disegno Resources/Diario/nipote_<id>. Se c'è un DiarioPuntoFoto per questa tappa, la foto vera ha la precedenza.")]
        public Sprite immagine;
    }

    [Serializable]
    public class Sezione
    {
        public string titolo;
        [Tooltip("Il ricordo del nonno in questo luogo")]
        [TextArea(2, 4)] public string ricordoNonno;
        [Tooltip("Dove deve andare il giocatore: compare sotto il ricordo quando è la prossima meta")]
        public string obiettivo;
        [Tooltip("Disegno del nonno. Vuoto = Resources/Diario/<risorsaNonno>")]
        public Sprite disegnoNonno;
        public string risorsaNonno;
        [Tooltip("Le tappe del nipote: la sezione passa al nipote alla prima tappa fatta")]
        public Tappa[] tappe;
    }

    [Header("Pagina del libro 3D (consigliato)")]
    [Tooltip("Trascina qui JournalBook: la pagina si incolla da sola sulle righe del libro e resta giusta a ogni risoluzione. " +
             "Vuoto = usa il RectTransform di questo oggetto sullo schermo.")]
    [SerializeField] private Transform libro;
    [Tooltip("Inizio del nome delle righe della pagina nel modello: Rule_R = pagina destra, Rule_L = pagina sinistra.")]
    [SerializeField] private string prefissoRighe = "Rule_R";
    [Tooltip("Spazio in più sopra la prima riga e sotto l'ultima.")]
    [SerializeField, Range(0f, 0.25f)] private float margineVerticale = 0.08f;
    [Tooltip("Spunta se il testo appare a testa in giù.")]
    [SerializeField] private bool capovolgi = false;

    [Header("Le sezioni, dall'alto in basso")]
    [SerializeField] private Sezione[] sezioni = SezioniPredefinite();

    [Header("Etichette davanti al testo")]
    [SerializeField] private string etichettaNonno = "Grandpa:";
    [SerializeField] private string etichettaNipote = "Me, today:";

    [Header("Stile")]
    [Tooltip("Facoltativo: un font scritto a mano (TMP Font Asset). Vuoto = font TMP di default.")]
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Color coloreTitolo = new Color(0.20f, 0.13f, 0.08f);
    [SerializeField] private Color inchiostroNonno = new Color(0.40f, 0.27f, 0.15f);
    [SerializeField] private Color inchiostroNipote = new Color(0.11f, 0.20f, 0.46f);
    [SerializeField] private Color colorePolaroid = new Color(0.97f, 0.95f, 0.89f);
    [SerializeField] private Color coloreNastro = new Color(0.93f, 0.90f, 0.78f, 0.6f);
    [SerializeField, Range(0.5f, 2f)] private float scalaTesto = 0.7f;
    [SerializeField, Range(0.25f, 0.55f)] private float larghezzaImmagine = 0.34f;
    [SerializeField] private bool evidenziaProssimaMeta = true;

    [Header("Animazione quando una riga si aggiorna")]
    [SerializeField, Min(0.1f)] private float durataScrittura = 1.6f;

    [Header("Debug, a diario aperto: 1-4 completano funghi/tetto/ponte/cervo, 0 azzera")]
    [SerializeField] private bool tastiDebug = false;

    private const string NomeContenitore = "_PaginaGenerata";
    private const float AspettoFoto = 4f / 3f;
    private static readonly float[] Rotazioni = { -3.5f, 2.5f, -2f, 3f };

    private class Riga
    {
        public RectTransform radice, cornice, foto;
        public AspectRatioFitter fitter;
        public Image sfondo, immagine, nastroA, nastroB;
        public TextMeshProUGUI titolo, corpo;
        public CanvasGroup gruppo;
        public float rotazione;
        public string firmaMostrata;
        public string firmaInArrivo;
        public Coroutine anim;
    }

    private struct Stato
    {
        public bool nipote;     // almeno una tappa della sezione è fatta
        public bool prossima;   // è la prossima meta del giocatore
        public Sprite immagine;
        public string corpo;
        public string firma;    // riassunto dello stato, per capire se la riga è cambiata
    }

    private readonly List<Riga> righe = new List<Riga>();
    private readonly Dictionary<string, Sprite> cacheRisorse = new Dictionary<string, Sprite>();
    private RectTransform contenitore;
    private RectTransform canvasLibro;
    private bool daRicostruire;

    // ------------------------------------------------------------------ ciclo di vita

    private void OnEnable()
    {
        // Il JournalBookController accende questa pagina solo a libro aperto:
        // è il momento giusto per misurare la pagina 3D rispetto alla camera.
        if (libro != null && canvasLibro == null) CreaCanvasSulLibro();
        if (canvasLibro != null) canvasLibro.gameObject.SetActive(true);
        if (contenitore == null) Costruisci(primaVolta: true);
        DiarioProgressi.Cambiato += Aggiorna;
        Aggiorna();
    }

    private void OnDisable()
    {
        DiarioProgressi.Cambiato -= Aggiorna;
        // Animazione interrotta: la riga verrà riscritta alla prossima apertura.
        StopAllCoroutines();
        foreach (Riga r in righe)
        {
            r.anim = null;
            r.firmaInArrivo = null;
        }
        if (canvasLibro != null) canvasLibro.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (canvasLibro != null) Destroy(canvasLibro.gameObject);
    }

    private void Update()
    {
        if (daRicostruire)
        {
            daRicostruire = false;
            // Margini, libro o righe cambiati: rimisura la pagina 3D da capo.
            if (canvasLibro != null)
            {
                Destroy(canvasLibro.gameObject);
                canvasLibro = null;
                contenitore = null;
            }
            if (libro != null) CreaCanvasSulLibro();
            Costruisci(primaVolta: false);
            Aggiorna();
        }

        if (!tastiDebug || Keyboard.current == null) return;
        Keyboard k = Keyboard.current;
        if (k.digit1Key.wasPressedThisFrame) DiarioProgressi.Completa(DiarioProgressi.Funghi);
        if (k.digit2Key.wasPressedThisFrame) DiarioProgressi.Completa(DiarioProgressi.Tetto);
        if (k.digit3Key.wasPressedThisFrame) DiarioProgressi.Completa(DiarioProgressi.Ponte);
        if (k.digit4Key.wasPressedThisFrame) DiarioProgressi.Completa(DiarioProgressi.Cervo);
        if (k.digit0Key.wasPressedThisFrame) DiarioProgressi.Azzera();
    }

    // Cambi nell'Inspector durante il Play: ricostruisce la pagina al frame dopo.
    private void OnValidate()
    {
        if (Application.isPlaying && (contenitore != null || canvasLibro != null)) daRicostruire = true;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (contenitore != null) AggiornaDimensioniTesto();
    }

    // ------------------------------------------------------------------ API

    /// <summary>L'immagine più recente del nipote (per la foto ingrandita). Null se non ha ancora fatto nulla.</summary>
    public Sprite UltimaImmagineNipote()
    {
        for (int i = sezioni.Length - 1; i >= 0; i--)
        {
            Tappa[] tappe = sezioni[i].tappe;
            if (tappe == null) continue;
            for (int j = tappe.Length - 1; j >= 0; j--)
            {
                if (!DiarioProgressi.IsCompletata(tappe[j].id)) continue;
                return DiarioProgressi.TryGetFoto(tappe[j].id, out Sprite foto) ? foto : ImmagineTappa(tappe[j]);
            }
        }
        return null;
    }

    // ------------------------------------------------------------------ costruzione UI

    private void Costruisci(bool primaVolta)
    {
        StopAllCoroutines();
        // Sulla pagina 3D del libro se c'è, altrimenti dentro questo RectTransform sullo schermo.
        Transform radicePagina = canvasLibro != null ? canvasLibro : transform;

        // Toglie la pagina generata in precedenza (rinominata, perché Destroy avviene a fine frame).
        Transform vecchia = contenitore != null ? contenitore : radicePagina.Find(NomeContenitore);
        if (vecchia != null)
        {
            vecchia.name = NomeContenitore + "_vecchia";
            Destroy(vecchia.gameObject);
        }

        contenitore = NuovoRect(NomeContenitore, radicePagina);
        Stira(contenitore, Vector2.zero, Vector2.one);
        righe.Clear();

        int n = Mathf.Max(1, sezioni.Length);
        for (int i = 0; i < sezioni.Length; i++)
        {
            float alto = 1f - (float)i / n;
            float basso = 1f - (float)(i + 1) / n;
            float margine = (alto - basso) * 0.04f;

            var r = new Riga { rotazione = Rotazioni[i % Rotazioni.Length] };
            r.radice = NuovoRect("Sezione_" + (i + 1), contenitore);
            Stira(r.radice, new Vector2(0f, basso + margine), new Vector2(1f, alto - margine));
            r.gruppo = r.radice.gameObject.AddComponent<CanvasGroup>();
            r.gruppo.interactable = false;
            r.gruppo.blocksRaycasts = false;

            // Immagine a sinistra: disegno del nonno oppure polaroid del nipote.
            RectTransform area = NuovoRect("AreaImmagine", r.radice);
            Stira(area, new Vector2(0f, 0.03f), new Vector2(larghezzaImmagine, 0.97f));

            r.cornice = NuovoRect("Cornice", area);
            Stira(r.cornice, Vector2.zero, Vector2.one);
            r.fitter = r.cornice.gameObject.AddComponent<AspectRatioFitter>();
            r.fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            r.fitter.aspectRatio = AspettoFoto;
            r.sfondo = r.cornice.gameObject.AddComponent<Image>();
            r.sfondo.raycastTarget = false;

            r.foto = NuovoRect("Foto", r.cornice);
            r.immagine = r.foto.gameObject.AddComponent<Image>();
            r.immagine.preserveAspect = true;
            r.immagine.raycastTarget = false;

            r.nastroA = Nastro("ScotchA", r.cornice, new Vector2(-0.10f, 0.84f), new Vector2(0.26f, 1.04f), 35f);
            r.nastroB = Nastro("ScotchB", r.cornice, new Vector2(0.74f, 0.84f), new Vector2(1.10f, 1.04f), -35f);

            // Testo a destra.
            RectTransform testo = NuovoRect("Testo", r.radice);
            Stira(testo, new Vector2(larghezzaImmagine + 0.04f, 0.02f), new Vector2(1f, 0.98f));
            r.titolo = NuovoTesto("Titolo", testo, new Vector2(0f, 0.74f), Vector2.one, FontStyles.Bold);
            r.corpo = NuovoTesto("Corpo", testo, Vector2.zero, new Vector2(1f, 0.74f), FontStyles.Normal);

            righe.Add(r);

            // Prima apertura: si parte dal ricordo del nonno, così le tappe già fatte
            // si vedono "scrivere". In una ricostruzione si mostra subito lo stato attuale.
            Stato iniziale = CalcolaStato(i, soloNonno: primaVolta);
            Applica(i, iniziale);
            r.firmaMostrata = iniziale.firma;
        }

        AggiornaDimensioniTesto();
    }

    private Image Nastro(string nome, RectTransform padre, Vector2 min, Vector2 max, float angolo)
    {
        RectTransform rt = NuovoRect(nome, padre);
        Stira(rt, min, max);
        rt.localRotation = Quaternion.Euler(0f, 0f, angolo);
        var img = rt.gameObject.AddComponent<Image>();
        img.raycastTarget = false;
        return img;
    }

    private TextMeshProUGUI NuovoTesto(string nome, RectTransform padre, Vector2 min, Vector2 max, FontStyles stile)
    {
        RectTransform rt = NuovoRect(nome, padre);
        Stira(rt, min, max);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontStyle = stile;
        t.alignment = TextAlignmentOptions.TopLeft;
        t.richText = true;
        t.enableAutoSizing = true;
        t.raycastTarget = false;
        return t;
    }

    private void AggiornaDimensioniTesto()
    {
        if (righe.Count == 0 || contenitore == null) return;
        float hRiga = contenitore.rect.height / righe.Count;
        if (hRiga <= 0f) return;

        foreach (Riga r in righe)
        {
            r.titolo.fontSizeMax = hRiga * 0.13f * scalaTesto;
            r.titolo.fontSizeMin = hRiga * 0.05f * scalaTesto;
            r.corpo.fontSizeMax = hRiga * 0.105f * scalaTesto;
            r.corpo.fontSizeMin = hRiga * 0.035f * scalaTesto;
        }
    }

    private static RectTransform NuovoRect(string nome, Transform padre)
    {
        var go = new GameObject(nome, typeof(RectTransform));
        go.layer = padre.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        return rt;
    }

    private static void Stira(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    // ------------------------------------------------------------------ pagina sul libro 3D

    /// <summary>
    /// Trova le righe della pagina nel modello (Rule_R_01, Rule_R_02...), ne misura il rettangolo
    /// e ci appoggia sopra un Canvas World Space figlio della pagina: così il diario segue il libro
    /// e resta allineato a qualsiasi risoluzione e proporzione dello schermo.
    /// </summary>
    private bool CreaCanvasSulLibro()
    {
        var righeLibro = new List<Renderer>();
        foreach (Renderer rr in libro.GetComponentsInChildren<Renderer>(true))
            if (rr.name.StartsWith(prefissoRighe, StringComparison.OrdinalIgnoreCase))
                righeLibro.Add(rr);

        if (righeLibro.Count < 2)
        {
            Debug.LogWarning($"DiarioPaginaDestra: dentro \"{libro.name}\" non trovo almeno 2 righe che iniziano con " +
                             $"\"{prefissoRighe}\". Uso il RectTransform di questo oggetto sullo schermo.", this);
            return false;
        }

        // Tutto si misura nello spazio del padre delle righe (la cerniera della pagina),
        // così il risultato non dipende da come è girato il libro in questo momento.
        Transform padre = righeLibro[0].transform.parent != null ? righeLibro[0].transform.parent : righeLibro[0].transform;
        Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity, rigaPiuLunga = Vector3.zero;
        foreach (Renderer rr in righeLibro)
        {
            Bounds b = BoundsLocali(rr);
            Vector3 rMin = Vector3.positiveInfinity, rMax = Vector3.negativeInfinity;
            for (int k = 0; k < 8; k++)
            {
                Vector3 segno = new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f);
                Vector3 p = padre.InverseTransformPoint(rr.transform.TransformPoint(b.center + Vector3.Scale(b.extents, segno)));
                rMin = Vector3.Min(rMin, p);
                rMax = Vector3.Max(rMax, p);
            }
            min = Vector3.Min(min, rMin);
            max = Vector3.Max(max, rMax);
            rigaPiuLunga = Vector3.Max(rigaPiuLunga, rMax - rMin);
        }

        // Asse più sottile = perpendicolare alla pagina; la riga è lunga in orizzontale; il resto è la verticale.
        Vector3 dim = max - min;
        int asseNormale = IndiceMinimo(dim);
        int asseOrizzontale = IndiceMassimo(rigaPiuLunga);
        if (asseOrizzontale == asseNormale) asseOrizzontale = (asseNormale + 1) % 3;
        int asseVerticale = 3 - asseNormale - asseOrizzontale;

        float larghezza = dim[asseOrizzontale];
        float altezza = dim[asseVerticale] * (1f + 2f * margineVerticale);
        if (larghezza <= 0f || altezza <= 0f) return false;

        Vector3 nLoc = Asse(asseNormale), vLoc = Asse(asseVerticale);
        Vector3 centro = (min + max) * 0.5f;

        // Il lato verso la camera e il "su" dello schermo decidono i versi.
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 centroMondo = padre.TransformPoint(centro);
            if (Vector3.Dot(padre.TransformDirection(nLoc), cam.transform.position - centroMondo) < 0f) nLoc = -nLoc;
            if (Vector3.Dot(padre.TransformDirection(vLoc), cam.transform.up) < 0f) vLoc = -vLoc;
        }
        if (capovolgi) vLoc = -vLoc;

        var go = new GameObject("DiarioPagina_Canvas", typeof(RectTransform));
        go.layer = padre.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = cam;

        const float unita = 1000f; // 1 unità del libro = 1000 unità UI (testi e immagini nitidi)
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(larghezza, altezza) * unita;
        rt.localScale = Vector3.one / unita;
        // Appena sopra le righe, dal lato della camera, per non "sparire" dentro la carta.
        rt.localPosition = centro + nLoc * (dim[asseNormale] * 0.5f + altezza * 0.01f);
        rt.rotation = Quaternion.LookRotation(-padre.TransformDirection(nLoc), padre.TransformDirection(vLoc));

        canvasLibro = rt;
        return true;
    }

    private static Bounds BoundsLocali(Renderer r)
    {
        MeshFilter mf = r.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null) return mf.sharedMesh.bounds;
        return r.localBounds;
    }

    private static Vector3 Asse(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;

    private static int IndiceMinimo(Vector3 v) => v.x <= v.y && v.x <= v.z ? 0 : v.y <= v.z ? 1 : 2;

    private static int IndiceMassimo(Vector3 v) => v.x >= v.y && v.x >= v.z ? 0 : v.y >= v.z ? 1 : 2;

    // ------------------------------------------------------------------ stato e aggiornamento

    private void Aggiorna()
    {
        if (!isActiveAndEnabled || righe.Count == 0) return;

        float attesa = 0f;
        for (int i = 0; i < righe.Count && i < sezioni.Length; i++)
        {
            Riga r = righe[i];
            Stato s = CalcolaStato(i, soloNonno: false);

            if (s.firma == r.firmaMostrata)
            {
                if (r.anim != null)
                {
                    StopCoroutine(r.anim);
                    r.anim = null;
                    r.firmaInArrivo = null;
                }
                Applica(i, s); // aggiorna solo l'indicazione della prossima meta
                continue;
            }

            if (r.anim != null && r.firmaInArrivo == s.firma) continue; // la sta già riscrivendo
            if (r.anim != null) StopCoroutine(r.anim);

            r.firmaInArrivo = s.firma;
            r.anim = StartCoroutine(Riscrivi(i, s, attesa));
            attesa += 0.35f; // più righe cambiate: si scrivono una dopo l'altra
        }
    }

    private Stato CalcolaStato(int indice, bool soloNonno)
    {
        Sezione sezione = sezioni[indice];
        Tappa[] tappe = sezione.tappe ?? Array.Empty<Tappa>();
        var stato = new Stato();
        var firma = new StringBuilder();
        int fatte = 0;

        foreach (Tappa t in tappe)
        {
            bool ok = !soloNonno && DiarioProgressi.IsCompletata(t.id);
            Sprite fotoScattata = null;
            bool conFoto = ok && DiarioProgressi.TryGetFoto(t.id, out fotoScattata);
            firma.Append(ok ? (conFoto ? 'F' : '1') : '0');
            if (!ok) continue;
            fatte++;
            stato.immagine = conFoto ? fotoScattata : ImmagineTappa(t);
        }

        stato.nipote = fatte > 0;
        stato.firma = firma.ToString();
        if (!stato.nipote)
            stato.immagine = sezione.disegnoNonno != null ? sezione.disegnoNonno : DaRisorse(sezione.risorsaNonno);
        stato.prossima = !soloNonno && indice == IndiceProssimaMeta();
        stato.corpo = ComponiCorpo(sezione, tappe, stato, soloNonno);
        return stato;
    }

    private int IndiceProssimaMeta()
    {
        for (int i = 0; i < sezioni.Length; i++)
        {
            Tappa[] tappe = sezioni[i].tappe;
            if (tappe == null) continue;
            foreach (Tappa t in tappe)
                if (!DiarioProgressi.IsCompletata(t.id)) return i;
        }
        return -1;
    }

    private string ComponiCorpo(Sezione sezione, Tappa[] tappe, Stato stato, bool soloNonno)
    {
        var sb = new StringBuilder();

        if (!stato.nipote)
        {
            if (!string.IsNullOrEmpty(etichettaNonno)) sb.Append("<b>").Append(etichettaNonno).Append("</b> ");
            sb.Append("<i>").Append(sezione.ricordoNonno).Append("</i>");
            if (stato.prossima && evidenziaProssimaMeta && !string.IsNullOrEmpty(sezione.obiettivo))
                sb.Append("\n<size=88%><b>» ").Append(sezione.obiettivo).Append("</b></size>");
            return sb.ToString();
        }

        if (!string.IsNullOrEmpty(etichettaNipote)) sb.Append("<b>").Append(etichettaNipote).Append("</b> ");
        Color c = inchiostroNipote;
        string sbiadito = "#" + ColorUtility.ToHtmlStringRGBA(new Color(c.r, c.g, c.b, 0.45f));
        bool prima = true;
        foreach (Tappa t in tappe)
        {
            bool ok = !soloNonno && DiarioProgressi.IsCompletata(t.id);
            if (!ok && string.IsNullOrEmpty(t.daFare)) continue;
            if (!prima) sb.Append('\n');
            prima = false;
            if (ok) sb.Append(t.fatto);
            else sb.Append("<color=").Append(sbiadito).Append(">» ").Append(t.daFare).Append("</color>");
        }
        return sb.ToString();
    }

    private void Applica(int indice, Stato s)
    {
        Riga r = righe[indice];
        r.gruppo.alpha = 1f;
        r.cornice.localScale = Vector3.one;

        r.titolo.text = sezioni[indice].titolo;
        r.titolo.color = coloreTitolo;
        r.corpo.text = s.corpo;
        r.corpo.color = s.nipote ? inchiostroNipote : inchiostroNonno;
        r.corpo.maxVisibleCharacters = 99999;

        r.immagine.sprite = s.immagine;
        r.immagine.color = Color.white;
        r.immagine.enabled = s.immagine != null;

        // Nonno: disegno direttamente sulla carta.
        // Nipote: polaroid color crema, un po' storta, con due pezzi di scotch.
        bool polaroid = s.nipote;
        r.sfondo.color = polaroid ? colorePolaroid : Color.clear;
        r.nastroA.enabled = r.nastroB.enabled = polaroid;
        r.nastroA.color = r.nastroB.color = coloreNastro;
        r.cornice.localRotation = Quaternion.Euler(0f, 0f, polaroid ? r.rotazione : 0f);

        if (polaroid)
        {
            // Bordo polaroid (più largo sotto): la cornice è più "alta" così la foto resta 4:3.
            const float x0 = 0.06f, x1 = 0.94f, y0 = 0.16f, y1 = 0.94f;
            r.fitter.aspectRatio = AspettoFoto * (y1 - y0) / (x1 - x0);
            Stira(r.foto, new Vector2(x0, y0), new Vector2(x1, y1));
        }
        else
        {
            r.fitter.aspectRatio = AspettoFoto;
            Stira(r.foto, Vector2.zero, Vector2.one);
        }
    }

    private IEnumerator Riscrivi(int indice, Stato s, float attesa)
    {
        Riga r = righe[indice];

        for (float t = 0f; t < attesa; t += Time.unscaledDeltaTime)
            yield return null;

        // 1) La vecchia riga sbiadisce.
        float alfaIniziale = r.gruppo.alpha;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f)
        {
            r.gruppo.alpha = Mathf.Lerp(alfaIniziale, 0f, t);
            yield return null;
        }

        // 2) La foto viene "appoggiata" sulla pagina.
        Applica(indice, s);
        r.gruppo.alpha = 0f;
        r.corpo.maxVisibleCharacters = 0;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.45f)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            r.gruppo.alpha = k;
            r.cornice.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, k);
            yield return null;
        }
        r.gruppo.alpha = 1f;
        r.cornice.localScale = Vector3.one;

        // 3) Il testo si scrive lettera per lettera.
        r.corpo.ForceMeshUpdate();
        int totale = r.corpo.textInfo.characterCount;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / durataScrittura)
        {
            r.corpo.maxVisibleCharacters = Mathf.CeilToInt(totale * t);
            yield return null;
        }
        r.corpo.maxVisibleCharacters = 99999;

        r.firmaMostrata = s.firma;
        r.firmaInArrivo = null;
        r.anim = null;
    }

    // ------------------------------------------------------------------ immagini

    private Sprite ImmagineTappa(Tappa t)
    {
        return t.immagine != null ? t.immagine : DaRisorse("nipote_" + DiarioProgressi.Normalizza(t.id));
    }

    // Carica da Assets/.../Resources/Diario/. Funziona sia se il PNG è importato come
    // Sprite sia come Texture normale.
    private Sprite DaRisorse(string nome)
    {
        if (string.IsNullOrEmpty(nome)) return null;
        if (cacheRisorse.TryGetValue(nome, out Sprite s) && s != null) return s;

        s = Resources.Load<Sprite>("Diario/" + nome);
        if (s == null)
        {
            Texture2D tex = Resources.Load<Texture2D>("Diario/" + nome);
            if (tex != null)
                s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
        cacheRisorse[nome] = s;
        return s;
    }

    // ------------------------------------------------------------------ testi predefiniti
    // Per vederli su un componente già esistente: menu ⋮ del componente > Reset.

    private static Sezione[] SezioniPredefinite()
    {
        return new[]
        {
            new Sezione
            {
                titolo = "I · Peter's house",
                ricordoNonno = "At Peter's we filled our baskets with mushrooms in a single afternoon.",
                obiettivo = "Go to Peter's house",
                risorsaNonno = "nonno_funghi",
                tappe = new[]
                {
                    new Tappa
                    {
                        id = DiarioProgressi.Funghi,
                        fatto = "The woods are dry and mushrooms are rare: I helped Peter find them.",
                        daFare = "Help Peter find mushrooms"
                    },
                    new Tappa
                    {
                        id = DiarioProgressi.Tetto,
                        fatto = "I found the planks in the bushes and fixed his roof against the rain.",
                        daFare = "Find the planks for the roof"
                    }
                }
            },
            new Sezione
            {
                titolo = "II · Noah's bridge",
                ricordoNonno = "With Noah we crossed the bridge to the bench across the river.",
                obiettivo = "Meet Noah by the river",
                risorsaNonno = "nonno_ponte",
                tappe = new[]
                {
                    new Tappa
                    {
                        id = DiarioProgressi.Ponte,
                        fatto = "The bridge was broken: I repaired it, and Noah and I reached the bench again.",
                        daFare = "Repair the bridge"
                    }
                }
            },
            new Sezione
            {
                titolo = "III · The ancient tree",
                ricordoNonno = "I used to lie down and rest in the shade of the ancient tree.",
                obiettivo = "Reach the ancient tree",
                risorsaNonno = "nonno_albero",
                tappe = new[]
                {
                    new Tappa
                    {
                        id = DiarioProgressi.Cervo,
                        fatto = "The ancient tree has fallen and trapped a deer: I set it free.",
                        daFare = "Free the deer"
                    }
                }
            }
        };
    }
}
