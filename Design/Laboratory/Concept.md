# The Discovery Bench in play

[Build a hydrogen pair](BuildHydrogen.png) · [Finish the reaction](ReactionComplete.png)

These are concept images for the first experiment. The classroom, bench and compact element selector illustrate a proposed visual direction. The Unity scene is unchanged.

## One action at a time

Students can follow the yellow underline on the equation and see the same symbols on the atoms. An arrow marks the drop spot, so the green ring is useful even to someone who cannot distinguish its color. Keep the middle of the screen open for aiming.

| Moment | Student sees | What changes on the bench |
| --- | --- | --- |
| First pick | Click H for hydrogen. | A chalk arrow points to H. The two large tiles are shortcuts into the full Periodic Table for this level. |
| First drop | Drag H to the Small Molecule Chamber. | The chamber lights up. After the drop, the first H waits in the ring. |
| Second pick | Pick one more H. | The H tile pulses once. |
| Second drop | Release to join the atoms. | The cue appears only while the second H is held over a valid target. The two spheres connect on release. |
| First pair | Drag H₂ to the Reaction Chamber. | The arrow moves to the other pad. Mark H₂ complete only when it arrives. |
| Second pair | Now make a chlorine pair. | Underline Cl₂. Repeat the same sequence with Cl. |
| Result | You made 2 molecules of hydrogen chloride! | Underline 2HCl and show the two separate pairs, each with one H and one Cl. Give keyboard focus to Next level and free the pointer. |

If a student picks chlorine too early, return the atom and say **Try H first.** Point to the H tile on the selector. Keep the current progress. If they press Esc mid-drag, cancel the grab and replace the drop cue with **Click to keep playing.**

## Interaction details

- The yellow mouse cue describes the current gesture. Keep it outside the hit area so a drop works even when the cursor passes over it. Give the clickable **Next level** button a raised edge, a play icon and the main menu’s keyboard focus treatment.
- Keep **Y** for help and **Esc** for freeing the cursor visible during play. Preserve Reset on the in-world objective display. Use the full element names alongside their symbols so beginners can learn both.
- On small laptop screens, let the goal wrap before shrinking the equation. Keep the chamber labels clear of the bottom cue.

<details>
<summary>Visual prompts and references</summary>

Both images used the built-in image generation tool. [The menu capture](../MainMenu/UnityMenu.png) supplied the visual style. The completion view also used the first concept as a reference.

### BuildHydrogen.png

```text
Use case: ui-mockup. Create ONE beautiful, release-quality widescreen 16:9 PC GAMEPLAY screenshot concept for the first-person chemistry game Molecular Laboratory for ages 11–14. The attached image is ONLY the game's main menu style reference. Take us INTO that very same inviting, sunlit, colorful 3D school laboratory, at the bench, actively playing level 1, with a designed minimal in-game HUD. Completely new composition. Full-bleed, edge to edge gameplay. No title logo, no main menu buttons, no giant left panel, no character, hands, arrows of a mouse pointer, frame, watermark or device mockup.

Art direction: Match the reference's beautifully rendered stylized 3D educational adventure game, warm golden wood tabletop in the lower half, sunlit windows with soft greenery on the right, out-of-focus teal cabinets, a few vivid glass test tubes and hanging plant leaves up high. Crisp near objects and softly defocused classroom background. Mint rim lights, tactile glossy materials with wonderful highlights and ambient shadows. Dark petrol-teal textured chalkboard UI edged by an imperfect hand-drawn bright mint border, plump cream lettering and rich golden yellow accents. Clear hierarchy, generous breathing room. Interface should feel designed for a child who can read but is new to chemistry, never babyish.

THE PLAYABLE MOMENT: First-person view angled down a little at the workbench. Player is holding the SECOND hydrogen atom over a valid drop zone. The hero in the middle foreground is a large, low, cream-and-teal round projector pad like the reference, its center at about 47% width and 73% height. A brilliant spring-green luminous target ring and a few floating sparks invite a drop. On its front a small integrated dark teal nameplate reads “Small Molecule Chamber”. Exactly TWO separate, glossy ivory-white spheres with large unambiguous navy “H” on each. One is already floating just above the pad on the left. The other slightly larger H atom is held a little higher toward the right, centered at the middle of the entire screen, with four delicate white aiming brackets around it and a short bright yellow chalk arrow immediately below this held ball pointing DOWN at the open spot on the glowing ring. A visible gap between spheres, no bond yet! Off to the right on the same bench, a second lower, wider EMPTY projector has a quiet cyan rim and its matching front nameplate “Reaction Chamber”. At the left on the bench a smaller angled physical element dispenser with an inset screen titled “Periodic Table” has two big raised square shortcut tiles side by side, white “H” with “Hydrogen” beneath and lime-green “Cl” with “Chlorine” beneath, in a chunky deep teal frame. Both tiles feature precisely written symbols. No full grid or guessed chemical symbols. Keep every device separated and fully visible. Make the center clearly dominant.

HUD, just three distinct elements, flat to the screen and in sharp focus:
1. In the upper LEFT corner ONLY, with a small outer margin, a compact rounded dark teal chalkboard objective panel, about 32% of screen width and 22% of screen height. Small tilted golden yellow tab “Level 1” above a bold rounded cream heading “Make hydrogen chloride”. Below that one clear, perfectly typeset, centered equation in large friendly cream text “H₂ + Cl₂ → 2HCl”. The tiny 2s in H₂ and Cl₂ are subscripts, final 2 full height. Highlight ONLY H₂ with a short hand-drawn gold underline. A tiny mint chalk flask doodle in the corner. Do not include other terms.
2. Bottom center anchored just above lower edge, clear of the physical labels, a compact sticker-like yellow action prompt with a navy outlined mouse icon showing left button and big bold navy words “Release to join the atoms”. This is the only call to action.
3. Upper right corner a neat small rounded dark teal strip containing two cream keycaps and cream words “[Y] Help    [Esc] Free cursor” (draw Y and Esc as raised keycaps, omit literal brackets).
No other text. No extra bars, inventories, lists, coins, points or cartoon mascots. Accurate readable letters with high contrast. Keep playful polish and the same distinctive art direction of the reference.
```

