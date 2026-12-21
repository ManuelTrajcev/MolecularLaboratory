using System.Collections;
using System.Collections.Generic;
using MolecularLab.Chemistry;
using MolecularLab.Interaction;
using MolecularLab.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolecularLab.Managers
{
    /// <summary>
    /// Orchestrates the two-stage level loop:
    ///   Stage 1: track which intermediate molecules have been built (via MoleculeIdentifier).
    ///   Stage 2: once Stage 1 targets are met, arm the ReactionChamber with the level's recipe.
    ///   On recipe react → advance to nextLevel.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [SerializeField] private LevelSO startingLevel;
        [SerializeField] private LevelObjectiveUI ui;
        [SerializeField] private ReactionChamber chamber;
        [SerializeField] private SmallMoleculeChamber smallChamber;
        [SerializeField] private MoleculeIdentifier identifier;
        [SerializeField] private float completionDelay = 0.25f;
        [SerializeField] private bool debugLog = false;

        [Header("Guidance")]
        [SerializeField] private string moleculeReadyMessage = "Pick up the molecule and move it to the reaction chamber";
        [SerializeField] private string atomReadyMessage = "Pick up the atom and move it to the small chamber";
        [SerializeField] private Color guidancePromptColor = new Color(1f, 0.94f, 0.58f, 0.92f);
        [SerializeField, Min(1f)] private float guidancePromptFontSize = 38f;
        [SerializeField, Min(1f)] private float atomPickHintPromptFontSize = 48f;
        [SerializeField, Min(1f)] private float atomPickHintDelay = 5f;
        [SerializeField] private string atomPickHintMessageFormat = "Pick {0} atom";
        [SerializeField] private string startHintMessage = "Look at table on your right to see the equation";
        [SerializeField] private Color startHintPromptColor = new Color(0.58f, 0.82f, 1f, 0.92f);
        [SerializeField, Min(1f)] private float startHintDuration = 30f;
        [SerializeField] private string wrongAtomHintMessage = "Wrong Atom";
        [SerializeField] private Color wrongAtomHintPromptColor = new Color(0.9f, 0.08f, 0.06f, 0.96f);
        [SerializeField] private Color wrongAtomHintTextColor = Color.white;
        [SerializeField, Min(0.1f)] private float wrongAtomHintDuration = 2.2f;
        [SerializeField] private Color guidanceArrowColor = new Color(1f, 0.85f, 0.05f, 1f);
        [SerializeField, Min(0.05f)] private float guidanceArrowTopHeight = 0.45f;
        [SerializeField, Min(0.05f)] private float guidanceArrowMaxLength = 0.7f;
        [SerializeField, Min(0f)] private float infoButtonPadding = 18f;
        [SerializeField] private Color infoButtonColor = new Color(0.58f, 0.82f, 1f, 0.5f);
        [SerializeField] private Color infoPromptBackgroundColor = new Color(0.18f, 0.18f, 0.18f, 0.58f);
        [SerializeField] private Color infoPanelColor = new Color(0.06f, 0.08f, 0.12f, 0.94f);
        [SerializeField] private Color infoTextColor = Color.white;

        private LevelSO _current;
        private readonly Dictionary<CompoundSO, int> _built = new Dictionary<CompoundSO, int>();
        private bool _stage1Complete;
        private bool _levelCompleted;
        private bool _benchActive;
        private Coroutine _completionRoutine;
        private Coroutine _startHintRoutine;
        private Coroutine _wrongAtomHintRoutine;
        private bool _hasWrongAtomHintSnapshot;
        private GuidanceMode _wrongAtomHintPreviousMode;
        private MoleculeTag _wrongAtomHintPreviousTag;
        private Atom _wrongAtomHintPreviousAtom;
        private bool _wrongAtomHintPreviousMessageVisible;
        private bool _wrongAtomHintPreviousArrowVisible;
        private string _wrongAtomHintPreviousMessage;
        private float _wrongAtomHintPreviousFontSize;
        private Color _wrongAtomHintPreviousBackgroundColor;
        private Color _wrongAtomHintPreviousTextColor;
        private GuidanceMode _guidanceMode = GuidanceMode.None;
        private MoleculeTag _guidanceTag;
        private Atom _guidanceAtom;
        private GameObject _guidancePrompt;
        private GameObject _guidanceShortcut;
        private RectTransform _guidanceMessageRoot;
        private Image _guidancePromptImage;
        private TextMeshProUGUI _guidanceLabel;
        private RectTransform _guidanceInfoPanelRoot;
        private Button _guidanceCloseButton;
        private GameObject _guidanceArrow;
        private LineRenderer _guidanceArrowShaft;
        private Transform _guidanceArrowHead;
        private Material _guidanceArrowMaterial;
        private ElementSO _lastNeededHintElement;
        private float _lastCorrectAtomSelectionTime;

        public LevelSO CurrentLevel => _current;
        public IReadOnlyDictionary<CompoundSO, int> Built => _built;
        public bool Stage1Complete => _stage1Complete;
        public bool LevelCompleted => _levelCompleted;
        public bool FormulaPending { get; private set; }
        public event System.Action LevelChanged;
        public event System.Action<bool> ExperimentCompleted;
        public LevelSO FirstLevel => startingLevel;

        public bool BenchActive
        {
            get => _benchActive;
            set
            {
                if (_benchActive == value)
                    return;

                _benchActive = value;
                HideMoleculeGuidance();
                if (_guidanceInfoPanelRoot != null)
                    HideGuidanceInfoPanel();
                if (!value && _current != null)
                    EnsureGuidancePrompt();
                if (_guidancePrompt != null)
                    _guidancePrompt.SetActive(!value);
                if (ui != null && _current != null)
                    ui.SetLevel(value ? null : _current, _built, _stage1Complete);
            }
        }

        public Button GuidanceCloseButton => _guidanceCloseButton != null && _guidanceCloseButton.isActiveAndEnabled
            ? _guidanceCloseButton
            : null;

        private enum GuidanceMode
        {
            None,
            StartHint,
            TransientMessage,
            AtomPickHint,
            AtomToSmallChamber,
            MoleculeToBigChamber,
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void Start()
        {
            if (identifier == null) identifier = MoleculeIdentifier.Instance ?? FindFirstObjectByType<MoleculeIdentifier>();
            if (chamber == null) chamber = FindFirstObjectByType<ReactionChamber>();
            if (smallChamber == null) smallChamber = FindFirstObjectByType<SmallMoleculeChamber>();
            if (ui == null) ui = FindFirstObjectByType<LevelObjectiveUI>();

            if (chamber != null)
            {
                chamber.RecipeReacted += OnRecipeReacted;
                chamber.ContentsChanged += OnChamberContentsChanged;
                chamber.MoleculeRejected += OnMoleculeRejected;
            }
            if (identifier != null)
                identifier.MoleculeFormed += OnMoleculeFormed;
            if (smallChamber != null)
            {
                smallChamber.MoleculeBuilt += OnSmallChamberMoleculeBuilt;
                smallChamber.AtomRejected += OnSmallChamberAtomRejected;
            }
            if (ui != null)
                ui.SetResetAction(ResetCurrentLevel);

            var initialLevel = LevelProgress.ConsumeSelection(startingLevel);
            if (initialLevel != null)
                SetLevel(initialLevel);
            ShowStartHint();
        }

        private void OnDestroy()
        {
            if (chamber != null)
            {
                chamber.RecipeReacted -= OnRecipeReacted;
                chamber.ContentsChanged -= OnChamberContentsChanged;
                chamber.MoleculeRejected -= OnMoleculeRejected;
            }
            if (identifier != null)
                identifier.MoleculeFormed -= OnMoleculeFormed;
            if (smallChamber != null)
            {
                smallChamber.MoleculeBuilt -= OnSmallChamberMoleculeBuilt;
                smallChamber.AtomRejected -= OnSmallChamberAtomRejected;
            }
            if (_guidancePrompt != null)
                Destroy(_guidancePrompt);
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            if (BenchActive)
                return;

            if (Application.isFocused && Keyboard.current?.yKey.wasPressedThisFrame == true && !IsAnyAtomHeld())
                ToggleGuidanceInfoPanel();

            UpdateAtomPickHintTimer();
            UpdateGuidanceArrow();
        }

        public void SetLevel(LevelSO level)
        {
            if (level && level.IsChallenge && !LevelProgress.IsUnlocked(startingLevel, level))
                return;

            _current = level;
            LevelProgress.RememberChapter(level);
            FormulaPending = level && level.IsChallenge;
            _built.Clear();
            _stage1Complete = false;
            _levelCompleted = false;
            RestartAtomPickHintTimer();
            HideMoleculeGuidance();
            if (_completionRoutine != null)
            {
                StopCoroutine(_completionRoutine);
                _completionRoutine = null;
            }
            if (_startHintRoutine != null)
            {
                StopCoroutine(_startHintRoutine);
                _startHintRoutine = null;
            }
            if (_wrongAtomHintRoutine != null)
            {
                StopCoroutine(_wrongAtomHintRoutine);
                _wrongAtomHintRoutine = null;
            }
            _hasWrongAtomHintSnapshot = false;

            if (ui != null)
            {
                ui.SetResetAction(ResetCurrentLevel);
                ui.SetLevel(BenchActive ? null : level, _built, _stage1Complete);
            }
            if (chamber != null) chamber.SetRecipe(level != null ? level.Stage2 : null, armed: false);
            UpdateSmallChamberTarget();
            if (debugLog) Debug.Log($"[Level] Set: {level?.Title}");
            LevelChanged?.Invoke();
        }

        internal bool ConfirmFormula(CompoundSO choice)
        {
            if (!FormulaPending || choice != _current.MissingCompound)
                return false;
            FormulaPending = false;
            return true;
        }

        private void Refresh()
        {
            if (_levelCompleted)
                return;

            bool wasComplete = _stage1Complete;
            _stage1Complete = Stage1Met();

            if (_stage1Complete != wasComplete && chamber != null)
                chamber.SetArmed(_stage1Complete);

            if (ui != null && !BenchActive) ui.UpdateStage1(_built, _stage1Complete);
            UpdateSmallChamberTarget();
            if (debugLog) Debug.Log($"[Level] Stage1 complete={_stage1Complete}");
        }

        private void OnChamberContentsChanged(IReadOnlyDictionary<CompoundSO, int> contents)
        {
            if (_current == null || FormulaPending || _levelCompleted) return;

            HideMoleculeGuidance();

            _built.Clear();
            if (contents != null)
            {
                foreach (var kv in contents)
                {
                    var target = FindStage1Compound(kv.Key);
                    if (target == null)
                        continue;

                    _built.TryGetValue(target, out int current);
                    _built[target] = current + kv.Value;
                }
            }

            Refresh();
        }

        private bool Stage1Met()
        {
            var stage1 = _current.Stage1;
            for (int i = 0; i < stage1.Count; i++)
            {
                var s = stage1[i];
                if (s.compound == null) return false;
                _built.TryGetValue(s.compound, out var c);
                if (c < s.count) return false;
            }
            return true;
        }

        private void OnRecipeReacted(ReactionRecipeSO recipe)
        {
            if (_current == null || FormulaPending || _levelCompleted || recipe == null || _current.Stage2 != recipe)
                return;

            _levelCompleted = true;
            bool firstSuccess = !LevelProgress.IsComplete(_current);
            LevelProgress.RecordCompletion(_current);
            if (debugLog) Debug.Log($"[Level] Completed: {_current.Title}");
            if (ExperimentCompleted != null)
            {
                ExperimentCompleted(firstSuccess);
                return;
            }
            if (BenchActive)
                return;

            if (_completionRoutine != null)
                StopCoroutine(_completionRoutine);
            _completionRoutine = StartCoroutine(CompleteAndPromptNext());
        }

        private IEnumerator CompleteAndPromptNext()
        {
            yield return new WaitForSeconds(completionDelay);
            if (_current != null && _current.NextLevel != null)
            {
                if (ui != null) ui.ShowNextButton(AdvanceToNextLevel);
            }
            else
            {
                if (ui != null) ui.ShowAllLevelsCompleted(RetryAllLevels);
            }
            _completionRoutine = null;
        }

        public void AdvanceToNextLevel()
        {
            if (!_levelCompleted || _current == null ||
                !LevelProgress.IsUnlocked(startingLevel, _current.NextLevel)) return;
            ClearRuntimeChemistry();
            SetLevel(_current.NextLevel);
        }

        private void RetryAllLevels()
        {
            ClearRuntimeChemistry();
            SetLevel(startingLevel);
        }

        public void ResetCurrentLevel()
        {
            if (_current == null)
                return;

            ClearRuntimeChemistry();
            SetLevel(_current);
        }

        private void ClearRuntimeChemistry()
        {
            if (_completionRoutine != null)
            {
                StopCoroutine(_completionRoutine);
                _completionRoutine = null;
            }

            if (chamber != null)
                chamber.ClearAllContents();
            if (smallChamber != null)
                smallChamber.ClearAllContents();

            var bondObjects = FindObjectsByType<Bond>(FindObjectsSortMode.None);
            for (int i = 0; i < bondObjects.Length; i++)
            {
                if (bondObjects[i] != null)
                    Destroy(bondObjects[i].gameObject);
            }

            var atomRoots = new HashSet<GameObject>();
            var atoms = FindObjectsByType<Atom>(FindObjectsSortMode.None);
            for (int i = 0; i < atoms.Length; i++)
            {
                var atom = atoms[i];
                if (atom == null) continue;
                atomRoots.Add(atom.transform.root.gameObject);
            }

            foreach (var root in atomRoots)
            {
                if (root != null)
                {
                    root.SetActive(false);
                    Destroy(root);
                }
            }

            _built.Clear();
            _stage1Complete = false;
            _levelCompleted = false;
            RestartAtomPickHintTimer();
            if (_wrongAtomHintRoutine != null)
            {
                StopCoroutine(_wrongAtomHintRoutine);
                _wrongAtomHintRoutine = null;
            }
            _hasWrongAtomHintSnapshot = false;
            HideMoleculeGuidance();
        }

        private void OnMoleculeRejected(string message)
        {
            if (ui != null && !BenchActive)
                ui.ShowStatus(message, new Color(1f, 0.45f, 0.45f, 1f), 2.2f);
        }

        private void OnSmallChamberAtomRejected(string message, Atom atom)
        {
            if (BenchActive)
                return;

            ShowWrongAtomHint();
            if (ui != null)
                ui.ShowStatus(wrongAtomHintMessage, new Color(1f, 0.45f, 0.45f, 1f), wrongAtomHintDuration);
        }

        private void OnSmallChamberMoleculeBuilt(CompoundSO compound, MoleculeTag tag)
        {
            if (_current == null || _levelCompleted || compound == null || tag == null)
                return;

            UpdateSmallChamberTarget();

            if (IsStillNeededForCurrentLevel(compound))
                ShowMoleculeGuidance(tag);
        }

        public void OnAtomSpawned(Atom atom)
        {
            if (BenchActive || atom == null || atom.Element == null || smallChamber == null || _levelCompleted)
                return;

            if (smallChamber.IsElementNeeded(atom.Element))
            {
                RestartAtomPickHintTimer(atom.Element);
                ShowAtomGuidance(atom);
            }
        }

        private void OnMoleculeFormed(CompoundSO compound, MoleculeTag tag)
        {
            if (_current == null || _levelCompleted || compound == null || tag == null)
                return;

            if (!IsStillNeededForCurrentLevel(compound))
                return;

            if (chamber != null && tag.Owner != null && chamber.IsAtomStaged(tag.Owner))
                return;

            ShowMoleculeGuidance(tag);
        }

        private bool IsStillNeededForCurrentLevel(CompoundSO compound)
        {
            return RemainingStage1Count(compound) > 0;
        }

        internal int RemainingStage1Count(CompoundSO compound)
        {
            if (_current == null || compound == null)
                return 0;

            var stage1 = _current.Stage1;
            for (int i = 0; i < stage1.Count; i++)
            {
                var target = stage1[i];
                if (!AreEquivalent(target.compound, compound))
                    continue;

                _built.TryGetValue(target.compound, out int placed);
                return Mathf.Max(0, target.count - placed);
            }

            return 0;
        }

        internal CompoundSO FindStage1Compound(CompoundSO compound)
        {
            if (_current == null || compound == null)
                return null;

            var stage1 = _current.Stage1;
            for (int i = 0; i < stage1.Count; i++)
            {
                var target = stage1[i].compound;
                if (AreEquivalent(target, compound))
                    return target;
            }

            return null;
        }

        private void UpdateSmallChamberTarget()
        {
            if (smallChamber == null)
                return;

            ElementSO previousNeeded = smallChamber.GetNextNeededElement();
            smallChamber.SetCurrentLevel(_current, GetSmallChamberTargetProgress());
            ElementSO currentNeeded = smallChamber.GetNextNeededElement();
            if (previousNeeded != currentNeeded)
                RestartAtomPickHintTimer(currentNeeded);
        }

        private IReadOnlyDictionary<CompoundSO, int> GetSmallChamberTargetProgress()
        {
            var progress = new Dictionary<CompoundSO, int>();

            foreach (var kv in _built)
                progress[kv.Key] = kv.Value;

            if (BenchActive || identifier == null)
                return progress;

            var activeTags = identifier.ActiveTags;
            for (int i = 0; i < activeTags.Count; i++)
            {
                var tag = activeTags[i];
                if (tag == null || tag.Owner == null || !tag.Owner.gameObject.activeInHierarchy || tag.Compound == null)
                    continue;

                if (chamber != null && chamber.IsAtomStaged(tag.Owner))
                    continue;

                var target = FindStage1Compound(tag.Compound);
                if (target == null)
                    continue;

                progress.TryGetValue(target, out int count);
                progress[target] = count + 1;
            }

            return progress;
        }

        private static bool AreEquivalent(CompoundSO a, CompoundSO b)
        {
            if (a == null || b == null)
                return false;

            if (ReferenceEquals(a, b))
                return true;

            return !string.IsNullOrWhiteSpace(a.Formula)
                && string.Equals(a.Formula, b.Formula, System.StringComparison.OrdinalIgnoreCase);
        }

        private void ShowMoleculeGuidance(MoleculeTag tag)
        {
            if (BenchActive)
                return;

            _guidanceMode = GuidanceMode.MoleculeToBigChamber;
            _guidanceTag = tag;
            _guidanceAtom = null;
            EnsureGuidancePrompt();
            EnsureGuidanceArrow();
            SetGuidancePrompt(moleculeReadyMessage, guidancePromptColor, guidancePromptFontSize);

            if (_guidanceMessageRoot != null)
                _guidanceMessageRoot.gameObject.SetActive(true);

            if (_guidanceArrow != null)
                _guidanceArrow.SetActive(true);
        }

        private void ShowAtomGuidance(Atom atom)
        {
            _guidanceMode = GuidanceMode.AtomToSmallChamber;
            _guidanceAtom = atom;
            _guidanceTag = null;
            EnsureGuidancePrompt();
            EnsureGuidanceArrow();
            SetGuidancePrompt(atomReadyMessage, guidancePromptColor, guidancePromptFontSize);

            if (_guidanceMessageRoot != null)
                _guidanceMessageRoot.gameObject.SetActive(true);

            if (_guidanceArrow != null)
                _guidanceArrow.SetActive(true);
        }

        private void HideMoleculeGuidance()
        {
            _guidanceMode = GuidanceMode.None;
            _guidanceTag = null;
            _guidanceAtom = null;

            if (_guidanceMessageRoot != null)
                _guidanceMessageRoot.gameObject.SetActive(false);

            if (_guidanceArrow != null)
                _guidanceArrow.SetActive(false);
        }

        private void EnsureGuidancePrompt()
        {
            if (_guidancePrompt != null)
                return;

            _guidancePrompt = new GameObject("LaboratoryGuidance", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = _guidancePrompt.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 250;

            var scaler = _guidancePrompt.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var root = _guidancePrompt.GetComponent<RectTransform>();
            var message = new GameObject("Message", typeof(RectTransform), typeof(Image));
            _guidanceMessageRoot = message.GetComponent<RectTransform>();
            PlaceGuidanceRect(_guidanceMessageRoot, root, new Vector2(0.5f, 1f),
                new Vector2(0f, -60f), new Vector2(760f, 84f));

            _guidancePromptImage = message.GetComponent<Image>();
            _guidancePromptImage.color = guidancePromptColor;
            _guidancePromptImage.raycastTarget = false;
            _guidanceLabel = SpawnGuidanceText("Label", string.Empty, _guidanceMessageRoot, Vector2.zero,
                new Vector2(704f, 68f), guidancePromptFontSize, Color.black, TextAlignmentOptions.Center);
            _guidanceLabel.enableAutoSizing = true;
            _guidanceLabel.fontSizeMin = 20f;
            message.SetActive(false);

            _guidanceShortcut = new GameObject("HelpShortcut", typeof(RectTransform), typeof(Image));
            var shortcutRoot = _guidanceShortcut.GetComponent<RectTransform>();
            var shortcutSize = new Vector2(200f, 40f);
            PlaceGuidanceRect(shortcutRoot, root, new Vector2(0.5f, 0f),
                new Vector2(0f, infoButtonPadding + shortcutSize.y * 0.5f), shortcutSize);
            var shortcutImage = _guidanceShortcut.GetComponent<Image>();
            shortcutImage.color = infoPromptBackgroundColor;
            shortcutImage.raycastTarget = false;
            SpawnGuidanceText("Label", "Press Y for help", shortcutRoot, Vector2.zero, shortcutSize,
                20f, infoTextColor, TextAlignmentOptions.Center);
        }

        private static void PlaceGuidanceRect(RectTransform rect, RectTransform parent, Vector2 anchor,
                                               Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private void SetGuidancePrompt(string message, Color backgroundColor, float fontSize)
        {
            SetGuidancePrompt(message, backgroundColor, fontSize, Color.black);
        }

        private void SetGuidancePrompt(string message, Color backgroundColor, float fontSize, Color textColor)
        {
            if (_guidanceLabel != null)
            {
                _guidanceLabel.text = message;
                _guidanceLabel.fontSize = fontSize;
                _guidanceLabel.fontSizeMin = Mathf.Min(20f, fontSize);
                _guidanceLabel.fontSizeMax = fontSize;
                _guidanceLabel.color = textColor;
            }

            if (_guidancePromptImage != null)
                _guidancePromptImage.color = backgroundColor;

            if (_guidanceMessageRoot != null)
                _guidanceMessageRoot.gameObject.SetActive(true);
        }

        private static TextMeshProUGUI SpawnGuidanceText(string objectName, string text, RectTransform parent,
                                                         Vector2 position, Vector2 size, float fontSize,
                                                         Color color, TextAlignmentOptions alignment)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
            var tmp = go.GetComponent<TextMeshProUGUI>();
            PlaceGuidanceRect(tmp.rectTransform, parent, new Vector2(0.5f, 0.5f), position, size);
            tmp.text = text;
            tmp.color = color;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private void ShowGuidanceInfoPanel()
        {
            EnsureGuidancePrompt();
            if (_guidanceInfoPanelRoot == null)
                BuildGuidanceInfoPanel();

            _guidanceInfoPanelRoot.gameObject.SetActive(true);
            _guidanceShortcut.SetActive(false);
        }

        private void BuildGuidanceInfoPanel()
        {
            var overlay = new GameObject("HelpOverlay", typeof(RectTransform), typeof(Image));
            _guidanceInfoPanelRoot = overlay.GetComponent<RectTransform>();
            _guidanceInfoPanelRoot.SetParent(_guidancePrompt.transform, false);
            _guidanceInfoPanelRoot.anchorMin = Vector2.zero;
            _guidanceInfoPanelRoot.anchorMax = Vector2.one;
            _guidanceInfoPanelRoot.offsetMin = Vector2.zero;
            _guidanceInfoPanelRoot.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.68f);

            var panel = new GameObject("HelpPanel", typeof(RectTransform), typeof(Image));
            var panelRoot = panel.GetComponent<RectTransform>();
            var center = new Vector2(0.5f, 0.5f);
            PlaceGuidanceRect(panelRoot, _guidanceInfoPanelRoot, center, Vector2.zero, new Vector2(1120f, 592f));
            panel.GetComponent<Image>().color = infoPanelColor;

            var title = SpawnGuidanceText("Title", "Instructions", panelRoot, new Vector2(0f, 244f),
                new Vector2(1040f, 48f), 38f, infoTextColor, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;

            SpawnGuidanceText("Welcome", LaboratoryInstructionContent.WelcomeText, panelRoot,
                new Vector2(0f, 200f), new Vector2(1040f, 32f), 22f, infoTextColor, TextAlignmentOptions.Center);

            var columnSize = new Vector2(486f, 366f);
            var gameplay = SpawnGuidanceText("Gameplay", LaboratoryInstructionContent.GameplayText, panelRoot,
                new Vector2(-264f, -8f), columnSize, 22f, infoTextColor, TextAlignmentOptions.TopLeft);
            var controls = SpawnGuidanceText("Controls", LaboratoryInstructionContent.GetActiveControlsText(), panelRoot,
                new Vector2(264f, -8f), columnSize, 22f, infoTextColor, TextAlignmentOptions.TopLeft);
            gameplay.enableAutoSizing = controls.enableAutoSizing = true;
            gameplay.fontSizeMin = controls.fontSizeMin = 16f;
            gameplay.fontSizeMax = controls.fontSizeMax = 22f;

            var close = new GameObject("CloseHelp", typeof(RectTransform), typeof(Image), typeof(Button));
            var closeRoot = close.GetComponent<RectTransform>();
            var closeSize = new Vector2(152f, 44f);
            PlaceGuidanceRect(closeRoot, panelRoot, center, new Vector2(0f, -246f), closeSize);
            var closeImage = close.GetComponent<Image>();
            closeImage.color = infoButtonColor;
            _guidanceCloseButton = close.GetComponent<Button>();
            _guidanceCloseButton.targetGraphic = closeImage;
            _guidanceCloseButton.onClick.AddListener(HideGuidanceInfoPanel);
            var label = SpawnGuidanceText("Label", "Close (Y)", closeRoot, Vector2.zero,
                closeSize, 22f, Color.black, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
        }

        private void ToggleGuidanceInfoPanel()
        {
            if (GuidanceCloseButton != null)
                HideGuidanceInfoPanel();
            else
                ShowGuidanceInfoPanel();
        }

        private void HideGuidanceInfoPanel()
        {
            _guidanceInfoPanelRoot.gameObject.SetActive(false);
            _guidanceShortcut.SetActive(true);
        }

        private void EnsureGuidanceArrow()
        {
            if (_guidanceArrow != null)
                return;

            _guidanceArrowMaterial = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard"));
            _guidanceArrowMaterial.color = guidanceArrowColor;

            _guidanceArrow = new GameObject("MoleculeToChamberArrow");

            var shaft = new GameObject("ArrowShaft", typeof(LineRenderer));
            shaft.name = "ArrowShaft";
            shaft.transform.SetParent(_guidanceArrow.transform, false);
            _guidanceArrowShaft = shaft.GetComponent<LineRenderer>();
            _guidanceArrowShaft.sharedMaterial = _guidanceArrowMaterial;
            _guidanceArrowShaft.useWorldSpace = false;
            _guidanceArrowShaft.positionCount = 2;
            _guidanceArrowShaft.widthMultiplier = 0.025f;
            _guidanceArrowShaft.numCapVertices = 6;
            _guidanceArrowShaft.colorGradient = CreateArrowShaftGradient();

            var head = new GameObject("ArrowHead", typeof(MeshFilter), typeof(MeshRenderer));
            head.transform.SetParent(_guidanceArrow.transform, false);
            head.GetComponent<MeshFilter>().sharedMesh = CreateConeMesh(0.04f, 0.1f, 24);
            head.GetComponent<MeshRenderer>().sharedMaterial = _guidanceArrowMaterial;
            _guidanceArrowHead = head.transform;
        }

        private void UpdateGuidanceArrow()
        {
            if (_guidanceMode == GuidanceMode.StartHint || _guidanceMode == GuidanceMode.TransientMessage || _guidanceMode == GuidanceMode.AtomPickHint)
                return;

            if (_guidanceMode == GuidanceMode.AtomToSmallChamber)
            {
                UpdateAtomGuidanceArrow();
                return;
            }

            if (_guidanceMode != GuidanceMode.MoleculeToBigChamber || _guidanceTag == null || _guidanceTag.Owner == null || chamber == null)
            {
                HideMoleculeGuidance();
                return;
            }

            if (chamber.IsAtomStaged(_guidanceTag.Owner))
            {
                HideMoleculeGuidance();
                return;
            }

            EnsureGuidanceArrow();

            Vector3 center = GetMoleculeCenter(_guidanceTag.Owner);
            bool isHeld = IsMoleculeBeingHeld(_guidanceTag.Owner);
            Vector3 start;
            Vector3 end;

            if (isHeld)
            {
                start = center;
                end = chamber.transform.position + Vector3.up * 0.18f;
            }
            else
            {
                start = center + Vector3.up * guidanceArrowTopHeight;
                end = center + Vector3.up * 0.08f;
            }

            ApplyGuidanceArrow(start, end);
        }

        private void UpdateAtomGuidanceArrow()
        {
            if (_guidanceAtom == null || smallChamber == null)
            {
                HideMoleculeGuidance();
                return;
            }

            if (smallChamber.IsAtomStaged(_guidanceAtom))
            {
                RestartAtomPickHintTimer();
                HideMoleculeGuidance();
                return;
            }

            if (_guidanceAtom.Element == null || !smallChamber.IsElementNeeded(_guidanceAtom.Element))
            {
                RestartAtomPickHintTimer(smallChamber.GetNextNeededElement());
                HideMoleculeGuidance();
                return;
            }

            EnsureGuidanceArrow();

            Vector3 center = _guidanceAtom.transform.position;
            bool isHeld = IsAtomBeingHeld(_guidanceAtom);
            Vector3 start = isHeld ? center : center + Vector3.up * guidanceArrowTopHeight;
            Vector3 end = isHeld ? smallChamber.GuidanceTarget + Vector3.up * 0.12f : center + Vector3.up * 0.08f;
            ApplyGuidanceArrow(start, end);
        }

        private void UpdateAtomPickHintTimer()
        {
            if (_levelCompleted || _stage1Complete || smallChamber == null || !smallChamber.HasActiveTarget)
            {
                HideAtomPickHint();
                return;
            }

            ElementSO needed = smallChamber.GetNextNeededElement();
            if (needed == null)
            {
                HideAtomPickHint();
                return;
            }

            if (needed != _lastNeededHintElement)
                RestartAtomPickHintTimer(needed);

            if (_guidanceMode != GuidanceMode.None && _guidanceMode != GuidanceMode.AtomPickHint)
                return;

            if (Time.time - _lastCorrectAtomSelectionTime >= atomPickHintDelay)
                ShowAtomPickHint(needed);
        }

        private void ShowAtomPickHint(ElementSO element)
        {
            if (element == null)
                return;

            _guidanceMode = GuidanceMode.AtomPickHint;
            _guidanceAtom = null;
            _guidanceTag = null;

            EnsureGuidancePrompt();
            SetGuidancePrompt(string.Format(atomPickHintMessageFormat, element.Symbol), guidancePromptColor, atomPickHintPromptFontSize);

            if (_guidanceMessageRoot != null)
                _guidanceMessageRoot.gameObject.SetActive(true);

            if (_guidanceArrow != null)
                _guidanceArrow.SetActive(false);
        }

        private void HideAtomPickHint()
        {
            if (_guidanceMode != GuidanceMode.AtomPickHint)
                return;

            HideMoleculeGuidance();
        }

        private void RestartAtomPickHintTimer(ElementSO neededElement = null)
        {
            _lastCorrectAtomSelectionTime = Time.time;
            _lastNeededHintElement = neededElement != null || smallChamber == null ? neededElement : smallChamber.GetNextNeededElement();
            HideAtomPickHint();
        }

        private void ShowStartHint()
        {
            if (BenchActive || string.IsNullOrWhiteSpace(startHintMessage) || startHintDuration <= 0f)
                return;

            if (_startHintRoutine != null)
                StopCoroutine(_startHintRoutine);

            _startHintRoutine = StartCoroutine(ShowStartHintRoutine());
        }

        private IEnumerator ShowStartHintRoutine()
        {
            _guidanceMode = GuidanceMode.StartHint;
            _guidanceAtom = null;
            _guidanceTag = null;

            EnsureGuidancePrompt();
            SetGuidancePrompt(startHintMessage, startHintPromptColor, guidancePromptFontSize);

            if (_guidanceMessageRoot != null)
                _guidanceMessageRoot.gameObject.SetActive(true);

            if (_guidanceArrow != null)
                _guidanceArrow.SetActive(false);

            yield return new WaitForSeconds(startHintDuration);

            if (_guidanceMode == GuidanceMode.StartHint)
                HideMoleculeGuidance();

            _startHintRoutine = null;
        }

        private void ShowWrongAtomHint()
        {
            if (string.IsNullOrWhiteSpace(wrongAtomHintMessage) || wrongAtomHintDuration <= 0f)
                return;

            if (_guidanceMode == GuidanceMode.StartHint)
            {
                if (_startHintRoutine != null)
                {
                    StopCoroutine(_startHintRoutine);
                    _startHintRoutine = null;
                }
                HideMoleculeGuidance();
            }

            if (_wrongAtomHintRoutine != null)
            {
                StopCoroutine(_wrongAtomHintRoutine);
                _wrongAtomHintRoutine = null;
            }

            _wrongAtomHintRoutine = StartCoroutine(ShowWrongAtomHintRoutine());
        }

        private IEnumerator ShowWrongAtomHintRoutine()
        {
            EnsureGuidancePrompt();

            if (!_hasWrongAtomHintSnapshot)
            {
                _wrongAtomHintPreviousMode = _guidanceMode;
                _wrongAtomHintPreviousTag = _guidanceTag;
                _wrongAtomHintPreviousAtom = _guidanceAtom;
                _wrongAtomHintPreviousMessageVisible = _guidanceMessageRoot != null && _guidanceMessageRoot.gameObject.activeSelf;
                _wrongAtomHintPreviousArrowVisible = _guidanceArrow != null && _guidanceArrow.activeSelf;
                _wrongAtomHintPreviousMessage = _guidanceLabel != null ? _guidanceLabel.text : string.Empty;
                _wrongAtomHintPreviousFontSize = _guidanceLabel != null ? _guidanceLabel.fontSizeMax : guidancePromptFontSize;
                _wrongAtomHintPreviousBackgroundColor = _guidancePromptImage != null ? _guidancePromptImage.color : guidancePromptColor;
                _wrongAtomHintPreviousTextColor = _guidanceLabel != null ? _guidanceLabel.color : Color.black;
                _hasWrongAtomHintSnapshot = true;
            }

            _guidanceMode = GuidanceMode.TransientMessage;
            _guidanceTag = null;
            _guidanceAtom = null;

            SetGuidancePrompt(wrongAtomHintMessage, wrongAtomHintPromptColor, guidancePromptFontSize, wrongAtomHintTextColor);
            if (_guidanceArrow != null)
                _guidanceArrow.SetActive(false);

            yield return new WaitForSeconds(wrongAtomHintDuration);

            if (_guidanceMode == GuidanceMode.TransientMessage)
            {
                _guidanceMode = _wrongAtomHintPreviousMode;
                _guidanceTag = _wrongAtomHintPreviousTag;
                _guidanceAtom = _wrongAtomHintPreviousAtom;

                if (_wrongAtomHintPreviousMessageVisible)
                    SetGuidancePrompt(_wrongAtomHintPreviousMessage, _wrongAtomHintPreviousBackgroundColor, _wrongAtomHintPreviousFontSize, _wrongAtomHintPreviousTextColor);
                else if (_guidanceMessageRoot != null)
                    _guidanceMessageRoot.gameObject.SetActive(false);

                if (_guidanceArrow != null)
                    _guidanceArrow.SetActive(_wrongAtomHintPreviousArrowVisible);
            }

            _hasWrongAtomHintSnapshot = false;
            _wrongAtomHintRoutine = null;
        }

        private void ApplyGuidanceArrow(Vector3 start, Vector3 end)
        {
            Vector3 direction = end - start;
            float distance = direction.magnitude;
            if (distance < 0.05f)
            {
                HideMoleculeGuidance();
                return;
            }

            direction /= distance;
            float arrowLength = Mathf.Clamp(distance * 0.65f, 0.18f, guidanceArrowMaxLength);
            float headLength = 0.1f;
            float shaftLength = Mathf.Max(0.08f, arrowLength - headLength);

            _guidanceArrow.transform.position = start;
            _guidanceArrow.transform.rotation = Quaternion.FromToRotation(Vector3.up, direction);

            if (_guidanceArrowShaft != null)
            {
                _guidanceArrowShaft.transform.localPosition = Vector3.zero;
                _guidanceArrowShaft.transform.localRotation = Quaternion.identity;
                _guidanceArrowShaft.transform.localScale = Vector3.one;
                _guidanceArrowShaft.SetPosition(0, Vector3.zero);
                _guidanceArrowShaft.SetPosition(1, new Vector3(0f, shaftLength, 0f));
            }

            if (_guidanceArrowHead != null)
            {
                _guidanceArrowHead.localPosition = new Vector3(0f, shaftLength + headLength * 0.5f, 0f);
                _guidanceArrowHead.localRotation = Quaternion.identity;
                _guidanceArrowHead.localScale = Vector3.one;
            }
        }

        private static bool IsAnyAtomHeld()
        {
            foreach (var atom in Atom.AllAtoms)
            {
                if (IsAtomBeingHeld(atom))
                    return true;
            }

            return false;
        }

        private static bool IsAtomBeingHeld(Atom atom)
        {
            return atom != null && atom.TryGetComponent<AtomGrabSensor>(out var sensor) && sensor.IsHeld;
        }

        private static bool IsMoleculeBeingHeld(Atom seed)
        {
            if (seed == null)
                return false;

            var snap = Molecule.BuildFrom(seed);
            for (int i = 0; i < snap.Atoms.Count; i++)
            {
                if (IsAtomBeingHeld(snap.Atoms[i]))
                    return true;
            }

            return false;
        }

        private Gradient CreateArrowShaftGradient()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(guidanceArrowColor, 0f),
                    new GradientColorKey(guidanceArrowColor, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(0.08f, 0f),
                    new GradientAlphaKey(0.35f, 0.45f),
                    new GradientAlphaKey(guidanceArrowColor.a, 1f),
                });
            return gradient;
        }

        private static Vector3 GetMoleculeCenter(Atom seed)
        {
            var snap = Molecule.BuildFrom(seed);
            if (snap.Atoms.Count == 0)
                return seed.transform.position;

            Vector3 center = Vector3.zero;
            int count = 0;
            for (int i = 0; i < snap.Atoms.Count; i++)
            {
                var atom = snap.Atoms[i];
                if (atom == null)
                    continue;

                center += atom.transform.position;
                count++;
            }

            return count > 0 ? center / count : seed.transform.position;
        }

        private static Mesh CreateConeMesh(float radius, float height, int segments)
        {
            var mesh = new Mesh { name = "GuidanceArrowCone" };
            var vertices = new Vector3[segments + 2];
            var triangles = new int[segments * 6];

            vertices[0] = new Vector3(0f, height * 0.5f, 0f);
            vertices[1] = new Vector3(0f, -height * 0.5f, 0f);

            for (int i = 0; i < segments; i++)
            {
                float angle = Mathf.PI * 2f * i / segments;
                vertices[i + 2] = new Vector3(Mathf.Cos(angle) * radius, -height * 0.5f, Mathf.Sin(angle) * radius);
            }

            int t = 0;
            for (int i = 0; i < segments; i++)
            {
                int current = i + 2;
                int next = i == segments - 1 ? 2 : current + 1;

                triangles[t++] = 0;
                triangles[t++] = current;
                triangles[t++] = next;

                triangles[t++] = 1;
                triangles[t++] = next;
                triangles[t++] = current;
            }

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
