using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

public class ReplaceObjectsTool : EditorWindow
{
    private GameObject newPrefab;
    private readonly Dictionary<string, bool> selectedObjectTypes = new Dictionary<string, bool>();
    private readonly List<GameObject> objectsToReplace = new List<GameObject>();
    private Vector2 scrollPosition;
    private int lastSelectionHash;

    [MenuItem("Tools/Sostituisci Oggetti")]
    public static void ShowWindow()
    {
        GetWindow<ReplaceObjectsTool>("Sostituisci Oggetti");
    }

    private void OnGUI()
    {
        GUILayout.Label("Sostituisci oggetti selezionati con un nuovo Prefab", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        RefreshObjectsToReplace();

        if (objectsToReplace.Count == 0)
        {
            EditorGUILayout.HelpBox("Seleziona un oggetto o un gruppo nella scena per visualizzare gli oggetti sostituibili.", MessageType.Info);
        }
        else
        {
            List<string> objectTypes = objectsToReplace
                .Select(obj => obj.name)
                .Distinct()
                .OrderBy(name => name)
                .ToList();

            EditorGUILayout.LabelField("Tipi di oggetto da sostituire", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Seleziona tutto"))
            {
                SetAllObjectTypes(objectTypes, true);
            }
            if (GUILayout.Button("Deseleziona tutto"))
            {
                SetAllObjectTypes(objectTypes, false);
            }
            EditorGUILayout.EndHorizontal();

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(Mathf.Min(180, 24 + objectTypes.Count * 22)));
            foreach (string objectType in objectTypes)
            {
                bool isSelected = selectedObjectTypes.ContainsKey(objectType) && selectedObjectTypes[objectType];
                selectedObjectTypes[objectType] = EditorGUILayout.ToggleLeft(
                    objectType + " (" + objectsToReplace.Count(obj => obj.name == objectType) + ")", isSelected);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.Space();
        }

        newPrefab = (GameObject)EditorGUILayout.ObjectField("Nuovo Prefab/Modello", newPrefab, typeof(GameObject), false);

        EditorGUILayout.Space();

        if (GUILayout.Button("Sostituisci Selezionati"))
        {
            if (newPrefab == null)
            {
                EditorUtility.DisplayDialog("Errore", "Trascina prima il nuovo Prefab nel campo apposito!", "OK");
                return;
            }

            List<GameObject> selectedObjects = objectsToReplace
                .Where(obj => selectedObjectTypes.ContainsKey(obj.name) && selectedObjectTypes[obj.name])
                .ToList();

            if (selectedObjects.Count == 0)
            {
                EditorUtility.DisplayDialog("Errore", "Seleziona almeno un tipo di oggetto da sostituire!", "OK");
                return;
            }

            foreach (GameObject oldObj in selectedObjects)
            {
                // Istanzia il nuovo oggetto mantenendo il collegamento come Prefab se applicabile
                GameObject newObj = (GameObject)PrefabUtility.InstantiatePrefab(newPrefab);
                if (newObj == null)
                {
                    newObj = Instantiate(newPrefab);
                }

                // Registra l'azione per poter fare Undo (Ctrl+Z) se necessario
                Undo.RegisterCreatedObjectUndo(newObj, "Crea nuovo oggetto");

                // Assegna genitore e coordinate esatte
                newObj.transform.SetParent(oldObj.transform.parent);
                newObj.transform.position = oldObj.transform.position;
                newObj.transform.rotation = oldObj.transform.rotation;
                newObj.transform.localScale = oldObj.transform.localScale;
                newObj.transform.SetSiblingIndex(oldObj.transform.GetSiblingIndex());

                // Distrugge il vecchio oggetto
                Undo.DestroyObjectImmediate(oldObj);
            }

            RefreshObjectsToReplace(true);
        }
    }

    private void OnSelectionChange()
    {
        RefreshObjectsToReplace(true);
        Repaint();
    }

    private void RefreshObjectsToReplace(bool force = false)
    {
        int selectionHash = Selection.gameObjects.Length;

        if (!force && selectionHash == lastSelectionHash)
        {
            return;
        }

        lastSelectionHash = selectionHash;
        HashSet<GameObject> uniqueObjects = new HashSet<GameObject>();
        foreach (GameObject selectedObject in Selection.gameObjects)
        {
            if (selectedObject.transform.childCount == 0)
            {
                uniqueObjects.Add(selectedObject);
                continue;
            }

            foreach (Transform child in selectedObject.transform)
            {
                uniqueObjects.Add(child.gameObject);
            }
        }

        objectsToReplace.Clear();
        objectsToReplace.AddRange(uniqueObjects);

        HashSet<string> availableTypes = new HashSet<string>(objectsToReplace.Select(obj => obj.name));
        foreach (string objectType in availableTypes)
        {
            if (!selectedObjectTypes.ContainsKey(objectType))
            {
                selectedObjectTypes[objectType] = true;
            }
        }

        foreach (string objectType in selectedObjectTypes.Keys.ToList())
        {
            if (!availableTypes.Contains(objectType))
            {
                selectedObjectTypes.Remove(objectType);
            }
        }
    }

    private void SetAllObjectTypes(IEnumerable<string> objectTypes, bool value)
    {
        foreach (string objectType in objectTypes)
        {
            selectedObjectTypes[objectType] = value;
        }
    }
}
