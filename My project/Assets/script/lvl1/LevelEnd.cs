using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PassaggioLivello : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform giocatore;
    [SerializeField] private GameObject testoProssimoLivello;

    [Header("Scene to load")]
    [SerializeField] private string nomeScenaSuccessiva;

    private readonly HashSet<Collider> colliderDentro = new();
    private bool caricamentoInCorso;
    private LevelExitQuestGate questGate;
    private string blockedExitReason = "";
    private GUIStyle blockedExitStyle;

    private void Awake()
    {
        questGate = new LevelExitQuestGate(gameObject.scene, nomeScenaSuccessiva);
        if (testoProssimoLivello != null)
            testoProssimoLivello.SetActive(false);
    }

    private bool CheckExit()
    {
        if (questGate == null)
            questGate = new LevelExitQuestGate(gameObject.scene, nomeScenaSuccessiva);
        bool allowed = questGate.CanLeave(out blockedExitReason);
        // Preserve the original prompt unchanged; the locked message replaces it.
        if (testoProssimoLivello != null && testoProssimoLivello.activeSelf != allowed)
            testoProssimoLivello.SetActive(allowed);
        return allowed;
    }

    private void OnGUI()
    {
        // List missing tasks only while inside the end zone, not throughout the map.
        if (caricamentoInCorso || colliderDentro.Count == 0 || string.IsNullOrEmpty(blockedExitReason)) return;
        bool level01 = string.Equals(gameObject.scene.name, "Scene_lvl1", System.StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(gameObject.scene.name, "scene1", System.StringComparison.OrdinalIgnoreCase);
        if (blockedExitStyle == null)
            blockedExitStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = level01 ? 18 : 14
            };
        float width = Mathf.Min(level01 ? 560f : 460f, Screen.width - 24f);
        float height = blockedExitStyle.CalcHeight(new GUIContent(blockedExitReason), width) + 10f;
        GUI.Box(new Rect((Screen.width - width) * .5f,
            Mathf.Max(12f, Screen.height * .68f - height * .5f), width, height),
            blockedExitReason, blockedExitStyle);
    }

    private void Update()
    {
        if (caricamentoInCorso || colliderDentro.Count == 0)
            return;

        if (!CheckExit()) return;

        if (Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            CaricaScenaSuccessiva();
        }
    }

    private bool AppartieneAlGiocatore(Collider other)
    {
        if (giocatore == null)
            return false;

        return other.transform == giocatore ||
               other.transform.IsChildOf(giocatore);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!AppartieneAlGiocatore(other))
            return;

        colliderDentro.Add(other);
        CheckExit();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!colliderDentro.Remove(other))
            return;

        if (colliderDentro.Count == 0 &&
            testoProssimoLivello != null)
        {
            testoProssimoLivello.SetActive(false);
        }
    }

    private void CaricaScenaSuccessiva()
    {
        // Guard the real loading method as well as the prompt.
        if (!CheckExit()) return;
        if (string.IsNullOrWhiteSpace(nomeScenaSuccessiva))
        {
            Debug.LogError(
                "Enter the name of the next scene in the Inspector.",
                this
            );
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(nomeScenaSuccessiva))
        {
            Debug.LogError(
                $"The scene '{nomeScenaSuccessiva}' cannot be loaded. " +
                "Check the name and the Scene List in the Build Profile.",
                this
            );
            return;
        }

        caricamentoInCorso = true;

        if (testoProssimoLivello != null)
            testoProssimoLivello.SetActive(false);

        SceneManager.LoadSceneAsync(nomeScenaSuccessiva);
    }

    private void OnDisable()
    {
        colliderDentro.Clear();

        if (testoProssimoLivello != null)
            testoProssimoLivello.SetActive(false);
    }
}
