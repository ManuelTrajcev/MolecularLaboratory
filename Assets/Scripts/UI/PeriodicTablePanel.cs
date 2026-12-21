using System;
using System.Collections.Generic;
using MolecularLab.Chemistry;
using MolecularLab.Interaction;
using MolecularLab.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static MolecularLab.UI.BenchHud;

namespace MolecularLab.UI
{
    // The miniature and the open table share the wall's elements and grid coordinates.
    internal sealed class PeriodicTablePanel
    {
        private static readonly Color Ink = new Color32(5, 38, 58, 255);
        private static readonly Color Cream = new Color32(255, 247, 220, 255);
        private static readonly Color Mint = new Color32(96, 255, 207, 255);
        private static readonly Color Deep = new Color32(3, 56, 65, 255);
        private readonly BenchHud _hud;
        private readonly BenchChemistry _bench;
        private readonly ChamberAssembly _chamber;
        private readonly Action<ElementSample> _prepare;
        private readonly Func<string> _readyFormula;
        private readonly Sprite _round;
        private readonly RectTransform _root, _panel, _strip, _chooser, _focus;
        private readonly RectTransform _idle, _details;
        private readonly CanvasGroup _page;
        private readonly Button _close;
        private readonly TextMeshProUGUI _symbol, _name, _facts, _action, _level, _tip;
        private readonly Image _sample;
        private readonly ErrorBanner _error;
        private readonly Dictionary<ElementSO, ElementTile> _tiles = new();
        private readonly List<Button> _shortcuts = new();
        private readonly List<Button> _choices = new();
        private ElementTile _source;
        private ElementTile _inspected;
        private bool _keyboardInspecting;
        private Button _choiceHint;
        private UnityEngine.UI.Outline _highlight;
        private float _opened;
        private bool Choosing => _chooser.gameObject.activeSelf;
        private bool Occupied => _bench.Ready || _chamber.Complete;
        internal bool Visible => _root.gameObject.activeSelf;

        // The shortcuts start with the first outstanding sample and end with Close.
        internal RectTransform HintTarget => (RectTransform)(Choosing ? _choiceHint : Occupied ? _close : _shortcuts[0]).transform;

