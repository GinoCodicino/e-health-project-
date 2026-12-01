using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// "Macchina fotografica" del nipote: quando la tappa indicata viene completata,
/// scatta una foto VERA della scena da questo punto e la incolla nel diario
/// (es. il ponte appena riparato).
///
/// Come si usa:
///  1. Crea un GameObject vuoto (es. "FotoPonte") e aggiungi questo script.
///  2. Scrivi l'id della tappa (funghi, tetto, ponte, cervo).
///  3. Nella Scene view inquadra il ponte come vuoi che appaia nella foto,
///     seleziona "FotoPonte" e premi Ctrl+Shift+F (GameObject > Align With View).
///     Il riquadro giallo (gizmo) mostra cosa verrà fotografato.
/// Se non metti nessun punto foto, il diario usa il disegno di riserva della tappa.
/// </summary>
[DisallowMultipleComponent]
public class DiarioPuntoFoto : MonoBehaviour
{
    [Tooltip("Id della tappa: funghi, tetto, ponte, cervo")]
    [SerializeField] private string idTappa = DiarioProgressi.Ponte;

    [Tooltip("Secondi di attesa dopo il completamento, per lasciar finire animazioni o comparse (es. le assi del ponte).")]
    [SerializeField, Min(0f)] private float ritardo = 1.5f;

    [SerializeField, Range(20f, 90f)] private float campoVisivo = 60f;
    [SerializeField] private Vector2Int risoluzione = new Vector2Int(640, 480);

    [Tooltip("Layer da NON fotografare (il layer UI è già escluso).")]
    [SerializeField] private LayerMask escludi = 0;

    public string IdTappa => idTappa;

    private void OnEnable() => DiarioProgressi.RegistraPuntoFoto(this);
    private void OnDisable() => DiarioProgressi.RimuoviPuntoFoto(this);

    public void Scatta(Action<Sprite> quandoPronta)
    {
        StartCoroutine(ScattaRoutine(quandoPronta));
    }

    private IEnumerator ScattaRoutine(Action<Sprite> quandoPronta)
    {
        // Tempo reale: funziona anche se il gioco è in pausa (timeScale = 0) durante un dialogo.
        if (ritardo > 0f) yield return new WaitForSecondsRealtime(ritardo);

        int w = Mathf.Max(64, risoluzione.x);
        int h = Mathf.Max(64, risoluzione.y);
        RenderTexture rt = RenderTexture.GetTemporary(w, h, 24);

        var go = new GameObject("DiarioFotoCamera") { hideFlags = HideFlags.HideAndDontSave };
        Camera cam = go.AddComponent<Camera>();

        Camera principale = Camera.main;
        if (principale != null)
        {
            cam.CopyFrom(principale); // cielo, colori, distanze... come la camera del gioco
            var datiSorgente = principale.GetComponent<UniversalAdditionalCameraData>();
            if (datiSorgente != null)
            {
                var dati = cam.GetUniversalAdditionalCameraData();
                dati.renderType = CameraRenderType.Base;
                dati.renderPostProcessing = datiSorgente.renderPostProcessing;
                dati.antialiasing = datiSorgente.antialiasing;
                dati.renderShadows = datiSorgente.renderShadows;
            }
        }

        cam.transform.SetPositionAndRotation(transform.position, transform.rotation);
        cam.fieldOfView = campoVisivo;
        cam.aspect = (float)w / h;
        cam.depth = -100f;
        cam.targetTexture = rt;

        int mask = cam.cullingMask & ~escludi.value;
        int layerUI = LayerMask.NameToLayer("UI");
        if (layerUI >= 0) mask &= ~(1 << layerUI);
        cam.cullingMask = mask;

        // La camera disegna nella RenderTexture durante il normale rendering del frame.
        yield return null;
        yield return new WaitForEndOfFrame();

        RenderTexture precedente = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false) { name = "DiarioFoto_" + idTappa };
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = precedente;

        cam.targetTexture = null;
        Destroy(go);
        RenderTexture.ReleaseTemporary(rt);

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = tex.name;
        quandoPronta?.Invoke(sprite);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
        Matrix4x4 prima = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        float aspetto = risoluzione.x / (float)Mathf.Max(1, risoluzione.y);
        Gizmos.DrawFrustum(Vector3.zero, campoVisivo, 6f, 0.3f, aspetto);
        Gizmos.matrix = prima;
    }
}
