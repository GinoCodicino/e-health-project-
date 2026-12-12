using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Sprite in stile cartoon (colori piatti + contorno scuro) generati da codice: nessun asset da importare.
// Servono a far somigliare funghi, foglie e sassi all'illustrazione di sfondo.
static class ForestToonArt
{
    const int Size = 128, Outline = 4;
    static readonly Color Ink = new Color(.09f, .07f, .05f);
    static readonly Color[] caps = { new Color(.80f, .24f, .14f), new Color(.88f, .52f, .16f), new Color(.62f, .36f, .18f), new Color(.60f, .34f, .55f) };
    static readonly Color[] leaves = { new Color(.93f, .55f, .16f), new Color(.88f, .76f, .20f), new Color(.45f, .62f, .22f), new Color(.62f, .34f, .14f), new Color(.75f, .25f, .12f) };
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite Mushroom(int variant)
    {
        int i = Mathf.Abs(variant) % caps.Length;
        bool spots = i == 0 || i == 3;
        return Get("mushroom" + i, () => Build((u, v) => MushroomRegion(u * .9f, v * .9f - .125f, spots),
            new Color(.94f, .86f, .68f), caps[i], new Color(.98f, .94f, .82f), true));
    }
    public static Sprite Leaf(int variant)
    {
        int i = Mathf.Abs(variant) % leaves.Length;
        return Get("leaf" + i, () => Build(LeafRegion, leaves[i], leaves[i], Color.Lerp(leaves[i], Ink, .35f), false));
    }
    public static Sprite Rock()
    {
        return Get("rock", () => Build(RockRegion, new Color(.63f, .65f, .60f), Color.clear, new Color(.78f, .80f, .74f), false));
    }
    static Sprite Get(string key, Func<Sprite> make)
    {
        Sprite s;
        if (!cache.TryGetValue(key, out s) || s == null) { s = make(); cache[key] = s; }
        return s;
    }

    // Regioni: 0 = vuoto, 1 = corpo/gambo, 2 = cappello, 3 = dettaglio (macchie, nervatura, luce).
    static int MushroomRegion(float u, float v, bool spots)
    {
        bool cap = v >= -0.02f && (u * u) / (0.95f * 0.95f) + (Mathf.Max(v, 0f) * Mathf.Max(v, 0f)) / (0.70f * 0.70f) <= 1f;
        if (cap)
        {
            if (spots)
            {
                if (Spot(u, v, -0.45f, 0.28f, 0.12f) || Spot(u, v, 0.12f, 0.45f, 0.10f) ||
                    Spot(u, v, 0.50f, 0.20f, 0.11f) || Spot(u, v, -0.05f, 0.14f, 0.07f)) return 3;
            }
            return 2;
        }
        float half = 0.23f + 0.07f * Mathf.Clamp01(-v);
        if (v < -0.95f || v > 0.05f) return 0;
        if (v < -0.80f)
        {
            float a = u / half, b = (v + 0.80f) / 0.15f;
            return a * a + b * b <= 1f ? 1 : 0;
        }
        return Mathf.Abs(u) <= half ? 1 : 0;
    }
    static bool Spot(float u, float v, float cu, float cv, float r) { return (u - cu) * (u - cu) + (v - cv) * (v - cv) <= r * r; }
    static int LeafRegion(float u, float v)
    {
        float t = 1f - Mathf.Abs(v) / 0.92f;
        if (t <= 0f) return 0;
        float half = 0.50f * Mathf.Pow(t, 0.7f);
        float uu = u - 0.10f * v * v;                        // leggera curvatura
        if (Mathf.Abs(uu) > half) return 0;
        if (Mathf.Abs(uu) < 0.04f && v < 0.55f) return 3;   // nervatura
        return 1;
    }
    static int RockRegion(float u, float v)
    {
        float a = Mathf.Atan2(v * 1.5f, u);
        float rad = 1f + 0.10f * Mathf.Sin(a * 5f + 1f) + 0.06f * Mathf.Sin(a * 3f);
        float d = (u * u) / (0.92f * 0.92f) + (v * v) / (0.62f * 0.62f);
        if (d > rad * rad) return 0;
        if (v > 0.12f && d < 0.55f && u < 0.2f) return 3;
        return 1;
    }

    static Sprite Build(Func<float, float, int> region, Color body, Color cap, Color detail, bool separate)
    {
        int[] map = new int[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                map[y * Size + x] = region((x + .5f) / Size * 2.4f - 1.2f, (y + .5f) / Size * 2.4f - 1.2f);
        Color[] px = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int r = map[y * Size + x];
                Color c = r == 1 ? body : r == 2 ? cap : r == 3 ? detail : Color.clear;
                // Contorno esterno (spessore Outline) e linea di separazione tra gambo e cappello.
                if (r == 0 || (separate && r == 1))
                {
                    int radius = r == 0 ? Outline : 2;
                    bool edge = false;
                    for (int dy = -radius; dy <= radius && !edge; dy++)
                        for (int dx = -radius; dx <= radius; dx++)
                        {
                            if (dx * dx + dy * dy > radius * radius) continue;
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= Size || ny >= Size) continue;
                            int n = map[ny * Size + nx];
                            if (r == 0 ? n != 0 : n == 2) { edge = true; break; }
                        }
                    if (edge) c = Ink;
                }
                px[y * Size + x] = c;
            }
        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear; tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(.5f, .5f), 100f);
    }
}