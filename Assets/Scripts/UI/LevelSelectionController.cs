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

        private IReadOnlyList<LevelSO> _levels;
        private MenuButtonFeedback _playFeedback;
        private MenuButtonFeedback _backFeedback;
        private int _selected;
        private int _next;
        private float _progress;
        private float _openedAt;
        private RectTransform _padlock;
        private float _lockedAt;
        private GameObject _focused;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _levels = LevelProgress.GetLevels(firstLevel);
            if (_levels.Count != tiles.Length || tiles.Length == 0)
            {
                Debug.LogError("The level chain and the level selection tiles must match.", this);
                enabled = false;
                return;
            }

            int completed = 0;
            _next = -1;
            for (int i = 0; i < tiles.Length; i++)
            {
                int index = i;
                bool done = LevelProgress.IsComplete(_levels[i]);
                if (done) completed++;
                else if (_next < 0) _next = i;

                tiles[i].SetState(done, LevelProgress.IsUnlocked(firstLevel, _levels[i]), i >= tiles.Length / 2);
                tiles[i].button.onClick.AddListener(() => Choose(index));
                MenuButtonFeedback.Attach(tiles[i].button);
            }

            count.text = $"{completed} of {tiles.Length} complete";
            _openedAt = Time.unscaledTime;
            _progress = completed / (float)tiles.Length;
            progressFill.gameObject.SetActive(completed > 0);
            play.onClick.AddListener(Play);
            back.onClick.AddListener(Back);
            _playFeedback = MenuButtonFeedback.Attach(play);
            _backFeedback = MenuButtonFeedback.Attach(back);
            Choose(Mathf.Max(_next, 0));
            tiles[_selected].button.Select();
        }

        private void Choose(int index)
        {
            if (!LevelProgress.IsUnlocked(firstLevel, _levels[index]))
            {
                // Explain the padlock while keeping the previous experiment ready to play.
                hint.text = $"Finish Level {index} to unlock Level {index + 1}.";
                if (_padlock) _padlock.localRotation = Quaternion.identity;
                _padlock = tiles[index].badge.rectTransform;
                _lockedAt = Time.unscaledTime;
                return;
            }

            _selected = index;
            var level = _levels[index];
            experiment.text = BenchRecipe.Title(level);
            playLabel.text = (LevelProgress.IsComplete(level) ? "Replay" : "Play") + $" Level {index + 1}";
            hint.text = _next < 0 ? "You finished every experiment! Pick one to replay."
                : _next == tiles.Length - 1 ? "Finish the last level to complete the lab!"
                : $"Finish Level {_next + 1} to unlock Level {_next + 2}.";
            preview.Show(level);
        }

        private void Play()
        {
            if (SceneFadeManager.IsTransitioning || !LevelProgress.Select(firstLevel, _levels[_selected]))
                return;
            SceneFadeManager.LoadScene("Laboratory - new models");
        }

        private void Back()
        {
            if (!SceneFadeManager.IsTransitioning)
                SceneFadeManager.LoadScene("MainMenu");
        }

        private void LateUpdate()
        {
            if (progressFill.anchorMax.x < _progress)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - _openedAt) / 0.7f);
                progressFill.anchorMax = new Vector2(_progress * (1 - Mathf.Pow(1 - t, 3)), 1);
            }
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
                current = current == play.gameObject ? (reverse ? grid : back.gameObject)
                    : current == back.gameObject ? (reverse ? play.gameObject : grid)
                    : (reverse ? back.gameObject : play.gameObject);
                events.SetSelectedGameObject(current);
            }
            else if (!current)
            {
                events.SetSelectedGameObject(grid);
                current = grid;
            }

            if (current == _focused) return;
            _focused = current;
            _playFeedback.ShowFocus(current == play.gameObject);
            _backFeedback.ShowFocus(current == back.gameObject);
            foreach (var tile in tiles)
                tile.focus.SetActive(current == tile.button.gameObject);
        }
    }
}
