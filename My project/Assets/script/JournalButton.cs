using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Da mettere sul bottone che apre il diario.
/// Evita un bug classico: dopo il click il bottone resta "selezionato"
/// e premendo SPAZIO o INVIO (es. per saltare) il diario si riaprirebbe da solo.
/// </summary>
[RequireComponent(typeof(Button))]
public class JournalButton : MonoBehaviour
{
    void Awake()
    {
        var button = GetComponent<Button>();

        // niente navigazione da tastiera/gamepad su questo bottone
        var nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;

        // dopo ogni click toglie la selezione
        button.onClick.AddListener(Deselect);
    }

    void Deselect()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }
}
