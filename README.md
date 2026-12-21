# Virtual Laboratory for Material Structure at the Molecular Level

Virtual Laboratory is a keyboard-and-mouse chemistry game for desktop computers and browsers. Explore the lab at the scale of atoms and molecules, assemble the ingredients in a recipe, and watch them react.

## Playing the game

Choose **Enter Lab** to open [Choose a Level](Assets/Scenes/LevelSelection.unity). **How to Play** shows the first reaction in pictures. You can click through every step or use the controls shown in the guide. Use the mouse, arrow keys, W/S or Tab/Shift+Tab to navigate the menu. Press Enter to select. Click **Close** or press Esc to dismiss the guide.

The gold tile shows your next experiment. Choose a tile to preview a molecule, then press **Play** or **Replay**. Arrow keys move between tiles and Enter chooses a tile. Tab or Shift+Tab moves between the chapter tabs, grid, Play and Menu. Click **Menu** or press Esc to return to the main menu. A padlock tells you which level to finish first.

Each successful reaction earns a mint checkmark and unlocks the next experiment. Progress is saved locally on this device. At the bench or on a formula question, choose **Levels** to pick another experiment or **Menu** to return to the main menu. Leaving an unfinished experiment discards its current attempt. Replaying or resetting a level keeps your checkmarks.

Finish all ten experiments in **Chapter 1 · Build Molecules** to unlock **Chapter 2 · Missing Formulas**. Levels 11–20 start with a reaction that has one formula missing. Count each kind of atom on both sides, including the numbers in front of the formulas. Click one of the three cards or use the arrow keys or Tab and press Enter. **Hint** gives a counting tip, which also appears after 30 seconds. Esc returns to Levels.

When the equation is complete, choose **Start experiment**. Build the reactants and finish the reaction to earn the checkmark. Reset and Replay start the challenge again with the formula question.

1. Click the **Periodic Table** on the left. Hover over any of the 118 elements or use the arrow keys to see its name, atomic number, mass, state and period. The recipe below the table shows how many of each ingredient you still need.
2. Click an element tile or a shortcut below the table. Choosing H places [one complete H₂ molecule](Design/PeriodicTable/HydrogenPair.png) on the small chamber.
3. If the element has several forms, choose one. For example, click O and choose [O₂](Design/PeriodicTable/OxygenDirect.png) or [O₃](Design/PeriodicTable/Ozone.png). The molecule appears with all its atoms joined.
4. When the **Small Molecule Chamber** shows a recipe, collect each sample there. In [Level 7](Design/PeriodicTable/Walkthrough.mp4), click **C** once to add a carbon atom. Open the table twice more and choose H each time to add two H₂ pairs. Click [Make CH₄](Design/PeriodicTable/MethaneReady.png) to join them. **Undo** removes the last sample.
5. Drag each finished molecule onto the **Reaction Chamber**, or click the molecule and then the chamber. You can also press Enter. In [Level 8](Design/PeriodicTable/WaterReady.png), two H₂ pairs and one O₂ pair make two H₂O molecules. The chamber discards the extra one. In Level 10, both are needed, so move them one at a time.
6. [See what you made](Design/LevelCompletion/Implementation.md) and choose **Play Level …** to continue, **Replay** to try the same experiment, or **Levels** to return to the selector. After the last reaction, **Choose a level** opens the completed set.

Once a sample is ready, move it to the Reaction Chamber before choosing another. You can still browse the table. If the sample doesn’t fit the recipe, the chamber clears it and gives you a hint. Your reaction count stays the same.

After 30 seconds without progress, a blinking outline shows the next step. It can point to the table, an element, a form or **Make**. Adding a correct sample restarts the timer. When a sample is ready, the hint shows where to move it. Opening Help or switching away pauses the timer.

On the completion screen, move between buttons with Tab or Shift+Tab and press Enter to choose. Press R to replay. After Level 10, **Start Chapter 2** takes you to the first missing formula.

| Guided bench | Control |
| --- | --- |
| Open and select | Enter to open the table, choose the focused ingredient or transfer the prepared sample |
| Browse | Arrow keys to explore the table. Tab or Shift+Tab to cycle through remaining ingredients and Close, or through choices in a popup |
| Build a molecule | Enter to add the focused sample, then Enter on Make to join the samples. Tab to reach Undo. |
| Cancel a pick or close a popup | Esc or right-click |
| Help | Y to open or close. Esc or the Close button also returns to the bench. |
| Restart this level | R or Reset |

## Set up the Unity project

- Install **Unity 6000.3.9f1** through Unity Hub. Add **Web Build Support** if you will build for browsers.
- Install Git and Git LFS. On macOS, use `brew install git git-lfs`. On Windows, use the Git and Git LFS installers.
- The project uses URP `17.3.0`, Input System `1.18.0`, and uGUI with TextMesh Pro.

```bash
git lfs install
git clone <repo-url>
cd <checkout-directory>
git lfs pull
```

