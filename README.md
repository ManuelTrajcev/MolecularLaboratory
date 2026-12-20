# Virtual Laboratory for Material Structure at the Molecular Level

Virtual Laboratory is a keyboard-and-mouse chemistry game for desktop computers and browsers. Explore the lab at the scale of atoms and molecules, assemble the ingredients in a recipe, and watch them react.

## Playing the game

Choose **Enter Lab** to open [Choose a Level](Assets/Scenes/LevelSelection.unity). **How to Play** shows the first reaction in pictures. Use the mouse, arrow keys, W/S or Tab/Shift+Tab to navigate the menu. Press Enter to select and Esc to close the guide.

The gold tile shows your next experiment. Choose a tile to preview its molecule, then press **Play** or **Replay**. Arrow keys move between tiles, Enter chooses a tile, Tab or Shift+Tab moves between the grid, Play and Back, and Esc returns to the main menu. A padlock tells you which level to finish first.

Each successful reaction earns a mint checkmark and unlocks the next experiment. Progress is saved locally on this device. Use **Levels** at the guided bench to pick another experiment. Leaving an unfinished experiment discards its current attempt. Replaying or resetting a level keeps your checkmarks.

1. Follow the yellow arrow to an element. Drag it onto the **Small Molecule Chamber** and release when the ring lights up. You can also click the element, then click the chamber.
2. Add the next atom until the ingredient is ready. Some recipes use a single atom.
3. Move the finished ingredient to the **Reaction Chamber** on the right. The counters track how many of each ingredient you have added.
4. [See what you made](Design/LevelCompletion/Implementation.md) and choose **Play Level …** to continue, **Replay** to try the same experiment, or **Levels** to return to the selector. After the last reaction, **Choose a level** opens the completed set.

The completion screen works at the guided bench and in the first-person room. Move between buttons with Tab or Shift+Tab and press Enter to choose. Press R to replay. You can use the buttons as soon as the reaction finishes. Continuing or replaying returns you to the mode you were using.

| Guided bench | Control |
| --- | --- |
| Select and place | Tab or Shift+Tab to move focus, Enter to place the selected atom or transfer a finished ingredient |
| Cancel a pick | Esc or right-click |
| Help | Y |
| Restart this level | R or Reset |
| Explore the room | Open Help and choose Explore lab. Press B to return to the bench. Switching modes restarts the current level. |

### First-person exploration

Click the room to capture the mouse. Read the equation on the table to your right and pick elements from the full Periodic Table. Both modes use the same ten reactions.

| In the lab | Control |
| --- | --- |
| Look and move | Mouse to look, **WASD** to move, **Space/C** to rise or descend |
| Move faster or more precisely | Hold **Shift** for speed or **Ctrl** for precision |
| Select or grab | **Left-click** to select. Hold left mouse and drag an atom or molecule, then release to drop it. |
| Adjust a held piece | Aim at a chamber for assisted placement. Hold **Ctrl** to place manually. Scroll to change depth. Use **Shift + movement keys** to reposition or **Q/E** to rotate. |
| Zoom | Hold **Z** or the **right mouse button** |
| Delete an atom | Aim at an unstaged atom and press **X** |
| Show or hide help | **Y** |
| Free or recapture the cursor | **Esc** releases the cursor and cancels a grab. Click the lab view to recapture it. |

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

The checked-in Web player consists of `index.html`, `Build/`, and `TemplateData/` at the repository root. Serve the checkout over HTTP to play this snapshot locally. For example, run the following command from the checkout and open [the local player](http://localhost:8000/) in a desktop browser.

```bash
python3 -m http.server 8000 --bind 127.0.0.1
```

Changes to Unity scripts or assets require a fresh Web build. In **File → Build Profiles**, switch to **Web** and use **Build And Run** in a separate output directory to test the new player. When refreshing the checked-in player, update the generated page, template assets, and Build files together.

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
- For a Web player that loads but ignores the mouse, click the lab view to capture the pointer.
