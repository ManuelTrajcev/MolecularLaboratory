using MolecularLab.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static MolecularLab.UI.BenchHud;

namespace MolecularLab.UI
{
    // Uses the same 1672 x 941 reference frame as the workbench and its product camera.
    internal sealed class CompletionPanel
    {
        private static readonly Color Cream = new Color32(255, 244, 219, 255);
        private static readonly Color Mint = new Color32(137, 255, 215, 255);
        private static readonly Color Ink = new Color32(3, 25, 54, 255);

        private readonly BenchHud _hud;
        private readonly RectTransform _root, _board, _cup, _equation, _underline, _check, _fill, _unlock;
        private readonly RawImage _level, _lab;
        private readonly TextMeshProUGUI _number, _numberShadow, _message, _count, _nextTitle, _action;
        private readonly CanvasGroup _content;
        private float _startedAt, _from, _to;
        private bool _animating;

        internal Button Next { get; }
        internal Button Replay { get; }
        internal Button Levels { get; }
        internal bool Visible => _root.gameObject.activeSelf;
        internal bool ReturnToLevels { get; private set; }

        internal CompletionPanel(BenchHud hud, Texture2D atlas, Texture2D menu, Material artMaterial, Sprite round)
        {
            _hud = hud;
            _root = Box(hud.Surface, "Level completion", 0, 0, 1672, 941);
            _board = Box(_root, "Results board", -836, -470.5f, 0, 0);
            _content = _board.gameObject.AddComponent<CanvasGroup>();

            RawImage Art(string name, Rect region, float x, float y, float width, float height)
            {
                var image = Box(_board, name, x, y, width, height).gameObject.AddComponent<RawImage>();
                image.texture = atlas;
                image.material = artMaterial;
                image.uvRect = UV(region);
                image.raycastTarget = false;
                return image;
            }

            _cup = Art("Trophy", new Rect(14, 3, 438, 407), 170, 132, 254, 241).rectTransform;
            _level = Art("ResultLevel", new Rect(460, 65, 565, 268), 447, 82, 318, 141);
            _lab = Art("ResultLab", new Rect(1060, 65, 455, 270), 489, 76, 249, 131);
            _numberShadow = hud.Label(_board, "Number shadow", 655, 83, 163, 154, 123, new Color32(0, 9, 41, 255));
            _number = hud.Label(_board, "ResultNumber", 654, 69, 163, 154, 123, Cream);
            foreach (var digit in new[] { _number, _numberShadow })
            {
                digit.fontStyle |= FontStyles.Italic;
                digit.rectTransform.localEulerAngles = new Vector3(0, 0, 5);
            }
            Art("Complete!", new Rect(30, 418, 932, 316), 523, 194, 561, 170);
            _message = hud.Label(_board, "ResultMessage", 415, 333, 683, 122, 52, Cream);
            _message.lineSpacing = -7;
            _equation = Box(_board, "Result equation", 411, 436, 0, 0);
            _underline = hud.Art(_equation, "Product highlight", new Rect(705,815,417,85), 0, 46, 170, 17).rectTransform;

            _check = Art("Checkmark", new Rect(974, 456, 238, 244), 92, 532, 70, 71).rectTransform;
            _count = hud.Label(_board, "ResultCount", 284, 531, 314, 64, 38, Cream);
            void Pill(RectTransform rect, Color color, float pixelsPerUnit)
            {
                var image = rect.gameObject.AddComponent<Image>();
                image.sprite = round;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = pixelsPerUnit;
                image.color = color;
                image.raycastTarget = false;
            }
            Pill(Box(_board, "Progress", 600, 533, 307, 57), Mint, .2f);
            Pill(Box(_board, "Track", 600, 533, 293, 43), new Color32(0, 56, 60, 255), .27f);
            var rail = Box(_board, "Progress range", 600, 533, 285, 36);
            _fill = Box(rail, "Completed", 0, 0, 0, 0);
            _fill.anchorMin = Vector2.zero;
            _fill.anchorMax = Vector2.up;
            Pill(_fill, new Color32(38, 255, 187, 255), .34f);
            _unlock = Art("New unlock", new Rect(1240, 405, 266, 296), 148, 605, 74, 79).rectTransform;
            _nextTitle = hud.Label(_board, "Next experiment", 452, 607, 483, 65, 39, Mint);
            _nextTitle.fontStyle |= FontStyles.Italic;

            var gold = Art("BenchNext", new Rect(103, 89, 1328, 310), 408, 714, 648, 132);
            gold.texture = menu;
            gold.material = null;
            Next = ButtonFor(gold);
            _action = hud.Label(gold.transform, "Label", 58, -6, 423, 90, 65, Ink);
            Replay = ButtonFor(Art("BenchReplay", new Rect(26, 768, 726, 240), 243, 839, 309, 103));
            hud.Label(Replay.transform, "Label", 36, -2, 175, 64, 43, Cream).text = "Replay";
            Levels = ButtonFor(Art("BenchLevels", new Rect(782, 768, 728, 240), 566, 839, 309, 103));
            hud.Label(Levels.transform, "Label", 36, -2, 175, 64, 43, Cream).text = "Levels";
            Hide();
        }

