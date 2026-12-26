# Guided laboratory

[First reaction video](FirstReaction.mp4) · [Assembly view](UnityBench.png) · [Completion screen](../LevelCompletion/Implementation.md) · [Original concepts](Concept.md)

From **Enter Lab**, [choose a level](../LevelSelection/Implementation.md) and press **Play** to open [the guided bench](../../Assets/Scenes/Laboratory%20-%20new%20models.unity). Use **Levels** to return to the selector. The main menu’s illustrated guide teaches the bench shortcuts. Press **Y** to read the [bench instructions](Help.png), then **Esc** to close them and continue the same experiment.

## How it works

- [LaboratoryBench](../../Assets/Scripts/UI/LaboratoryBench.cs) manages picking, dragging, click-to-place, keyboard focus and cancellation. A free pointer works throughout the bench. Reset changes to Cancel during a pick.
- [BenchChemistry](../../Assets/Scripts/Interaction/BenchChemistry.cs) uses the existing element spawners, Small Molecule Chamber, Reaction Chamber and LevelManager. The guided drop zones replace physical proximity tests at the bench. The room camera and first-person input stay disabled.
- [BenchHud](../../Assets/Scripts/UI/BenchHud.cs) draws the objective, equation, shortcut tiles and instructions from the active recipe. The [Periodic Table](../PeriodicTable/Implementation.md) opens on the bench and displays every element. The underline moves with the required ingredient. Counters increase when a piece reaches the Reaction Chamber.
- [BenchPresentation](../../Assets/Scripts/UI/BenchPresentation.cs) draws the workbench and product view using a dedicated orthographic camera on layer 30. The reference area is 1672 × 941. The [art folder](../../Assets/Art/Laboratory) contains two background images, the control atlas and the illustrated guide. Atoms and bonds use live 3D meshes. The aiming brackets, moving arrow, projector lighting and product reveal are independent of the artwork.
- [BenchGeometry](../../Assets/Scripts/UI/BenchGeometry.cs) uses simplified teaching models. The iron oxide result shows formula units. The simulation and preview share a [β-D-glucose model](../../Assets/Scripts/Chemistry/GlucoseStructure.cs). Five carbons and one oxygen form the ring. Carbon 6 attaches to carbon 5 outside it. Level 8 advances to level 9 and level 10 uses the glucose recipe.

## Verification

The first visual review found a guide arrow across the element selector, a tight heading and stars crossing molecules. The next pass moved the arrow below the tiles, resized the heading and spaced the product groups. Later passes checked the drag preview and corrected a TextMesh Pro subscript exception for glucose.

Unity 6000.3.9f1 Play Mode ran from the menu through all ten levels using the element and transfer controls, including 96 placements, 42 transfers and a return to level 1. Checks covered the illustrated guide, help, a wrong element, reset and switching to the room and back. Captures included a widescreen layout and a 4:3 layout. Unity Editor's search index logged an unrelated startup exception in batch Play Mode. The game checks completed.

A separate instrumented macOS player used virtual mouse and keyboard events to verify wrong picks, Escape cancellation, two-click placement, keyboard placement, dragging, Reset, Help, focus, Next level and both view changes. The video is a 1280 × 720 capture of that first reaction. The delivery build was compiled separately without the verifier and passed macOS code signature verification. Web Build Support was absent, so the checked-in Web snapshot remains unchanged.

The layout follows the project's installed uGUI guides for Canvas, Canvas Scaler, multiple resolutions, Rect Transform, basic layout, Event System, Input Modules, Graphic Raycaster and TextMesh Pro.

<details>
<summary>Artwork prompts</summary>

The built-in image generation tool used the two concept images as references for the background layers and controls, and the previous illustrated guide for the new control legend. The control atlas requested transparency.

### Workbench.png

