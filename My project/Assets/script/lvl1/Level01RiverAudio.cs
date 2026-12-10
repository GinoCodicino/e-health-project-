using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Acqua corrente udibile in funzione della distanza dalla superficie realmente
/// bagnata del terreno. Non modifica acqua, terreno, vento o movimento del player.
/// Aggiungere una sola volta a un GameObject vuoto della scena.
/// </summary>
[DisallowMultipleComponent]
public sealed class Level01RiverAudio : MonoBehaviour
{
    [Header("Riferimenti (ricerca automatica se vuoti)")]
    [SerializeField] private Transform player;
    [SerializeField] private Terrain terrain;
    [Tooltip("Trascina il Water sotto ENVIROMENT: il piano viene trovato tra i figli.")]
    [SerializeField] private Transform waterRoot;
    [Tooltip("Eventuali altri piani d'acqua da includere. Lascia vuoto per il fiume principale.")]
    [SerializeField] private Transform[] additionalWaterRoots = new Transform[0];

    [Header("Distanza e volume")]
    [SerializeField, Range(0f, 1f)] private float maximumVolume = .50f;
    [SerializeField, Min(0f)] private float fullVolumeDistance = 3f;
    [SerializeField, Min(4f)] private float audibleDistance = 30f;
    [SerializeField, Range(.1f, 3f)] private float fadeSeconds = .65f;
    [Tooltip("Evita piccoli avvallamenti appena coperti d'acqua.")]
    [SerializeField, Range(0f, 2f)] private float minimumWaterDepth = .08f;

    [Header("Suono")]
    [Tooltip("Facoltativo: usa una clip di fiume in loop. None = acqua generata automaticamente.")]
    [SerializeField] private AudioClip riverClip;
    [SerializeField, Range(0f, 1f)] private float directionality = .35f;

    [Header("Diagnostica (aggiornata in Play)")]
    [SerializeField] private float distanceToWater = -1f;
    [SerializeField] private float currentVolume;

    private sealed class Surface
    {
        public MeshRenderer renderer;
        public Transform transform;
        public Bounds localBounds;
        public Matrix4x4 worldToLocal;
        public Bounds worldBounds;
        public float level;
    }

    private readonly List<Surface> surfaces = new List<Surface>();
    private readonly List<Vector2> offsets = new List<Vector2>();
    private AudioSource source;
    private AudioClip generatedClip;
    private AudioLowPassFilter lowPass;
    private GameObject audioObject;
    private float nextProbe, targetVolume, targetPan, currentPan;
    private float cachedRadius = -1f;
    private Vector3 nearestWater;
    private bool waterFound;
    private bool warned;

    private void Start()
    {
        FindReferences();
        CollectSurfaces();
        BuildOffsets();
        if (terrain == null || surfaces.Count == 0 || player == null)
        {
            WarnMissing();
            return;
        }

        audioObject = new GameObject("RiverAudioSource");
        audioObject.transform.SetParent(transform, false);
        source = audioObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f; // distance is computed from the river itself
        source.dopplerLevel = 0f;
        source.reverbZoneMix = 0f;
        source.volume = 0f;
        source.priority = 140;
        source.clip = riverClip != null ? riverClip : (generatedClip = MakeRiverClip());
        lowPass = audioObject.AddComponent<AudioLowPassFilter>();
        lowPass.cutoffFrequency = 5500f;
        source.Play();

        Debug.Log("[Fiume livello 1] " + surfaces.Count + " superficie/i acqua; volume controllato dalla distanza.", this);
    }

    private void OnEnable()
    {
        nextProbe = 0f;
        if (source != null && !source.isPlaying)
        {
            source.volume = 0f;
            source.Play();
        }
    }

    private void OnDisable()
    {
        if (source != null) { source.volume = 0f; source.Stop(); }
        currentVolume = targetVolume = currentPan = targetPan = 0f;
        waterFound = false;
        distanceToWater = -1f;
    }

    private void OnDestroy()
    {
        if (source != null) { source.Stop(); source.clip = null; }
        if (generatedClip != null) Destroy(generatedClip);
        if (audioObject != null) Destroy(audioObject);
    }

