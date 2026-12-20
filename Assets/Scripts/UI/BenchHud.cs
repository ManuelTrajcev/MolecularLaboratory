using System;
using System.Collections.Generic;
using MolecularLab.Chemistry;
using MolecularLab.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolecularLab.UI
{
    // Coordinates are in the 1672 x 941 reference illustration, measured from its top left.
    internal sealed class BenchHud
    {
        private static readonly Color Cream = new Color32(255, 244, 219, 255);
        private static readonly Color Ink = new Color32(4, 27, 52, 255);
        private static readonly Color Mint = new Color32(100, 255, 211, 255);
        private static readonly Rect Board = new(7, 5, 845, 402);
        private static readonly Rect Pill = new(856, 137, 670, 185);
        private static readonly Rect Gold = new(14, 439, 1168, 226);
        private static readonly Rect Key = new(1205, 402, 296, 286);
        private static readonly Rect Arrow = new(447, 710, 198, 274);
        private static readonly Rect Star = new(1199, 727, 236, 239);
        private readonly Texture2D _sheet;
        private readonly TMP_FontAsset _font;
        private readonly TextMeshProUGUI _level, _title, _cue, _summary, _nextLabel, _helpText, _progress;
        private readonly RectTransform _step, _result, _starLeft, _starRight, _frame, _keys, _goal;
        private readonly RectTransform _line, _equation, _arrow, _modal;
        private readonly List<(RectTransform rect, CompoundSO compound, bool product)> _terms = new();
        private readonly CanvasGroup _controls;
        private readonly GameObject _progressPanel;
        private readonly List<BenchPiece> _tiles = new();
        private readonly Dictionary<ElementSO, BenchPiece> _byElement = new();
        private readonly RectTransform _origin;
        private readonly RectTransform _surface;
        private readonly TextMeshProUGUI _helpTitle, _resetKey, _resetLabel;
        internal static Rect Zone(bool staging) => staging
            ? new Rect(1120,205,535,506) : new Rect(458,246,662,529);
        internal bool TransferFocused { get; set; }
        internal Button Next { get; }
        internal Button Help { get; }
        internal Button Close { get; }
        internal Button Explore { get; }
        internal Button Reset { get; }
        internal Button Levels { get; }
        internal Button Back { get; }
        internal Button Drop { get; }
        internal BenchPiece Transfer { get; }
        internal bool Modal => _modal.gameObject.activeSelf;
        internal Button Tile(ElementSO element) => element && _byElement.TryGetValue(element, out var tile) ? tile : null;
        internal RectTransform Surface => _surface;

        internal BenchHud(Transform parent, Texture2D sheet, Texture2D menu, TMP_FontAsset font)
        {
            _sheet = sheet;
            _font = font;
            var go = new GameObject("Laboratory interface", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1672, 941);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _surface = Box(go.transform, "Reference frame", 0, 0, 1672, 941);
            _origin = Box(_surface, "Workbench HUD", -836, -470.5f, 0, 0);
            _controls = _origin.gameObject.AddComponent<CanvasGroup>();

            _goal = Art(_origin, "Objective", Board, 308, 132, 588, 247).rectTransform;
            _level = Label(_goal, "Level", -173, -77, 159, 52, 35, Ink);
            _level.rectTransform.localEulerAngles = new Vector3(0, 0, 7);
            _title = Label(_goal, "Goal", -13, -19, 432, 50, 38, Cream);
            _equation = Box(_goal, "Equation", 0, 40, 0, 0);
            _line = Art(_goal, "Current ingredient", new Rect(705, 815, 417, 85), 0, 84, 80, 13).rectTransform;

            _keys = Art(_origin, "Shortcuts", Pill, 1432, 55, 456, 88).rectTransform;
            Help = ActionButton(_keys, "BenchHelp", -131, 0, 165, 68);
            Keycap(Help.transform, "Y", -39, 49);
            Label(Help.transform, "Label", 28, 0, 77, 50, 30, Cream).text = "Help";
            Reset = ActionButton(_keys, "BenchReset", 80, 0, 206, 68);
            _resetKey = Keycap(Reset.transform, "R", -56, 63);
            _resetLabel = Label(Reset.transform, "Label", 36, 0, 108, 50, 30, Cream);
            _resetLabel.text = "Reset";
            var levelsPanel = Art(_origin, "Level selection", Pill, 1094, 55, 188, 88).rectTransform;
            Levels = ActionButton(levelsPanel, "BenchLevels", 0, 0, 164, 68);
            Label(Levels.transform, "Label", 0, 0, 132, 50, 30, Cream).text = "Levels";
            _progressPanel = Art(_origin, "Staged ingredients", Pill, 1380, 163, 372, 67).gameObject;
            _progress = Label(_progressPanel.transform, "Progress", 0, 0, 323, 42, 28, Cream);
            _step = Art(_origin, "Action", Gold, 836, 855, 750, 112).rectTransform;
            Art(_step, "Left mouse", new Rect(151,714,204,291), -305, -1, 52, 75);
            _cue = Label(_step, "Instruction", 37, -2, 584, 70, 44, Ink);

            Transfer = Piece(_origin, "BenchTransfer", 780, 467, 550, 327, null);
            Drop = ActionButton(_origin, "Drop target", 780, 495, 637, 520);
            Drop.navigation = new Navigation { mode = Navigation.Mode.None };
            Drop.gameObject.SetActive(false);
            _arrow = Art(_origin, "Guide", Arrow, 0, 0, 62, 92).rectTransform;
            _frame = Box(_origin, "Grab marker", 0, 0, 0, 0);
            foreach (int x in new[] { -1, 1 })
            foreach (int y in new[] { -1, 1 })
            {
                Block(_frame, 94*x, 108*y, 34, 7, Color.white);
                Block(_frame, 108*x, 94*y, 7, 34, Color.white);
            }

            _result = Art(_origin, "Result", Pill, 836, 831, 1055, 180).rectTransform;
            _summary = Label(_result, "Discovery", -204, -3, 493, 125, 42, Cream);
            Next = GoldButton(_result, "BenchNext", 261, 0, 424, 116, "Next level");
            var face = Next.GetComponent<RawImage>();
            face.texture = menu;
            face.uvRect = UV(new Rect(103,89,1328,310));
            _nextLabel = Next.GetComponentInChildren<TextMeshProUGUI>();
            _nextLabel.rectTransform.anchoredPosition = new Vector2(40,4);
            _nextLabel.rectTransform.sizeDelta = new Vector2(276,82);
            _nextLabel.fontSizeMax = 50;
            _starLeft = Art(_result, "Spark", Star, -550, -426, 51, 57).rectTransform;
            _starRight = Art(_result, "Spark", Star, 468, -630, 56, 62).rectTransform;
            _result.gameObject.SetActive(false);

            _modal = Box(_surface, "Bench help", 0, 0, 0, 0);
            Block(_modal, 0, 0, 7500, 5200, new Color(0, .035f, .07f, .8f)).raycastTarget = true;
            Art(_modal, "Guide board", Pill, 0, 0, 1210, 674);
            _helpTitle = Label(_modal, "Help title", 0, -208, 876, 90, 56, Mint);
            _helpText = Label(_modal, "Guide", 0, -22, 942, 320, 36, Cream);
            _helpText.alignment = TextAlignmentOptions.MidlineLeft;
            _helpText.lineSpacing = 14;
            Explore = GoldButton(_modal, "Explore", -186, 185, 350, 91, "Explore lab");
            Close = GoldButton(_modal, "Close", 183, 185, 298, 91, "Close  (Esc)");
            _modal.gameObject.SetActive(false);
            Back = GoldButton(_surface, "Return to bench", -663, -421, 307, 69, "B   Back to bench");
            Back.gameObject.SetActive(false);
        }

        internal void EnableBench(bool active)
        {
            _origin.gameObject.SetActive(active);
            Back.gameObject.SetActive(!active);
        }

        internal void ShowHelp(bool show, LevelSO level)
        {
            _modal.gameObject.SetActive(show);
            _controls.interactable = _controls.blocksRaycasts = !show;
            if (!show) return;
            _helpTitle.text = BenchRecipe.Title(level);
            _helpText.text = "1. Drag an atom to the Small Molecule Chamber.\n" +
                "2. Follow the arrow until your ingredient is ready.\n" +
                "3. Move it to the Reaction Chamber. Repeat until it glows.\n\n" +
                "<color=#86FFDA>Tab</color> to select   ·   <color=#86FFDA>Enter</color> to place   ·   <color=#86FFDA>Esc</color> to cancel\n" +
                "Explore with WASD. Changing modes restarts this level.";
        }

        internal void SetLevel(LevelSO level, Action<BenchPiece,ElementSO> setup)
        {
            _level.text = BenchRecipe.Number(level);
            _title.text = BenchRecipe.Title(level);
            _result.gameObject.SetActive(false);
            _step.gameObject.SetActive(true);
            _progressPanel.SetActive(false);
            _summary.text = BenchRecipe.Summary(level);
            _nextLabel.text = level.NextLevel ? "Next level" : "Play again";
            foreach (var tile in _tiles) Retire(tile.gameObject);
            _tiles.Clear();
            _byElement.Clear();
            var elements = new List<ElementSO>();
            foreach (var ingredient in level.Stage1)
            foreach (var part in ingredient.compound.Inputs)
                if (!elements.Contains(part.element)) elements.Add(part.element);
            float width = Mathf.Min(158, 317f / elements.Count);
            for (int i = 0; i < elements.Count; i++)
            {
                var element = elements[i];
                float offset = (i - (elements.Count - 1) * .5f) * width;
                var tile = Piece(_origin, "BenchElement_" + element.Symbol, 265 + offset, 528 - offset*.055f,
                    width - 4, 154, element);
                tile.transform.localEulerAngles = new Vector3(0,0,4);
                _tiles.Add(tile);
                _byElement.Add(element, tile);
                setup(tile, element);
            }
            _arrow.SetAsLastSibling();
            _frame.SetAsLastSibling();
            BuildEquation(level);
        }

        private void BuildEquation(LevelSO level)
        {
            foreach (var term in _terms) Retire(term.rect.gameObject);
            _terms.Clear();
            float x = 0;
            void Term(string value, CompoundSO compound, bool product)
            {
                var text = Label(_equation, "Term", 0, 0, 600, 98, 65, Cream);
                text.enableAutoSizing = false;
                text.text = value;
                float width = text.preferredWidth;
                text.rectTransform.sizeDelta = new Vector2(width + 3, 99);
                text.rectTransform.anchoredPosition = new Vector2(x + width / 2, 0);
                x += width + 11;
                _terms.Add((text.rectTransform, compound, product));
            }
            void Side(IReadOnlyList<ReactionRecipeSO.CompoundCount> side, bool product)
            {
                for (int i = 0; i < side.Count; i++)
                {
                    if (i != 0) Term("+", null, product);
                    var item = side[i];
                    Term((item.count > 1 ? item.count.ToString() : "") + BenchRecipe.Formula(item.compound.Formula),
                        item.compound, product);
                }
            }
            Side(level.Stage1, false);
            var arrow = Art(_equation, "Makes", Arrow, x+29, 0, 37, 62).rectTransform;
            arrow.localEulerAngles = new Vector3(0,0,90);
            _terms.Add((arrow,null,false));
            x += 70;
            Side(level.Stage2.Outputs, true);
            float scale = Mathf.Min(1, 511 / (x-11));
            _equation.localScale = Vector3.one * scale;
            _equation.anchoredPosition = new Vector2(-(x-11)*scale/2, -37);
        }

        internal void Refresh(BenchChemistry bench)
        {
            var level = bench.Levels.CurrentLevel;
            bool done = bench.Completed;
            _title.text = done ? "Reaction complete!" : BenchRecipe.Title(level);
            _step.gameObject.SetActive(!done);
            _result.gameObject.SetActive(done);
            foreach (var tile in _tiles) tile.gameObject.SetActive(!done);
            Transfer.gameObject.SetActive(!done && bench.Ready);
            _line.gameObject.SetActive(false);
            foreach (var term in _terms)
            {
                if (!term.compound || term.product != done || (!done && term.compound != bench.Target)) continue;
                float scale = _equation.localScale.x;
                _line.anchoredPosition = new Vector2(_equation.anchoredPosition.x + term.rect.anchoredPosition.x * scale, -83);
                float lineWidth = term.rect.sizeDelta.x * scale + 8;
                if (done)
                {
                    // Underline the complete product side, including by-products.
                    var last = _terms[_terms.Count - 1].rect;
                    float extra = (last.anchoredPosition.x + last.sizeDelta.x / 2 -
                        term.rect.anchoredPosition.x - term.rect.sizeDelta.x / 2) * scale;
                    _line.anchoredPosition += Vector2.right * extra * .5f;
                    lineWidth += extra;
                }
                _line.sizeDelta = new Vector2(lineWidth, 13);
                _line.gameObject.SetActive(true);
                break;
            }
            var counts = new List<string>();
            bool progress = false;
            foreach (var item in level.Stage1)
            {
                bench.Levels.Built.TryGetValue(item.compound, out int count);
                progress |= count > 0 || item.count > 1;
                counts.Add($"{BenchRecipe.Formula(item.compound.Formula)}   {count}/{item.count}");
            }
            _progress.text = string.Join("     ·     ", counts);
            _progressPanel.SetActive(progress && !done);
        }

        internal void Guide(string cue, Vector2 aim, Vector2 pointer, bool holding, bool staging, bool error)
        {
            _cue.text = cue;
            _cue.color = error ? new Color32(120,32,7,255) : Ink;
            _arrow.gameObject.SetActive(aim != Vector2.zero && !_result.gameObject.activeSelf);
            bool tileHint = !holding && aim.x < 460;
            _arrow.localScale = tileHint ? new Vector3(.69f,-.69f,1) : Vector3.one;
            _arrow.anchoredPosition = new Vector2(aim.x, -aim.y + Mathf.Sin(Time.unscaledTime * 4.6f)*5);
            bool highlight = TransferFocused && Transfer.isActiveAndEnabled && !holding;
            _frame.gameObject.SetActive(holding || highlight);
            if (highlight) pointer = new Vector2(780,444);
            _frame.anchoredPosition = new Vector2(pointer.x,-pointer.y);
            _frame.localScale = new Vector3(highlight ? 2.17f : staging ? 1.65f : 1, highlight ? 1.16f : 1, 1);
            _resetKey.text = holding ? "Esc" : "R";
            _resetLabel.text = holding ? "Cancel" : "Reset";
            if (Drop.gameObject.activeSelf != holding) Drop.gameObject.SetActive(holding);
            if (holding)
            {
                var zone = Zone(staging);
                var rect = (RectTransform)Drop.transform;
                rect.anchoredPosition = new Vector2(zone.center.x,-zone.center.y);
                rect.sizeDelta = zone.size;
            }
            if (_result.gameObject.activeSelf)
            {
                float pulse = Mathf.Sin(Time.unscaledTime*3) * .22f;
                _starLeft.localScale = Vector3.one * (1+pulse);
                _starRight.localScale = Vector3.one * (1-pulse);
            }
        }

        internal Vector2 Point(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_surface, screen, null, out var p);
            return new Vector2(836+p.x,470.5f-p.y);
        }

        private static void Retire(GameObject go)
        {
            go.SetActive(false);
            UnityEngine.Object.Destroy(go);
        }

        private BenchPiece Piece(Transform parent, string name, float x, float y, float w, float h, ElementSO element)
        {
            var rt = Box(parent,name,x,y,w,h);
            var image = rt.gameObject.AddComponent<RawImage>();
            var button = rt.gameObject.AddComponent<BenchPiece>();
            button.targetGraphic = image;
            if (!element)
            {
                image.color = Color.clear;
                return button;
            }
            image.texture = _sheet;
            image.uvRect = UV(Key);
            image.color = BenchModel.ColorFor(element);
            var ink = element.AtomicNumber == 6 || element.AtomicNumber == 7 ? Color.white : Ink;
            Label(rt, "Symbol",0,-18,w-14,85,79,ink).text = element.Symbol;
            Label(rt, "Name",0,39,w-24,44,25,ink).text = element.ElementName;
            return button;
        }

        private TextMeshProUGUI Keycap(Transform parent, string key, float x, float w)
        {
            Art(parent,"Key", Key,x,0,w,48);
            var label = Label(parent,"Key label",x,-1,w-9,43,29,Ink);
            label.text = key;
            return label;
        }

        private Button GoldButton(Transform parent, string name, float x, float y, float w, float h, string label)
        {
            var image = Art(parent,name,Gold,x,y,w,h);
            image.raycastTarget = true;
            var b = image.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            Label(image.transform,"Label",0,-2,w*.83f,h*.73f,h*.46f,Ink).text = label;
            return b;
        }

        private static Button ActionButton(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = Box(parent,name,x,y,w,h);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = Color.clear;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            return b;
        }

        private static Image Block(Transform parent,float x,float y,float w,float h,Color tint)
        {
            var image = Box(parent,"Fill",x,y,w,h).gameObject.AddComponent<Image>();
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform Box(Transform parent,string name,float x,float y,float w,float h)
        {
            var rt = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent,false);
            rt.anchoredPosition = new Vector2(x,-y);
            rt.sizeDelta = new Vector2(w,h);
            return rt;
        }

        private static Rect UV(Rect r) => new(r.x/1536,1-r.yMax/1024,r.width/1536,r.height/1024);

        private RawImage Art(Transform parent,string name,Rect area,float x,float y,float w,float h)
        {
            var image = Box(parent,name,x,y,w,h).gameObject.AddComponent<RawImage>();
            image.texture = _sheet;
            image.uvRect = UV(area);
            image.raycastTarget = false;
            return image;
        }

        private TextMeshProUGUI Label(Transform parent,string name,float x,float y,float w,float h,float size,Color color)
        {
            var text = Box(parent,name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = _font;
            text.fontStyle = FontStyles.Bold;
            text.characterSpacing = -4;
            text.color = color;
            text.fontSize = text.fontSizeMax = size;
            text.fontSizeMin = size * .48f;
            text.enableAutoSizing = true;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
