using UnityEngine;

/// <summary>
/// Collega una quest al diario SENZA toccare il codice della quest.
///
/// Mettilo su un oggetto sempre attivo (es. un vuoto "DiarioTrigger") e scegli:
///  - Quando Oggetto Si Attiva: per un oggetto che compare a quest finita
///      (es. il ponte riparato, il tetto nuovo, il pannello "quest completata").
///  - Quando Oggetto Si Disattiva O Sparisce: per un oggetto che viene spento o distrutto
///      a quest finita (es. il ponte rotto, l'albero che schiaccia il cervo).
///  - Solo Da Evento: chiama Completa() da un UnityEvent, da un Animation Event o da un altro script.
/// </summary>
public class DiarioTappaTrigger : MonoBehaviour
{
    public enum Quando
    {
        QuandoOggettoSiAttiva,
        QuandoOggettoSiDisattivaOSparisce,
        SoloDaEvento
    }

    [Tooltip("Id della tappa: funghi, tetto, ponte, cervo")]
    [SerializeField] private string idTappa = DiarioProgressi.Ponte;
    [SerializeField] private Quando quando = Quando.QuandoOggettoSiAttiva;
    [Tooltip("L'oggetto da osservare (non questo stesso oggetto).")]
    [SerializeField] private GameObject oggetto;

    private bool eraAttivo;
    private bool fatto;

    private void Start()
    {
        eraAttivo = oggetto != null && oggetto.activeInHierarchy;
    }

    private void Update()
    {
        if (fatto || quando == Quando.SoloDaEvento) return;

        // "oggetto != null" è falso anche quando l'oggetto è stato distrutto (Destroy).
        bool attivo = oggetto != null && oggetto.activeInHierarchy;

        if (quando == Quando.QuandoOggettoSiAttiva && attivo && !eraAttivo) Completa();
        else if (quando == Quando.QuandoOggettoSiDisattivaOSparisce && eraAttivo && !attivo) Completa();

        eraAttivo = attivo;
    }

    /// <summary>Segna la tappa come fatta. Si può collegare a qualsiasi UnityEvent.</summary>
    public void Completa()
    {
        if (fatto) return;
        fatto = true;
        DiarioProgressi.Completa(idTappa);
    }

    private void OnValidate()
    {
        if (oggetto == gameObject && quando != Quando.SoloDaEvento)
            Debug.LogWarning($"[{name}] DiarioTappaTrigger: osserva un ALTRO oggetto, non se stesso " +
                             "(un oggetto spento non può accorgersi di essersi spento).", this);
    }
}