    private void FindReferences()
    {
        if (player == null)
            player = FindNamedTransform("main_character");
        if (terrain == null)
        {
            foreach (Terrain t in Terrain.activeTerrains)
                if (t.gameObject.scene == gameObject.scene)
                { terrain = t; break; }
        }
        if (waterRoot == null)
        {
            // In Scene_lvl1, Water and Terrain are siblings under ENVIROMENT.
            if (terrain != null && terrain.transform.parent != null)
                waterRoot = terrain.transform.parent.Find("Water");
            if (waterRoot == null)
                waterRoot = FindNamedTransform("Water");
        }
    }

    private Transform FindNamedTransform(string objectName)
    {
        Transform match = null;
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(false))
            {
                if (!string.Equals(child.name, objectName, StringComparison.OrdinalIgnoreCase)) continue;
                if (match != null) return null; // Ambiguous: set the field in Inspector.
                match = child;
            }
        }
        return match;
    }

    private void WarnMissing()
    {
        if (warned) return;
        warned = true;
        Debug.LogWarning("[Fiume livello 1] Riferimenti mancanti. Assegna Player, Terrain e Water Root (ENVIROMENT/Water) nell'Inspector.", this);
    }

    private void CollectSurfaces()
    {
        surfaces.Clear();
        AddRoot(waterRoot);
        if (additionalWaterRoots != null)
            foreach (Transform root in additionalWaterRoots) AddRoot(root);
    }

    private void AddRoot(Transform root)
    {
        if (root == null) return;
        MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer renderer in renderers)
        {
            if (renderer == null) continue;
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) continue;
            Bounds bounds = filter.sharedMesh.bounds;
            // The scene uses the horizontal Water Plane mesh. Only select
            // flat XZ meshes here, not incidental props or vertical surfaces.
            if (bounds.size.x <= .001f || bounds.size.z <= .001f ||
                bounds.size.y > Mathf.Min(bounds.size.x, bounds.size.z) * .1f ||
                Vector3.Dot(renderer.transform.up, Vector3.up) < .95f) continue;
            bool duplicate = false;
            foreach (Surface old in surfaces)
                if (old.renderer == renderer) { duplicate = true; break; }
            if (duplicate) continue;

            var surface = new Surface
            {
                renderer = renderer,
                transform = renderer.transform,
                localBounds = bounds
            };
            RefreshSurface(surface);
            surfaces.Add(surface);
        }
    }

    private static void RefreshSurface(Surface surface)
    {
        surface.level = surface.transform.TransformPoint(surface.localBounds.center).y;
        surface.worldBounds = surface.renderer.bounds;
        surface.worldToLocal = surface.transform.worldToLocalMatrix;
    }

    // Small search around the player, sorted by horizontal distance.
    // No scene-wide scanning, no extra colliders and no per-frame raycast.
    private void BuildOffsets()
    {
        float radius = Mathf.Clamp(audibleDistance, 4f, 150f);
        cachedRadius = radius;
        offsets.Clear();
        const float minSpacing = .75f;
        float step = Mathf.Max(minSpacing, radius / 32f);
        int n = Mathf.CeilToInt(radius / step);
        for (int z = -n; z <= n; z++)
            for (int x = -n; x <= n; x++)
            {
                Vector2 offset = new Vector2(x * step, z * step);
                if (offset.sqrMagnitude <= radius * radius) offsets.Add(offset);
            }
        offsets.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
    }

    private bool TryWater(float x, float z, out float highestSurface)
    {
        highestSurface = float.NegativeInfinity;
        if (terrain == null || terrain.terrainData == null) return false;
        TerrainData data = terrain.terrainData;
        Vector3 origin = terrain.transform.position;
        float nx = (x - origin.x) / data.size.x;
        float nz = (z - origin.z) / data.size.z;
        if (nx < 0f || nx > 1f || nz < 0f || nz > 1f) return false;

        bool sampledGround = false;
        float ground = 0f;
        foreach (Surface surface in surfaces)
        {
            if (surface.renderer == null || !surface.renderer.enabled ||
                !surface.renderer.gameObject.activeInHierarchy) continue;

            Bounds box = surface.worldBounds;
            if (x < box.min.x || x > box.max.x || z < box.min.z || z > box.max.z)
                continue;
            Vector3 local = surface.worldToLocal.MultiplyPoint3x4(new Vector3(x, surface.level, z));
            Bounds b = surface.localBounds;
            if (local.x < b.min.x || local.x > b.max.x || local.z < b.min.z || local.z > b.max.z)
                continue;

            if (!sampledGround)
            {
                ground = origin.y + data.GetInterpolatedHeight(nx, nz);
                sampledGround = true;
            }
            if (surface.level - ground >= minimumWaterDepth)
                highestSurface = Mathf.Max(highestSurface, surface.level);
        }
        return !float.IsNegativeInfinity(highestSurface);
    }

    private void Probe()
    {
        float radius = Mathf.Clamp(audibleDistance, 4f, 150f);
        if (!Mathf.Approximately(cachedRadius, radius)) BuildOffsets();
        foreach (Surface surface in surfaces)
            if (surface.renderer != null) RefreshSurface(surface);

        waterFound = false;
        targetVolume = 0f;
        targetPan = 0f;
        distanceToWater = -1f;

        if (player == null) return;
        Vector3 p = player.position;
        float bestSq = radius * radius;
        foreach (Vector2 offset in offsets)
        {
            // Horizontal distance is a lower bound on total distance.
            if (offset.sqrMagnitude > bestSq) break;
            float x = p.x + offset.x, z = p.z + offset.y;
            if (!TryWater(x, z, out float level)) continue;
            Vector3 candidate = new Vector3(x, level, z);
            float sq = (candidate - p).sqrMagnitude;
            if (sq > bestSq) continue;
            bestSq = sq;
            nearestWater = candidate;
            waterFound = true;
        }

        if (!waterFound) return;

        // Refine the nearby shoreline between the player and the nearest
        // sampled point. This reduces audible steps as the player walks.
        if (!TryWater(p.x, p.z, out _))
        {
            Vector2 dry = new Vector2(p.x, p.z);
            Vector2 wet = new Vector2(nearestWater.x, nearestWater.z);
            for (int i = 0; i < 7; i++)
            {
                Vector2 middle = (dry + wet) * .5f;
                if (TryWater(middle.x, middle.y, out float level))
                {
                    wet = middle;
                    Vector3 candidate = new Vector3(middle.x, level, middle.y);
                    if ((candidate - p).sqrMagnitude < bestSq)
                    {
                        nearestWater = candidate;
                        bestSq = (candidate - p).sqrMagnitude;
                    }
                }
                else dry = middle;
            }
        }

        distanceToWater = Mathf.Sqrt(bestSq);
        float near = Mathf.Clamp(fullVolumeDistance, 0f, radius - .1f);
        float closeness = 1f - Mathf.InverseLerp(near, radius, distanceToWater);
        targetVolume = maximumVolume * Mathf.SmoothStep(0f, 1f, closeness);
    }

    private void Update()
    {
        if (source == null) return;
        if (Time.unscaledTime >= nextProbe)
        {
            nextProbe = Time.unscaledTime + .25f;
            Probe();
        }

        if (waterFound && player != null)
        {
            Vector3 direction = nearestWater - player.position;
            direction.y = 0f;
            Camera cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : player.right;
            right.y = 0f;
            targetPan = direction.sqrMagnitude > .1f && right.sqrMagnitude > .001f
                ? Vector3.Dot(direction.normalized, right.normalized) * directionality : 0f;
        }
        float alpha = 1f - Mathf.Exp(-Time.unscaledDeltaTime / Mathf.Max(.03f, fadeSeconds));
        currentVolume = Mathf.Lerp(currentVolume, targetVolume, alpha);
        if (targetVolume <= 0f && currentVolume < .0005f) currentVolume = 0f;
        currentPan = Mathf.Lerp(currentPan, targetPan, alpha);
        source.volume = currentVolume;
        source.panStereo = currentPan;
        float proximity = maximumVolume > .001f ? currentVolume / maximumVolume : 0f;
        lowPass.cutoffFrequency = Mathf.Lerp(1800f, 6500f, Mathf.Clamp01(proximity));
    }

    // Original procedural flowing-water ambience: broad rushing layer,
    // modulated bubbly mid frequencies and fine splashes. A wrapped
    // crossfade creates a seamless loop; synthesis happens only once.
    private sealed class WaterNoise
    {
        public float low, mid, high, fast, slow, flutter;
        private float bubblePhase, bubbleFrequency, bubbleAmplitude;
        public float Step(float noise, float noise2, float rate)
        {
            low += .018f * (noise - low);
            mid += .095f * (noise - mid);
            high += .31f * (noise - high);
            fast += .17f * (noise2 - fast);
            slow += .0006f * (noise2 - slow);
            flutter += .004f * (noise2 - flutter);
            float rush = (high - low) * .57f;
            float bubbling = (mid - low) * (1.15f + Mathf.Clamp(flutter * 16f, -.6f, 1f));
            float splash = (noise2 - fast) * (.055f + Mathf.Clamp01(Mathf.Abs(flutter) * 4f) * .11f);
            float swell = .88f + Mathf.Clamp(slow * 8f, -.18f, .18f);
            // Small, irregular damped ripples add a watery burble to the rush.
            if (noise2 > .9975f && bubbleAmplitude < .01f)
            {
                bubbleFrequency = 500f + (noise + 1f) * 480f;
                bubbleAmplitude = .035f + .025f * Mathf.Abs(noise);
                bubblePhase = 0f;
            }
            bubblePhase += 2f * Mathf.PI * bubbleFrequency / rate;
            if (bubblePhase > 2f * Mathf.PI) bubblePhase -= 2f * Mathf.PI;
            bubbleFrequency = Mathf.Min(2000f, bubbleFrequency * 1.00042f);
            bubbleAmplitude *= .995f;
            float ripple = Mathf.Sin(bubblePhase) * bubbleAmplitude;
            return (rush + bubbling + splash + ripple) * swell;
        }
    }

    private static AudioClip MakeRiverClip()
    {
        const int rate = 32000;
        const int seconds = 18;
        int frames = rate * seconds, cross = rate / 2;
        int total = frames + cross;
        var data = new float[total * 2];
        var random = new System.Random(4791);
        var left = new WaterNoise();
        var right = new WaterNoise();
        // Warm the filter states before recording a loop.
        for (int i = -rate; i < total; i++)
        {
            float common = (float)(random.NextDouble() * 2.0 - 1.0);
            float l = (float)(random.NextDouble() * 2.0 - 1.0);
            float r = (float)(random.NextDouble() * 2.0 - 1.0);
            float a = left.Step(common * .72f + l * .28f, l, rate);
            float b = right.Step(common * .72f + r * .28f, r, rate);
            if (i < 0) continue;
            data[2 * i] = a;
            data[2 * i + 1] = b;
        }
        var loop = new float[frames * 2];
        Array.Copy(data, loop, loop.Length);
        for (int i = 0; i < cross; i++)
        {
            float t = .5f - .5f * Mathf.Cos(Mathf.PI * i / (cross - 1));
            // First sample continues the end, then fades into the start.
            for (int c = 0; c < 2; c++)
                loop[2 * i + c] = Mathf.Lerp(data[2 * (frames + i) + c], data[2 * i + c], t);
        }
        // Headroom for the wind, music and voices; no clipping.
        float peak = 0f;
        for (int i = 0; i < loop.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(loop[i]));
        if (peak > .001f)
        {
            float gain = .80f / peak;
            for (int i = 0; i < loop.Length; i++) loop[i] *= gain;
        }
        AudioClip clip = AudioClip.Create("Level01 River Flow", frames, 2, rate, false);
        clip.SetData(loop, 0);
        return clip;
    }
}
