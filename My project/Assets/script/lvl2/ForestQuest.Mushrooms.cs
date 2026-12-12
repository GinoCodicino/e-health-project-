using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Minigioco dei funghi.
public partial class ForestQuest
{
    const float ViewW = 1100f, ViewH = 430f, MaxZoom = 2.5f;
    class HiddenItem { public Vector2 pos; public float sortY, h, rot; public bool flip; public int kind, variant, mushroom = -1; }
    // kind: 0 = oggetto di scena, 2 = oggetto che copre in parte un fungo, 3 = fungo da trovare (tutti i funghi visibili sono cliccabili)

    public void BeginMushroomGame()
    {
        // replaying: permette di rigiocare anche dopo aver finito la missione, senza cambiare lo stato della quest.
        if ((CurrentStage != Stage.FindMushrooms && !replaying) || player == null) return;
        ClearPage(true);
        if (vistaPeter) vistaPeter.Chiudi();
        Label("FIND THE MUSHROOMS", -540, 295, 850, 45, 30);
        counter = Label("", -540, 247, 1000, 35);
        Image field = MushroomUI.Image("MountainPicture", page.transform, new Color(.22f, .29f, .15f));
        MushroomUI.Place(field.rectTransform, 0, -5, ViewW, ViewH);
        field.gameObject.AddComponent<RectMask2D>();
        view = field.rectTransform;

        // La scena è più grande del riquadro: si trascina per spostarla e si usa la rotellina per lo zoom.
        float worldW = ViewW * sceneScale, worldH = ViewH * sceneScale;
        Image worldImage = MushroomUI.Image("World", field.transform, new Color(1, 1, 1, 0));
        worldImage.raycastTarget = false;
        world = worldImage.rectTransform;
        MushroomUI.Place(world, 0, 0, worldW, worldH);
        zoom = 1f / sceneScale;                       // si parte con la panoramica di tutta la scena
        world.localScale = new Vector3(zoom, zoom, 1);
        if (forestBackground != null)
        {

            // Effetto "cover": l'immagine riempie la scena senza deformarsi, il resto viene tagliato.
            Image picture = MushroomUI.Image("Picture", world, Color.white);
            picture.sprite = forestBackground; picture.raycastTarget = false;
            Vector2 s = forestBackground.rect.size;
            float k = Mathf.Max(worldW / s.x, worldH / s.y);
            MushroomUI.Place(picture.rectTransform, 0, 0, s.x * k, s.y * k);
        }
        // Un clic a vuoto (o su un fungo esca) conta come errore.
        Button wrong = field.gameObject.AddComponent<Button>();
        wrong.targetGraphic = field; wrong.transition = Selectable.Transition.None;
        Navigation none = wrong.navigation; none.mode = Navigation.Mode.None; wrong.navigation = none;
        wrong.onClick.AddListener(() => { if (!dragMoved && found < target) { misses++; RefreshCounter(); } });

        if (target == 0) NewRound();

        // Tutti gli oggetti vengono generati con un seed: se esci e rientri la scena è identica,
        // a ogni nuova partita il seed cambia e cambia tutto.
        float hx = worldW * .5f - 60f, hy = worldH * .5f - 60f;
        List<HiddenItem> items = new List<HiddenItem>();
        System.Random deco = new System.Random(roundSeed);
        for (int i = 0; i < decorations; i++)
        {
            HiddenItem it = new HiddenItem();
            it.pos = new Vector2((float)((deco.NextDouble() * 2 - 1) * (hx + 40)), (float)((deco.NextDouble() * 2 - 1) * (hy + 40)));
            it.variant = deco.Next(0, 1000); it.h = deco.Next(45, 110); it.rot = deco.Next(-20, 21); it.flip = deco.Next(0, 2) == 0;
            it.sortY = it.pos.y;
            if (NearMushroom(it.pos, 32f)) continue;       // niente oggetti a caso sopra un fungo
            items.Add(it);
        }
        for (int i = 0; i < target; i++)
        {
            if (!collected.Contains(i))
                items.Add(new HiddenItem { kind = 3, mushroom = i, pos = slots[i], sortY = slots[i].y });
            if (coverMushrooms)
            {
                // Una foglia, un sasso (o uno dei tuoi sprite) copre circa metà del fungo.
                System.Random r = new System.Random(roundSeed + 500 + i);
                float side = r.Next(0, 2) == 0 ? -1f : 1f;
                HiddenItem c = new HiddenItem { kind = 2, variant = r.Next(0, 1000), h = r.Next(60, 90), rot = r.Next(-30, 31), flip = side < 0 };
                c.pos = slots[i] + new Vector2(side * r.Next(20, 32), r.Next(-14, 10));
                c.sortY = slots[i].y - 2f;                   // sempre disegnato sopra al suo fungo
                items.Add(c);
            }
        }
        // Come in un disegno prospettico: gli oggetti più in basso stanno davanti a quelli più in alto.
        items.Sort((a, b) => b.sortY.CompareTo(a.sortY));
        foreach (HiddenItem it in items)
        {
            if (it.kind == 3) SpawnMushroom(world, it);
            else SpawnClutter(world, it);
        }

        hint = Label("Drag to move, scroll to zoom. Click each hidden mushroom once. No time limit.", -540, -260, 1080, 45, 21);
        RefreshCounter();
        Choice("Back to the forest", -250, -310, 460, CloseDialogue);
        Choice("New random search", 250, -310, 460, NewSearch);

        centerMsg = MushroomUI.Text("VictoryBanner", page.transform, "", 34, new Color(1f, 0f, 0f));
        centerMsg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        MushroomUI.Place(centerMsg.rectTransform, 0, -5, 760, 110);
        centerMsg.alignment = TextAlignmentOptions.Center;
        centerMsg.raycastTarget = false;
        centerMsg.gameObject.SetActive(false);
    }
    // Genera una nuova partita: numero e posizioni dei funghi cambiano ogni volta.
    void NewRound()
    {
        found = 0; misses = 0; collected.Clear(); slots.Clear();
        roundSeed = UnityEngine.Random.Range(1, int.MaxValue);
        target = UnityEngine.Random.Range(minimumMushrooms, maximumMushrooms + 1);
        float hx = ViewW * sceneScale * .5f - 60f, hy = ViewH * sceneScale * .5f - 60f;
        float minDistance = 110f + 50f * sceneScale;
        int attempts = 0;
        while (slots.Count < target)
        {
            Vector2 p = new Vector2(UnityEngine.Random.Range(-hx, hx), UnityEngine.Random.Range(-hy, hy));
            bool free = true;
            foreach (Vector2 other in slots) if (Vector2.Distance(p, other) < minDistance) { free = false; break; }
            // Dopo troppi tentativi accetta comunque il punto, per non bloccarsi con tanti funghi.
            if (free || ++attempts > 200) slots.Add(p);
        }
    }
    void NewSearch()
    {
        replaying = CurrentStage != Stage.FindMushrooms;
        NewRound();
        BeginMushroomGame();
    }
    void FinishSearch()
    {
        if (centerMsg != null)
        {
            centerMsg.text = "You found them all!";
            centerMsg.gameObject.SetActive(true);
            StartCoroutine(FesteggiaFunghi(centerMsg));
        }

        if (CurrentStage == Stage.FindMushrooms)
        {
            CurrentStage = Stage.ReportMushrooms;
            DiarioProgressi.Completa(DiarioProgressi.Funghi);   // ← AGGIUNGI QUESTA
            if (hint != null)
                hint.text = "You found them all! Return to Peter to receive your next task, or play again with new positions.";
        }
        else
        {
            if (hint != null)
                hint.text = "You found them all! Press \"New random search\" to play another round.";
        }
    }


