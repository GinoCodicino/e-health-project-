using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ricerca delle travi e cespugli.
public partial class ForestQuest
{
    // ---------- Pezzi di tetto nascosti tra i cespugli ----------
    class Bush { public Transform t; public bool hasPiece, done, generated; public Vector3 basePos; public Quaternion baseRot; public GameObject sparkle; }
    List<Bush> bushes = new List<Bush>();
    Material[] bushMaterials;
    static Mesh blobMesh;
    readonly List<Material> runtimeMaterials = new List<Material>();

    Material Mat(Color color, bool unlit)
    {
        Shader shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find(unlit ? "Sprites/Default" : "Standard");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material m = new Material(shader); m.color = color;
        runtimeMaterials.Add(m);
        return m;
    }
    // Icosaedro a facce piatte: l'aspetto "low poly" dei cespugli e delle scintille.
    static Mesh LowPolyBlob()
    {
        if (blobMesh != null) return blobMesh;
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        Vector3[] v = { new Vector3(-1,t,0), new Vector3(1,t,0), new Vector3(-1,-t,0), new Vector3(1,-t,0),
            new Vector3(0,-1,t), new Vector3(0,1,t), new Vector3(0,-1,-t), new Vector3(0,1,-t),
            new Vector3(t,0,-1), new Vector3(t,0,1), new Vector3(-t,0,-1), new Vector3(-t,0,1) };
        int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                    3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        Vector3[] verts = new Vector3[60]; int[] tris = new int[60];
        for (int i = 0; i < 60; i += 3)
        {
            Vector3 a = v[f[i]].normalized * .5f, b = v[f[i + 1]].normalized * .5f, c = v[f[i + 2]].normalized * .5f;
            // Unity disegna il lato "orario": se la faccia guarda verso l'interno, inverte l'ordine.
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f) { Vector3 tmp = b; b = c; c = tmp; }
            verts[i] = a; verts[i + 1] = b; verts[i + 2] = c;
            tris[i] = i; tris[i + 1] = i + 1; tris[i + 2] = i + 2;
        }
        Mesh m = new Mesh(); m.name = "LowPolyBlob";
        m.vertices = verts; m.triangles = tris; m.RecalculateNormals(); m.RecalculateBounds();
        blobMesh = m;
        return m;
    }
    Transform BuildBush(Vector3 position)
    {
        if (bushMaterials == null)
            bushMaterials = new[] { Mat(new Color(.20f, .45f, .16f), false), Mat(new Color(.27f, .55f, .20f), false), Mat(new Color(.15f, .36f, .14f), false) };
        GameObject root = new GameObject("Quest_RoofBush_Runtime");
        root.transform.position = position;
        root.transform.rotation = Quaternion.Euler(0, UnityEngine.Random.Range(0f, 360f), 0);
        int blobs = UnityEngine.Random.Range(3, 6);
        for (int i = 0; i < blobs; i++)
        {
            GameObject g = new GameObject("Leaves");
            g.transform.SetParent(root.transform, false);
            g.transform.localPosition = new Vector3(UnityEngine.Random.Range(-.55f, .55f), UnityEngine.Random.Range(.35f, .7f), UnityEngine.Random.Range(-.55f, .55f));
            float s = UnityEngine.Random.Range(1.1f, 1.7f);
            g.transform.localScale = new Vector3(s, s * .8f, s);
            g.transform.localRotation = UnityEngine.Random.rotation;
            g.AddComponent<MeshFilter>().sharedMesh = LowPolyBlob();
            g.AddComponent<MeshRenderer>().sharedMaterial = bushMaterials[UnityEngine.Random.Range(0, bushMaterials.Length)];
        }
        return root.transform;
    }
    // Piccole scintille low poly che compaiono sopra il cespuglio giusto quando ti avvicini.
    GameObject BuildSparkle(Transform parent)
    {
        GameObject root = new GameObject("Sparkle");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = new Vector3(0, 2.1f, 0);
        Material m = Mat(new Color(1f, .88f, .30f), true);
        for (int i = 0; i < 3; i++)
        {
            GameObject g = new GameObject("Spark");
            g.transform.SetParent(root.transform, false);
            float a = i * Mathf.PI * 2f / 3f;
            g.transform.localPosition = new Vector3(Mathf.Cos(a) * .45f, i * .18f, Mathf.Sin(a) * .45f);
            g.transform.localScale = Vector3.one * .2f;
            g.AddComponent<MeshFilter>().sharedMesh = LowPolyBlob();
            g.AddComponent<MeshRenderer>().sharedMaterial = m;
        }
        root.SetActive(false);
        return root;
    }
    Vector3 GroundAt(Vector3 p, float fallbackY)
    {
        RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 60f, Vector3.down, 150f, ~0, QueryTriggerInteraction.Ignore);
        float y = fallbackY; bool terrainFound = false;
        foreach (RaycastHit h in hits) if (h.collider is TerrainCollider) { y = h.point.y; terrainFound = true; break; }
        if (!terrainFound && hits.Length > 0)
        {
            y = float.MaxValue;
            foreach (RaycastHit h in hits) y = Mathf.Min(y, h.point.y);
        }
        return new Vector3(p.x, y, p.z);
    }
    Vector3 PickBushPosition(List<Vector3> placed)
    {
        Vector3 c = roofSearchArea.position, best = c;
        for (int attempt = 0; attempt < 30; attempt++)
        {
            Vector2 r = UnityEngine.Random.insideUnitCircle * searchRadius;
            Vector3 p = GroundAt(new Vector3(c.x + r.x, c.y, c.z + r.y), c.y);
            best = p;
            bool free = true;
            foreach (Vector3 q in placed) if ((q - p).sqrMagnitude < 2.5f * 2.5f) { free = false; break; }
            // Evita di finire dentro un albero o un sasso.
            if (free && Physics.CheckSphere(p + Vector3.up * 1.4f, .7f, ~0, QueryTriggerInteraction.Ignore)) free = false;
            if (free) return p;
        }
        return best;
    }
    Transform FallbackSearchArea()
    {
        Debug.LogWarning("Roof Search Area non assegnata: uso una posizione provvisoria. Usa Tools > Level 02 > Create roof search area and repair point e spostala davanti alla casa, dal lato opposto del path.", this);
        GameObject go = new GameObject("Quest_RoofSearchArea_TEMP");
        go.transform.position = transform.position + transform.right * 12f;
        return go.transform;
    }
    Transform FindHousePoint()
    {
        GameObject house = GameObject.Find("Quest_RedHouse_" + gameObject.name);
        if (house == null) { Debug.LogWarning("Casa rossa non trovata: assegna House Point sull'NPC.", this); return null; }
        Transform existing = house.transform.Find("Quest_RoofRepair_POINT");
        if (existing != null) return existing;
        GameObject p = new GameObject("Quest_RoofRepair_POINT");
        p.transform.SetParent(house.transform, false);
        p.transform.localPosition = new Vector3(0, 0, 4.2f);      // davanti alla porta
        return p.transform;
    }
    // Crea i cespugli (o usa i tuoi) e sceglie a caso quali nascondono un pezzo: cambia a ogni partita.
    void SetupBushes()
    {
        ClearBushes();
        piecesFound = 0;
        if (roofSearchArea == null) roofSearchArea = FallbackSearchArea();
        int pieces = Mathf.Clamp(piecesToFind, 1, 6);
        List<Bush> list = new List<Bush>();
        int usable = 0;
        if (existingBushes != null) foreach (Transform t in existingBushes) if (t != null) usable++;
        if (usable >= pieces + 1)
        {
            foreach (Transform t in existingBushes) if (t != null) list.Add(new Bush { t = t });
        }
        else
        {
            List<Vector3> placed = new List<Vector3>();
            int total = Mathf.Max(bushCount, pieces + 3);
            for (int i = 0; i < total; i++)
            {
                Vector3 p = PickBushPosition(placed);
                placed.Add(p);
                list.Add(new Bush { t = BuildBush(p), generated = true });
            }
        }
        List<int> order = new List<int>();
        for (int i = 0; i < list.Count; i++) order.Add(i);
        for (int i = order.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int tmp = order[i]; order[i] = order[j]; order[j] = tmp;
        }
        for (int k = 0; k < pieces; k++) list[order[k]].hasPiece = true;
        foreach (Bush b in list)
        {
            b.basePos = b.t.position; b.baseRot = b.t.rotation;
            if (b.hasPiece) b.sparkle = BuildSparkle(b.t);
        }
        bushes = list;
    }
    void ClearBushes()
    {
        foreach (Bush b in bushes)
        {
            if (b.sparkle != null) Destroy(b.sparkle);
            if (b.t == null) continue;
            if (b.generated) Destroy(b.t.gameObject);
            else { b.t.position = b.basePos; b.t.rotation = b.baseRot; }
        }
        bushes.Clear();
    }
    int NearestBush()
    {
        if (player == null) return -1;
        int best = -1; float bestDistance = interactionDistance;
        for (int i = 0; i < bushes.Count; i++)
        {
            if (bushes[i].done || bushes[i].t == null) continue;
            float d = Vector3.Distance(player.transform.position, bushes[i].basePos);
            if (d <= bestDistance) { bestDistance = d; best = i; }
        }
        return best;
    }
    // Il cespuglio giusto trema e brilla quando sei vicino; gli altri restano fermi.
    void UpdateBushes()
    {
        bushKick = Mathf.MoveTowards(bushKick, 0f, Time.unscaledDeltaTime * 4f);
        if (CurrentStage != Stage.FindRoofPieces || player == null) return;
        if (bushes.Count == 0) SetupBushes();
        for (int i = 0; i < bushes.Count; i++)
        {
            Bush b = bushes[i];
            if (b.t == null) continue;
            float d = Vector3.Distance(player.transform.position, b.basePos);
            bool hint = b.hasPiece && !b.done && d <= hintDistance;
            float shake = 0f;
            if (bushOpen && i == activeBush) shake = bushKick * .12f;
            else if (hint) shake = (0.03f + 0.06f * (1f - d / hintDistance)) * Mathf.Clamp01(Mathf.Sin(Time.time * 2.4f + i * 1.7f) * 4f);
            Vector3 o = new Vector3(Mathf.Sin(Time.time * 45f + i), 0f, Mathf.Cos(Time.time * 41f + i)) * shake;
            b.t.position = b.basePos + o;
            b.t.rotation = b.baseRot * Quaternion.Euler(o.z * 30f, 0f, -o.x * 30f);
            if (b.sparkle != null)
            {
                if (b.sparkle.activeSelf != hint) b.sparkle.SetActive(hint);
                if (hint)
                {
                    b.sparkle.transform.Rotate(0f, 200f * Time.deltaTime, 0f);
                    Vector3 lp = b.sparkle.transform.localPosition; lp.y = 2.1f + Mathf.Sin(Time.time * 3f + i) * .15f;
                    b.sparkle.transform.localPosition = lp;
                }
            }
        }
    }

    // ---------- Mini-interazione: scostare i rami ----------
    float BushRequired() { return activeBush >= 0 && activeBush < bushes.Count && bushes[activeBush].hasPiece ? 1f : 0.35f; }
    void OpenBush(int index)
    {
        if (CurrentStage != Stage.FindRoofPieces || index < 0 || index >= bushes.Count || bushes[index].done || player == null) return;
        ClearPage(false);
        activeBush = index; bushProgress = 0f; bushKick = 0f;
        bushOpen = true;
        Label("SEARCHING THE BUSH", -550, 116, 1000, 30, 22);
        Label("Push the branches aside! Press SPACE (or click the button) again and again.", -550, 64, 1100, 44, 22);
        Image track = MushroomUI.Image("PushTrack", page.transform, new Color(.12f, .20f, .14f));
        MushroomUI.Place(track.rectTransform, 0, 6, 900, 26); track.raycastTarget = false;
        Image fill = MushroomUI.Image("PushFill", track.transform, new Color(.45f, .72f, .38f));
        bushFill = fill.rectTransform; fill.raycastTarget = false;
        bushFill.anchorMin = new Vector2(0, 0); bushFill.anchorMax = new Vector2(0, 1);
        bushFill.offsetMin = bushFill.offsetMax = Vector2.zero;
        Button push = Choice("Push the branches (Space)", -285, -103, 530, Push);
        Navigation nav = push.navigation; nav.mode = Navigation.Mode.None; push.navigation = nav;
        Choice("Step back", 285, -103, 530, CloseDialogue);
        UpdateBushFill();
    }
    void Push()
    {
        if (!bushOpen || !IsOpen) return;
        bushProgress = Mathf.Min(1f, bushProgress + 1f / Mathf.Max(3, pushesNeeded));
        bushKick = 1f;
    }
    void UpdateBushFill()
    {
        if (bushFill != null) bushFill.anchorMax = new Vector2(Mathf.Clamp01(bushProgress / BushRequired()), 1f);
    }
    void UpdateBushGame(Keyboard keyboard)
    {
        if (activeBush < 0 || activeBush >= bushes.Count) { CloseDialogue(); return; }
        // Nessun pulsante resta selezionato, così Spazio non lo preme una seconda volta.
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        if (keyboard.spaceKey.wasPressedThisFrame) Push();
        // Prima controlla se è completa, poi applica il calo: altrimenti la barra arriva a ~99,7% e non finisce mai.
        if (bushProgress >= BushRequired() - 0.02f) { FinishBush(); return; }
        bushProgress = Mathf.Max(0f, bushProgress - 0.20f * Time.unscaledDeltaTime);
        UpdateBushFill();
    }
    void FinishBush()
    {
        Bush b = bushes[activeBush];
        b.done = true;
        bushLockUntil = Time.unscaledTime + 0.6f;
        if (b.sparkle != null) b.sparkle.SetActive(false);
        b.t.position = b.basePos; b.t.rotation = b.baseRot;
        CloseDialogue();
        if (b.hasPiece)
        {
            piecesFound++;
            StartCoroutine(PlankPop(b.basePos));
            if (piecesFound >= Mathf.Clamp(piecesToFind, 1, 6))
            {
                CurrentStage = Stage.RepairRoof;
                Toast("Roof beam found! All beams collected - bring them back to the house.", 4f);
            }
            else Toast("Roof beam found! " + piecesFound + "/" + Mathf.Clamp(piecesToFind, 1, 6), 3f);
        }
        else Toast("Nothing here but leaves. Try another bush.", 2.5f);
    }
    IEnumerator PlankPop(Vector3 start)
    {
        GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plank.name = "Quest_RoofPlank_Runtime";
        Collider col = plank.GetComponent<Collider>(); if (col != null) Destroy(col);
        plank.transform.localScale = new Vector3(.95f, .07f, .28f);
        plank.GetComponent<Renderer>().sharedMaterial = Mat(new Color(.55f, .34f, .16f), false);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.9f;
            Vector3 end = player != null ? player.transform.position + Vector3.up * 1.2f : start + Vector3.up * 2f;
            plank.transform.position = Vector3.Lerp(start + Vector3.up * .9f, end, t * t) + Vector3.up * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * .9f;
            plank.transform.rotation = Quaternion.Euler(t * 360f, t * 540f, 0f);
            yield return null;
        }
        Destroy(plank);
    }
    void Toast(string text, float seconds) { toast = text; toastUntil = Time.unscaledTime + seconds; }
}
