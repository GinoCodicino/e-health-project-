using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public class AutoBoxCollider : MonoBehaviour
{
    void Reset() { FitBoxCollider(); }

    [ContextMenu("Fit Box Collider to meshes")]
    public void FitBoxCollider()
    {
        bool has = false;
        Bounds total = new Bounds();

        foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            if (mf.sharedMesh != null)
                Accumulate(mf.sharedMesh.bounds, mf.transform, ref total, ref has);

        foreach (var sm in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (sm.sharedMesh != null)
                Accumulate(sm.sharedMesh.bounds, sm.transform, ref total, ref has);

        if (!has)
        {
            Debug.LogWarning("Nessuna mesh trovata.", this);
            return;
        }

        var box = GetComponent<BoxCollider>();
        if (box == null) box = gameObject.AddComponent<BoxCollider>();

        box.center = total.center;
        box.size = total.size;

#if UNITY_EDITOR
        if (!Application.isPlaying)
            EditorUtility.SetDirty(box);
#endif
    }

    void Accumulate(Bounds b, Transform t, ref Bounds total, ref bool has)
    {
        // Matrice da t allo spazio locale di questo oggetto (senza passare dal mondo)
        Matrix4x4 m = transform.worldToLocalMatrix * t.localToWorldMatrix;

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
}
