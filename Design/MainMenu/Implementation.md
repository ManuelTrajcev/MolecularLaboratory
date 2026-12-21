# Discovery Bench in Unity

[Original concept](DiscoveryBench.png) · [Animation in the macOS player](UnityMenu.mp4) · [Menu capture](UnityMenu.png) · [Guide capture](HowToPlay.png)

Open [MainMenu.unity](../../Assets/Scenes/MainMenu.unity) in Unity 6000.3.9f1 and press Play. **Enter Lab** opens [Choose a Level](../LevelSelection/Implementation.md) through `SceneFadeManager`.

## Artwork and controls

The logo uses the spelling **Molecular Laboratory** from the approved concept. The four button labels and the How to Play caption use TextMesh Pro. The menu textures are in [Assets/Art/MainMenu](../../Assets/Art/MainMenu).

| Asset | What it controls |
| --- | --- |
| DiscoveryBench.png | The classroom, chalkboard, projector and logo form a single background. |
| AtomSurfaces.png | Artwork for H and Cl, including both symbols. The two atlas regions on **Hydrogen Chloride** set the centers and radii. |
| MenuControls.png | Text-free button faces and icons. Each **Artwork** child uses a separate UV rectangle from this sheet. |
| [BenchGuide.png](../../Assets/Art/Laboratory/BenchGuide.png) | One illustrated card shows all three steps together. The caption below it explains that players can click through the steps or use the listed controls. Click **Close** or press Esc to dismiss the guide. Refresh the card when the first reaction or keyboard shortcuts change. |

[MenuMolecule](../../Assets/Scripts/UI/MenuMolecule.cs) creates two spheres and a cylinder in Play Mode. They move together around a common pivot. [MenuMolecule.shader](../../Assets/Shaders/MenuMolecule.shader) maps the letters to the spheres and shades the metal bond. The model stays separate from the lab simulation and has no colliders.

[MenuCamera](../../Assets/Scripts/UI/MenuCamera.cs) fits the same 1920 × 1080 reference area as the overlay canvas. The [backdrop shader](../../Assets/Shaders/MenuBackdrop.shader) extends the edge colors on taller or wider displays. The central image keeps its proportions.

[MainMenuController](../../Assets/Scripts/UI/MainMenuController.cs) manages selection, modal isolation and scene loading. [MenuButtonFeedback](../../Assets/Scripts/UI/MenuButtonFeedback.cs) tints the artwork on hover and press, and underlines the selected label for keyboard navigation. The browser player omits Exit.

## Verification

- Unity Play Mode rendered the menu at 1672 × 941 and 1200 × 900. The first pass showed wide button labels and a dense help panel. The second tightened the labels and introduced the illustrated guide. The final pass enlarged the guide and left a gap above Close.
- The still captures used the game camera and a temporary render texture in an isolated project copy. The scene uses an overlay canvas in the player.
- The Play Mode check validated the three hit areas, molecule motion, modal focus and click blocking, return focus, keyboard navigation events, and scene transition. It spawned two H and two Cl atoms through the periodic table, moved the pairs into the reaction chamber through the grab API and verified **Next** advanced the level.
- The standalone macOS build passed code-signature verification. A separate 1280 × 720 test build recorded the animation and used a virtual keyboard to verify Tab, Shift+Tab, W/S, arrow keys, Enter, Escape, focus highlighting, modal isolation and quitting through Exit. The delivered app excludes the test scripts.
- The checked-in Web snapshot is unchanged. The installed Unity editor has the macOS module only.

## Design references

The layout follows the uGUI documentation installed with this project for Canvas, Canvas Scaler, designing for multiple resolutions, Rect Transform, basic layout, Graphic Raycaster, Event System, Input Modules and TextMesh Pro.

<details>
<summary>Artwork generation prompts</summary>

Each image used the built-in image generation tool with [the approved concept](DiscoveryBench.png) as its reference. Only the button sheet requested transparency.

### DiscoveryBench.png

```text
Produce the BACKGROUND layer of this exact game menu for use as an actual production Unity background, preserving the original 16:9 widescreen canvas and keeping every unedited feature in the EXACT SAME position and size. Precise inpainting only. The Molecular Laboratory two-line hand-lettered logo with orbit and underline stays IDENTICAL, same size and position, spelled "Molecular Laboratory". Keep both edge chalk doodles, board contours, all leaves, sunlit windows, warm desk, and glowing projector base. Make exactly TWO removals:
1. Erase ALL three menu controls on the left BELOW the logo, including the entire yellow bar, the teal bar, play icon, open book, exit door, and all three text labels Enter Lab, How to Play, Exit. Fill this area with uninterrupted blank dark teal chalkboard in exactly the same texture. Nothing else on that board changes. Preserve the title's underline above this area, the lower left molecule doodle and leaves. This area must be empty so that real buttons can be placed here.
2. Remove the two floating balls H and Cl and the connecting rod entirely, including their letters. Seamlessly fill their footprints with the soft, out-of-focus lab window and cabinets behind them. Keep the light coming up from the glowing turquoise podium, the floating points of light, yellow star, and the two thin white curved sweep marks around the now EMPTY space where the molecule was. We will put our own moving 3D molecule there.
Do not move or resize the pedestal, artwork, chalkboard or title. No other writing except Molecular Laboratory in the original logo, no new objects. Match source edge to edge, retain extremely high image quality, clarity and saturated colors, landscape 16:9.
```

