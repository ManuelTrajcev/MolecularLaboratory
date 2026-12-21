using System;
using System.Collections.Generic;
using MolecularLab.Chemistry;
using MolecularLab.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolecularLab.UI
{
    public sealed class LevelSelectionController : MonoBehaviour
    {
        [Serializable]
        private sealed class Tile
        {
            public Button button;
            public TMP_Text number;
            public RawImage badge;
            public GameObject focus;

            public void SetState(bool complete, bool unlocked, bool lowerRow)
            {
                // The three faces and four icons share one transparent 1536 x 1024 sheet.
                var face = (RawImage)button.targetGraphic;
                face.uvRect = Region(complete ? 30 : unlocked ? 523 : 1017, 96, 484, 492);
                number.color = unlocked ? new Color32(0, 24, 56, 255) : new Color32(255, 244, 219, 255);
                if (complete)
                    badge.uvRect = Region(77, 655, 288, 294);
                else if (!unlocked)
                    badge.uvRect = Region(438, 648, 253, 290);
                else
                    badge.uvRect = Region(770, 675, 330, 198);

                badge.rectTransform.sizeDelta = complete ? new Vector2(57, 58)
                    : unlocked ? new Vector2(72, 42) : new Vector2(44, 50);
                badge.rectTransform.anchoredPosition = complete ? new Vector2(50, 60)
                    : unlocked ? new Vector2(0, 99) : new Vector2(47, 58);
                if (lowerRow && unlocked && !complete)
                {
                    // The gap between rows only has room for a smaller burst.
                    badge.rectTransform.sizeDelta = new Vector2(48, 27);
                    badge.rectTransform.anchoredPosition = new Vector2(0, 87);
                }
            }

            private static Rect Region(float x, float y, float w, float h) =>
                new Rect(x / 1536, 1 - (y + h) / 1024, w / 1536, h / 1024);
        }

        [SerializeField] private LevelSO firstLevel;
        [SerializeField] private LevelPreview preview;
        [SerializeField] private Tile[] tiles;
        [SerializeField] private TMP_Text count;
        [SerializeField] private RectTransform progressFill;
        [SerializeField] private TMP_Text experiment;
        [SerializeField] private TMP_Text hint;
        [SerializeField] private Button play;
        [SerializeField] private TMP_Text playLabel;
        [SerializeField] private Button back;

        private sealed class ChapterTab
        {
            public Button button;
            public TMP_Text title;
            public TMP_Text progress;
            public Outline outline;
        }

        private static readonly string[] ChapterNames = { "Build Molecules", "Missing Formulas" };
        private static readonly Color32 Cream = new Color32(255, 244, 219, 255);
        private static readonly Color32 Ink = new Color32(0, 39, 48, 255);
        private static readonly Color32 Mint = new Color32(94, 245, 202, 255);

        private readonly ChapterTab[] _chapterTabs = new ChapterTab[ChapterNames.Length];

        private IReadOnlyList<LevelSO> _levels;
        private MenuButtonFeedback _playFeedback;
        private MenuButtonFeedback _backFeedback;
        private int _chapter;
        private int _selected;
        private int _next;
        private bool _chapterTwoUnlocked;

        private int ChapterStart => _chapter * tiles.Length;
        private RectTransform _padlock;
        private float _lockedAt;
        private GameObject _focused;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _levels = LevelProgress.GetLevels(firstLevel);
            if (tiles.Length == 0 || _levels.Count != ChapterNames.Length * tiles.Length)
            {
                Debug.LogError("Each chapter must have one level per selection tile.", this);
                enabled = false;
                return;
            }

            _chapterTwoUnlocked = LevelProgress.IsChapterTwoUnlocked(firstLevel);
            for (int i = 0; i < tiles.Length; i++)
            {
                int slot = i;
                tiles[i].button.onClick.AddListener(() => Choose(slot, fromInput: true));
                MenuButtonFeedback.Attach(tiles[i].button);
            }

            BuildChapterButtons();
            play.onClick.AddListener(Play);
            back.onClick.AddListener(Back);
            _playFeedback = MenuButtonFeedback.Attach(play);
            _backFeedback = MenuButtonFeedback.Attach(back);
            ShowChapter(LevelProgress.PreferredChapter(firstLevel) - 1);
            tiles[_selected].button.Select();
        }

        private void BuildChapterButtons()
        {
            var board = count.rectTransform.parent;
            var cardSprite = progressFill.GetComponent<Image>().sprite;
            count.gameObject.SetActive(false);
            progressFill.parent.gameObject.SetActive(false);
            board.Find("Progress")?.gameObject.SetActive(false);
            board.Find("Track")?.gameObject.SetActive(false);

            for (int i = 0; i < ChapterNames.Length; i++)
            {
                int chapter = i;
                string chapterTitle = $"Chapter {i + 1}";
                var card = new GameObject(chapterTitle, typeof(RectTransform), typeof(Image), typeof(Outline),
                    typeof(Button)) { layer = count.gameObject.layer };
                var rect = (RectTransform)card.transform;
                rect.SetParent(board, false);
                rect.anchoredPosition = new Vector2(244 + i * 416, -227);
                rect.sizeDelta = new Vector2(394, 76);

                var background = card.GetComponent<Image>();
                background.sprite = cardSprite;
                background.type = Image.Type.Sliced;
                background.pixelsPerUnitMultiplier = 0.38f;
                var button = card.GetComponent<Button>();
                button.targetGraphic = background;
                button.onClick.AddListener(() => ShowChapter(chapter, fromInput: true));
                var colors = button.colors;
                colors.highlightedColor = new Color(0.86f, 1f, 0.97f);
                colors.selectedColor = Color.white;
                button.colors = colors;
                var title = AddChapterLabel(rect, "Title", new Vector2(-62, 0),
                    new Vector2(230, 68), TextAlignmentOptions.MidlineLeft);
                title.text = $"<size=21>{chapterTitle}</size>\n{ChapterNames[i]}";
                var progress = AddChapterLabel(rect, "Completion", new Vector2(118, 0),
                    new Vector2(128, 64), TextAlignmentOptions.MidlineRight);
                string status = i == 1 && !_chapterTwoUnlocked ? "Locked" : "Complete";
                int completed = 0;
                for (int slot = 0; slot < tiles.Length; slot++)
                {
                    if (LevelProgress.IsComplete(_levels[i * tiles.Length + slot]))
                        completed++;
                }
                progress.text = $"{completed}/{tiles.Length}\n<size=18>{status}</size>";
                _chapterTabs[i] = new ChapterTab
                {
                    button = button,
                    title = title,
                    progress = progress,
                    outline = card.GetComponent<Outline>()
                };
            }

            for (int i = 0; i < _chapterTabs.Length; i++)
            {
                _chapterTabs[i].button.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = back,
                    selectOnLeft = i == 0 ? null : _chapterTabs[i - 1].button,
                    selectOnRight = i == _chapterTabs.Length - 1 ? null : _chapterTabs[i + 1].button
                };
            }

            var backNavigation = back.navigation;
            backNavigation.selectOnDown = _chapterTabs[0].button;
            back.navigation = backNavigation;
            int columns = tiles.Length / 2;
            for (int i = 0; i < columns; i++)
            {
                var button = tiles[i].button;
                var navigation = button.navigation;
                navigation.selectOnUp = _chapterTabs[i * _chapterTabs.Length / columns].button;
                button.navigation = navigation;
            }
        }

        private TMP_Text AddChapterLabel(RectTransform parent, string labelName, Vector2 position, Vector2 size,
            TextAlignmentOptions alignment)
        {
            var label = new GameObject(labelName, typeof(RectTransform), typeof(TextMeshProUGUI))
            {
                layer = parent.gameObject.layer
            }.GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(parent, false);
            label.rectTransform.anchoredPosition = position;
            label.rectTransform.sizeDelta = size;
            label.font = count.font;
            label.fontSize = 28;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        private void ShowChapter(int chapter, bool fromInput = false)
        {
            if (chapter == 1 && !_chapterTwoUnlocked)
            {
                if (fromInput) LabAudio.Play(LabCue.Locked);
                hint.text = "Complete Chapter 1 to unlock Missing Formulas.";
                return;
            }

            if (fromInput) LabAudio.Play(LabCue.Select);
            if (_padlock)
            {
                _padlock.localRotation = Quaternion.identity;
                _padlock = null;
            }

            _chapter = chapter;
            _next = -1;
            for (int slot = 0; slot < tiles.Length; slot++)
            {
                int index = ChapterStart + slot;
                var level = _levels[index];
                bool done = LevelProgress.IsComplete(level);
                bool unlocked = LevelProgress.IsUnlocked(firstLevel, level);
                if (_next < 0 && unlocked && !done)
                    _next = index;

                tiles[slot].number.text = (index + 1).ToString();
                tiles[slot].number.fontSize = index + 1 >= 10 ? 86 : 100;
                tiles[slot].SetState(done, unlocked, slot >= tiles.Length / 2);
            }

            Choose(_next < 0 ? 0 : _next - ChapterStart);
            UpdateChapterAppearance();
        }

        private void UpdateChapterAppearance()
        {
            for (int i = 0; i < _chapterTabs.Length; i++)
            {
                var tab = _chapterTabs[i];
                bool active = i == _chapter;
                bool focused = tab.button.gameObject == _focused;
                bool locked = i == 1 && !_chapterTwoUnlocked;
                tab.button.targetGraphic.color = active ? Mint : new Color32(14, 64, 73, 255);
                tab.outline.effectColor = focused ? Cream : locked
                    ? new Color32(108, 148, 149, 255) : Mint;
                tab.outline.effectDistance = Vector2.one * (focused ? 4f : 2f);
                tab.title.color = active ? Ink : Cream;
                tab.progress.color = active ? Ink : Cream;
            }
        }

        private void Choose(int slot, bool fromInput = false)
        {
            int index = ChapterStart + slot;
            var level = _levels[index];
            if (!LevelProgress.IsUnlocked(firstLevel, level))
            {
                if (fromInput) LabAudio.Play(LabCue.Locked);
                hint.text = $"Finish Level {index} to unlock Level {index + 1}.";
                if (_padlock) _padlock.localRotation = Quaternion.identity;
                _padlock = tiles[slot].badge.rectTransform;
                _lockedAt = Time.unscaledTime;
                return;
            }

            if (fromInput) LabAudio.Play(LabCue.Select);
            _selected = slot;
            foreach (var tab in _chapterTabs)
            {
                var navigation = tab.button.navigation;
                navigation.selectOnDown = tiles[slot].button;
                tab.button.navigation = navigation;
            }

            experiment.text = level.IsChallenge
                ? (level.MissingProduct ? "Find the missing product" : "Find the missing reactant")
                : BenchRecipe.Title(level);
            playLabel.text = (LevelProgress.IsComplete(level) ? "Replay" : "Play") + $" Level {index + 1}";
            hint.text = ChapterHint();
            preview.Show(level);
        }

        private string ChapterHint()
        {
            if (_next < 0)
                return _chapter == 0 ? "Chapter 1 complete! Pick Chapter 2 to continue."
                    : "Chapter 2 complete! Pick an experiment to replay.";

            int nextNumber = _next + 1;
            if (_next == ChapterStart + tiles.Length - 1)
                return _chapter == 0 ? $"Finish Level {nextNumber} to unlock Chapter 2."
                    : $"Finish Level {nextNumber} to complete the lab.";

            return $"Finish Level {nextNumber} to unlock Level {nextNumber + 1}.";
        }

        private void Play()
        {
            if (SceneFadeManager.IsTransitioning || !LevelProgress.Select(firstLevel, _levels[ChapterStart + _selected]))
                return;
            LabAudio.Play(LabCue.Click);
            SceneFadeManager.LoadScene("Laboratory - new models");
        }

        private void Back()
        {
            if (SceneFadeManager.IsTransitioning) return;
            LabAudio.Play(LabCue.Back);
            SceneFadeManager.LoadScene("MainMenu");
        }

        private void LateUpdate()
        {
            if (_padlock)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - _lockedAt) / 0.35f);
                float angle = 18f * (1 - t) * Mathf.Sin(4 * Mathf.PI * t);
                _padlock.localRotation = Quaternion.Euler(0, 0, angle);
                if (t >= 1) _padlock = null;
            }

            var events = EventSystem.current;
            if (!events) return;
            var current = events.currentSelectedGameObject;
            var grid = tiles[_selected].button.gameObject;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                Back();
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
            {
                bool reverse = keyboard.shiftKey.isPressed;
                var chapterOne = _chapterTabs[0].button.gameObject;
                var chapterTwo = _chapterTabs[1].button.gameObject;
                current = current == back.gameObject ? (reverse ? play.gameObject : chapterOne)
                    : current == chapterOne ? (reverse ? back.gameObject : chapterTwo)
                    : current == chapterTwo ? (reverse ? chapterOne : grid)
                    : current == play.gameObject ? (reverse ? grid : back.gameObject)
                    : (reverse ? chapterTwo : play.gameObject);
                events.SetSelectedGameObject(current);
            }
            else if (!current)
            {
                events.SetSelectedGameObject(grid);
                current = grid;
            }

            if (current == _focused) return;
            _focused = current;
            UpdateChapterAppearance();
            _playFeedback.ShowFocus(current == play.gameObject);
            _backFeedback.ShowFocus(current == back.gameObject);
            foreach (var tile in tiles)
                tile.focus.SetActive(current == tile.button.gameObject);
        }
    }
}
