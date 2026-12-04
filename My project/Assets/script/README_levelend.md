# Level End and Grandpa's Memories

## Common rules

- **Names**: object `LevelEnd`, text `PressE_Text`, photo scene `Grandpaphotos_lvl` + level number (e.g. `Grandpaphotos_lvl3`).
- **Scene names**: must be written **exactly the same** everywhere, uppercase letters included.

---

## Part 1 — LevelEnd in your level

### 1.1 Create the object
1. Open your level's scene.
2. **GameObject → Create Empty**.
3. Rename it **LevelEnd** (select it and press **F2**).
4. In the Inspector, in the **Transform** component:
   - **Position**: where the level ends (you can drag it in the Scene view);
   - **Rotation**: 0, 0, 0;
   - **Scale**: 1, 1, 1.

### 1.2 Box Collider (the zone)
1. **Add Component → Box Collider**.
2. Tick **Is Trigger**. This is essential: without it, the script never detects the player.
3. **Center**: X 0, Y 1.5, Z 0.
4. **Size**: X 3, Y 3, Z 3 (a 3-meter zone; you can make it bigger).

The green box you see in the Scene view is the zone: the player has to walk into it.

### 1.3 Rigidbody
1. **Add Component → Rigidbody**.
2. Tick **Is Kinematic** and untick **Use Gravity**. Otherwise LevelEnd falls when you press Play.

### 1.4 PassaggioLivello script
**Add Component** → search for **Passaggio Livello** → add it. You fill in its fields in step 1.6.

### 1.5 The "Press E to continue" text
1. In the **Hierarchy**, right-click an empty spot → **UI → Text - TextMeshPro**.
   - If the scene already has a Canvas, right-click directly on that Canvas so the text goes inside it.
   - If the *TMP Importer* window appears, click **Import TMP Essentials** and close it.
2. Rename **Text (TMP)** to **PressE_Text**.
3. In the Inspector, **TextMeshPro - Text (UI)** component:
   - **Text Input**: `Press E to continue`
   - **Font Size**: 40
   - **Alignment**: *center* (horizontal) and *middle* (vertical) buttons.
4. In the **Rect Transform** (at the top of the Inspector):
   - click the **square with the crosshair** on the left;
   - while holding **Alt + Shift**, click the square in the **bottom** row, **center** column;
   - **Pos Y**: 80 · **Width**: 800 · **Height**: 80.
5. Select the **Canvas** → **Canvas Scaler** component:
   - **UI Scale Mode**: Scale With Screen Size
   - **Reference Resolution**: 1920 × 1080
6. In the **Game** tab you should see the text at the bottom center. In Play mode it stays hidden until you enter the zone: that's normal.

### 1.6 Fill in the LevelEnd fields
Select **LevelEnd** and fill in the **Passaggio Livello** component:

| Field | What to put in it |
|---|---|
| **Giocatore** | The player character **taken from the Hierarchy** (e.g. `main_character`), not the prefab from the Project window |
| **Testo Prossimo Livello** | Drag `PressE_Text` from the Hierarchy |
| **Nome Scena Successiva** | `Grandpaphotos_lvlN` (N = your level number) |

Save the scene with **Ctrl + S**.

---

## Part 2 — The photo scene

### 2.1 Prepare the photos
1. Put Grandpa's photos for your level in a folder (e.g. `Assets/<your level>/GrandpaPhotos`).
2. Select them all in the **Project** window.
3. In the Inspector: **Texture Type → Sprite (2D and UI)** → **Apply**.

### 2.2 Create the scene
1. **File → New Scene** → choose the basic template with a camera (e.g. **Basic (URP)**) → **Create**.
2. **File → Save As** → name it **Grandpaphotos_lvlN** (e.g. `Grandpaphotos_lvl3`).
3. Keep the **Main Camera** that is already there.

### 2.3 Add the script
1. **GameObject → Create Empty** and rename it **GrandpaMemories**.
2. **Add Component** → search for **Grandpa Memories** → add it.

You don't need to create a Canvas, images or texts: the script creates them by itself when the scene starts.

### 2.4 Add the photos
1. In the **Grandpa's Path Photos** section, click **+** once for each photo.
2. In each element:
   - **Photo**: drag the photo from the Project window;
   - **Caption**: sentence shown at the bottom (can be left empty);
   - **Duration**: seconds for that photo. **0** = use the *Photo Duration* value.
