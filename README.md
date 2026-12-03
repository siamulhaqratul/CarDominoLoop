# Car Domino Loop

A 3D top-down/angled hypercasual color-sorting puzzle game built in Unity (`2022.3.62f2`, URP) on top of **RatulFramework** (`RT*`).

## High Concept
Tap cars from the bottom launch queue to send them onto a counter-clockwise rounded-rectangle road conveyor surrounding a central multi-lane parking lot:
- **Top-In, Bottom-Out Domino Chain Reactions:** Parking lanes hold up to 5 cars. Entering a full lane pops the bottom-most car onto the conveyor to circle into its own matching lane.
- **Linked Cars (Level 5+):** Paired cars connected by an elastic rod launch together in a staggered zipper merge.
- **Mystery Cars `?` (Level 11+):** Slate-purple disguised cars that reveal their true color upon merging onto the conveyor loop.
- **30 Handcrafted Levels:** Imported from `Assets/Data/levels.json` into individual `CarDominoLevelSO` assets under `Assets/Resources/Levels/`.

## Project Structure
- `Assets/Scripts/Runtime/` — Core gameplay, conveyor track, car state machine, parking lot, queue, diorama, UI, and audio/haptics (`Ratul Structure`).
- `Assets/Scripts/Editor/` — JSON-to-ScriptableObject level importer and level solvability validator.
- `Assets/Data/levels.json` — Master 30-level dataset.
- `Assets/Resources/Levels/` — Individual `CarDominoLevelSO` assets and `RTLevelSOHolder`.
- `Assets/ThirdParty/RatulFramework/` & `Assets/ThirdParty/RatulExt/` — Core game backend, managers, pooling, save system, and extensions.

## Platform & Settings
- **Unity:** `2022.3.62f2` (URP)
- **Target:** Mobile Portrait (`9:16`, `1080×1920` reference resolution)
- **Company / Product:** `Ratul` / `Car Domino Loop`
- **Bundle ID:** `com.ratul.cardominoloop`

## Car Visuals Pipeline (Mini_Car)
- **Source model:** `Assets/GameAssets/Art Graphics/Models/Cars/Mini_Car.fbx` (import settings are enforced by `CarModelImportPostprocessor`).
- **RTTools → Car Domino Loop → Build Car Visual Assets:** splits the FBX into body + 4 wheel meshes (pivot at each hub), tags temporary colour regions (paint / black / white) into vertex colours, generates temporary eye sprites, the 9 `Custom/CarPaint` colour materials and `CarUnit_Mini.prefab`, and writes `Assets/Resources/CarVisualConfig.asset`. Re-run it whenever the artist updates the FBX.
- **Final art swap (no code changes):** texture → enable *Use Texture* on the `Car_*` materials and assign Albedo + Paint Mask; eye sprite sheet → replace sprites in `CarEyesSheet_Temp.asset` (or point `CarVisualConfig` at a new `CarEyesSheetSO`).
- **Motion tuning:** wheel spin, steering, lean, bounce, squash & stretch live in `CarVisualConfig → Motion`.
- **RTTools → Car Domino Loop → Build Car VFX Library:** copies the Epic Toon FX effects we use into `Assets/GameAssets/VFX Effects/Particles/Car/`, converts their materials to URP particles (soft particles off) and writes `Assets/Resources/CarDominoVfxLibrary.asset`.
- **RTTools → Car Domino Loop → Build Runtime Material Templates:** template materials in `Resources/MaterialTemplates` keep runtime-created materials' shaders in player builds.
