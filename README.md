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
