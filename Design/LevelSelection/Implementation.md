# Choose a Level in Unity

[Original concept](ChooseALevel.png) · [First visit](FirstVisit.png) · [Level 4 unlocked](UnitySelector.png) · [All ten completed](Completed.png)

Open [MainMenu.unity](../../Assets/Scenes/MainMenu.unity) and choose **Enter Lab**. To edit the board, open [LevelSelection.unity](../../Assets/Scenes/LevelSelection.unity). Its canvas contains all ten buttons, the progress bar, the experiment title, the hint and the Play and Menu controls. The preview creates its model when Play Mode starts.

## Interaction

The [chapter tabs](../Chapter2/Plan.md) replace the progress bar at runtime. Each shows its own count and uses the same ten tiles. Chapter 2 unlocks when all ten original experiments are complete.

Arrow keys move the cream focus ring. Enter selects a tile. Tab and Shift+Tab move among the chapters, grid, Play and Menu. The **Menu** button and Esc both return to the main menu. The gold tile shows the next new experiment, even while a student previews a completed one. Choosing a padlock makes it wiggle and explains what to finish. The Play button keeps the last playable choice.

**Levels** returns from the guided bench, including after a successful reaction. Leaving a level discards the current attempt and keeps earned checkmarks.

## Data and rendering

- [LevelProgress](../../Assets/Scripts/Managers/LevelProgress.cs) follows the chain starting at `Level01_HCl`. Keep the selector’s first level and the lab’s starting level aligned. The one-time selection is validated against that chain when entering the lab. Opening the lab directly still starts at Level 1.
- [LevelManager](../../Assets/Scripts/Managers/LevelManager.cs) saves a successful reaction once in local PlayerPrefs under `MolecularLab.LevelProgress.Completed.<level asset name>`. Preserve unique asset names when changing the displayed titles. A shared computer account shares the saved checkmarks.
- [LevelPreview](../../Assets/Scripts/UI/LevelPreview.cs) displays the first product from each recipe, or a known reactant when the product is missing. It reuses the bench’s animated models and atom lettering. The rust preview shows a group of iron and oxygen atoms representing a formula unit. The carbon dioxide preview uses paired bonds.
- The board uses a 1672 × 941 Expand canvas. The projector uses the menu camera and background shader. The gold action button shares the main menu artwork. The controls shader removes the atlas haze and renders the keyboard outline.
- The build order is `MainMenu` → `LevelSelection` → `Laboratory - new models`. The checked-in Web snapshot requires a separate rebuild.

## Verification

Unity 6000.3.9f1 Play Mode ran from the main menu through all ten reactions, checking reset, locked tiles, progress, every preview, Play again, replay and returning to the menu. Two macOS player launches checked a fresh save and a returning save at 1440 × 810 and 1280 × 800. Test runs used separate preference keys. The release build excludes the temporary verifier.

Unity UI references consulted include Canvas, Canvas Scaler, Designing UI for Multiple Resolutions, Rect Transform, Basic Layout, Event System, Input Modules, Graphic Raycaster and TextMesh Pro.

### Artwork prompts

Both edits used the built-in image generator with [the approved screen](ChooseALevel.png) as the reference.

<details>
<summary>Opaque background · Assets/Art/LevelSelection/Projector.png</summary>

Edit this supplied game screenshot to produce its clean background art layer, landscape 16:9 exactly matching the original frame. Do not redesign. Preserve the original off-center curved chalkboard at the same size, shape and position, green rim, the elegant illustrated “Choose a Level” title, doodle flask, stars and curved mint underline EXACTLY where they are. Preserve the full laboratory background, projection base, glowing beams, white curved orbit lines, twinkles, leaves, notebook, pencil and glassware. Erase the three spherical atoms O C O and their metallic rods completely from mid-air on the right, restoring empty softly blurred sunlit laboratory windows in their place. On the left, ERASE “← Back”, progress text and entire progress bar, all ten square tiles including their badges and yellow accent strokes, molecule name, entire gold button and bottom tip. Restore continuous blank dark textured teal chalkboard in all those areas. The ONLY text left is the original large decorative title “Choose a Level” at the top left. Everything below the underline on the board is empty dark teal, ready for me to overlay real Unity controls. No change in crop or composition.

</details>

<details>
<summary>Transparent control sheet · Assets/Art/LevelSelection/LevelControls.png</summary>

Create an isolated TRANSPARENT game sprite sheet, ratio 3:2 landscape, from this approved UI screenshot. Extract ONLY its game keycaps and small icons, redrawing them cleanly for reuse. No backdrop or board, no digits, no characters, no letters, no words. Exactly two rows. Top row: three LARGE IDENTICALLY SIZED blank square rounded keycaps, spaced evenly, straight-on, each about 395px square. First the luminous mint green keycap from tile 1, then the sunny yellow keycap from tile 4 (no outline, no rays), then the dark petrol teal keycap from tile 5. Preserve the generously rounded corners, subtle gradient, upper left arcing narrow white reflection line, thin light rim highlight and deep bottom bevel, tiny soft drop shadow. Remove all numbers, checks and padlocks from the squares; they must be clean blank usable button faces. Bottom row: four separate smaller individual icons each centered in its own space: 1 round badge with bright mint outline dark teal fill white check mark, 2 closed ivory padlock with dark navy keyhole, 3 set of three short yellow attention rays as above 4, 4 chunky cream left pointing arrow as in Back. Make every asset isolated with large transparent margins on all sides, no overlaps. No other elements.

</details>