    IEnumerator FesteggiaFunghi(TMP_Text titolo)
    {
        Image bordo = MushroomUI.Image("PremioFunghi", titolo.transform.parent,
            new Color32(210, 170, 83, 255));
        RectTransform cartello = bordo.rectTransform;
        MushroomUI.Place(cartello, 0f, -5f, 500f, 86f);
        bordo.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

        Image fondo = MushroomUI.Image("Fondo", cartello, new Color32(24, 54, 42, 255));
        MushroomUI.Fill(fondo.rectTransform, 3f);

        titolo.transform.SetParent(cartello, false);
        MushroomUI.Fill(titolo.rectTransform, 8f);
        titolo.fontStyle |= FontStyles.Bold;
        titolo.fontSize = 42f;
        titolo.color = new Color32(255, 230, 164, 255);

        // Usiamo le stesse foglie illustrate del minigioco.
        Image[] foglie = new Image[8];
        for (int i = 0; i < foglie.Length; i++)
        {
            Image foglia = MushroomUI.Image("Foglia", cartello, Color.white);
            foglia.sprite = ForestToonArt.Leaf(i);
            MushroomUI.Place(foglia.rectTransform, 0f, 0f, 36f, 36f);
            foglie[i] = foglia;
        }

        const float durata = 1.2f;
        for (float tempo = 0f; tempo < durata; tempo += Time.unscaledDeltaTime)
        {
            if (!cartello || !cartello.gameObject.activeInHierarchy) break;

            float t = tempo / durata;
            float pop = Mathf.Clamp01(tempo / 0.38f);
            float scala = Mathf.Lerp(0.82f, 1f, pop) + 0.15f * Mathf.Sin(pop * Mathf.PI);
            cartello.localScale = Vector3.one * scala;

            float arco = Mathf.Sin(t * Mathf.PI);
            float opacita = 1f - Mathf.InverseLerp(0.55f, 1f, t);

            for (int i = 0; i < foglie.Length; i++)
            {
                int coppia = i / 2;
                float lato = i % 2 == 0 ? -1f : 1f;
                float x = lato * (245f + (70f + 24f * coppia) * t);
                float y = (80f + 18f * coppia) * arco + 8f * coppia - 40f * t;

                RectTransform foglia = foglie[i].rectTransform;
                foglia.anchoredPosition = new Vector2(x, y);
                foglia.localRotation = Quaternion.Euler(0f, 0f, lato * (20f * coppia + 160f * t));
                foglie[i].color = new Color(1f, 1f, 1f, opacita);
            }

            yield return null;
        }

        if (cartello) cartello.localScale = Vector3.one;
        foreach (Image foglia in foglie)
            if (foglia) Destroy(foglia.gameObject);
    }


