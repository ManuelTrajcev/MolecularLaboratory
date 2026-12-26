# Level completion in Unity

[Watch the celebration](Celebration.mp4) · [Level 4](UnityResult.png) · [Final reaction](LabComplete.png) · [Approved concept](LevelComplete.png)

From **Enter Lab**, choose an experiment and finish its reaction. [LaboratoryBench](../../Assets/Scripts/UI/LaboratoryBench.cs) presents the result inside [the laboratory scene](../../Assets/Scenes/Laboratory%20-%20new%20models.unity). It restores the guided bench when the student replays or continues.

- **Play Level** advances to the next experiment. The gold button has focus as soon as the reaction finishes. Finishing Chapter 1 offers **Start Chapter 2**. Levels 11–20 begin with a [missing formula](../Chapter2/Plan.md) on every attempt.
- **Replay** or **R** resets the attempt and preserves completed levels. The next experiment stays available without another unlock notice.
- **Levels** opens the selector. At the end, **Choose a level** takes its place as the gold action, with **Replay** underneath.

## What the student sees

[CompletionPanel](../../Assets/Scripts/UI/CompletionPanel.cs) displays the saved count, next experiment, product summary and equation. The title art, trophy, badges and secondary controls share a [transparent sheet](../../Assets/Art/Laboratory/Celebration.png). The lab and chamber are a separate [background](../../Assets/Art/Laboratory/ResultBench.png). The classroom artwork and interface share a 1672 × 941 reference frame.

[BenchPresentation](../../Assets/Scripts/UI/BenchPresentation.cs) creates one 3D model per product from the accepted recipe. The [iron oxide display](Rust.png) shows two formula units. Each uses six Fe–O links to illustrate a small part of the [hematite crystal structure](https://www.nature.com/articles/ncomms10661). The [level selector](RustSelector.png) uses the same geometry. The glucose display shows one [β-D-glucose ring](https://pubchem.ncbi.nlm.nih.gov/compound/beta-D-glucose) with six oxygen molecules in a separate row. The level preview and reaction chamber share the same [24 atoms and 24 connections](../../Assets/Scripts/Chemistry/GlucoseStructure.cs). The models illustrate composition and connectivity at a readable scale.

[CompletionCelebration](../../Assets/Scripts/UI/CompletionCelebration.cs) draws tumbling confetti behind the models. [LabAudio](../../Assets/Scripts/Managers/LabAudio.cs) lowers the music for a short success tune, with a longer finale at the end of each chapter. Enable **Reduce Completion Motion** on the Laboratory Bench component to show the finished state immediately with stationary ribbons and products.

## Verification

Unity 6000.3.9f1 Play Mode and the macOS player completed the ten recipes starting at the main menu. Automated checks compared each output formula, model count, atom count by element, and number of bond rods with the expected products. The checks covered Level 4 replay, a selector round trip, and the final return at 10 of 10. A separate Play Mode run used the room’s spawners and chambers to complete the first reaction and advance to Level 2.

The macOS controls check exercised keyboard focus, Enter, cursor capture and release, reduced motion, and pointer actions. Test runs used isolated save keys. The video shows an earlier build with the original completion chime. The shipping player excludes those test scripts.

Unity UI references consulted include Canvas, Canvas Scaler, Designing UI for Multiple Resolutions, Rect Transform, Basic Layout, Event System, Input Modules, Graphic Raycaster and TextMesh Pro.

<details>
<summary>Image generation prompts</summary>

The built-in image generator used [LevelComplete.png](LevelComplete.png) as the source for both edits.

### ResultBench.png

Edit this supplied 16:9 landscape game concept into its pixel-matching empty background plate for Unity. Preserve the EXACT framing and position of the curved chalkboard with narrow mint edge taking the left 49%, the wooden desk and notebook, glowing cyan projector platform labelled "Reaction Chamber", sunlit classroom, plants, colorful test tubes, and windows. On the left REMOVE EVERYTHING overlaying the board including trophy, title, all letters, numbers, buttons, all decorative marks and all UI, leaving just an empty deep dark textured teal chalkboard. On the right, erase BOTH molecules including rods and atoms, and ALL pieces of colored ribbon confetti. Restore empty air in their places revealing softly blurred lab. Preserve exactly the cyan projector beams, small light flecks, the three golden four-pointed sparkles and two curved white swooshes. The only remaining text anywhere is “Reaction Chamber” on the front of the projector. Do not add anything. Match the existing geometry, rich material texture and light, keep original landscape 16:9 crop.

### Celebration.png

Using this game interface as reference, extract and redraw a production-ready 3:2 landscape transparent PNG sprite atlas of separate interface elements. Preserve the reference's exact styling and colors. No background, no scenes. Space everything apart with generous clear transparent margins and no overlaps between different sprites. Three rows of isolated UI sprites. TOP ROW: at left a big beautiful golden trophy cup tilted about 12 degrees with teal atom emblem, hand-drawn yellow radiating lines like the supplied trophy, completely visible. At top center the isolated word "Level" in the exact chunky cream italic raised lettering as reference with deep navy drop shadow, NO number. At top right the isolated word "Lab" in the same cream italic styling. SECOND ROW: at left occupying two thirds width, the huge isolated word "complete!" in the same mint playful tilted custom lettering with dark navy drop shadow AND curved mint chalk underline directly beneath it, precisely like reference. To its right, two separated icons side by side, round teal mint checkmark badge, and golden open padlock icon with yellow accent rays. BOTTOM ROW: two equal-sized dark teal rounded rectangular glossy buttons mint rim like the Replay and Levels buttons. First has cream looping double-arrow Replay icon near far left inside button, then empty space. Second has cream four-square grid icon near left inside button, then empty space. Absolutely NO LABELS inside buttons. No numbers. The ONLY text in the entire sheet is "Level", "Lab", "complete!" as three separate illustrated assets. Keep each element completely separate to be cropped independently, wide blank transparent gutters, generous padding.

</details>
