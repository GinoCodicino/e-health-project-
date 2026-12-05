using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Level 02 wind without replacing materials or shaders. Visual-only copies
/// share the original meshes and materials; collision and scene objects stay still.
/// Reuses the WindSystem direction and gust strength already used by audio/particles.
/// </summary>
[DisallowMultipleComponent]
public sealed class Level02VegetationWind : MonoBehaviour
{
    [Header("Collegamenti")]
    [SerializeField] private Transform environment;

    [Header("Ampiezza del movimento (metri alla punta)")]
    [Range(0f, 1f)] [SerializeField] private float alberi = 0.50f;
    [Range(0f, 0.5f)] [SerializeField] private float erba = 0.15f;
    [Range(0f, 0.3f)] [SerializeField] private float alberiSecchi = 0.06f;

    [Header("Prestazioni")]
    [Min(20f)] [SerializeField] private float distanzaAnimazione = 160f;

    private sealed class Plant
    {
        public Transform pivot;
        public Vector3 position;
        public float height;
        public float phase;
        public int type;
        public bool moving;
    }

    private sealed class SavedRenderer
    {
        public MeshRenderer original;
        public bool forceRenderingOff;
    }

    private sealed class SavedLod
    {
        public LODGroup group;
        public LOD[] original;
    }

    private readonly List<Plant> plants = new List<Plant>();
    private readonly List<SavedRenderer> originals = new List<SavedRenderer>();
    private readonly List<SavedLod> lods = new List<SavedLod>();
    private bool started;

    private void Start()
    {
        started = true;
        Apply();
    }

    private void OnEnable()
    {
        if (started) Apply();
    }

    private void Apply()
    {
        if (plants.Count > 0) return;
        if (environment == null)
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                if (root.name == "Environment") { environment = root.transform; break; }
        }

        if (environment == null || environment.gameObject.scene != gameObject.scene)
        {
            Debug.LogError("[Vento livello 2] Assegna Environment della stessa scena.", this);
            return;
        }

        // Snapshot the existing hierarchy before creating any visual copies.
        Transform[] groups = environment.GetComponentsInChildren<Transform>(true);
        foreach (Transform group in groups)
        {
            if (group.parent == null || group.parent.name != "Bosco_Generato") continue;
            bool grass = group.name == "Erba";
            if (!grass && group.name != "Alberi") continue;

            foreach (Transform plant in group)
            {
                if (!plant.gameObject.activeInHierarchy) continue;
                int type = grass ? 1 : (plant.name.IndexOf("OldTree", StringComparison.OrdinalIgnoreCase) >= 0 ? 2 : 0);
                AddPlant(plant, type);
            }
        }

