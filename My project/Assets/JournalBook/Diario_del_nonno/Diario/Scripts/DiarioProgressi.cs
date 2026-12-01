using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Memoria del diario: quali tappe ha già completato il nipote e le foto scattate sul posto.
///
/// Dalle quest basta UNA riga nel punto in cui la quest è finita, per esempio:
///     DiarioProgressi.Completa(DiarioProgressi.Funghi);   // funghi trovati
///     DiarioProgressi.Completa(DiarioProgressi.Tetto);    // travi trovate, tetto riparato
///     DiarioProgressi.Completa(DiarioProgressi.Ponte);    // ponte riparato
///     DiarioProgressi.Completa(DiarioProgressi.Cervo);    // cervo liberato
///
/// Funziona anche se il diario è chiuso o la pagina è disattivata: la prossima volta
/// che il giocatore apre il libro, la riga si riscrive da sola.
/// </summary>
public static class DiarioProgressi
{
    public const string Funghi = "funghi";
    public const string Tetto = "tetto";
    public const string Ponte = "ponte";
    public const string Cervo = "cervo";

    /// <summary>Una tappa è appena stata completata (id della tappa).</summary>
    public static event Action<string> TappaCompletata;

    /// <summary>Qualcosa nel diario è cambiato (tappa completata, foto pronta, reset).</summary>
    public static event Action Cambiato;

    private static readonly HashSet<string> completate = new HashSet<string>();
    private static readonly Dictionary<string, Sprite> foto = new Dictionary<string, Sprite>();
    private static readonly Dictionary<string, DiarioPuntoFoto> puntiFoto = new Dictionary<string, DiarioPuntoFoto>();

    /// <summary>Segna una tappa come fatta. Ritorna false se era già fatta.</summary>
    public static bool Completa(string id)
    {
        id = Normalizza(id);
        if (id.Length == 0 || !completate.Add(id)) return false;

        // Se nella scena c'è un DiarioPuntoFoto per questa tappa, scatta la foto del luogo.
        if (puntiFoto.TryGetValue(id, out DiarioPuntoFoto punto) && punto != null && punto.isActiveAndEnabled)
        {
            string idFoto = id;
            punto.Scatta(sprite =>
            {
                if (sprite == null) return;
                foto[idFoto] = sprite;
                Cambiato?.Invoke();
            });
        }

        TappaCompletata?.Invoke(id);
        Cambiato?.Invoke();
        return true;
    }

    public static bool IsCompletata(string id) => completate.Contains(Normalizza(id));

    public static bool TryGetFoto(string id, out Sprite sprite)
    {
        return foto.TryGetValue(Normalizza(id), out sprite) && sprite != null;
    }

    /// <summary>Solo per test: rende di nuovo "da fare" una tappa.</summary>
    public static void Annulla(string id)
    {
        id = Normalizza(id);
        bool cambiato = completate.Remove(id) | foto.Remove(id);
        if (cambiato) Cambiato?.Invoke();
    }

    /// <summary>Solo per test: riporta il diario allo stato iniziale (solo ricordi del nonno).</summary>
    public static void Azzera()
    {
        completate.Clear();
        foto.Clear();
        Cambiato?.Invoke();
    }

    internal static void RegistraPuntoFoto(DiarioPuntoFoto punto)
    {
        string id = Normalizza(punto.IdTappa);
        if (id.Length > 0) puntiFoto[id] = punto;
    }

    internal static void RimuoviPuntoFoto(DiarioPuntoFoto punto)
    {
        string id = Normalizza(punto.IdTappa);
        if (puntiFoto.TryGetValue(id, out DiarioPuntoFoto registrato) && registrato == punto)
            puntiFoto.Remove(id);
    }

    internal static string Normalizza(string id)
    {
        return string.IsNullOrWhiteSpace(id) ? string.Empty : id.Trim().ToLowerInvariant();
    }

    // Con "Enter Play Mode Options" (senza domain reload) i campi statici sopravvivono
    // tra una Play e l'altra: li azzeriamo all'avvio.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void AzzeraAllAvvio()
    {
        completate.Clear();
        foto.Clear();
        puntiFoto.Clear();
        TappaCompletata = null;
        Cambiato = null;
    }
}