### ReactionComplete.png

```text
Create the NEXT gameplay UI concept frame in this exact same game. 16:9 widescreen, edge-to-edge. Image 1 is the gameplay screenshot to continue. Image 2 is only the main menu style reference for the correct hydrogen chloride molecule, typography and yellow button. The shot is the LEVEL COMPLETE moment in the same 3D school chemistry lab. Keep the same room, palette, window light, foreground warm wooden workbench, small bright test tubes, glossy atoms, chalky teal game UI and AAA finish. The camera has moved a little closer and panned RIGHT to center the "Reaction Chamber" projector pad in the shot. The old small molecule pad is now empty and inactive at far left, partially off camera. The periodic table can be completely out of frame. The bright room and tabletop remain visible. No full-screen overlay. Use these precise details:

1. HERO: Above the one big glowing aqua projector centered in the lower middle, whose dark teal front nameplate now reads "Reaction Chamber", show EXACTLY TWO DISTINCT hydrogen chloride molecules floating SIDE BY SIDE. For BOTH, match the model in image 2: ONE smaller glossy pearl white ball marked “H” in navy connected by a short shiny silver rod to ONE larger glossy chartreuse green ball clearly labeled “Cl” in navy (uppercase C followed by lowercase L). Exactly FOUR balls total, two white H and two green Cl in the entire image. Each pair has one white and one green. Arrange one pair to left and one pair to right of center floating above that SAME single wide pad with a clear air gap between the pairs. No rod between pairs. Gentle evocative turquoise rays from the projector and a few golden hand-drawn sparkles and little white curved motion trails celebrate the discovery. NO extra atoms or bonds, no aiming brackets, no arrow, no mouse icon.
2. The small objective chalkboard from image 1 remains in the upper left, same scale, same outline, same "Level 1" tab, now with a mint checkmark. Change its heading to "Reaction complete!" On its second line exactly reproduce “H₂ + Cl₂ → 2HCl” in cream, now with a bright yellow chalk underline under the product "2HCl" ONLY. Same key hints "Y Help    Esc Free cursor" top right, including neat cream keycaps. Nothing else along top.
3. Just below the projector at bottom center, present a single grounded dark petrol-teal rounded summary strip with hand-drawn mint border and drop shadow, matching the brand. Left side of this strip has EXACTLY two lines: "You made 2 molecules" then "of hydrogen chloride!" in rounded bold cream type. To its right, inside that same strip, one large juicy GOLDEN YELLOW beveled button reading “Next level” in dark navy with a navy right-pointing triangle. Clearly distinct button. Keep generous spacing. No other buttons, titles, text, scores or interface. Preserve all chemistry lettering. No word logo. Make it uncluttered and joyful.
```

</details>
