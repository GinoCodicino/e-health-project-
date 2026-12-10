using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

// Add to an independent GameObject in Scene_lvl1, never to the shared player prefab.
// This adapter only writes diary progress; it never modifies the quests or their markers.
[DisallowMultipleComponent]
public sealed class Level01JournalProgress : MonoBehaviour
{
    public const string VegetableGarden = "lvl1_vegetable_garden";
    public const string GreenPastures = "lvl1_green_pastures";
    public const string WoodlandWalk = "lvl1_woodland_walk";

    [Header("Missioni del livello 1")]
    [SerializeField] private Anziana anziana;
    [SerializeField] private Malgaro malgaro;
    [SerializeField] private Inventore inventore;

    [Header("Pagina del diario (solo istanza nella scena 1)")]
    [SerializeField] private DiarioPaginaDestra paginaDiario;

    public const string VegetableGardenDone = VegetableGarden + "_done";
    public const string GreenPasturesDone = GreenPastures + "_done";
    public const string WoodlandWalkDone = WoodlandWalk + "_done";

    private Inventore inventoreCollegato;

    private T FindInThisScene<T>() where T : Component
    {
        T result = null;
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            foreach (T candidate in root.GetComponentsInChildren<T>(true))
            {
                // If several matches exist, require an explicit Inspector reference.
                if (result != null) return null;
                result = candidate;
            }
        }
        return result;
    }

    private void OnEnable()
    {
        if (anziana == null) anziana = FindInThisScene<Anziana>();
        if (malgaro == null) malgaro = FindInThisScene<Malgaro>();
        if (inventore == null) inventore = FindInThisScene<Inventore>();
        if (anziana == null || anziana.gameObject.scene != gameObject.scene || anziana.punto == null)
            Debug.LogWarning("[Diario livello 1] Riferimento Anziana/Punto Torrente da controllare.", this);
        if (malgaro == null || malgaro.gameObject.scene != gameObject.scene || malgaro.punto == null)
            Debug.LogWarning("[Diario livello 1] Riferimento Malgaro/Punto Minigioco da controllare.", this);
        if (inventore != null && inventore.gameObject.scene == gameObject.scene && inventore.onMissioneIniziata != null)
        {
            inventoreCollegato = inventore;
            inventoreCollegato.onMissioneIniziata.AddListener(OnWoodlandAccepted);
            inventoreCollegato.onMissioneCompletata?.AddListener(OnWoodlandCompleted);
        }
        else Debug.LogWarning("[Diario livello 1] Riferimento Inventore/evento iniziale da controllare.", this);
    }

    private void OnDisable()
    {
        if (inventoreCollegato != null && inventoreCollegato.onMissioneIniziata != null)
            inventoreCollegato.onMissioneIniziata.RemoveListener(OnWoodlandAccepted);
        if (inventoreCollegato != null)
            inventoreCollegato.onMissioneCompletata?.RemoveListener(OnWoodlandCompleted);
        inventoreCollegato = null;
    }

    private void LateUpdate()
    {
        // A mission can be accepted or completed independently of the others.
        if (anziana != null && anziana.gameObject.scene == gameObject.scene && anziana.punto != null)
        {
            if (anziana.punto.abilitato || anziana.punto.completato)
                CompleteOnce(VegetableGarden);
            // Il minigioco vinto non basta: l'acqua va riportata all'NPC.
            if (anziana.punto.completato && anziana.AcquaConsegnata)
                CompleteOnce(VegetableGardenDone);
        }

        if (malgaro != null && malgaro.gameObject.scene == gameObject.scene && malgaro.punto != null)
        {
            PuntoMinigioco punto = malgaro.punto;
            if (punto.abilitato || punto.completato)
                CompleteOnce(GreenPastures);

            // Winning the memory game is not enough: the calf must be delivered.
            VitellinoRaccoglibile calf = malgaro.vitellino;
            if (calf == null && punto.minigioco != null)
                calf = punto.minigioco.vitellino;
            if (punto.completato && calf != null && calf.consegnato)
                CompleteOnce(GreenPasturesDone);
        }
    }

    private void OnWoodlandAccepted() => CompleteOnce(WoodlandWalk);

    private void OnWoodlandCompleted()
    {
        CompleteOnce(WoodlandWalk);
        CompleteOnce(WoodlandWalkDone);
    }

    private static void CompleteOnce(string id)
    {
        if (!DiarioProgressi.IsCompletata(id)) DiarioProgressi.Completa(id);
    }