```text
Perform a precise production inpaint of this exact 16:9 video game frame, a CLEAN EMPTY PLAYABLE BENCH background layer for a Unity game. Match original canvas, EXACT composition, framing, size, lighting and colors, no new objects. Keep the worktop, laboratory, test tubes, leaves and notebook. Preserve both projector devices in EXACT position, front labels "Small Molecule Chamber" and "Reaction Chamber" exactly as written on their physical bases. Keep the projector concentric luminous rings on each top surface but make both rings CYAN like the one on the right, with no rising beams. Keep the ANGLED Periodic Table device in EXACT position at left with its title "Periodic Table" and underline, but remove BOTH H and Cl buttons to leave the entire dark teal display under that heading blank. Unity will insert real buttons there.
Erase COMPLETELY the following UI elements and fill in matching background behind them:
- Erase entire Level 1 chalkboard top left including badge, text, outline and doodles; fill with blurred teal classroom shelving continuing the background.
- Erase entire Y and Esc bar top right, filling with window and tree leaves.
- Erase BOTH white H atoms, green light rays, floating sparkles, white reticle, yellow arrow above the main projector, leave empty air between room and the empty circular cyan platform.
- Erase entire yellow bottom button along with text and mouse icon. Fill with bare wooden surface.
Exactly THREE texts remain in the full frame: "Periodic Table" on the empty terminal, "Small Molecule Chamber" on middle platform, and "Reaction Chamber" on the right. No added marks. This must be a pixel-matched wide clean plate.
```

### Original ResultBench.png

The [completion design](../LevelCompletion/Implementation.md) supersedes this earlier result artwork.

```text
Precise production inpaint for a Unity game, make this 16:9 image into an EMPTY background art layer. Keep this same composition and size and lighting. Preserve the same exact bright lab, wood tabletop, foreground leaves, pencil and notebook, test tubes, teal cabinets and windows. Keep the large centered projector EXACTLY where it is with its glowing turquoise concentric cyan rings and upward teal glow beams and lovely specks of light. Keep the existing dark teal physical label on the front of the main device, exact spelling "Reaction Chamber".
Completely erase ALL of these elements and replace each with continuous matching scenery: both floating HCl molecules (all four spheres and both silver bonds), both white curves and sparkles; whole top left level 1 HUD and chalkboard; entire upper right keys and dark strip; ENTIRE bottom dark wide bar including its text and Next level button. Fill that gap with continuous bare wood. The only text in the resulting frame must be the single physical front nameplate "Reaction Chamber". No UI no bubbles no atoms, perfectly clean plate for overlaying real 3D objects.
```

### Hud.png

```text
Generate a clean cutout sprite atlas for this exact existing game HUD using the attached screenshot as the style and shapes reference. WIDE 3:2 landscape. Transparent alpha PNG. Extract ONLY these separated game UI sprites, perfectly front-facing, no perspective. NO LETTERS, NO WORDS, NO CHEMISTRY SYMBOLS OR NUMBERS, NO text anywhere. Keep each button body solid and opaque, no checkerboard.
FIRST ROW: on the LEFT occupying 55% width, the dark teal textured rounded chalkboard panel from the top left, with its hand-drawn mint outline and small doodle of a flask in its upper right corner. Keep the attached tilted bright golden yellow badge at its top left but completely BLANK inside, erase Level 1. Leave the board completely empty too, no underline, no checkmark. On the RIGHT half a separate reusable blank wide dark teal rounded horizontal pill panel, bright mint rim, no icons or text, isolated.
SECOND ROW: one very wide long blank golden yellow rounded glossy button, like the bottom prompt, empty center without words or icons. To its right, a single isolated cream white beveled rounded square keycap with shading and empty face for game element buttons.
THIRD ROW: 4 SEPARATE icons generously spaced: a dark navy outline computer mouse like bottom screenshot with yellow left button, a thick rough yellow chalk arrow pointing straight DOWN, a rough horizontal hand-drawn yellow underline stroke, a yellow cartoon four-point star sparkle with dark outline.
All separate cutouts with comfortable empty transparent gutters for easy slicing. Match style including teal textures, fresh mint, warm yellow. High quality sharply defined. NO SCENE or background or ground shadows.
```

### BenchGuide.png

```text
Only change the single line of text in the bottom strip beneath the horizontal mint rule. Keep all 3 steps, illustrations, chemistry letters H and Cl (lowercase L), numbers, mint frame, typography, and the wide landscape 2:1 aspect unchanged. Replace the whole existing "WASD to move ... Esc to free the mouse" footer with exactly these words in the same single centered row of mint green bold text: "Drag to move   •   Tab to select   •   Enter to place   •   Y for help   •   Esc to cancel". Leave comfortable padding. No other changes.
```

</details>