        internal PeriodicTablePanel(BenchHud hud, BenchChemistry bench, ChamberAssembly chamber,
            IReadOnlyList<ElementSO> elements, Texture2D frame, Texture2D elementInfo, Sprite round,
            Action<ElementSample> prepare, Func<string> readyFormula)
        {
            _hud = hud;
            _bench = bench;
            _chamber = chamber;
            _prepare = prepare;
            _readyFormula = readyFormula;
            _round = round;
            _root = Box(hud.Surface, "Periodic table", 0, 0, 0, 0);
            _root.gameObject.SetActive(false);
            Shade(_root);
            _panel = Box(_root, "Table board", 0, 0, 1632, 905);
            _panel.gameObject.AddComponent<RawImage>().texture = frame;
            var page = Box(_panel, "Table page", -816, -452, 0, 0);
            _page = page.gameObject.AddComponent<CanvasGroup>();
            Text(page, "Heading", 263, 69, 448, 77, 63, Cream, "Periodic Table");
            _tip = Text(page, "Instructions", 930, 70, 820, 57, 33, Mint, "");
            _error = new ErrorBanner(hud, page, round, "Instructions", 930, 70, 850, 80, 33);
            _close = hud.GoldButton(page, "PeriodicClose", 1483, 71, 204, 65, "Close  Esc");
            _close.onClick.AddListener(() => Close(fromInput: true));

            _level = Text(page, "Experiment", 502, 234, 612, 56, 37, Cream, "");
            for (int i = 1; i <= 18; i++)
                Text(page, "Group", X(i), 133, 52, 27, 20, Mint, i.ToString());
            for (int i = 1; i <= 7; i++)
                Text(page, "Period", 40, Y(i), 26, 32, 20, Mint, i.ToString());
            Text(page, "Row 6", 150, Y(8), 177, 42, 21, Cream, "Lanthanides");
            Text(page, "Row 7", 150, Y(9), 177, 42, 21, Cream, "Actinides");

            var mini = Box(hud.Table.transform, "Miniature", 24, 7, 0, 0);
            mini.localEulerAngles = new Vector3(0, 0, 4);
            Text(mini, "Expand", -41, -48, 123, 33, 23, Cream, "Open");
            foreach (var element in elements)
            {
                if (!element || !PeriodicTableUtils.TryGetPosition(element.AtomicNumber, out var p)) continue;
                var tint = Tint(element);
                float offset = (p.Period - 5) * 16 + (p.Period > 7 ? 4 : 0);
                Fill(mini, "Mini " + element.Symbol, (p.Group - 9.5f) * 16.3f + offset * .13f,
                    offset, 14.4f, 13.8f, tint, 2);
                var tile = Fill(page, "Element_" + element.Symbol, X(p.Group), Y(p.Period), 59, 59, tint);
                tile.raycastTarget = true;
                var button = tile.gameObject.AddComponent<ElementTile>();
                button.targetGraphic = tile;
                button.Element = element;
                button.onClick.AddListener(() => Pick(element));
                _tiles.Add(element, button);
                Text(tile.transform, "Number", -11, -19, 34, 18, 15, Ink, element.AtomicNumber.ToString());
                Text(tile.transform, "Symbol", 0, 6, 55, 40, 34, Ink, element.Symbol);
            }
            _focus = Fill(page, "Inspected tile", 0, 0, 65, 65, Cream).rectTransform;
            _focus.SetAsFirstSibling();
            _focus.gameObject.SetActive(false);

            var panel = Fill(page, "Element card", 1419, 441, 338, 621, Cream, .23f).transform;
            _idle = Box(panel, "Element info prompt", 0, 0, 338, 621);
            Text(_idle, "Heading", 0, -244, 295, 66, 42, Ink, "Element info");
            var icon = Box(_idle, "Hover illustration", 0, -86, 238, 238).gameObject.AddComponent<RawImage>();
            icon.texture = elementInfo;
            icon.raycastTarget = false;
            Text(_idle, "Hover tip", 0, 86, 296, 106, 31, Ink, "Hover over an element\nto see its details.");
            Fill(_idle, "Keyboard tip", 0, 221, 304, 131, Deep, .32f);
            Text(_idle, "Arrow keys", 0, 221, 280, 100, 26, Cream,
                "You can also use\nthe <color=#60FFCF>arrow keys</color>.");

            _details = Box(panel, "Element details", 0, 0, 338, 621);
            _details.gameObject.SetActive(false);
            _sample = Fill(_details, "Sample", 0, -220, 132, 128, Mint, .37f);
            _symbol = Text(_details, "Element symbol", 0, -220, 126, 104, 81, Ink, "");
            _name = Text(_details, "Element name", 0, -117, 306, 56, 42, Ink, "");
            var labels = Text(_details, "Properties", -55, -3, 174, 192, 23, Deep,
                "Atomic number\nAtomic mass\nState\nPeriod");
            labels.lineSpacing = 19;
            labels.alignment = TextAlignmentOptions.MidlineLeft;
            _facts = Text(_details, "Element facts", 94, -3, 110, 192, 23, Ink, "");
            _facts.lineSpacing = 19;
            _facts.alignment = TextAlignmentOptions.MidlineRight;
            Fill(_details, "Action panel", 0, 195, 304, 185, Deep, .32f);
            _action = Text(_details, "Element hint", 0, 195, 280, 165, 26, Cream, "");
            _strip = Box(page, "Recipe", 815, 820, 0, 0);
            _chooser = Box(_root, "Choose a form", 0, 0, 0, 0);
            _chooser.gameObject.SetActive(false);
        }

        private static float X(int group) => 90 + (group - 1) * 65;
        private static float Y(int period) => 183 + (period - 1) * 65 + (period > 7 ? 16 : 0);