        Debug.Log($"[Vento livello 2] {plants.Count} piante, {originals.Count} renderer, materiali ORIGINALI conservati.", this);
    }

    private void AddPlant(Transform root, int type)
    {
        MeshRenderer[] sources = root.GetComponentsInChildren<MeshRenderer>(false);
        if (sources.Length == 0) return;

        // All meshes and LODs share one pivot at the bottom of the plant.
        Bounds bounds = default;
        bool hasBounds = false;
        foreach (MeshRenderer source in sources)
        {
            MeshFilter filter = source.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) continue;
            if (!hasBounds) { bounds = source.bounds; hasBounds = true; }
            else bounds.Encapsulate(source.bounds);
        }
        if (!hasBounds || bounds.size.y < 0.001f) return;

        LODGroup[] groups = root.GetComponentsInChildren<LODGroup>(false);
        // Do not duplicate an external renderer referenced by another hierarchy.
        foreach (LODGroup group in groups)
            foreach (LOD lod in group.GetLODs())
                foreach (Renderer renderer in lod.renderers)
                    if (renderer != null && !renderer.transform.IsChildOf(root) && renderer.transform != root)
                        return;

        Vector3 position = new Vector3(root.position.x, bounds.min.y, root.position.z);
        Transform pivot = NewTransform("_WindVisual", root);
        pivot.position = position;

        // Exact copy of the original local transform chain: works for imported
        // trees whose trunk and leaves have different rotations and scales.
        Transform mirrorRoot = NewTransform("_Visual", pivot);
        mirrorRoot.localPosition = -pivot.localPosition;
        var mirrors = new Dictionary<Transform, Transform> { { root, mirrorRoot } };
        var rendererMap = new Dictionary<Renderer, Renderer>();
        var block = new MaterialPropertyBlock();

        foreach (MeshRenderer source in sources)
        {
            MeshFilter filter = source.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) continue;

            Transform mirror = Mirror(source.transform, root, mirrors);
            mirror.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            MeshRenderer visual = mirror.gameObject.AddComponent<MeshRenderer>();
            // Do not copy any physics, gameplay scripts or material instances.
            visual.sharedMaterials = source.sharedMaterials;
            visual.enabled = source.enabled;
            visual.forceRenderingOff = source.forceRenderingOff;
            visual.shadowCastingMode = source.shadowCastingMode;
            visual.receiveShadows = source.receiveShadows;
            visual.lightProbeUsage = source.lightProbeUsage;
            visual.reflectionProbeUsage = source.reflectionProbeUsage;
            visual.probeAnchor = source.probeAnchor;
            visual.lightProbeProxyVolumeOverride = source.lightProbeProxyVolumeOverride;
            visual.motionVectorGenerationMode = source.motionVectorGenerationMode;
            visual.renderingLayerMask = source.renderingLayerMask;
            visual.allowOcclusionWhenDynamic = source.allowOcclusionWhenDynamic;
            visual.sortingLayerID = source.sortingLayerID;
            visual.sortingOrder = source.sortingOrder;
            visual.lightmapIndex = source.lightmapIndex;
            visual.lightmapScaleOffset = source.lightmapScaleOffset;
            visual.realtimeLightmapIndex = source.realtimeLightmapIndex;
            visual.realtimeLightmapScaleOffset = source.realtimeLightmapScaleOffset;
            visual.localBounds = source.localBounds;

            block.Clear();
            source.GetPropertyBlock(block);
            if (!block.isEmpty) visual.SetPropertyBlock(block);
            for (int i = 0; i < source.sharedMaterials.Length; i++)
            {
                block.Clear();
                source.GetPropertyBlock(block, i);
                if (!block.isEmpty) visual.SetPropertyBlock(block, i);
            }

            rendererMap.Add(source, visual);
            originals.Add(new SavedRenderer { original = source, forceRenderingOff = source.forceRenderingOff });
            source.forceRenderingOff = true;
        }

        // Preserve the original LOD thresholds and transitions.
        foreach (LODGroup group in groups)
        {
            LOD[] oldLevels = group.GetLODs();
            LOD[] newLevels = new LOD[oldLevels.Length];
            for (int i = 0; i < oldLevels.Length; i++)
            {
                newLevels[i] = oldLevels[i];
                Renderer[] oldRenderers = oldLevels[i].renderers;
                Renderer[] newRenderers = (Renderer[])oldRenderers.Clone();
                for (int j = 0; j < newRenderers.Length; j++)
                    if (oldRenderers[j] != null && rendererMap.TryGetValue(oldRenderers[j], out Renderer visual))
                        newRenderers[j] = visual;
                newLevels[i].renderers = newRenderers;
            }
            lods.Add(new SavedLod { group = group, original = oldLevels });
            group.SetLODs(newLevels);
        }

        plants.Add(new Plant
        {
            pivot = pivot, position = position, height = bounds.size.y,
            type = type, phase = position.x * 0.19f + position.z * 0.13f
        });
    }

    private static Transform NewTransform(string objectName, Transform parent)
    {
        var go = new GameObject(objectName);
        go.layer = parent.gameObject.layer;
        go.hideFlags = HideFlags.DontSave;
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static Transform Mirror(Transform source, Transform root,
        Dictionary<Transform, Transform> map)
    {
        if (map.TryGetValue(source, out Transform existing)) return existing;
        Transform parent = Mirror(source.parent, root, map);
        Transform copy = NewTransform(source.name, parent);
        copy.gameObject.layer = source.gameObject.layer;
        copy.localPosition = source.localPosition;
        copy.localRotation = source.localRotation;
        copy.localScale = source.localScale;
        map[source] = copy;
        return copy;
    }

    private void LateUpdate()
    {
        WindSystem wind = WindSystem.Instance;
        if (wind == null) return;

        Vector3 direction = wind.Direction;
        if (direction.sqrMagnitude < 0.001f) return;
        float strength = Mathf.Max(0f, wind.Strength);
        Vector3 worldAxis = Vector3.Cross(Vector3.up, direction).normalized;
        float time = Time.time;
        Camera camera = Camera.main;
        float maxDistanceSquared = distanzaAnimazione * distanzaAnimazione;

        foreach (Plant plant in plants)
        {
            if (plant.pivot == null || !plant.pivot.gameObject.activeInHierarchy) continue;
            if (camera != null && (camera.transform.position - plant.position).sqrMagnitude > maxDistanceSquared)
            {
                if (plant.moving) plant.pivot.localRotation = Quaternion.identity;
                plant.moving = false;
                continue;
            }

            float amplitude = plant.type == 1 ? erba : plant.type == 2 ? alberiSecchi : alberi;
            float frequency = plant.type == 1 ? 2.4f : 0.9f;
            float wave = Mathf.Sin(time * frequency + plant.phase) * 0.75f
                         + Mathf.Sin(time * frequency * 1.63f + plant.phase * 0.81f) * 0.25f;
            float displacement = amplitude * strength * (0.4f + 0.6f * wave);
            float angle = Mathf.Atan2(displacement, plant.height) * Mathf.Rad2Deg;
            float maxAngle = plant.type == 1 ? 15f : 5f;
            Vector3 axis = plant.pivot.parent.InverseTransformDirection(worldAxis);
            plant.pivot.localRotation = Quaternion.AngleAxis(Mathf.Clamp(angle, -maxAngle, maxAngle), axis);
            plant.moving = true;
        }
    }

    private void OnDisable()
    {
        foreach (SavedLod saved in lods)
            if (saved.group != null) saved.group.SetLODs(saved.original);

        foreach (SavedRenderer saved in originals)
            if (saved.original != null) saved.original.forceRenderingOff = saved.forceRenderingOff;

        foreach (Plant plant in plants)
            if (plant.pivot != null)
            {
                plant.pivot.gameObject.SetActive(false);
                Destroy(plant.pivot.gameObject);
            }

        lods.Clear();
        originals.Clear();
        plants.Clear();
    }
}
