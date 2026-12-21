using System;
using System.Collections.Generic;
using MolecularLab.Chemistry;
using MolecularLab.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static MolecularLab.UI.BenchHud;

namespace MolecularLab.UI
{
    // One question per attempt. The workbench stays hidden until the player
    // has seen the complete equation and chosen to start the experiment.
    internal sealed class FormulaChallenge
    {
        private static readonly Color Cream = new Color32(255, 246, 220, 255);
        private static readonly Color Mint = new Color32(99, 255, 210, 255);
        private static readonly Color Gold = new Color32(255, 218, 60, 255);
        private readonly BenchHud _hud;
        private readonly Sprite _round;
        private readonly RectTransform _root, _board, _choices;
        private readonly TextMeshProUGUI _chapter, _question, _left, _right, _feedback;
        private readonly Button _menu, _levels, _hint, _start;
        private readonly ErrorBanner _error;
        private readonly List<Button> _navigation = new();
        private readonly List<FormulaCard> _cards = new();
        private readonly System.Random _random = new();
        private LevelSO _level;
        private CompoundSO _answer;
        private float _opened, _idle;

        internal FormulaChallenge(BenchHud hud, Texture2D frame, Sprite round,
            Action openMenu, Action openLevels, Action<CompoundSO> start)
        {
            _hud = hud;
            _round = round;
            _root = Box(hud.Surface, "Formula challenge", 0, 0, 0, 0);
            var shade = Box(_root, "Backdrop", 0, 0, 7200, 7200).gameObject.AddComponent<Image>();
            shade.color = new Color(0, .05f, .09f, .64f);
            _board = Box(_root, "Formula board", 0, 0, 1330, 812);
            _board.gameObject.AddComponent<RawImage>().texture = frame;

            _menu = hud.GoldButton(_board, "FormulaMenu", -534, -336, 144, 68, "Menu");
            _menu.onClick.AddListener(() => openMenu());
            _levels = hud.GoldButton(_board, "FormulaLevels", -372, -336, 144, 68, "Levels");
            _levels.onClick.AddListener(() => openLevels());
            _hint = hud.GoldButton(_board, "FormulaHint", 534, -336, 144, 68, "Hint");
            _hint.onClick.AddListener(() => Hint(fromInput: true));
            _chapter = hud.Label(_board, "Chapter", 0, -336, 550, 46, 30, Mint);
            _question = hud.Label(_board, "Question", 0, -264, 785, 72, 59, Cream);

            var strip = Box(_board, "Equation", 0, -120, 1112, 176);
            var background = strip.gameObject.AddComponent<Image>();
            background.type = Image.Type.Sliced;
            background.sprite = round;
            background.pixelsPerUnitMultiplier = .17f;
            background.color = new Color32(1, 38, 49, 245);
            background.raycastTarget = false;
            _left = EquationSide(-290, "Reactants", "What goes in");
            _right = EquationSide(290, "Products", "What comes out");
            var arrow = hud.Art(strip, "Produces", new Rect(447,710,198,274), 0, 14, 57, 82);
            arrow.rectTransform.localEulerAngles = new Vector3(0, 0, 90);
            TextMeshProUGUI EquationSide(int x, string side, string caption)
            {
                hud.Label(strip, side + " caption", x, -49, 470, 44, 30, Mint).text = caption;
                return hud.Label(strip, side, x, 21, 464, 106, 76, Cream);
            }

            _choices = Box(_board, "Answer cards", 0, 127, 0, 0);
            _feedback = hud.Label(_board, "FormulaFeedback", 0, 318, 1140, 82, 34, Cream);
            _error = new ErrorBanner(hud, _board, round, "Try again", 0, 318, 1138, 80, 34);
            _start = hud.GoldButton(_board, "FormulaContinue", 325, 318, 428, 87, "Start experiment");
            _start.onClick.AddListener(() => start(_answer));
            foreach (var button in new[] { _menu, _levels, _hint, _start })
            {
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                MenuButtonFeedback.Attach(button);
            }
            Hide();
        }

        internal void Hide() => _root.gameObject.SetActive(false);