        // Regions of the table are easier to follow with bands of related colours.
        private static Color Tint(ElementSO e) => e.Period switch
        {
            8 => new Color32(193, 172, 255, 255),
            9 => new Color32(237, 169, 223, 255),
            _ => e.Group switch
            {
                1 when e.AtomicNumber > 1 => new Color32(255, 156, 139, 255),
                2 => new Color32(255, 196, 143, 255),
                >= 3 and <= 12 => new Color32(140, 207, 249, 255),
                17 => new Color32(191, 243, 129, 255),
                18 => new Color32(105, 234, 225, 255),
                _ => new Color32(152, 237, 184, 255)
            }
        };

        private void Inspect(ElementTile tile)
        {
            if (_inspected == tile) return;
            _inspected = tile;
            _focus.gameObject.SetActive(tile);
            _idle.gameObject.SetActive(!tile);
            _details.gameObject.SetActive(tile);
            if (!tile) return;

            _focus.anchoredPosition = ((RectTransform)tile.transform).anchoredPosition;
            ElementSO element = tile.Element;
            _sample.color = Tint(element);
            _symbol.text = element.Symbol;
            _name.text = element.ElementName;
            // The two detached rows are part of periods six and seven.
            int period = element.Period > 7 ? element.Period - 2 : element.Period;
            string state = element.AtomicNumber >= 100 ? "Unknown" : element.State.ToString();
            _facts.text = $"{element.AtomicNumber}\n{element.AtomicMass:0.###}\n{state}\n{period}";
            var forms = _chamber.Forms(element);
            string heading = forms.Count == 1 ? "Sample  ·  " + BenchRecipe.Formula(forms[0].Formula) : "Available forms";
            string action = _bench.Ready ? "Move your sample first" :
                _chamber.Complete ? "Close the table and click Make" :
                forms.Count > 1 ? "Click to choose" :
                _chamber.IsPart(forms[0]) ? "Click to add to the chamber" : "Click to take a sample";
            _action.text = $"<color=#60FFCF>{heading}</color>\n{ElementSample.Overview(forms)}\n" +
                $"<size=85%><color=#60FFCF>{action}</color></size>";
        }

        private string OccupiedMessage => _bench.Ready ? $"Move {_readyFormula()} to the Reaction Chamber first."
            : "Close the table and click Make.";

        internal void Open()
        {
            _hud.EnableControls(false);
            _keyboardInspecting = false;
            Inspect(null);
            _root.gameObject.SetActive(true);
            _opened = Time.unscaledTime;
            _level.text = BenchRecipe.Title(_bench.Levels.CurrentLevel);
            bool occupied = Occupied;
            if (occupied)
            {
                ShowError(OccupiedMessage);
            }
            else
            {
                _error.Hide();
                _tip.text = _chamber.FirstTarget ? "Choose samples for the Small Molecule Chamber."
                    : "Choose an ingredient for your reaction.";
                _tip.gameObject.SetActive(true);
            }
            BuildStrip();
            (occupied ? _close : _shortcuts[0]).Select();
        }

        internal void Close(bool fromInput = false)
        {
            if (!Visible) return;
            if (fromInput) LabAudio.Play(LabCue.Back);
            if (Choosing) Back();
            _root.gameObject.SetActive(false);
            _hud.EnableControls(true);
            if (_bench.Ready) _hud.Transfer.Select();
            else if (_chamber.Complete) _hud.Make.Select();
            else _hud.Table.Select();
        }

        private void BuildStrip()
        {
            Clear(_strip);
            _shortcuts.Clear();
            var items = _chamber.Choices;
            Text(_strip, "Label", -586, 0, 358, 63, 37, Cream, Occupied ? "Recipe samples" : "Choose a sample");
            float stride = 1140f / Mathf.Max(1, items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                var sample = items[i];
                int left = _chamber.Needed(sample);
                float x = -376 + (i + .5f) * stride;
                float width = stride - 18;
                var strip = Fill(_strip, "Ingredient_" + sample.Formula, x, 0, width, 84, Cream, .29f);
                strip.raycastTarget = true;
                var button = strip.gameObject.AddComponent<Button>();
                button.targetGraphic = strip;
                button.interactable = left > 0 || _bench.Ready;
                Text(strip.transform, "Formula", -width * .33f, 0, width * .28f, 70, 44, Ink,
                    BenchRecipe.Formula(sample.Formula));
                Text(strip.transform, "Name", width * .13f, -14, width * .67f, 39, 28, Ink, sample.Name);
                Text(strip.transform, "Count", width * .13f, 17, width * .67f, 31, 22, Deep,
                    left > 0 ? $"{left} left" : "Added");
                if (!button.interactable) continue;
                button.onClick.AddListener(() => Choose(sample));
                if (left <= 0) continue;
                var tile = _tiles[sample.Element];
                if (!_shortcuts.Contains(tile)) _shortcuts.Add(tile);
            }
            _shortcuts.Add(_close);
        }

