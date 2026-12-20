# Choose a Level

[See the proposed level selector](ChooseALevel.png)

The screen opens between **Enter Lab** and the guided bench. The example shows three finished experiments. The student can replay those three or start **Level 4 · Make carbon dioxide**. The projector previews the selected product using the game's blue oxygen and graphite carbon.

## What happens when a student chooses a tile

| State | Visible cue | Action |
| --- | --- | --- |
| Completed | Mint tile and checkmark | Show the experiment and change the button to **Replay Level 2**, for example. Keep the checkmark. |
| Next unlocked level | Gold tile and chalk rays | Select it by default. Show the experiment name, a molecule preview and **Play Level 4**. |
| Locked | Dark tile and closed padlock | Explain what unlocks it. For example, **Finish Level 4 to unlock Level 5.** Keep the current playable selection. |

Move the cream outline with keyboard focus. Use arrow keys to move between tiles, Enter to choose, Tab to reach Play or Back, and Esc to return to the main menu. A selection changes the preview before the student starts the experiment.

## Progress across visits

- First visit starts at **0 of 10 complete** with Level 1 available.
- Save each distinct completed level locally when its reaction succeeds. Advance the count and bar once, then replace the next padlock with the gold tile. Replaying or resetting a level preserves earned progress.
- Returning students start with the next unfinished experiment selected. The bar shows the number completed divided by ten.
- At **10 of 10 complete**, show ten checkmarks and **You finished every experiment! Pick one to replay.** Keep all levels available.

See the [Unity implementation](Implementation.md) for the working scene and save behavior.

<details>
<summary>Image generation prompt</summary>

The built-in image generation tool used the [Unity menu](../MainMenu/UnityMenu.png) and [laboratory](../Laboratory/UnityBench.png) as visual references.

```text
Use case: ui-mockup. Create one final polished 16:9 widescreen PC level-selection screen concept for the exact same middle-school science game as the two supplied gameplay captures. It is the screen BETWEEN them. This must feel like a shipped game screenshot edge-to-edge, with no monitor, no device, no external captions. Use Image 1 for the exact menu visual identity and environment. Use Image 2 for the rounded dark teal board texture with chalk mint trim, level tab design and lettering. An inviting, easy to read, sharply typeset screen for 11 to 14 year olds.

Composition: keep Image 1's sunlit chemistry classroom with warm wood bench, turquoise cabinets, bright natural windows, a few colorful test tubes, trailing leaves at the top and a pencil on graph paper at bottom. Keep its dramatic soft depth of field, saturated highlights, 3D shiny materials and turquoise light. Make the dark petrol-teal chalkboard on the LEFT a little wider than image 1, now filling about 55 percent of the screen, top to bottom, with one gently curved irregular chalk-mint right edge. It contains ONLY the interface below. The right 45 percent is a lush sunny 3D classroom preview with a molecule. All screen text belongs to the board on the left except for atom letters.

From top to bottom on the chalkboard:
- Top left, a small unboxed cream left-pointing arrow and the word "Back".
- Centered across the top of the board, big friendly slanted chunky title "Choose a Level" on ONE line matching the exact raised rounded typography of the original Molecular Laboratory title, cream “Choose a” and bright mint “Level”, deep navy offset shadows. A restrained chalk flask doodle and two tiny golden sparkle accents in the margins.
- Progress summary: the large readable cream words “3 of 10 complete” paired with a slim pill-shaped recessed progress bar with mint filling precisely the left 30%, remaining 70% dark teal.
- Main focus: exactly TEN evenly spaced, big, tactile rounded-square level buttons in a tidy grid of EXACTLY TWO rows of FIVE. No duplicates, no extra tiles. Each number is LARGE centered legible rounded. Top row in exact reading order "1" "2" "3" "4" "5". Bottom row "6" "7" "8" "9" "10". All buttons are the same size, neatly aligned. The FIRST THREE, numbered 1,2,3, are bright seafoam mint buttons with navy numerals and each has a small dark teal circular badge with a clear WHITE CHECKMARK overlapping the upper right corner. Number 4 is the ONLY selected tile, bright golden yellow with a large dark navy "4", thin cream outline, a couple of little yellow drawn rays just above, NO checkmark and NO padlock. The other SIX buttons (number 5 and the entire bottom row 6–10) are subdued slate teal with clearly visible pale cream numbers and each has a small closed padlock in its upper right corner. No text other than numerals inside the tiles.
- Beneath the grid, a prominent centered cream line “Make carbon dioxide” and one big wide raised golden-yellow button exactly like Image 1's Enter Lab button, with a navy play triangle followed by bold navy "Play Level 4". At bottom a small but easily readable single line of mint text “Finish Level 4 to unlock Level 5.” Leave margins and breathing room.
On the right: show the selected experiment preview as ONE giant glossy floating carbon dioxide molecule above a bright turquoise glowing round projector just like Image 1. Three glossy spheres arranged in a perfectly STRAIGHT line with gentle upward tilt together: one sky-blue oxygen on left with dark "O", a dark graphite carbon with white "C" in the middle, one sky-blue oxygen on right with dark "O". Exactly O, C, O in that order, connected by short silver bonds. Use two parallel silver rods between each oxygen and carbon for the double bonds. Keep the whole molecule in frame and make all three bold letters face us. Add a little hand-drawn white swoosh and warm yellow twinkles. No extra atoms. No H or Cl. No other words or numbers on the right.
No game logo, no menu from original, no equations, no star scores, no currency, no additional navigation. Composed like a high-end 3D educational game, very clear level states, spacious and joyful.
```

</details>
