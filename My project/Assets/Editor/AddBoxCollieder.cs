using UnityEngine;
using UnityEditor;

public static class AddBoxColliders
{
    [MenuItem("Tools/Add Fitted Box Collider to Selection")]
    static void Run()
    {
        foreach (var obj in Selection.gameObjects)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            bool isAsset = !string.IsNullOrEmpty(path);

            GameObject root = isAsset ? PrefabUtility.LoadPrefabContents(path) : obj;

            if (!isAsset) Undo.RegisterCompleteObjectUndo(root, "Add Box Collider");

            Fit(root);

            if (isAsset)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
            else EditorUtility.SetDirty(root);
        }
    }

    static void Fit(GameObject root)
    {
        bool has = false;
        Bounds total = new Bounds();
        Matrix4x4 rootInv = root.transform.worldToLocalMatrix;

        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            Mesh mesh = null;
            if (r is MeshRenderer) mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
            else if (r is SkinnedMeshRenderer s) mesh = s.sharedMesh;
            if (mesh == null) continue;

            Matrix4x4 m = rootInv * r.transform.localToWorldMatrix;
            Bounds b = mesh.bounds;

            for (int i = 0; i < 8; i++)
            {
                Vector3 sign = new Vector3(
                    (i & 1) == 0 ? -1 : 1,
                    (i & 2) == 0 ? -1 : 1,
                    (i & 4) == 0 ? -1 : 1);
                Vector3 p = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, sign));
                if (!has) { total = new Bounds(p, Vector3.zero); has = true; }
                else total.Encapsulate(p);
            }
        }

        if (!has) { Debug.LogWarning("Nessuna mesh in " + root.name); return; }

        var box = root.GetComponent<BoxCollider>() ?? root.AddComponent<BoxCollider>();
        box.center = total.center;
        box.size = total.size;
    }
}