In Unity Hub, add the checkout directory and open it. Allow Unity to finish importing the assets on first launch. Open [MainMenu.unity](Assets/Scenes/MainMenu.unity) and press **Play** to test the full flow. For a standalone local test, open **File → Build Profiles**, switch to **macOS**, and use **Build And Run**. The enabled scenes are `MainMenu`, `LevelSelection` and `Laboratory - new models`, in that order.

## Play or rebuild the Web player

The checked-in Web player consists of `index.html`, `Build/`, and `TemplateData/` at the repository root. To publish with [GitHub Pages](https://docs.github.com/en/pages/getting-started-with-github-pages/configuring-a-publishing-source-for-your-github-pages-site), choose **Deploy from a branch**, select the branch containing the build and choose **/ (root)**. Keep `.nojekyll` at the root and the template images outside Git LFS.

For local testing, run the following command from the checkout and open [the local player](http://localhost:8000/) in a desktop browser.

```bash
python3 -m http.server 8000 --bind 127.0.0.1
```

Changes to Unity scripts or assets require a fresh Web build. Switch to **Web** in **File → Build Profiles**. In **Player Settings → Publishing Settings**, set **Compression Format** to **Gzip** and enable **Decompression Fallback** so the Unity loader can unpack the `.unityweb` files on GitHub Pages. Use **Build And Run** in a separate output directory for testing. When refreshing the snapshot, replace the root `index.html`, `Build/`, and `TemplateData/` together.

## Music and sound effects

[Listen to a 31-second preview](Design/Audio/Preview.mp3) of the original score and effects. **Discovery** continues through the menu and level selection. **Experiment** plays at a slower pace during puzzles and reactions. Both chapters end with a longer celebration tune.

[LabAudio](Assets/Scripts/Managers/LabAudio.cs) starts automatically, crossfades the two tracks and lowers the music for correct answers and celebrations. The [audio files](Assets/Resources/LabAudio) are 44.1 kHz WAVs. Keep each effect’s filename aligned with its `LabCue` name when replacing a sound.

## Project layout

- `Assets/Scenes/` contains the main menu, level selection and laboratory scenes.
- `Assets/Scripts/Chemistry/` and `Assets/ScriptableObjects/` contain atoms, bonds, element definitions, and level and reaction data.
- `Assets/Scripts/Interaction/` contains the desktop camera, atom grabbing, periodic table, and chamber interactions.
- `Assets/Scripts/Managers/` and `Assets/Scripts/UI/` handle progression, scene transitions, audio, and UI.

See [AGENTS.md](AGENTS.md) for project conventions.

## Setting up Unity YAML merge (optional, per-machine)

`.gitattributes` declares `merge=unityyamlmerge` for Unity scene/prefab/asset files, but git only honors that if you've registered the driver. Without it, git falls back to a default 3-way merge — fine for small files, but can corrupt large scenes. Configure once per machine:

**macOS** — locate the tool inside your Unity install:

```bash
# Adjust the version segment to match your installed Editor
TOOL="/Applications/Unity/Hub/Editor/6000.3.9f1/Unity.app/Contents/Tools/UnityYAMLMerge"

git config --global merge.unityyamlmerge.name "Unity SmartMerge"
git config --global merge.unityyamlmerge.driver "$TOOL merge -p %O %B %A %A"
git config --global merge.unityyamlmerge.recursive binary
```

**Windows (PowerShell):**

```powershell
$Tool = "C:\Program Files\Unity\Hub\Editor\6000.3.9f1\Editor\Data\Tools\UnityYAMLMerge.exe"
git config --global merge.unityyamlmerge.name "Unity SmartMerge"
git config --global merge.unityyamlmerge.driver "`"$Tool`" merge -p %O %B %A %A"
git config --global merge.unityyamlmerge.recursive binary
```

**Linux:**

```bash
TOOL="$HOME/Unity/Hub/Editor/6000.3.9f1/Editor/Data/Tools/UnityYAMLMerge"
git config --global merge.unityyamlmerge.name "Unity SmartMerge"
git config --global merge.unityyamlmerge.driver "$TOOL merge -p %O %B %A %A"
git config --global merge.unityyamlmerge.recursive binary
```

Verify it took:

```bash
git config --global --get merge.unityyamlmerge.driver
```

Now merging branches that touch the same scene falls back to Unity's structural YAML merge first, which understands GameObject hierarchy and component overrides. If that fails (genuinely conflicting changes), you'll be dropped into a normal text conflict to resolve manually.

## Troubleshooting

- If Unity reports a version mismatch, open the project with **6000.3.9f1**.
- If binary assets are missing, run `git lfs install` and `git lfs pull` from the checkout.
- If **Web** is missing in Build Profiles, add **Web Build Support** to this Editor version in Unity Hub.
- If the Web player ignores keyboard input, click inside the game to give it focus.