3. Put the photos **in the order of the path** through the level.

### 2.5 Other settings

To keep all levels consistent, **only change the photos, the captions and Next Scene Name**, and leave everything else at its default value.

| Field | What it does |
|---|---|
| **Title** | Text fixed at the top (default: *The path Grandpa walked*) |
| **End Text** | Final message on a black screen; empty = no message |
| **Skip Text** | Small text at the top right that explains how to skip |
| **Font** | TextMeshPro font; empty = default font |
| **Text Color / Title Size / Caption Size** | Color and size of the texts |
| **Photo Duration** | Seconds for each photo (default 5) |
| **Fade Duration** | Length of the fades between photos |
| **End Text Duration** | How long the final message stays on screen |
| **Fill Screen** | On: photos fill the screen (edges may be cropped). Off: whole photo with black borders |
| **Slow Zoom / Max Zoom** | Slow zoom on the photos and how much to zoom |
| **Letterbox / Letterbox Height** | Black cinema bars and their height |
| **Photo Tint** | Photo tint: sepia = old photo look, white = original colors |
| **Vignette** | Dark edges around the photos (0 = off) |
| **Film Flicker** | Subtle old-film flicker |
| **Music / Music Volume** | Optional music and its volume |
| **Next Scene Name** | **Scene to load after the photos: the next level** |
| **Allow Skip** | If on, Space, Esc or the gamepad Start button skip the photos |

### 2.6 Test the scene on its own
Press **Play** in `Grandpaphotos_lvlN`: the photos should start. Then save with **Ctrl + S**.

---

## Part 3 — Add the scenes to the build

1. **File → Build Profiles**.
2. In the **Scene List**, with the scene open, click **Add Open Scenes**. Do this for:
   - your level's scene;
   - `Grandpaphotos_lvlN`;
   - the next level's scene, if it already exists.
3. Check that they are all ticked.

The first scene in the list is the one the game starts from; the order of the others doesn't matter.

---

## Part 4 — Full test

1. Open your level's scene and press **Play**.
2. Walk to LevelEnd: *Press E to continue* appears.
3. Walk away: the text disappears.
4. Walk back in and press **E**: Grandpa's photos start.
5. When the photos end, the next level loads.

---

## Common problems

| Problem | Solution |
|---|---|
| The text doesn't appear near LevelEnd | **Is Trigger** is off; the **Giocatore** field is empty or uses the prefab; the zone is too small; the player has no **CharacterController** or **Rigidbody** |
| LevelEnd falls when I press Play | In the Rigidbody, tick **Is Kinematic** and untick **Use Gravity** |
| I press E and the Console says *"non è caricabile"* or *"can't be loaded"* | The scene isn't in the **Scene List**, or its name is spelled differently |
| The Console says *"Inserisci il nome della scena successiva"* or *"set the Next Scene Name"* | The scene name field is empty |
| The E key does nothing and there are no errors | **Edit → Project Settings → Player → Other Settings → Active Input Handling**: *Input System Package* or *Both* |
| I can't drag a photo into **Photo** | The photo isn't a Sprite: **Texture Type → Sprite (2D and UI) → Apply** |
| The photo scene stays black | The **Photos** list is empty (Console: *"no photos assigned"*) |
| The photos are cropped at the edges | Untick **Fill Screen** |
| The texts in the photo scene don't show | **Window → TextMeshPro → Import TMP Essential Resources** |
| The component shows *"Missing script"* | The file name must match the class name: `PassaggioLivello.cs` and `GrandpaMemories.cs` |

---

## Quick checklist

- [ ] **LevelEnd** with Box Collider (**Is Trigger** ✓), Rigidbody (**Is Kinematic** ✓) and **Passaggio Livello**
- [ ] **PressE_Text** created and linked to LevelEnd
- [ ] **Giocatore** linked from the Hierarchy
- [ ] **Nome Scena Successiva** = `Grandpaphotos_lvlN`
- [ ] **Grandpaphotos_lvlN** scene with **GrandpaMemories** and the photos in order
- [ ] **Next Scene Name** = next level
- [ ] All scenes in the **Scene List**
- [ ] Everything tested with Play