        private static Button ButtonFor(RawImage image)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        internal void Hide() => _root.gameObject.SetActive(false);

        internal void Show(LevelManager manager, bool firstSuccess, bool reduceMotion)
        {
            var level = manager.CurrentLevel;
            var first = manager.FirstLevel;
            var levels = LevelProgress.GetLevels(first);
            var next = level.NextLevel;
            int completed = 0, chapterCompleted = 0, chapterTotal = 0, number = 0;
            for (int i = 0; i < levels.Count; i++)
            {
                var current = levels[i];
                bool complete = LevelProgress.IsComplete(current);
                if (current == level) number = i + 1;
                if (complete) completed++;
                if (current.IsChallenge == level.IsChallenge)
                {
                    chapterTotal++;
                    if (complete) chapterCompleted++;
                }
            }

            _root.gameObject.SetActive(true);
            _hud.ShowCompletion(level, _equation, _underline);
            bool finished = LevelProgress.IsChapterTwoUnlocked(first) && completed == levels.Count
                && (firstSuccess || !next);
            ReturnToLevels = finished || !LevelProgress.IsUnlocked(first, next);
            bool startsChapterTwo = !ReturnToLevels && !level.IsChallenge && next.IsChallenge;
            // At the end the gold action already opens Levels, so keep a single centered Replay.
            Levels.gameObject.SetActive(!ReturnToLevels);
            ((RectTransform)Replay.transform).anchoredPosition = new Vector2(ReturnToLevels ? 409 : 243, -839);
            _lab.gameObject.SetActive(finished);
            _level.gameObject.SetActive(!finished);
            _number.gameObject.SetActive(!finished);
            _numberShadow.gameObject.SetActive(!finished);
            _number.text = _numberShadow.text = number.ToString();
            string summary = BenchRecipe.Summary(level);
            _message.text = summary.Replace("\n", "\n<color=#46FFD2><i>") + "</i></color>";
            _count.text = $"{chapterCompleted} of {chapterTotal} complete";
            _action.text = startsChapterTwo ? "Start Chapter 2" :
                ReturnToLevels ? "Choose a level" : $"Play Level {number + 1}";
            bool unlocked = !ReturnToLevels && firstSuccess && !LevelProgress.IsComplete(next);
            _unlock.gameObject.SetActive(unlocked);
            if (finished)
                _nextTitle.text = "You finished every experiment!";
            else if (startsChapterTwo)
                _nextTitle.text = unlocked ? "Chapter 2 unlocked!" : "Up next: Missing Formulas";
            else if (ReturnToLevels)
                _nextTitle.text = "Choose another experiment!";
            else
                _nextTitle.text = (unlocked ? "Unlocked: " : "Up next: ") +
                    (next.IsChallenge ? $"Challenge Level {number + 1}" : BenchRecipe.Title(next));
            if (unlocked)
            {
                float textWidth = Mathf.Min(505, _nextTitle.preferredWidth);
                _unlock.anchoredPosition = new Vector2(400 - (textWidth + 22) / 2, -605);
            }
            _nextTitle.rectTransform.anchoredPosition = new Vector2(unlocked ? 447 : 409, -607);
            _nextTitle.rectTransform.sizeDelta = new Vector2(unlocked ? 505 : 660, 65);

            _from = Mathf.Max(0, chapterCompleted - (firstSuccess ? 1 : 0)) / (float)chapterTotal;
            _to = chapterCompleted / (float)chapterTotal;
            _startedAt = Time.unscaledTime;
            _animating = true;
            Animate(reduceMotion ? 2f : 0f);
        }

        internal void Tick()
        {
            if (_animating) Animate(Time.unscaledTime - _startedAt);
        }

        private static float Pop(float t)
        {
            float remaining = 1 - Mathf.Clamp01(t);
            return 1 + remaining * remaining * (1.65f - 2.65f * remaining);
        }

        private void Animate(float elapsed)
        {
            float entrance = Mathf.SmoothStep(0, 1, elapsed / .34f);
            _content.alpha = entrance;
            _board.anchoredPosition = new Vector2(-836 - 70 * (1 - entrance), 470.5f);
            _cup.localScale = Vector3.one * Pop((elapsed - .08f) / .48f);
            _cup.localRotation = Quaternion.Euler(0, 0, 18 * (1 - _cup.localScale.x));
            _underline.localScale = new Vector3(Mathf.SmoothStep(0, 1, (elapsed - .23f) / .32f), 1, 1);
            _check.localScale = Vector3.one * Pop((elapsed - .42f) / .35f);
            _fill.anchorMax = new Vector2(Mathf.SmoothStep(_from, _to, (elapsed - .43f) / .52f), 1);
            _unlock.localScale = Vector3.one * Pop((elapsed - .68f) / .4f);
            _animating = elapsed < 1.1f;
        }
    }
}
