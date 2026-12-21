namespace MolecularLab.UI
{
    public static class LaboratoryInstructionContent
    {
        public const string WelcomeText = "Welcome to the Molecular Laboratory";

        public const string ChamberText =
            "1. Check the recipe above the Small Molecule Chamber.\n"
            + "2. Open the table for each sample. Then click Make.\n"
            + "3. Drag the new molecule to the Reaction Chamber.\n\n"
            + BenchKeys;

        public const string BenchText =
            "1. Open the Periodic Table and choose an element.\n"
            + "2. Pick a form if asked. The whole sample appears.\n"
            + "3. Drag the sample to the Reaction Chamber.\n\n"
            + BenchKeys;

        private const string BenchKeys =
            "<color=#86FFDA>Tab</color> to select   ·   <color=#86FFDA>Enter</color> to place   ·   <color=#86FFDA>Esc</color> to cancel";

        public const string GameplayText =
            "<b>Build a reaction</b>\n\n"
            + "1. Read the equation on the table to your right.\n"
            + "2. Pick the atoms you need from the Periodic Table.\n"
            + "3. Drop atoms into the Small Molecule Chamber.\n"
            + "4. Move completed molecules to the Reaction Chamber.\n\n"
            + "Aim at a chamber to line up a drop. Hold Ctrl to place manually.\n"
            + "Use Reset to restart. After a reaction, choose Play, Replay or Levels.";

        public const string MouseControlsText =
            "<b>Move and look</b>\n"
            + "Mouse to look · WASD to move · Space / C to rise / descend\n"
            + "Shift to move faster · Ctrl for precision\n"
            + "Hold Z or right mouse to zoom\n\n"
            + "<b>Handle atoms and molecules</b>\n"
            + "Left-click to select, or hold and drag to move a piece\n"
            + "Scroll to adjust depth · Q / E to rotate\n"
            + "Shift + movement keys to reposition the held piece\n"
            + "X to delete the aimed unstaged atom\n\n"
            + "Y toggles help. Esc frees the cursor and cancels a grab.\n"
            + "Click the lab view to recapture the mouse.";

        public static string GetActiveControlsText()
        {
            return MouseControlsText;
        }
    }
}
