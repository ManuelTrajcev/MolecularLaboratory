using System.Collections.Generic;
using MolecularLab.Chemistry;
using MolecularLab.Interaction;
using MolecularLab.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolecularLab.UI
{
    [DisallowMultipleComponent]
    public sealed class LaboratoryBench : MonoBehaviour
    {
        private const float FocusedButtonScale = 1.035f;

        [SerializeField] private Texture2D workbench;
        [SerializeField] private Texture2D tableFrame;
        [SerializeField] private Texture2D elementInfo;
        [SerializeField] private CompoundSO[] elementalForms;
        [SerializeField] private Texture2D resultBench;
        [SerializeField] private Texture2D controls;
        [SerializeField] private Texture2D menuButtons;
        [SerializeField] private Texture2D celebrationArt;
        [SerializeField] private Material celebrationMaterial;
        [SerializeField] private Sprite progressSprite;
        [SerializeField] private bool reduceCompletionMotion;
        [SerializeField] private Texture2D atomAtlas;
        [SerializeField] private Shader backgroundShader;
        [SerializeField] private Shader atomShader;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private MouseControlCamera room;

        private readonly List<Button> _navigation = new();
        private LevelManager _levels;
        private BenchChemistry _bench;
        private ChamberAssembly _chamber;
        private BenchHud _hud;
        private CompletionPanel _completion;
        private FormulaChallenge _challenge;
        private BenchPresentation _view;
        private PeriodicTablePanel _table;
        private BenchGuidance _guidance;
        private bool _paused;
        private bool _movingGroup;
        private ElementSample _sample;
        private SampleShape CurrentShape => _bench.Preview ? _sample.Shape : SampleShape.Default;
        private bool _keyboardFocus;
        private readonly Dictionary<Button, MenuButtonFeedback> _feedback = new();
        private Vector2 _down;
        private Vector2 _preview;
        private int _total;
        private float _hintUntil;
        private float _makePulseStart = -1;
        private string _hint;
        private string _pickCue;
        private string _moveCue;
        private bool _dirty;
        private (int placed, bool ready, bool busy, bool finished) _last;

        private void Awake()
        {
            _levels = FindFirstObjectByType<LevelManager>();
            _levels.BenchActive = true;
        }

        private void Start()
        {
            room.enabled = false;
            room.GetComponent<Camera>().enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _bench = gameObject.AddComponent<BenchChemistry>();
            _view = new BenchPresentation(transform, workbench, resultBench, backgroundShader, atomAtlas, atomShader, font);
            _hud = new BenchHud(transform, controls, font, progressSprite);
            _completion = new CompletionPanel(_hud, celebrationArt, menuButtons, celebrationMaterial, progressSprite);
            _completion.Next.onClick.AddListener(() => LeaveResult(false));
            _completion.Replay.onClick.AddListener(() => LeaveResult(true));
            _completion.Levels.onClick.AddListener(OpenLevelSelection);
            _levels.ExperimentCompleted += ShowResult;
            var elements = FindFirstObjectByType<PeriodicTableWall>().Elements;
            _chamber = new ChamberAssembly(_bench, elements, elementalForms);
            _table = new PeriodicTablePanel(_hud, _bench, _chamber, elements,
                tableFrame, elementInfo, progressSprite, Prepare, ReadyFormula);
            _challenge = new FormulaChallenge(_hud, tableFrame, progressSprite,
                OpenMainMenu, OpenLevelSelection, StartExperiment);
            _guidance = new BenchGuidance(_hud, _table, _bench);
            _hud.Table.onClick.AddListener(() =>
            {
                if (_levels.FormulaPending || _bench.Busy || _bench.Completed || SceneFadeManager.IsTransitioning) return;
                Cancel();
                _hintUntil = 0;
                LabAudio.Play(LabCue.Open);
                _table.Open();
            });
            _hud.Make.onClick.AddListener(Combine);
            _hud.Undo.onClick.AddListener(() =>
            {
                if (_chamber.Parts.Count > 0) LabAudio.Play(LabCue.Undo);
                _chamber.Undo();
                _hintUntil = 0;
                _dirty = true;
            });
            WireTransfer(_hud.Transfer);
            _hud.Drop.onClick.AddListener(Commit);
            _hud.Help.onClick.AddListener(ToggleHelp);
            _hud.Close.onClick.AddListener(ToggleHelp);
            _hud.Menu.onClick.AddListener(OpenMainMenu);
            _hud.Levels.onClick.AddListener(OpenLevelSelection);
            _hud.Reset.onClick.AddListener(() =>
            {
                if (_movingGroup) CancelPick();
                else Restart();
            });
            _levels.LevelChanged += BeginLevel;
            if (_levels.CurrentLevel) BeginLevel();
        }

        private void OnDestroy()
        {
            if (_levels)
            {
                _levels.LevelChanged -= BeginLevel;
                _levels.ExperimentCompleted -= ShowResult;
            }
            _view?.Dispose();
        }

        private void BeginLevel()
        {
            if (!_levels.CurrentLevel) return;
            Cancel();
            _guidance.Reset();
            _view.Reset();
            _chamber.Reset();
            _hud.ShowHelp(false, _levels.CurrentLevel);
            _hintUntil = 0;
            _total = 0;
            foreach (var item in _levels.CurrentLevel.Stage1) _total += item.count;
            _navigation.Clear();
            _feedback.Clear();
            _table.Close();
            _challenge.Hide();
            if (_levels.FormulaPending)
            {
                _hud.HideWorkbench();
                _challenge.Show(_levels.CurrentLevel);
                return;
            }
            OpenWorkbench();
        }

        private void StartExperiment(CompoundSO answer)
        {
            if (!_levels.ConfirmFormula(answer)) return;
            LabAudio.Play(LabCue.Click);
            _challenge.Hide();
            OpenWorkbench();
        }

        private void OpenWorkbench()
        {
            _hud.SetLevel(_levels.CurrentLevel);
            _navigation.Add(_hud.Table);
            _navigation.Add(_hud.Make);
            _navigation.Add(_hud.Undo);
            _navigation.Add(_hud.Transfer);
            _navigation.Add(_hud.Menu);
            _navigation.Add(_hud.Levels);
            _navigation.Add(_hud.Help);
            _navigation.Add(_hud.Reset);
            _navigation.Add(_hud.Close);
            AttachFeedback();
            _dirty = true;
        }

        private void AttachFeedback()
        {
            foreach (var button in _navigation)
            {
                var feedback = button.GetComponent<MenuButtonFeedback>();
                _feedback.Add(button, feedback ? feedback : MenuButtonFeedback.Attach(button));
            }
        }

        private void ShowResult(bool firstSuccess)
        {
            Cancel();
            _guidance.Reset();
            var next = _levels.CurrentLevel.NextLevel;
            bool chapterEnd = !next || next.IsChallenge != _levels.CurrentLevel.IsChallenge;
            LabAudio.Play(chapterEnd ? LabCue.Finale : LabCue.Success);
            _view.ShowProducts(_levels.CurrentLevel, reduceCompletionMotion);
            _completion.Show(_levels, firstSuccess, reduceCompletionMotion);
            _navigation.Clear();
            _feedback.Clear();
            _navigation.Add(_completion.Next);
            _navigation.Add(_completion.Replay);
            if (!_completion.ReturnToLevels) _navigation.Add(_completion.Levels);
            AttachFeedback();
            Select(_completion.Next);
        }

        private void LeaveResult(bool replay)
        {
            if (!_completion.Visible || SceneFadeManager.IsTransitioning) return;
            if (!replay && _completion.ReturnToLevels)
            {
                OpenLevelSelection();
                return;
            }
            _completion.Hide();
            EventSystem.current?.SetSelectedGameObject(null);
            if (replay) Restart();
            else
            {
                LabAudio.Play(LabCue.Click);
                _bench.Next();
            }
        }

        private void Restart()
        {
            LabAudio.Play(LabCue.Click);
            _bench.Restart();
        }

        private void ToggleHelp()
        {
            Cancel();
            _hud.ShowHelp(!_hud.Modal, _levels.CurrentLevel);
            LabAudio.Play(_hud.Modal ? LabCue.Open : LabCue.Back);
            Select(_hud.Modal ? _hud.Close : Primary());
        }

        private void OpenMainMenu() => LeaveLab("MainMenu");

        private void OpenLevelSelection() => LeaveLab("LevelSelection");

        private void LeaveLab(string sceneName)
        {
            if (_hud.Modal || _table.Visible || SceneFadeManager.IsTransitioning) return;
            Cancel();
            LabAudio.Play(LabCue.Back);
            EventSystem.current?.SetSelectedGameObject(null);
            SceneFadeManager.LoadScene(sceneName);
        }

        private Button Primary() => _completion.Visible ? _completion.Next :
            _bench.Ready ? _hud.Transfer : _chamber.Complete ? _hud.Make : _hud.Table;

        private static void Select(Button button)
        {
            if (button && button.isActiveAndEnabled && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        private string ReadyFormula() =>
            BenchRecipe.Formula(_bench.Preview ? _sample.Formula : _bench.PreparedCompound.Formula);

        private void Prepare(ElementSample sample)
        {
            if (_bench.Ready) return;
            _sample = sample;
            var cue = LabCue.Sample;
            if (_chamber.TryAdd(sample))
                _guidance.Reset();
            else if (!sample.Ingredient || _bench.Remaining(sample.Ingredient) == 0)
                _bench.PreviewForm(sample.Element, sample.Count);
            else if (_bench.TryPrepare(sample.Ingredient))
                _guidance.Reset();
            else
            {
                cue = LabCue.Retry;
                _hint = "Couldn’t prepare that ingredient. Try again.";
                _hintUntil = Time.unscaledTime + 2;
            }
            LabAudio.Play(cue);
            _dirty = true;
        }

        private void Combine()
        {
            if (!_chamber.Complete || _bench.Ready || _bench.Busy || _table.Visible || _hud.Modal) return;
            UpdateMakeScale(false);
            if (_bench.TryPrepare(_chamber.Target, _chamber.Yield(_chamber.Target)))
            {
                LabAudio.Play(LabCue.Combine);
                _guidance.Reset();
                _hintUntil = 0;
                _chamber.Reset();
            }
            else
            {
                LabAudio.Play(LabCue.Retry);
                _hint = "Couldn’t join these samples. Try again.";
                _hintUntil = Time.unscaledTime + 2;
            }
            _dirty = true;
        }

        private void WireTransfer(BenchPiece button)
        {
            button.Press = position =>
            {
                _down = _hud.Point(position);
                BeginPick();
            };
            button.Release = position =>
            {
                if (!_movingGroup) return;
                Vector2 point = _hud.Point(position);
                if (Valid(point)) Commit();
                else if (Vector2.Distance(point, _down) > 12) CancelPick();
            };
            button.onClick.AddListener(() =>
            {
                if (BeginPick(playSound: false)) Commit();
            });
        }

        private bool BeginPick(bool playSound = true)
        {
            bool wasHolding = _movingGroup;
            Cancel();
            if (SceneFadeManager.IsTransitioning || !_levels.BenchActive || _hud.Modal || _bench.Completed || _bench.Busy)
                return false;
            _hintUntil = 0;
            if (!_bench.Ready || _table.Visible) return false;
            _preview = _bench.DoubleBatch && !_bench.DiscardExtra ? new Vector2(675, 456) : new Vector2(780, 444);
            _movingGroup = true;
            _view.Hold(_bench.Placed, CurrentShape);
            if (playSound && !wasHolding) LabAudio.Play(LabCue.PickUp);
            return true;
        }

        private static bool Valid(Vector2 p) => BenchHud.ReactionZone.Contains(p);

        private static bool Cancelling => Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
            Mouse.current?.rightButton.wasPressedThisFrame == true;

        private void Commit()
        {
            if (!_movingGroup) return;
            if (Cancelling)
            {
                CancelPick();
                return;
            }
            if (!Application.isFocused && !Application.isBatchMode)
            {
                Cancel();
                return;
            }
            var atoms = new List<ElementSO>(_bench.Placed);
            Cancel();
            if (_bench.Preview)
            {
                LabAudio.Play(LabCue.Retry);
                _bench.DiscardPreview();
                ElementSample replacement = null;
                foreach (var part in _chamber.Choices)
                {
                    if (_chamber.Needed(part) <= 0) continue;
                    replacement ??= part;
                    if (part.Element != _sample.Element) continue;
                    replacement = part;
                    break;
                }
                _hint = replacement == null ? "Check your sample against the recipe."
                    : $"{_sample.Label} doesn't match. Try {replacement.Name} ({replacement.Label}).";
                _hintUntil = Time.unscaledTime + 3;
            }
            else if (_bench.TryStage())
            {
                LabAudio.Play(_bench.Reacting ? LabCue.Reaction : LabCue.Place);
                _guidance.Reset();
                _view.Stage(atoms, _total);
                _chamber.Reset();
            }
            else
            {
                LabAudio.Play(LabCue.Retry);
                _hint = "Try that drop again.";
                _hintUntil = Time.unscaledTime + 1.3f;
            }
            _dirty = true;
        }

        private void CancelPick()
        {
            if (_movingGroup) LabAudio.Play(LabCue.Back);
            Cancel();
        }

        private void Cancel()
        {
            _movingGroup = false;
            _view?.Release();
            if (_hud != null) _hud.Drop.gameObject.SetActive(false);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Cancel();
            _guidance?.Suspend();
        }

        private void OnApplicationPause(bool paused)
        {
            _paused = paused;
            if (paused) Cancel();
            _guidance?.Suspend();
        }

        private void Refresh()
        {
            _last = (_bench.Placed.Count, _bench.Ready, _bench.Busy, _bench.Completed);
            _dirty = false;
            _hud.Refresh(_bench, _chamber, CurrentShape);
            if (_chamber.Target) _view.ShowParts(_chamber.Parts);
            else if (_bench.DoubleBatch) _view.ShowBatch(_bench.Placed, _bench.DiscardExtra);
            else _view.ShowSmall(_bench.Placed, CurrentShape);
            _pickCue = "Open the Periodic Table";
            foreach (var part in _chamber.Choices)
            {
                if (_chamber.Needed(part) <= 0) continue;
                _pickCue = $"Open the Periodic Table for {part.Label}";
                break;
            }
            if (_chamber.Ambiguous)
                _pickCue = $"Add C for {BenchRecipe.Formula("CO2")} or {BenchRecipe.Formula("H2")} for water";
            if (_chamber.Complete)
                _pickCue = "Click Make to join the samples";
            if (_bench.Ready)
                _moveCue = $"Move {ReadyFormula()} to the Reaction Chamber";
            if (!_hud.Modal && !_table.Visible) Select(Primary());
        }

        private void LateUpdate()
        {
            // Frame the bench and show the first cue while the new scene fades in.
            var keyboard = Keyboard.current;
            bool input = !SceneFadeManager.IsTransitioning && Application.isFocused && keyboard != null;
            if (_levels.FormulaPending)
            {
                _view.Tick(Vector2.zero, 0, false);
                _challenge.Tick(input ? keyboard : null);
                return;
            }
            if (_completion.Visible)
            {
                UpdateMakeScale(false);
                _view.Tick(Vector2.zero, 0, true);
                _completion.Tick();
                if (input)
                {
                    if (keyboard.rKey.wasPressedThisFrame) LeaveResult(true);
                    else Navigate(keyboard, Mouse.current);
                }
                return;
            }
            if (!_levels.CurrentLevel) return;
            if (_dirty || _last != (_bench.Placed.Count, _bench.Ready, _bench.Busy, _bench.Completed))
                Refresh();

            var mouse = Mouse.current;
            if (_table.Visible)
            {
                UpdateMakeScale(false);
                _view.Tick(Vector2.zero, 0, false);
                _table.Tick(input ? keyboard : null, input && Cancelling);
                _guidance.Tick(_movingGroup, _paused);
                return;
            }
            Vector2 p = mouse != null ? _hud.Point(mouse.position.ReadValue()) : new Vector2(836,470);
            if (input)
            {
                if (keyboard.yKey.wasPressedThisFrame || (_hud.Modal && keyboard.escapeKey.wasPressedThisFrame))
                    ToggleHelp();
                else if (!_hud.Modal && keyboard.rKey.wasPressedThisFrame)
                    Restart();
                else if (Cancelling)
                    CancelPick();
                Navigate(keyboard, mouse);
            }
            UpdateMakeScale(!_hud.Modal && !_bench.Busy && _chamber.Complete && _hud.Make.isActiveAndEnabled);
            int target = _movingGroup && Valid(p) ? 2 : 0;
            Vector2 destination = target == 2 ? new Vector2(1380, 342)
                : new Vector2(Mathf.Clamp(p.x, 525, 1470), Mathf.Clamp(p.y, 313, 650));
            _preview = Vector2.Lerp(_preview, destination, 1 - Mathf.Exp(-21 * Time.unscaledDeltaTime));
            _view.Tick(_preview, target, false);
            _guidance.Tick(_movingGroup, _paused);
            Guide(_preview, target != 0);
        }

        private void UpdateMakeScale(bool ready)
        {
            float scale = 1;
            if (ready)
            {
                float now = Time.unscaledTime;
                if (_makePulseStart < 0) _makePulseStart = now;
                float phase = (now - _makePulseStart) * (2 * Mathf.PI / 1.5f);
                scale += 0.0175f * (1 - Mathf.Cos(phase));
                var events = EventSystem.current;
                if (_keyboardFocus && events && events.currentSelectedGameObject == _hud.Make.gameObject)
                    scale *= FocusedButtonScale;
            }
            else _makePulseStart = -1;

            var button = _hud.Make.transform;
            Vector3 localScale = Vector3.one * scale;
            if (button.localScale != localScale) button.localScale = localScale;
        }

        private void Guide(Vector2 pointer, bool canDrop)
        {
            bool error = Time.unscaledTime < _hintUntil;
            string cue = _pickCue;
            Vector2 aim = Vector2.zero;
            if (_bench.Completed || _bench.Busy) cue = _levels.Stage1Complete ? "Making the products..." : "Preparing your ingredient...";
            else if (_chamber.Complete) aim = Vector2.zero;
            else if (_movingGroup || _bench.Ready)
            {
                if (!canDrop) aim = new Vector2(1383, 457);
                cue = _moveCue;
            }
            else aim = new Vector2(263, 735);
            _hud.Guide(error ? _hint : cue, aim, pointer, _movingGroup, error);
        }

        private void Navigate(Keyboard keyboard, Mouse mouse)
        {
            if (mouse != null && (mouse.delta.ReadValue() != Vector2.zero || mouse.leftButton.wasPressedThisFrame))
                _keyboardFocus = false;
            if (keyboard.tabKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame ||
                keyboard.downArrowKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame ||
                keyboard.rightArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame ||
                keyboard.sKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
                _keyboardFocus = true;

            var events = EventSystem.current;
            if (!events) return;
            if (keyboard.tabKey.wasPressedThisFrame)
            {
                Cancel();
                int direction = keyboard.shiftKey.isPressed ? -1 : 1;
                int index = _navigation.FindIndex(b => b.gameObject == events.currentSelectedGameObject);
                for (int i = 0; i < _navigation.Count; i++)
                {
                    index = (index + direction + _navigation.Count) % _navigation.Count;
                    Button b = _navigation[index];
                    if (!b.isActiveAndEnabled || !b.IsInteractable()) continue;
                    Select(b);
                    break;
                }
            }
            if (!events.currentSelectedGameObject) Select(_hud.Modal ? _hud.Close : Primary());
            _hud.TransferFocused = _keyboardFocus && events.currentSelectedGameObject == _hud.Transfer.gameObject;
            foreach (var button in _navigation)
            {
                bool focused = _keyboardFocus && events.currentSelectedGameObject == button.gameObject;
                _feedback[button].ShowFocus(focused);
                if (button == _hud.Make) continue;
                Vector3 scale = Vector3.one * (focused ? FocusedButtonScale : 1);
                if (button.transform.localScale != scale) button.transform.localScale = scale;
            }
        }
    }
}
