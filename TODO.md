# TODO — Virtual Molecular Laboratory

Living list of work remaining. Group order = rough priority. Mark items `[x]` as they finish; move completed sections to a "Done" footer if it gets cluttered.

---

## Immediate (unblocks user testing)

- [ ] **`M_Atom.mat`: enable GPU Instancing** (currently OFF, `m_EnableInstancingVariants: 0`)
- [ ] **Smoke test** end-to-end: 2H + O → log "Formed Water"; Na + Cl → log "Formed Sodium Chloride"

## Periodic Table UI

- [x] Build a curved periodic table with 118 clickable cells and element labels.
- [x] Select elements with the mouse and use the spawn cooldown to prevent duplicate clicks.
- [ ] "Trash" zone — drop atoms into it to despawn (auto-destroys connected bonds via existing `breakDistance` logic)
- [ ] Element info card on hover (atomic number, mass, common compounds)

## Reaction & Molecule Polish

- [ ] **VFX**
  - [ ] Bond formation flash (small particle burst at midpoint)
  - [ ] Reaction completion particle: water = blue droplet sparkle, salt = white crystalline sparkle, generic = soft glow
  - [ ] Per-element subtle rim glow on the atom shader (URP Shader Graph)
- [ ] **SFX (spatial audio, AudioSource on atom/bond/molecule)**
  - [ ] Bond click on formation
  - [ ] Bond snap on break
  - [ ] Reaction chime per ReactionSO (water = soft drip, salt = crystal ting)
  - [ ] Ambient lab background loop (low volume)
- [ ] **Bond order UI** for switching between single, double and triple bonds
- [ ] Visual distinction for bond order (1/2/3 cylinders side-by-side, or thicker)
- [ ] Add more reactions: CO₂, NH₃, CH₄, O₂, N₂
- [ ] Reaction "swap" mode — option in ReactionSO to replace constituent atoms with a stable molecule prefab on completion (vs. just visual feedback)
- [ ] **Structural validation** — currently only composition is checked. For isomers (organic chem), add graph-isomorphism matching to `ReactionSO`
- [ ] **Multiple-bond support** — implement real double/triple bonds so molecules like `O2`, `N2`, `CO2` work as valid closed molecules and later levels can use them reliably

## Scenes

- [ ] **MainMenu scene**
  - [x] Mouse and keyboard menu for entering the lab, reading instructions and quitting
  - [x] Async scene load with fade transition
  - [ ] Background ambient (microscope hum, soft sci-fi pad)
- [ ] **MicroWorld scene** — alternate "zoomed in" environment for free-form atom play (vs. structured Laboratory)
- [ ] **Tutorial flow** in Laboratory: scripted prompts walking the user through grab → bond → form water
- [ ] Scene manager singleton with async transitions and loading screen

## Desktop polish

- [ ] In-game mouse sensitivity and invert-Y settings
- [ ] Test pointer capture with a trackpad and a high-DPI mouse in desktop browsers
- [ ] Lightmap re-bake after final scene layout
- [ ] Profile draw calls (target < 100), confirm atoms batch via GPU instancing in Frame Debugger

## Lab Environment Art

- [ ] Workbench / table mesh (low-poly, baked lighting)
- [ ] Shelves / cabinets for visual context
- [ ] Periodic table wall poster (texture)
- [ ] Floor / wall / ceiling materials (currently flat grey plane)
- [ ] Skybox or window with outdoor view (optional ambience)
- [ ] Bake static lighting once final layout is set

## Code Quality / Architecture

- [ ] Move chemistry namespace into its own `MolecularLab.Chemistry.asmdef` for faster iteration compile times
- [ ] Same for `MolecularLab.Interaction.asmdef`
- [ ] Pool Bond prefabs
- [ ] Pool Atom prefabs (when spawner / despawn UX is added)
- [ ] Replace `FindFirstObjectByType<BondManager>` fallback in `ReactionSystem.OnEnable` with explicit Inspector assignment (or DI bootstrap)
- [ ] Unit tests for `Molecule.BuildFrom` and `ReactionSO.Matches` (Unity Test Framework, edit mode)
- [ ] `IsClosed` reaction gating: dedupe so the same molecule doesn't re-trigger if a transient bond breaks/reforms within X seconds

## Accessibility / Comfort

- [ ] Remappable movement and interaction keys
- [ ] Subtitle / caption display for any voiceover or sound-cue-driven feedback
- [ ] Adjustable atom/UI scale for users uncomfortable with the default

## Build & Release

- [ ] Test native desktop builds on Windows and macOS
- [ ] Rebuild and verify the Web player in a browser
- [ ] Versioning + CI build script (optional)

## Documentation

- [x] Document desktop controls in the README
- [ ] Thesis writeup material: architecture diagram (Atom ↔ Bond ↔ Molecule ↔ Reaction), screenshots, performance numbers
- [ ] In-app credits / about panel

## Notes / Current Constraints

- [ ] Level 2 currently sets `nextLevel = null` on purpose. Level 3 still depends on `N2`, which needs multiple-bond support the current chemistry system does not support yet.