#if UNITY_EDITOR
    // Run once in Edit Mode to populate the existing page instance. Does NOT edit
    // the DiarioPaginaDestra script or its shared prefab asset.
    [ContextMenu("Configura testi diario livello 1")]
    private void ConfigurePage()
    {
        if (Application.isPlaying || !gameObject.scene.IsValid() ||
            !string.Equals(gameObject.scene.name, "Scene_lvl1", System.StringComparison.OrdinalIgnoreCase) ||
            EditorUtility.IsPersistent(this))
        {
            Debug.LogWarning("Apri Scene_lvl1 e usa il comando fuori da Play Mode.", this);
            return;
        }

        DiarioPaginaDestra page = paginaDiario != null ? paginaDiario : FindInThisScene<DiarioPaginaDestra>();
        if (page == null || page.gameObject.scene != gameObject.scene || EditorUtility.IsPersistent(page))
        {
            Debug.LogError("Assegna il componente DiarioPaginaDestra della scena 1 (non un prefab del Project).", this);
            return;
        }

        var data = new SerializedObject(page);
        var sections = data.FindProperty("sezioni");
        if (sections == null || !sections.isArray)
        {
            Debug.LogError("Struttura DiarioPaginaDestra diversa dalla versione del livello 2.", page);
            return;
        }

        try
        {
            sections.arraySize = 3;
            SetSection(sections.GetArrayElementAtIndex(0), VegetableGarden, VegetableGardenDone,
                "I · The vegetable garden",
                "Today, I was welcomed by a kind old lady who proudly showed me her beautiful vegetable garden. She told me all about the plants she grows.",
                "The old lady needs water from the dwindling stream.",
                "I collected clean water and brought it back to her.",
                "Meet the old lady", "Collect water and bring it back");
            SetSection(sections.GetArrayElementAtIndex(1), GreenPastures, GreenPasturesDone,
                "II · The green pastures",
                "I remember the beautiful green pastures surrounding the village, where cows and little calves used to graze freely.",
                "The shepherd asked me to find his missing calf.",
                "I brought the calf safely back to him.",
                "Meet the shepherd", "Find and return the calf");
            SetSection(sections.GetArrayElementAtIndex(2), WoodlandWalk, WoodlandWalkDone,
                "III · The woodland walk",
                "I used to love walking through the woods near the village. They were full of wonderful creatures and ancient trees.",
                "The inventor needs sticks to build a shelter for wildlife.",
                "Together we built a safe shelter for the woodland creatures.",
                "Meet the inventor in the woods", "Collect sticks and build a shelter");

            // No single suggested first NPC in a level with independent quests.
            var nextObjective = data.FindProperty("evidenziaProssimaMeta");
            if (nextObjective != null) nextObjective.boolValue = false;

            var pastLabel = data.FindProperty("etichettaNonno");
            if (pastLabel != null) pastLabel.stringValue = "Grandfather's diary – Past";
            var presentLabel = data.FindProperty("etichettaNipote");
            if (presentLabel != null) presentLabel.stringValue = "Present – Grandchild";
            var debugKeys = data.FindProperty("tastiDebug");
            if (debugKeys != null) debugKeys.boolValue = false;

            Undo.RecordObject(page, "Configura diario livello 1");
            data.ApplyModifiedProperties();
            if (PrefabUtility.IsPartOfPrefabInstance(page))
                PrefabUtility.RecordPrefabInstancePropertyModifications(page);
            Undo.RecordObject(this, "Collega diario livello 1");
            paginaDiario = page;
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
            Debug.Log("[Diario livello 1] Tre sezioni con due tappe ciascuna configurate. Salva Scene_lvl1.", page);
        }
        catch (System.Exception exception)
        {
            // No pending changes have been applied if the expected fields are missing.
            Debug.LogError("[Diario livello 1] Configurazione non riuscita: " + exception.Message, page);
        }
    }

    private static SerializedProperty Field(SerializedProperty parent, string name)
    {
        return parent.FindPropertyRelative(name) ??
            throw new System.InvalidOperationException("Campo mancante: " + name);
    }

    private static void SetSection(SerializedProperty section, string acceptedId, string doneId,
        string title, string past, string accepted, string completed, string objective, string todo)
    {
        Field(section, "titolo").stringValue = title;
        Field(section, "ricordoNonno").stringValue = past;
        Field(section, "obiettivo").stringValue = objective;
        var milestones = Field(section, "tappe");
        bool sameId = milestones.arraySize > 0 &&
                      Field(milestones.GetArrayElementAtIndex(0), "id").stringValue == acceptedId;
        if (!sameId)
        {
            Field(section, "disegnoNonno").objectReferenceValue = null;
            Field(section, "risorsaNonno").stringValue = "";
        }

        milestones.arraySize = 2;
        SetMilestone(milestones.GetArrayElementAtIndex(0), acceptedId, accepted, "");
        SetMilestone(milestones.GetArrayElementAtIndex(1), doneId, completed, todo);
    }

    private static void SetMilestone(SerializedProperty milestone, string id, string text, string todo)
    {
        Field(milestone, "id").stringValue = id;
        Field(milestone, "fatto").stringValue = text;
        Field(milestone, "daFare").stringValue = todo;
        // The diary automatically loads Resources/Diario/nipote_<id>.png.
        // Clear inherited sprite assignments so the new matching image is used.
        Field(milestone, "immagine").objectReferenceValue = null;
    }
#endif
}
