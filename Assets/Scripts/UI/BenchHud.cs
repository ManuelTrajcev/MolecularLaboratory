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
        private readonly Texture2D _sheet;
        private readonly TMP_FontAsset _font;
        private readonly TextMeshProUGUI _level, _title, _cue, _helpText, _progress;
        private readonly GameObject _action;
        private readonly ErrorBanner _error;
        private readonly RectTransform _frame, _goal;
        private readonly RectTransform _line, _equation, _arrow, _modal;
        private readonly List<(RectTransform rect, CompoundSO compound, bool product)> _terms = new();
        private readonly CanvasGroup _controls;
        private readonly GameObject _progressPanel, _assemblyPanel;
        private bool _showAssemblyHelp;
        private readonly TextMeshProUGUI _assemblyTitle, _parts, _makeLabel, _batchProduct;
        private readonly GameObject _batchArrow;
        private readonly RectTransform _origin;
        private readonly RectTransform _surface;
        private readonly TextMeshProUGUI _helpTitle, _resetKey, _resetLabel;
        internal static readonly Rect ReactionZone = new(1120,205,535,506);
        internal Button Table { get; }
        internal bool TransferFocused { get; set; }
        internal Button Help { get; }
        internal Button Close { get; }
        internal Button Reset { get; }
        internal Button Menu { get; }
        internal Button Levels { get; }
        internal Button Drop { get; }
        internal Button Make { get; }
        internal Button Undo { get; }
        internal BenchPiece Transfer { get; }
        internal bool Modal => _modal.gameObject.activeSelf;
        internal void EnableControls(bool active) => _controls.interactable = _controls.blocksRaycasts = active;
        internal void HideWorkbench() => _origin.gameObject.SetActive(false);
        internal RectTransform Surface => _surface;

        internal BenchHud(Transform parent, Texture2D sheet, TMP_FontAsset font, Sprite round)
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

            var keys = Art(_origin, "Shortcuts", Pill, 1432, 55, 456, 88).rectTransform;
            Help = ActionButton(keys, "BenchHelp", -131, 0, 165, 68);
            Keycap(Help.transform, "Y", -39, 49);
            Label(Help.transform, "Label", 28, 0, 77, 50, 30, Cream).text = "Help";
            Reset = ActionButton(keys, "BenchReset", 80, 0, 206, 68);
            _resetKey = Keycap(Reset.transform, "R", -56, 63);
            _resetLabel = Label(Reset.transform, "Label", 36, 0, 108, 50, 30, Cream);
            _resetLabel.text = "Reset";
            var menuPanel = Art(_origin, "Main menu", Pill, 890, 55, 188, 88).rectTransform;
            Menu = ActionButton(menuPanel, "BenchMenu", 0, 0, 164, 68);
            Label(Menu.transform, "Label", 0, 0, 132, 50, 30, Cream).text = "Menu";
            var levelsPanel = Art(_origin, "Level selection", Pill, 1094, 55, 188, 88).rectTransform;
            Levels = ActionButton(levelsPanel, "BenchLevels", 0, 0, 164, 68);
            Label(Levels.transform, "Label", 0, 0, 132, 50, 30, Cream).text = "Levels";
            _progressPanel = Art(_origin, "Staged ingredients", Pill, 1380, 163, 372, 67).gameObject;
            _progress = Label(_progressPanel.transform, "Progress", 0, 0, 323, 42, 28, Cream);
            var assembly = Art(_origin, "Small chamber recipe", Pill, 854, 181, 482, 142).rectTransform;
            _assemblyPanel = assembly.gameObject;
            _assemblyTitle = Label(assembly, "Chamber task", 0, -25, 384, 41, 31, Cream);
            _parts = Label(assembly, "Chamber parts", 0, 19, 393, 55, 39, Cream);
            var arrow = Art(assembly, "Chamber yield", Arrow, 44, 21, 23, 39).rectTransform;
            arrow.localEulerAngles = new Vector3(0, 0, 90);
            _batchArrow = arrow.gameObject;
            _batchProduct = Label(assembly, "Batch product", 126, 19, 115, 55, 39, Mint);
            Undo = GoldButton(_origin, "ChamberUndo", 850, 292, 165, 70, "Undo");
            Make = GoldButton(_origin, "ChamberMake", 943, 292, 255, 76, "");
            Make.targetGraphic.color = new Color32(62, 255, 154, 255);
            _makeLabel = Make.GetComponentInChildren<TextMeshProUGUI>();
            var step = Art(_origin, "Action", Gold, 836, 855, 750, 112).rectTransform;
            _action = step.gameObject;
            Art(step, "Left mouse", new Rect(151,714,204,291), -305, -1, 52, 75);
            _cue = Label(step, "Instruction", 37, -2, 584, 70, 44, Ink);
            _error = new ErrorBanner(this, _origin, round, "Instruction", 836, 855, 750, 112, 40);

            Table = ActionButton(_origin, "BenchTable", 239, 520, 443, 340);
            var transfer = Box(_origin, "BenchTransfer", 780, 467, 550, 327);
            var target = transfer.gameObject.AddComponent<Image>();
            target.color = Color.clear;
            Transfer = transfer.gameObject.AddComponent<BenchPiece>();
            Transfer.targetGraphic = target;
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

            _modal = Box(_surface, "Bench help", 0, 0, 0, 0);
            Block(_modal, 0, 0, 7500, 5200, new Color(0, .035f, .07f, .8f)).raycastTarget = true;
            Art(_modal, "Guide board", Pill, 0, 0, 1210, 674);
            _helpTitle = Label(_modal, "Help title", 0, -208, 876, 90, 56, Mint);
            _helpText = Label(_modal, "Guide", 0, -22, 942, 320, 36, Cream);
            _helpText.alignment = TextAlignmentOptions.MidlineLeft;
            _helpText.lineSpacing = 14;
            Close = GoldButton(_modal, "Close", 0, 185, 190, 91, "Close");
            _modal.gameObject.SetActive(false);
        }

        internal void ShowHelp(bool show, LevelSO level)
        {
            _modal.gameObject.SetActive(show);
            EnableControls(!show);
            if (!show) return;
            _helpTitle.text = BenchRecipe.Title(level);
            _helpText.text = _showAssemblyHelp ? LaboratoryInstructionContent.ChamberText
                : LaboratoryInstructionContent.BenchText;
        }

        internal void SetLevel(LevelSO level)
        {
            _origin.gameObject.SetActive(true);
            _level.text = BenchRecipe.Number(level);
            _title.text = BenchRecipe.Title(level);
            _equation.SetParent(_goal, false);
            _progressPanel.SetActive(false);
            BuildEquation(level);
        }

        private void BuildEquation(LevelSO level, bool result = false)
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
            Side(level.Stage2.Inputs, false);
            var arrow = Art(_equation, "Makes", Arrow, x+29, 0, 37, 62).rectTransform;
            arrow.localEulerAngles = new Vector3(0,0,90);
            _terms.Add((arrow,null,false));
            x += 70;
            Side(level.Stage2.Outputs, true);
            float scale = result ? Mathf.Min(1.06f, 654 / (x-11)) : Mathf.Min(1, 511 / (x-11));
            _equation.localScale = Vector3.one * scale;
            _equation.anchoredPosition = new Vector2(-(x-11)*scale/2, result ? 0 : -37);
        }

        internal void ShowCompletion(LevelSO level, RectTransform holder, RectTransform underline)
        {
            ShowHelp(false, level);
            _origin.gameObject.SetActive(false);
            _equation.SetParent(holder, false);
            BuildEquation(level, true);
            var first = _terms.Find(term => term.product).rect;
            var last = _terms[_terms.Count - 1].rect;
            float start = first.anchoredPosition.x - first.sizeDelta.x / 2;
            float end = last.anchoredPosition.x + last.sizeDelta.x / 2;
            float scale = _equation.localScale.x;
            underline.sizeDelta = new Vector2((end - start) * scale + 10, 17);
            underline.anchoredPosition = new Vector2(_equation.anchoredPosition.x + (start + end) * scale / 2, -46);
        }

        private void ShowAssembly(ChamberAssembly assembly, BenchChemistry bench, SampleShape shape)
        {
            var target = assembly.FirstTarget;
            bool show = target && !bench.Ready;
            bool equation = show && !assembly.Ambiguous;
            _showAssemblyHelp = show || bench.DoubleBatch;
            _assemblyPanel.SetActive(_showAssemblyHelp || shape.IsCrystal());
            Make.gameObject.SetActive(show && assembly.Complete);
            Undo.gameObject.SetActive(show && assembly.Parts.Count > 0);
            _batchArrow.SetActive(equation);
            _batchProduct.gameObject.SetActive(equation);
            _parts.rectTransform.anchoredPosition = new Vector2(equation ? -77 : 0, -19);
            _parts.rectTransform.sizeDelta = new Vector2(equation ? 196 : 393, 55);
            if (shape.IsCrystal())
            {
                var element = bench.Placed[0];
                _assemblyTitle.text = $"{element.ElementName} crystal ({element.Symbol})";
                _parts.text = shape.ShowsBonds() ? "Lines show bonds" : "Lines trace the pattern";
                return;
            }
            if (bench.DoubleBatch)
            {
                _assemblyTitle.text = "Made 2" + BenchRecipe.Formula(bench.PreparedCompound.Formula);
                _parts.text = bench.DiscardExtra ? "1 kept  ·  1 extra discarded" : "Move one at a time";
                return;
            }
            if (!show) return;
            ((RectTransform)Undo.transform).anchoredPosition = new Vector2(assembly.Complete ? 715 : 850, -292);
            if (assembly.Ambiguous)
            {
                _assemblyTitle.text = BenchRecipe.Formula("O2") + " added";
                _parts.text = "Choose C or " + BenchRecipe.Formula("H2");
                return;
            }

            var parts = assembly.Recipe(target);
            var labels = new List<string>();
            for (int i = 0; i < parts.Count;)
            {
                var part = parts[i];
                int count = 1;
                while (i + count < parts.Count && parts[i + count] == part) count++;
                string label = (count > 1 ? count.ToString() : "") + BenchRecipe.Formula(part.Formula);
                if (assembly.Needed(part) == 0) label = $"<color=#60FFCF>{label}</color>";
                labels.Add(label);
                i += count;
            }
            int yieldCount = assembly.Yield(target);
            string formula = (yieldCount > 1 ? yieldCount.ToString() : "") + BenchRecipe.Formula(target.Formula);
            _assemblyTitle.text = $"Make {formula}   ·   {assembly.Parts.Count}/{parts.Count} samples";
            _parts.text = string.Join(" + ", labels);
            _batchProduct.text = formula;
            _makeLabel.text = "Make " + formula;
        }

        internal void Refresh(BenchChemistry bench, ChamberAssembly assembly, SampleShape shape)
        {
            ShowAssembly(assembly, bench, shape);
            var level = bench.Levels.CurrentLevel;
            Transfer.gameObject.SetActive(bench.Ready);
            _line.gameObject.SetActive(false);
            foreach (var term in _terms)
            {
                if (!term.compound || term.product || term.compound != (bench.PreparedCompound ?? assembly.FirstTarget ?? bench.Target)) continue;
                float scale = _equation.localScale.x;
                _line.anchoredPosition = new Vector2(_equation.anchoredPosition.x + term.rect.anchoredPosition.x * scale, -83);
                _line.sizeDelta = new Vector2(term.rect.sizeDelta.x * scale + 8, 13);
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
            _progressPanel.SetActive(progress);
        }

        internal void Guide(string cue, Vector2 aim, Vector2 pointer, bool holding, bool error)
        {
            if (error)
            {
                if (_action.activeSelf) _action.SetActive(false);
                _error.Show(cue);
                _error.Tick();
            }
            else
            {
                if (!_action.activeSelf)
                {
                    _error.Hide();
                    _action.SetActive(true);
                }
                _cue.text = cue;
            }
            _arrow.gameObject.SetActive(aim != Vector2.zero);
            bool tileHint = !holding && aim.x < 460;
            _arrow.localScale = tileHint ? new Vector3(.69f,-.69f,1) : Vector3.one;
            _arrow.anchoredPosition = new Vector2(aim.x, -aim.y + Mathf.Sin(Time.unscaledTime * 4.6f)*5);
            bool highlight = TransferFocused && Transfer.isActiveAndEnabled && !holding;
            _frame.gameObject.SetActive(holding || highlight);
            if (highlight) pointer = new Vector2(780,444);
            _frame.anchoredPosition = new Vector2(pointer.x,-pointer.y);
            _frame.localScale = new Vector3(highlight ? 2.17f : 1.65f, highlight ? 1.16f : 1, 1);
            _resetKey.text = holding ? "Esc" : "R";
            _resetLabel.text = holding ? "Cancel" : "Reset";
            if (Drop.gameObject.activeSelf != holding) Drop.gameObject.SetActive(holding);
            if (holding)
            {
                var zone = ReactionZone;
                var rect = (RectTransform)Drop.transform;
                rect.anchoredPosition = new Vector2(zone.center.x,-zone.center.y);
                rect.sizeDelta = zone.size;
            }
        }

        internal sealed class ErrorBanner
        {
            private readonly RectTransform _root;
            private readonly TextMeshProUGUI _text;
            private float _shownAt;

            internal ErrorBanner(BenchHud hud, Transform parent, Sprite round, string label,
                float x, float y, float width, float height, float fontSize)
            {
                _root = Box(parent, "Error banner", x, y, width, height);
                float rim = height * .078f;
                Layer(0, 3, new Color32(158, 26, 39, 210));
                Layer(0, 0, new Color32(246, 60, 69, 255));
                Layer(rim, 0, new Color32(255, 241, 241, 255));
                _text = hud.Label(_root, label, 0, 0, width - height, height * .74f,
                    fontSize, new Color32(172, 22, 41, 255));
                Hide();

                void Layer(float inset, float offset, Color32 tint)
                {
                    var layer = Block(_root, 0, offset, width - 2 * inset, height - 2 * inset, tint);
                    layer.sprite = round;
                    layer.type = Image.Type.Sliced;
                    layer.pixelsPerUnitMultiplier = .16f;
                }
            }

            internal void Show(string message, bool repeat = false)
            {
                if (!repeat && _root.gameObject.activeSelf && _text.text == message) return;
                _shownAt = Time.unscaledTime;
                _text.text = message;
                _root.gameObject.SetActive(true);
            }

            internal void Hide() => _root.gameObject.SetActive(false);

            internal void Tick()
            {
                if (!_root.gameObject.activeSelf) return;
                float t = Mathf.Clamp01((Time.unscaledTime - _shownAt) / .18f);
                _root.localScale = Vector3.one * (1 - .08f * (1 - t) * (1 - t));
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

        private TextMeshProUGUI Keycap(Transform parent, string key, float x, float w)
        {
            Art(parent,"Key", Key,x,0,w,48);
            var label = Label(parent,"Key label",x,-1,w-9,43,29,Ink);
            label.text = key;
            return label;
        }

        internal Button GoldButton(Transform parent, string name, float x, float y, float w, float h, string label)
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

        internal static RectTransform Box(Transform parent,string name,float x,float y,float w,float h)
        {
            var rt = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent,false);
            rt.anchoredPosition = new Vector2(x,-y);
            rt.sizeDelta = new Vector2(w,h);
            return rt;
        }

        internal static Rect UV(Rect r) => new(r.x/1536,1-r.yMax/1024,r.width/1536,r.height/1024);

        internal RawImage Art(Transform parent,string name,Rect area,float x,float y,float w,float h)
        {
            var image = Box(parent,name,x,y,w,h).gameObject.AddComponent<RawImage>();
            image.texture = _sheet;
            image.uvRect = UV(area);
            image.raycastTarget = false;
            return image;
        }

        internal TextMeshProUGUI Label(Transform parent,string name,float x,float y,float w,float h,float size,Color color)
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
