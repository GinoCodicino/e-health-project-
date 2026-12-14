using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Level02.DeerRescue
{
    // Geometry query only. Independent from the river audio and the NPC animation.
    // scene2 uses a flat water plane covering the lowered parts of a Terrain.
    internal sealed class MiaWaterTraversal
    {
        sealed class Surface
        {
            public MeshRenderer renderer;
            public Bounds meshBounds;
        }

        readonly Terrain terrain;
        readonly GameObject bridge;
        readonly Collider[] bridgeColliders;
        readonly List<Surface> surfaces = new List<Surface>();

        public bool Ready => terrain && terrain.terrainData && surfaces.Count > 0;

        public MiaWaterTraversal(Scene scene, Terrain explicitTerrain, Transform explicitWater, GameObject repairedBridge)
        {
            terrain = explicitTerrain;
            if (!terrain)
            {
                foreach (Terrain item in Terrain.activeTerrains)
                    if (item && item.gameObject.scene == scene) { terrain = item; break; }
            }
            bridge = repairedBridge;
            bridgeColliders = bridge ? bridge.GetComponentsInChildren<Collider>(true) : new Collider[0];

            Transform root = explicitWater;
            if (!root)
            {
                foreach (GameObject obj in scene.GetRootGameObjects())
                {
                    if (obj.name != "Environment") continue;
                    root = obj.transform.Find("Water");
                    if (root) break;
                }
            }
            if (!root)
            {
                foreach (GameObject obj in scene.GetRootGameObjects())
                    if (obj.name == "Water") { root = obj.transform; break; }
            }
            if (!root) return;

            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh) continue;
                Bounds bounds = filter.sharedMesh.bounds;
                if (bounds.size.x <= .001f || bounds.size.z <= .001f ||
                    bounds.size.y > Mathf.Min(bounds.size.x, bounds.size.z) * .1f ||
                    Vector3.Dot(renderer.transform.up, Vector3.up) < .95f) continue;
                surfaces.Add(new Surface { renderer = renderer, meshBounds = bounds });
            }
        }

        public bool TryTerrainHeight(Vector3 p, out float height)
        {
            height = 0f;
            if (!terrain || !terrain.terrainData) return false;
            TerrainData data = terrain.terrainData;
            Vector3 origin = terrain.transform.position;
            float x = (p.x - origin.x) / data.size.x;
            float z = (p.z - origin.z) / data.size.z;
            if (x < 0f || x > 1f || z < 0f || z > 1f) return false;
            height = origin.y + data.GetInterpolatedHeight(x, z);
            return true;
        }

        bool TryWaterSurface(Vector3 p, out float water)
        {
            water = float.NegativeInfinity;
            foreach (Surface surface in surfaces)
            {
                MeshRenderer r = surface.renderer;
                if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                Bounds box = r.bounds;
                if (p.x < box.min.x || p.x > box.max.x ||
                    p.z < box.min.z || p.z > box.max.z) continue;
                float y = r.transform.TransformPoint(surface.meshBounds.center).y;
                Vector3 local = r.transform.InverseTransformPoint(new Vector3(p.x, y, p.z));
                Bounds b = surface.meshBounds;
                if (local.x < b.min.x || local.x > b.max.x ||
                    local.z < b.min.z || local.z > b.max.z) continue;
                water = Mathf.Max(water, y);
            }
            return !float.IsNegativeInfinity(water);
        }

        // Check the actual supporting collider, not the bridge's overall bounds:
        // the water beside the bridge must remain swimmable.
        public bool TryBridgeDeck(Vector3 p, out float height)
        {
            height = float.NegativeInfinity;
            if (!bridge || !bridge.activeInHierarchy) return false;
            foreach (Collider col in bridgeColliders)
            {
                if (!col || !col.enabled || col.isTrigger || !col.gameObject.activeInHierarchy) continue;
                Bounds b = col.bounds;
                if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
                Ray ray = new Ray(new Vector3(p.x, b.max.y + .5f, p.z), Vector3.down);
                if (col.Raycast(ray, out RaycastHit hit, b.size.y + 1f) && hit.normal.y > .55f)
                    height = Mathf.Max(height, hit.point.y);
            }
            return !float.IsNegativeInfinity(height);
        }

        public bool TryOpenWater(Vector3 p, float minDepth, out float water, out float ground)
        {
            water = ground = 0f;
            if (!Ready || !TryTerrainHeight(p, out ground) ||
                !TryWaterSurface(p, out water) || water - ground < minDepth) return false;
            // A bridge deck above the water supports Mia: never activate swim there.
            if (TryBridgeDeck(p, out float deck) && deck >= water - .015f) return false;
            return true;
        }

        // Only a geometrical check of a straight segment, not a global navigation mesh.
        // Used at intervals to decide whether the two land legs of the bridge route
        // require swimming anyway.
        public bool SegmentDry(Vector3 a, Vector3 b, float minDepth)
        {
            if (!Ready) return true;
            Vector3 delta = b - a;
            delta.y = 0f;
            int samples = Mathf.Clamp(Mathf.CeilToInt(delta.magnitude / .85f), 1, 200);
            for (int i = 0; i <= samples; ++i)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)samples);
                if (TryOpenWater(p, minDepth, out _, out _)) return false;
            }
            return true;
        }
    }
}