    bool NearMushroom(Vector2 point, float radius)
    {
        foreach (Vector2 s in slots) if (Vector2.Distance(point, s) < radius) return true;
        return false;
    }
    void SpawnMushroom(Transform parent, HiddenItem it)
    {
        int index = it.mushroom;
        System.Random r = new System.Random(roundSeed + index);
        float size = mushroomSize * (0.85f + 0.3f * (float)r.NextDouble());
        Image hit = MushroomUI.Image("Mushroom_" + index, parent, new Color(1, 1, 1, 0));
        MushroomUI.Place(hit.rectTransform, it.pos.x, it.pos.y, size, size);
        hit.rectTransform.localRotation = Quaternion.Euler(0, 0, r.Next(-15, 16));
        Button b = hit.gameObject.AddComponent<Button>(); b.targetGraphic = hit;
        b.transition = Selectable.Transition.None;
        MushroomVisual(hit.transform, r.Next(0, 4));
        b.onClick.AddListener(() =>
        {
            if (dragMoved || !collected.Add(index)) return;   // un trascinamento non è un clic
            found++; hit.gameObject.SetActive(false); RefreshCounter();
            if (found == target) FinishSearch();
        });
    }
    void MushroomVisual(Transform parent, int variant)
    {
        // Fungo in stile cartoon con contorno, come lo sfondo; oppure il tuo sprite, se assegnato.
        Image img = MushroomUI.Image("Mushroom", parent, Color.Lerp(Color.white, new Color(.72f, .66f, .58f), camouflage * .6f));
        img.sprite = mushroomSprite != null ? mushroomSprite : ForestToonArt.Mushroom(variant);
        img.preserveAspect = true; img.raycastTarget = false;
        MushroomUI.Fill(img.rectTransform);
    }
    void SpawnClutter(Transform parent, HiddenItem it)
    {
        // Oggetti non cliccabili: il clic passa attraverso e arriva al fungo che sta sotto.
        if (clutterSprites != null && clutterSprites.Length > 0)
        {
            Sprite sp = clutterSprites[it.variant % clutterSprites.Length];
            if (sp != null)
            {
                Image img = MushroomUI.Image("Clutter", parent, Color.white);
                img.sprite = sp; img.preserveAspect = true; img.raycastTarget = false;
                MushroomUI.Place(img.rectTransform, it.pos.x, it.pos.y, it.h * sp.rect.width / sp.rect.height, it.h);
                img.rectTransform.localRotation = Quaternion.Euler(0, 0, it.rot * .4f);
                img.rectTransform.localScale = new Vector3(it.flip ? -1f : 1f, 1f, 1f);
                return;
            }
        }
        bool rock = it.variant % 5 == 0;
        Image g = MushroomUI.Image("ForestObject", parent, Color.white);
        g.sprite = rock ? ForestToonArt.Rock() : ForestToonArt.Leaf(it.variant);
        g.preserveAspect = true; g.raycastTarget = false;
        float size = it.h * (rock ? 1.0f : 0.85f);
        MushroomUI.Place(g.rectTransform, it.pos.x, it.pos.y, size, size);
        g.rectTransform.localRotation = Quaternion.Euler(0, 0, rock ? it.rot : (it.variant * 7) % 360);
    }
    // Trascinamento col tasto sinistro per spostarsi, rotellina per lo zoom (centrato sul cursore).
    void UpdateMushroomView()
    {
        if (world == null || view == null || !IsOpen || !view.gameObject.activeInHierarchy) return;
        Mouse mouse = Mouse.current;
        if (mouse == null) return;
        Canvas c = view.GetComponentInParent<Canvas>();
        Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(view, mouse.position.ReadValue(), cam, out local);
        bool inside = view.rect.Contains(local);
        if (mouse.leftButton.wasPressedThisFrame && inside) { dragging = true; dragMoved = false; dragDist = 0f; dragLast = local; }
        if (dragging)
        {
            if (!mouse.leftButton.isPressed) dragging = false;
            else
            {
                Vector2 delta = local - dragLast; dragLast = local;
                dragDist += delta.magnitude; if (dragDist > 8f) dragMoved = true;
                world.anchoredPosition += delta;
            }
        }
        float scroll = mouse.scroll.ReadValue().y;
        if (inside && Mathf.Abs(scroll) > 0.01f)
        {
            float minZoom = 1f / sceneScale;
            float newZoom = Mathf.Clamp(zoom * Mathf.Exp(Mathf.Clamp(scroll, -120f, 120f) * 0.002f), minZoom, MaxZoom);
            Vector2 under = (local - world.anchoredPosition) / zoom;     // punto della scena sotto il cursore
            zoom = newZoom; world.localScale = new Vector3(zoom, zoom, 1);
            world.anchoredPosition = local - under * zoom;
        }
        // La scena non esce mai dal riquadro.
        Vector2 limit = (world.rect.size * zoom - view.rect.size) * .5f;
        Vector2 pos = world.anchoredPosition;
        pos.x = Mathf.Clamp(pos.x, -Mathf.Max(0, limit.x), Mathf.Max(0, limit.x));
        pos.y = Mathf.Clamp(pos.y, -Mathf.Max(0, limit.y), Mathf.Max(0, limit.y));
        world.anchoredPosition = pos;
    }
    void RefreshCounter() { counter.text = "Mushrooms remaining: " + (target - found) + "     Wrong clicks: " + misses; }
}