        private void Pick(ElementSO element)
        {
            if (WarnIfOccupied()) return;
            var options = _chamber.Forms(element);
            if (options.Count == 1) Choose(options[0]);
            else ShowForms(element, options);
        }

        private void Choose(ElementSample form)
        {
            if (WarnIfOccupied()) return;
            if (_chamber.Target && _chamber.Needed(form) == 0)
            {
                if (Choosing) Back();
                LabAudio.Play(LabCue.Retry);
                ShowError("Choose a missing sample below, or close to undo.");
                return;
            }
            Close();
            _prepare(form);
        }

        private bool WarnIfOccupied()
        {
            if (!Occupied) return false;
            if (Choosing) Back();
            LabAudio.Play(LabCue.Retry);
            ShowError(OccupiedMessage);
            return true;
        }

        private void ShowError(string message)
        {
            _tip.gameObject.SetActive(false);
            _error.Show(message, repeat: true);
        }

        private void ShowForms(ElementSO element, IReadOnlyList<ElementSample> forms)
        {
            LabAudio.Play(LabCue.Select);
            _source = _tiles[element];
            Inspect(null);
            _page.interactable = _page.blocksRaycasts = false;
            _chooser.gameObject.SetActive(true);
            Clear(_chooser);
            _choices.Clear();
            _choiceHint = null;
            Shade(_chooser);
            float stride = Mathf.Min(336, 1510f / forms.Count);
            float width = Mathf.Max(744, stride * forms.Count + 72);
            Fill(_chooser, "Edge", 0, 0, width, 630, Mint, .15f);
            Fill(_chooser, "Card", 0, 0, width - 12, 618, Deep, .15f);
            Text(_chooser, "Title", 0, -254, width - 60, 72, 48, Cream,
                "Choose a form of " + element.ElementName.ToLowerInvariant());
            for (int i = 0; i < forms.Count; i++)
            {
                var form = forms[i];
                float x = stride * (i - (forms.Count - 1) * .5f);
                float w = stride - 22;
                string id = form.Shape == SampleShape.Default ? form.Formula : form.Name;
                var card = Fill(_chooser, "Form_" + id, x, -5, w, 395, Cream, .23f);
                card.raycastTarget = true;
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card;
                button.onClick.AddListener(() => Choose(form));
                _choices.Add(button);
                if (!_choiceHint && _chamber.Needed(form) > 0) _choiceHint = button;
                DrawModel(card.transform, form);
                Text(card.transform, "Formula", 0, 1, w - 24, 78, 56, Ink, BenchRecipe.Formula(form.Formula));
                Text(card.transform, "Name", 0, 60, w - 22, 50, 35, Ink, form.Name);
                Text(card.transform, "Explanation", 0, 132, w - 20, 92, 26, Deep, form.Description);
            }
            var back = _hud.GoldButton(_chooser, "FormsBack", 0, 250, 269, 72, "Back  Esc");
            back.onClick.AddListener(() => Back(fromInput: true));
            _choices.Add(back);
            (_choiceHint ? _choiceHint : _choices[0]).Select();
            if (!_choiceHint) _choiceHint = back;
        }

