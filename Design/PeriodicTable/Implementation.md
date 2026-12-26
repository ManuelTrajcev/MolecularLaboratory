# Periodic table implementation

[View the concept and player captures](Concept.md) · [Watch the walkthrough](Walkthrough.mp4) · [Playing the game](../../README.md#playing-the-game)

## Scene and chemistry

The [laboratory scene](../../Assets/Scenes/Laboratory%20-%20new%20models.unity) supplies the board artwork and the elemental forms on LaboratoryBench. [PeriodicTablePanel](../../Assets/Scripts/UI/PeriodicTablePanel.cs) reads the 118 ElementSO references from PeriodicTableWall. Both views use PeriodicTableUtils. The detached rows use periods six and seven in the details card. Color bands help trace the columns. Tile colors stay the same across recipes. The outline tracks pointer and keyboard focus.

[ElementSample](../../Assets/Scripts/UI/ElementSample.cs) combines the scene's H₂, N₂, O₂, O₃, Cl₂, Fe, S and S₈ with additional forms for a total of 122 choices across 118 elements. Each tile offers samples of that element alone. C gives a single carbon atom immediately. Matching by element, sample shape and atom count distinguishes an oxygen atom from O₂ and cobalt (Co) from carbon monoxide (CO).

[SampleLayout](../../Assets/Scripts/UI/SampleLayout.cs) shares geometry between the card, bench and held sample. Each crystal shows a small piece of a repeating solid. The sphere count in a crystal has no effect on a recipe. Thin mint lines trace packing, while silver sticks show chemical bonds. Atomic sizes, bond lengths and viewing angles are adjusted for readability.

The crystal samples include [cubic and hexagonal packing](https://matse1.matse.illinois.edu/metals/prin.html), [layer sequences](https://www.liverpool.ac.uk/~sdb/Research/Chapter1.pdf#page=11), [boron cages](https://web.mit.edu/5.03/www/readings/boranes_boron/out.pdf#page=48) and [tellurium chains](https://engineering.purdue.edu/~yep/Papers/CSR_Tellurene_2018_Final.pdf#page=1). [CrystalSites](../../Assets/Scripts/UI/CrystalSites.cs) records the published positions and sources for manganese, gallium, white tin, uranium, neptunium and plutonium. The models represent one selected form per solid. Mercury, astatine, francium and elements 99–118 use single-atom samples.

The [carbon tile](Carbon.png) adds an atom in one click. The table still includes [white phosphorus P₄](Phosphorus.png), [selenium rings Se₈](Selenium.png), O₃, S₂ and S₈. The diagrams illustrate the [bonding patterns of nonmetals](https://pressbooks-dev.oer.hawaii.edu/chemistry/chapter/structure-and-general-properties-of-the-nonmetals/) and the [Se₈ ring](https://chemistry-europe.onlinelibrary.wiley.com/doi/10.1002/ejic.201900744).

Fe and S are counted as written in the original levels. The S₈ preview illustrates [the puckered sulfur ring described by OpenStax](https://chem.libretexts.org/Bookshelves/General_Chemistry/Chemistry_-_Atoms_First_2e_%28OpenStax%29/18%3A_Representative_Metals_Metalloids_and_Nonmetals/18.05%3A_Structure_and_General_Properties_of_the_Nonmetals). Both ozone bonds have a solid line and a partial line. The bench, selector and result models preserve bond order, including [C≡O in carbon monoxide and O=C=O in carbon dioxide](https://mccord.cm.utexas.edu/courses/fall2022/ch301n/key3/ex3-ch301n-KEY-386.pdf#page=6). The small chamber treats a completed CO pair as closed, leaving free oxygen atoms available for normal bonding in other compounds.

## Building compounds at the bench

[ChamberAssembly](../../Assets/Scripts/UI/ChamberAssembly.cs) reads the atom counts for one copy of each outstanding compound. Both element tiles and shortcuts below the table provide the same samples. The chamber uses whole H₂ and O₂ molecules. When the atom count for one product would split a pair, the chamber doubles the entire equation. The simulation teaches atom counting and omits real synthesis conditions.

| Small Molecule Chamber | Balanced equation |
| --- | --- |
| Methane | C + 2H₂ → CH₄ |
| Carbon monoxide | 2C + O₂ → 2CO |
| Carbon dioxide | C + O₂ → CO₂ |
| Water | 2H₂ + O₂ → 2H₂O |

Partial progress stays on the pad between table visits. [Help](ChamberHelp.png) explains the steps. **Undo** removes the most recent sample. When oxygen fits both CO₂ and H₂O, choosing C or H₂ resolves the choice. In Level 4, picking O₂ first prepares oxygen for the main reaction. Starting with C uses the next O₂ for carbon monoxide.

[BenchChemistry](../../Assets/Scripts/Interaction/BenchChemistry.cs) reserves the second product only if the reaction needs it. Each successful transfer adds one to the level count. Level 4 keeps [both CO molecules](BothCO.png) and Level 5 keeps one. [Level 8](Water.mp4) keeps one water molecule. Level 10 needs six, so both molecules in each of the three batches are available.

## Selecting a whole molecule

Element tiles, form cards and recipe shortcuts all call `PeriodicTablePanel.Choose`. A valid choice closes the table and passes the whole sample to [LaboratoryBench](../../Assets/Scripts/UI/LaboratoryBench.cs). Choosing [O₂](OxygenDirect.png) supplies two bonded atoms in a single step. [Ozone](Ozone.png) works the same way. [MoleculeDiagram](../../Assets/Scripts/UI/MoleculeDiagram.cs) draws the complete model on each form card.

When a compound is in progress, the chamber accepts only its missing ingredients. Once a sample is ready, students can browse the table but must move that sample to the Reaction Chamber before choosing another. Clicking a tile or shortcut highlights the reminder with the current formula. Closing the table returns keyboard focus to the sample. The Reaction Chamber counts a matching ingredient and clears an incorrect sample with feedback.

## Timed hints

[BenchGuidance](../../Assets/Scripts/UI/BenchGuidance.cs) counts 30 seconds of active play since the last correct sample, preparation or transfer. It pauses while the game is unfocused, during Help, fades, and reactions. Opening and closing the table, hovering, trying an extra sample, and dropping outside the chamber preserve elapsed time. Reset and level changes start fresh.

The [border](../../Assets/Scripts/UI/GuidanceBorder.cs) pulses once per second without intercepting clicks. The table suggests a missing element. When a chooser is open the border moves to a valid form, or to Back if none apply. It highlights **Make** when the chamber holds all the samples, then guides the player to transfer the finished molecule.

## Verification

Run **Molecular Lab → Verify Molecule Structures** in the Unity Editor to check all 118 elements, their 122 sample forms and the reaction models. The check opens the laboratory in a separate preview scene and tests the sampled views for overlapping atoms during rotation.

The [methane walkthrough](Walkthrough.mp4) uses 514 frames captured from a 1280 × 720 macOS test player at 30 fps. A temporary driver supplied pointer input and drew the pointer for the recording. It chose a carbon atom, added H₂ twice, clicked Make CH₄, dragged the finished molecule and checked that the methane count increased by one.

The checks covered direct selection of all 12 elemental molecules and the chamber recipes for CO, CO₂, CH₄ and H₂O. They exercised both selection paths, reversed sample order, rejected extra carbon and oxygen during methane assembly, and checked Undo and Reset. They also checked keyboard-only assembly and delivery, staging oxygen first, and undoing a choice after starting with O₂. Advancing the hint clock verified the carbon tile, the new hydrogen target after adding C and the Make button.

The sample tests entered from the main menu, chose all 122 samples, checked extra transfers against the recipe and completed all ten levels. They checked that Co left the CO count unchanged and that the two [iron oxide formula units](../LevelCompletion/Rust.png) had six Fe–O links apiece. The standalone input test dragged Pt to the chamber and selected C in one click.

Unity Play Mode and the macOS player completed all ten levels on the 2D bench and replayed the first level. The macOS test opened and closed [Help](../Laboratory/Help.png) with a sample staged, moved between [copper](Copper.png) and the [hover prompt](ElementInfo.png), navigated with the arrow keys and Tab, dismissed the oxygen chooser and reopened the table.

After the color and hint changes, Play Mode and the standalone player checked all 118 tile colors against the miniature across all ten levels and completed the first reaction. In the standalone run, the first pulse appeared 30.001 seconds into a real wait. Subsequent tests advanced the timer to check transfer, compound and form targets. They also checked the effects of Help, a wrong choice, a correct choice, and dragging a sample into the chamber.

## Original table verification

Unity 6000.3.9f1 Play Mode and a 1440 × 810 macOS test player started in MainMenu, entered LevelSelection, selected Level 1, and completed all ten reactions. A temporary test driver checked the 118 unique tile buttons, the correct atom counts for each prepared ingredient, staging in reverse recipe order, all 42 units, saved completions and the final return to LevelSelection. It also tried O₃ and S₈, verified unchanged counts, and prepared water from the H tile.

The macOS input check exercised table opening, oganesson details, nested Esc, Tab, Enter, pointer selection, drag cancellation, transfer and reset. A separate Play Mode run used the original room spawners and chambers for the first reaction, replayed, and returned to the guided bench. Unity Editor logged a SearchDatabase indexing exception during batch startup. The game checks passed and the standalone log contained no exceptions.

The original water walkthrough contained 284 frames captured in the macOS player at 30 fps. The test scripts and isolated save keys were excluded from the final build. The macOS signature check passed. Only MacStandaloneSupport was installed, so the Web snapshot was left untouched and untested.

The panel uses the existing uGUI and TextMesh Pro setup. The local package documentation consulted included Canvas, Canvas Scaler, Designing UI for Multiple Resolutions, Rect Transform, Basic Layout, Event System, Input Modules, Graphic Raycaster, Button and TextMesh Pro.

During screenshot review, the front Fe–O link edged into the Fe label. Reducing the depth of the display model kept the labels clear in both views. The second pass also enlarged the fullerene atoms and tightened the packing of metal samples. Test scripts and isolated progress keys stayed in temporary copies. The batch editor reported a SearchDatabase indexing exception at startup. The player checks ran without game exceptions.

<details>
<summary>Image generation prompts</summary>

The built-in image generator edited the original BenchGuide.png and used [Workbench.png](../../Assets/Art/Laboratory/Workbench.png) as the reference for the frame. The [guide](../../Assets/Art/Laboratory/BenchGuide.png), [frame](../../Assets/Art/Laboratory/TableFrame.png), and [hover illustration](../../Assets/Art/Laboratory/ElementInfo.png) use generated artwork. The grid, labels, diagrams and molecule models are drawn by Unity.

### BenchGuide.png

Edit this exact wide two-to-one aspect ratio teaching panel for a middle school chemistry game. Keep the whole double mint rounded border, chalk texture, dark teal background, same playful type, bright jewel-like 3D illustrations, footer exactly as shown, and 'How to Play' header. Redesign the 3 steps. Column one heading exactly "1. Open the table" and draw a miniature dark teal screen with a pastel periodic table grid silhouette (tiny squares in correct shape with two rows below, no need for labels), big ivory cursor with yellow click lines. Text underneath exactly "Click the Periodic Table to see all 118 elements." Column two heading exactly "2. Pick a molecule" and show an ivory H tile followed by a short right arrow pointing at a pair of connected glossy white spheres, each H, held together by a silver rod, no pad. Caption exactly "Choose H to get a whole hydrogen molecule. It has two H atoms." Column three heading exactly "3. Start a reaction" and keep its diagram as in source above. Its text must now read exactly "Drag the hydrogen pair to the Reaction Chamber. Then add a chlorine pair!" Footer exactly "Drag to move  •  Tab to select  •  Enter to place  •  Y for help  •  Esc to cancel". Large legible text, warm white. No additional words. Show all four edges of the panel, no crop.

### TableFrame.png

Turn the little dark teal Periodic Table screen at left in this chemistry game screenshot into a standalone EMPTY education game UI background texture, zoomed up to fill the ENTIRE frame, landscape 16:9. Orthographic dead straight perfectly level front view, large dark petrol-blue teal green chalkboard across the whole screen, rounded corners. Very thin vivid mint illuminated glazed enamel trim with a fine interior line, barely 2% of frame width all around attached to extreme image edges. Small brass circle fasteners right at four corners. Almost all the image (96%) should be uniformly dark blue-green chalkboard surface, same rich deep dark teal as the tablet in the reference, soft velvety board grain, subtle lighting at the edges. Leave the whole interior blank for Unity to add the interactive table. No text, no lettering, no icons, no cards, no illustrations, no graphics, no grid, no background environment, no white borders, no base or stand. Just the single game UI texture at full bleed.

### ElementInfo.png

Create a SINGLE polished, bold, charming 3D educational game UI icon on TRANSPARENT background. Square aspect, intended to display at only 215 pixels on warm ivory. In the center there are three overlapping beveled rounded-square periodic table tiles, fanned slightly like cards. Behind, a pastel sky-blue tile tilted counterclockwise on the left and a lavender tile tilted clockwise on the right, both BLANK, partially hidden. The large topmost front tile is glossy seafoam mint turquoise, gently beveled, with one big navy blue chunky friendly QUESTION MARK '?' printed on it. At the bottom right, overlapping the green tile, is a LARGE white classic computer arrow mouse pointer with dark navy outline, pointing toward the question mark. Bright tiny gold action lines at the tip convey hover, two or three simple glints. Strong readable silhouette. Toy-like enamel with soft highlights, warm soft shadows on each tile, not photorealistic, vivid clean flat colors, dark teal edging. No words, no letters, no numbers, no scenery or frame, no platform, no outer cast shadow. Beautiful icon artwork fills the square centered with a small transparent margin on all sides.

</details>