### AtomSurfaces.png

```text
Use the reference for a precise extraction of two ball-and-stick atom textures for the 3D game. Generate a wide landscape 2:1 atlas showing ONLY two perfect isolated glossy round balls on a flat pure near-black solid background. Abstract scientific asset sheet. Ball on LEFT: copy precisely the white pearl ceramic glossy H sphere from the provided image with its large centered deep navy printed "H" and beautiful turquoise edge light along the underside, copy fine white specular rim highlights and soft window reflections. Ball on RIGHT: copy precisely the vivid lime green glossy Cl sphere with "Cl" (capital C lowercase l, for chlorine) in deep navy as in concept. Rich green reflections and pale aqua rim light at the bottom, white window highlights on the upper left. Exactly match reference highlights, fonts, colors, relative lettering size. Key instruction: the two balls must both be the SAME apparent size in this texture sheet, large with complete crisp round silhouettes, straight-on orthographic, front-facing, left and right centered on their respective halves with a small gap between. Each occupies approximately 87% of the height. They float separately on a featureless charcoal background. No connecting bar, no holes, no sockets, no other marks. No orbit lines, no shadows beneath them, no glows outside the spheres, no props, no diagram, no border, no scene. Only two separate circular spheres, no other text.
```

### MenuControls.png

```text
Make a transparent PNG production UI sprite sheet for this exact game. Extract ONLY three graphic assets from the left side of the reference, exactly as in the reference image, but remove ALL LETTERING. All 3 assets should be vertically stacked, centered, fully visible with generous transparent gaps between. Canvas landscape 3:2. These are the three assets:
1. A wide, raised rounded rectangular golden yellow and orange play button, 4.5 times wider than tall, rounded corners, dimensional lower orange edge, delicate textured highlight at top left, like the concept. Keep the small solid dark navy right-facing play triangle centered at about 18% from the left edge. ENTIRE REMAINDER of button is EMPTY clean yellow space.
2. Below, a separate slightly less wide dark teal raised rectangular button of 5:1 ratio, with thin luminous mint-green rim, darker teal shadow edge and white open-book outline icon in its left area at 19% from edge. Rest of button is solid deep teal and perfectly blank. Same styling as reference.
3. At bottom, a single standalone small simple cream white open door outline icon with tiny round doorknob, as on the original Exit control. No button shape, no background.
Show ONLY these isolated assets on completely transparent alpha. Absolutely no lettering, words, numbers or marks other than play icon, book icon, and open door icon. No black or colored backdrop, no glow, no surrounding scene or menu, no logo, no chemistry art. Front-facing, horizontal, pixel-clean UI art. Make the icon shapes crisp. Space all three rows to allow cropping without overlap.
```

### HowToPlay.png

```text
Create ONE landscape 2:1 rectangular, straight-on instruction poster as the actual How to Play artwork for the Unity game in the reference image. This is a separate full bleed rectangular illustration, no lab background and no game menu. Fill the entire image with a deep blue-teal textured chalkboard. Use a thin rounded mint double keyline border inset around the edges, crisp cream and mint type, and the same appealing 3D glossy atoms as the supplied game artwork. Friendly middle school science. Accurate, simple, high contrast, every word clearly legible. No buttons, absolutely no menu controls, no logo.
Across the top, large playful cream title exactly "How to Play" flanked by two tiny chalk sparkle doodles. Three equal width columns, separated by two subtle vertical mint chalk lines. Each has a numbered heading in bold yellow, a single simple illustration, and a short left-aligned or centered cream caption below. Keep text LARGE enough to read.
Left heading "1. Pick an atom". Illustration of a mouse pointer pressing a periodic table tile labeled H with a small 1 in the upper left of this tile. Caption EXACTLY "Click H on the Periodic Table to get a hydrogen atom."
Middle heading "2. Make a pair". Illustration of two glossy white spheres with dark navy H on each, side by side over a small glowing cyan round platform with a downward arrow. Caption EXACTLY "Drag two H atoms into the Small Molecule Chamber, one at a time."
Right heading "3. Start a reaction". Illustration of two side-by-side pairs above one wider glowing chamber. On left two smaller connected white H spheres. On right two connected bright lime green spheres each labeled Cl (capital C lowercase L). Caption EXACTLY "Move the H pair to the Reaction Chamber. Make a Cl pair and add it too!"
At bottom center across whole width separated by a horizontal mint rule a simple single line in mint bold font exactly "WASD to move    •    Mouse to look    •    Y for controls    •    Esc to free the mouse".
No other lettering or symbols. Make it a beautifully polished, inviting guide, no shadows behind text that hurt readability, no photographic scenes.
```

</details>