        internal void Show(LevelSO level)
        {
            _level = level;
            _answer = null;
            _root.gameObject.SetActive(true);
            _opened = Time.unscaledTime;
            _idle = 0;
            _chapter.text = "Chapter 2    ·    " + BenchRecipe.Number(level);
            _question.text = level.MissingProduct ? "Find the missing product" : "Find the missing reactant";
            _hint.gameObject.SetActive(true);
            _start.gameObject.SetActive(false);
            _error.Hide();
            _feedback.gameObject.SetActive(true);
            _feedback.text = "Pick a formula so each kind of atom has the same count on both sides.";
            _feedback.color = Cream;
            _feedback.rectTransform.anchoredPosition = new Vector2(0, -318);
            _feedback.rectTransform.sizeDelta = new Vector2(1140, 82);
            DrawEquation();

            foreach (var card in _cards)
            {
                card.Button.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(card.Button.gameObject);
            }
            _cards.Clear();
            _navigation.Clear();
            var options = new List<CompoundSO>(level.Distractors) { level.MissingCompound };
            for (int i = options.Count - 1; i > 0; --i)
            {
                int j = _random.Next(i + 1);
                (options[i], options[j]) = (options[j], options[i]);
            }
            for (int i = 0; i < options.Count; i++)
            {
                var card = new FormulaCard(_hud, _choices, _round, options[i], (i - 1) * 382, Choose);
                _cards.Add(card);
                _navigation.Add(card.Button);
            }
            _navigation.Add(_hint);
            _navigation.Add(_menu);
            _navigation.Add(_levels);
            _navigation[0].Select();
        }

        private void DrawEquation()
        {
            _left.text = Side(_level.Stage2.Inputs);
            _right.text = Side(_level.Stage2.Outputs);
        }

        private string Side(IReadOnlyList<ReactionRecipeSO.CompoundCount> terms)
        {
            var parts = new List<string>();
            foreach (var term in terms)
            {
                string value = BenchRecipe.Formula(term.compound.Formula);
                if (term.compound == _level.MissingCompound)
                    value = _answer ? $"<color=#62FFD2>{value}</color>" : "<color=#FFDA3C>?</color>";
                parts.Add((term.count > 1 ? term.count.ToString() : "") + value);
            }
            return string.Join(" + ", parts);
        }

        private void Hint(bool fromInput = false)
        {
            if (_answer) return;
            if (fromInput) LabAudio.Play(LabCue.Hint);
            _error.Hide();
            _idle = 0;
            _feedback.gameObject.SetActive(true);
            _feedback.color = Gold;
            _feedback.text = _level.PuzzleHint;
        }

        private void Choose(CompoundSO choice)
        {
            if (_answer || SceneFadeManager.IsTransitioning) return;
            bool correct = choice == _level.MissingCompound;
            foreach (var card in _cards)
            {
                card.ClearMark();
                if (card.Compound == choice) card.Mark(correct);
            }
            _idle = 0;
            if (!correct)
            {
                LabAudio.Play(LabCue.Retry);
                _feedback.gameObject.SetActive(false);
                _error.Show("Try again. " + _level.PuzzleHint, repeat: true);
                return;
            }

            LabAudio.Play(LabCue.Correct);
            _answer = choice;
            DrawEquation();
            _question.text = "The atoms match!";
            _hint.gameObject.SetActive(false);
            _error.Hide();
            _feedback.gameObject.SetActive(true);
            _feedback.color = Mint;
            _feedback.rectTransform.anchoredPosition = new Vector2(-237, -318);
            _feedback.rectTransform.sizeDelta = new Vector2(640, 82);
            _feedback.text = "Now build the reactants in the lab.";
            foreach (var card in _cards) card.Button.interactable = false;
            _start.gameObject.SetActive(true);
            _navigation.Clear();
            _navigation.Add(_start);
            _navigation.Add(_menu);
            _navigation.Add(_levels);
            _start.Select();
        }

        internal void Tick(Keyboard keyboard)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - _opened) / .24f);
            _board.localScale = Vector3.one * (1 - .1f * (1 - t) * (1 - t));
            _error.Tick();
            if (SceneFadeManager.IsTransitioning) return;
            if (Application.isFocused && !_answer)
            {
                _idle += Time.unscaledDeltaTime;
                if (_idle >= 30) Hint();
            }
            var events = EventSystem.current;
            if (!events) return;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                _levels.onClick.Invoke();
                return;
            }
            int index = _navigation.IndexOf(events.currentSelectedGameObject
                ? events.currentSelectedGameObject.GetComponent<Button>() : null);
            if (index < 0) _navigation[0].Select();
            else if (keyboard != null)
            {
                bool previous = keyboard.leftArrowKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame ||
                    (keyboard.tabKey.wasPressedThisFrame && keyboard.shiftKey.isPressed);
                bool next = keyboard.tabKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame ||
                    keyboard.downArrowKey.wasPressedThisFrame;
                if (previous || next)
                    _navigation[(index + (previous ? -1 : 1) + _navigation.Count) % _navigation.Count].Select();
            }
            var selected = events.currentSelectedGameObject;
            foreach (var card in _cards) card.Tick(!_answer && selected == card.Button.gameObject);
            foreach (var button in _navigation)
                if (button == _start || button == _menu || button == _levels || button == _hint)
                    button.GetComponent<MenuButtonFeedback>().ShowFocus(selected == button.gameObject);
        }
    }
}