        private void DrawModel(Transform parent, ElementSample form)
        {
            var atoms = new List<ElementSO>();
            for (int i = 0; i < form.Count; i++) atoms.Add(form.Element);
            var geometry = new BenchGeometry(atoms, true, 223, 128, false, form.Shape);
            var model = Box(parent, "Molecule", 0, -106, 230, 132);
            var diagram = model.gameObject.AddComponent<MoleculeDiagram>();
            diagram.raycastTarget = false;
            diagram.Geometry = geometry;
            diagram.color = Ink;
            if (geometry.Atoms.Count > 8) return;
            foreach (var atom in geometry.Atoms)
            {
                float size = 2 * atom.Radius;
                var ink = BenchModel.ColorFor(atom.Element).linear.grayscale < .25f ? Cream : Ink;
                Text(model, "Symbol", atom.Position.x, -atom.Position.y, size, size, size * .56f, ink, atom.Element.Symbol);
            }
        }

        private void Back(bool fromInput = false)
        {
            if (fromInput) LabAudio.Play(LabCue.Back);
            _chooser.gameObject.SetActive(false);
            _page.interactable = _page.blocksRaycasts = true;
            _source.Select();
        }

        internal void Tick(Keyboard keyboard, bool cancel)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - _opened) / .23f);
            float ease = 1 - Mathf.Pow(1 - t, 3);
            _panel.localScale = Vector3.one * Mathf.Lerp(.21f, 1, ease);
            _panel.anchoredPosition = Vector2.Lerp(new Vector2(-576, -53), Vector2.zero, ease);
            _error.Tick();
            if (cancel)
            {
                if (Choosing) Back(fromInput: true);
                else Close(fromInput: true);
                return;
            }
            var events = EventSystem.current;
            if (!events) return;
            var list = Choosing ? _choices : _shortcuts;
            var current = events.currentSelectedGameObject;
            bool tab = keyboard?.tabKey.wasPressedThisFrame == true;
            if (!current) list[0].Select();
            else if (tab)
            {
                int i = list.FindIndex(button => button.gameObject == current);
                int step = keyboard.shiftKey.isPressed ? -1 : 1;
                if (i < 0 && step < 0) i = 0;
                list[(i + step + list.Count) % list.Count].Select();
            }

            current = events.currentSelectedGameObject;
            UpdateInspection(events, keyboard, current, t >= 1 && !Choosing, tab);
            bool tile = current && current.TryGetComponent<ElementTile>(out _);
            if (_highlight && _highlight.gameObject != current) _highlight.enabled = false;
            if (current && !tile && current.transform.IsChildOf(_root))
            {
                if (!current.TryGetComponent(out _highlight))
                {
                    _highlight = current.AddComponent<UnityEngine.UI.Outline>();
                    _highlight.effectColor = Color.white;
                    _highlight.effectDistance = new Vector2(4, 4);
                }
                _highlight.enabled = true;
            }
        }

        private void UpdateInspection(EventSystem events, Keyboard keyboard, GameObject selected, bool canInspect, bool tab)
        {
            var mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue() != Vector2.zero || mouse.leftButton.wasPressedThisFrame))
                _keyboardInspecting = false;
            else if (tab || (keyboard != null && (keyboard.upArrowKey.wasPressedThisFrame ||
                     keyboard.downArrowKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame ||
                     keyboard.rightArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame ||
                     keyboard.aKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame ||
                     keyboard.dKey.wasPressedThisFrame)))
                _keyboardInspecting = true;

            if (!canInspect) return;
            GameObject target = selected;
            if (!_keyboardInspecting)
            {
                target = mouse != null && events.currentInputModule is InputSystemUIInputModule ui
                    ? ui.GetLastRaycastResult(mouse.deviceId).gameObject
                    : null;
            }

            Inspect(target && target.TryGetComponent(out ElementTile tile) && tile.IsInteractable() ? tile : null);
        }

        private void Shade(Transform parent)
        {
            Fill(parent, "Backdrop", 0, 0, 7500, 5200, new Color(0, .04f, .10f, .77f)).raycastTarget = true;
        }

        private Image Fill(Transform parent, string name, float x, float y, float w, float h, Color color, float ppu = .72f)
        {
            var image = Box(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = _round;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = ppu;
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        private TextMeshProUGUI Text(Transform parent, string name, float x, float y, float w, float h,
            float size, Color color, string value)
        {
            var label = _hud.Label(parent, name, x, y, w, h, size, color);
            label.text = value;
            return label;
        }

        private static void Clear(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }
    }
}
