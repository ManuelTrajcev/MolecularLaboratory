using System;
using System.Collections.Generic;
using MolecularLab.Chemistry;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolecularLab.UI
{
    internal sealed class FormulaCard
    {
        private const float Width = 342f;
        private const float Height = 248f;
        private static readonly Color Ink = new Color32(4, 27, 52, 255);
        private static readonly Color Ivory = new Color32(255, 249, 230, 255);
        private static readonly Color DefaultFrame = new Color32(195, 182, 146, 255);
        private static readonly Color FocusFrame = new Color32(83, 250, 205, 255);
        private static readonly Color CorrectFrame = new Color32(25, 168, 100, 255);
        private static readonly Color RetryFrame = new Color32(225, 82, 72, 255);

        private readonly RectTransform _root;
        private readonly Image _frame;
        private bool _focused;
        private bool? _correct;

        internal Button Button { get; }
        internal CompoundSO Compound { get; }

        internal FormulaCard(BenchHud hud, Transform parent, Sprite round, CompoundSO compound, float x,
            Action<CompoundSO> choose)
        {
            Compound = compound;
            _root = BenchHud.Box(parent, "Answer_" + compound.Formula, x, 0, Width, Height);
            _frame = RoundedImage(_root, round, DefaultFrame);
            _frame.raycastTarget = true;

            var shadow = _root.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(5, 50, 55, 150);
            shadow.effectDistance = new Vector2(0, -6);
            var rim = BenchHud.Box(_root, "Inset frame", 0, 0, Width - 10, Height - 10);
            RoundedImage(rim, round, new Color32(228, 218, 188, 255));
            var face = BenchHud.Box(_root, "Ivory face", 0, -1, Width - 16, Height - 16);
            RoundedImage(face, round, Ivory);

            DrawMolecule(hud, compound);

            var formula = hud.Label(_root, "Formula", 0, 38, Width - 40, 62, 53, Ink);
            formula.characterSpacing = 0;
            formula.text = BenchRecipe.Formula(compound.Formula);
            var name = hud.Label(_root, "Compound name", 0, 85, Width - 38, 35, 28, Ink);
            name.characterSpacing = 0;
            name.text = compound.CompoundName.Trim();

            Button = _root.gameObject.AddComponent<Button>();
            Button.targetGraphic = _frame;
            Button.navigation = new Navigation { mode = Navigation.Mode.Explicit };
            var colors = Button.colors;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            Button.colors = colors;
            Button.onClick.AddListener(() => choose(compound));

            var pointer = _root.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ =>
            {
                if (Button.IsInteractable()) Button.Select();
            });
            pointer.triggers.Add(enter);
        }

        internal void Tick(bool focused)
        {
            _focused = Button.IsInteractable() && focused;
            UpdateFrame();
            float scale = _focused ? 1.025f : 1f;
            float blend = 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime);
            _root.localScale = Vector3.Lerp(_root.localScale, Vector3.one * scale, blend);
        }

        internal void Mark(bool correct)
        {
            _correct = correct;
            UpdateFrame();
        }

        internal void ClearMark()
        {
            _correct = null;
            UpdateFrame();
        }

        private void UpdateFrame()
        {
            _frame.color = _correct switch
            {
                true => CorrectFrame,
                false => RetryFrame,
                null => _focused ? FocusFrame : DefaultFrame
            };
        }

        private void DrawMolecule(BenchHud hud, CompoundSO compound)
        {
            var elements = new List<ElementSO>();
            foreach (var input in compound.Inputs)
            {
                for (int i = 0; i < input.count; i++)
                    elements.Add(input.element);
            }

            var geometry = new BenchGeometry(elements, true, 264, 108, false);
            var model = BenchHud.Box(_root, "Molecule", 0, -49, 270, 114);
            var diagram = model.gameObject.AddComponent<MoleculeDiagram>();
            diagram.raycastTarget = false;
            diagram.color = Ink;
            diagram.Geometry = geometry;
            if (geometry.Atoms.Count > 8)
                return;

            foreach (var atom in geometry.Atoms)
            {
                float diameter = atom.Radius * 2f;
                var ink = BenchModel.ColorFor(atom.Element).linear.grayscale < .25f ? Ivory : Ink;
                var symbol = hud.Label(model, "Symbol", atom.Position.x, -atom.Position.y,
                    diameter, diameter, diameter * .56f, ink);
                symbol.characterSpacing = 0;
                symbol.text = atom.Element.Symbol;
            }
        }

        private static Image RoundedImage(RectTransform rect, Sprite round, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = round;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = .38f;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
