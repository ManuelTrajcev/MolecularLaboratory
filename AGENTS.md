# AGENTS.md

## Project

Virtual Laboratory for Material Structure at the Molecular Level is an educational chemistry game for keyboard and mouse. Target standalone computers first and keep the Web player usable in desktop browsers. Use Unity Play Mode and standalone macOS builds for local development and testing.

- Unity `6000.3.9f1` with URP `17.3.0` and Linear color space.
- Input System `1.18.0` is the active input backend. Main-menu UI uses uGUI, TextMesh Pro, and `InputSystemUIInputModule`.
- The build starts in `Assets/Scenes/MainMenu.unity`, opens `Assets/Scenes/LevelSelection.unity`, then enters `Assets/Scenes/Laboratory - new models.unity`. Check the active Build Profile's scene list when changing the startup flow.
- `LevelSelectionController` follows the same first level and `NextLevel` chain as `LevelManager`. `LevelProgress` uses level asset names as local save identifiers. Keep them stable and unique.

## Gameplay and code

- The Periodic Table spawns atoms. Players assemble required molecules in the Small Molecule Chamber and stage them in the Reaction Chamber. `LevelManager` coordinates recipe progression, feedback, hints, and reset/next/retry actions.
- `Assets/Scripts/Chemistry/` contains atoms, bonds, molecule identification, and reaction logic. Element, level, and reaction data are ScriptableObjects under `Assets/ScriptableObjects/`.
- `LaboratoryBench` opens the guided workbench in the lab scene. `BenchChemistry` routes its drops through the existing spawners and chambers. `BenchHud` displays the current recipe and `BenchPresentation` renders the models. Keep the existing room available through Help → Explore lab.
- `MouseControlCamera` owns first-person navigation, cursor capture, selection, and manipulation. `AtomGrabSensor` handles the held-object lifecycle. Preserve cancellation on cursor release and focus loss.
- `MainMenuController` owns menu focus and the instructions modal. The menu uses a free pointer. Keep the keyboard path usable and keep focus and clicks inside the active modal.
- `LaboratoryInstructionContent` provides in-lab instructions. The illustrated menu guide is `Assets/Art/Laboratory/BenchGuide.png`. Keep both and the [README controls](README.md#playing-the-game) current when bindings change.

## Conventions

- Use PascalCase for types and methods, camelCase for fields, and an underscore prefix for private implementation fields. Prefer `[SerializeField] private` for Inspector references.
- Namespace scripts under `MolecularLab`, grouped by responsibility. Prefer ScriptableObjects for authored data and events for decoupled notifications.
- Use existing URP shaders and TextMesh Pro for UI text. Preserve lightweight meshes and materials for repeated atoms. Use asynchronous scene transitions through `SceneFadeManager`.
- Commit Unity assets with their `.meta` files. Keep Force Text serialization for scenes, prefabs, and assets. Git LFS tracks large binary assets, and Git ignores generated Unity caches. The [README](README.md) describes LFS setup and the optional UnityYAMLMerge driver.

## Builds and verification

- Exercise the normal path from **Enter Lab** through a complete reaction when changing interaction, UI, or progression. Check pointer capture and cancellation separately in a fresh Web build when changing input code.
- The root `index.html`, `Build/`, and `TemplateData/` are a checked-in Web snapshot. Unity changes require a fresh Web build to appear there. Use a separate output directory for local tests and update the snapshot only when the task calls for it. Follow [the Web build notes](README.md#play-or-rebuild-the-web-player).

## Agent workflow

When sub-agents are available and the session permits delegation, use `gpt-6.3-astra` at extra-high reasoning effort for planning, complex reasoning, and integration review. Then delegate scoped implementation and simpler tasks to `gpt-6.2-sol` at low or medium reasoning effort. Give each sub-agent a clear deliverable and file ownership, then review the combined changes and verify the result from the normal entry points.
