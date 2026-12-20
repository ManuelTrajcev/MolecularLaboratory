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
        [SerializeField] private Texture2D workbench;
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
        private BenchHud _hud;
        private CompletionPanel _completion;
        private bool _fromRoom;
        private BenchPresentation _view;
        private Camera _roomCamera;
        private ElementSO _heldAtom;
        private bool _movingGroup;
        private bool _keyboardFocus;
        private bool _clickPick;
        private readonly Dictionary<Button, MenuButtonFeedback> _feedback = new();
        private Vector2 _down;
        private Vector2 _preview;
        private int _total;
        private float _hintUntil;
        private string _hint;
        private string _pickCue;
        private string _moveCue;
        private bool _dirty;
        private (int placed, bool ready, bool busy, bool finished) _last;
        private bool Holding => _movingGroup || _heldAtom != null;

        private void Awake()
        {
            _levels = FindFirstObjectByType<LevelManager>();
            _levels.BenchActive = true;
        }

        private void Start()
        {
            _roomCamera = room.GetComponent<Camera>();
            room.enabled = false;
            _roomCamera.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _bench = gameObject.AddComponent<BenchChemistry>();
            _view = new BenchPresentation(transform, workbench, resultBench, backgroundShader, atomAtlas, atomShader, font);
            _hud = new BenchHud(transform, controls, font);
            _completion = new CompletionPanel(_hud, celebrationArt, menuButtons, celebrationMaterial, progressSprite);
            _completion.Next.onClick.AddListener(() => LeaveResult(false));
            _completion.Replay.onClick.AddListener(() => LeaveResult(true));
            _completion.Levels.onClick.AddListener(OpenLevelSelection);
            _levels.ExperimentCompleted += ShowResult;
            WirePiece(_hud.Transfer, null);
            _hud.Drop.onClick.AddListener(Commit);
            _hud.Help.onClick.AddListener(ToggleHelp);
            _hud.Close.onClick.AddListener(ToggleHelp);
            _hud.Levels.onClick.AddListener(OpenLevelSelection);
            _hud.Reset.onClick.AddListener(() =>
            {
                if (Holding) Cancel();
                else _bench.Restart();
            });
            _hud.Explore.onClick.AddListener(() => SwitchMode(false));
            _hud.Back.onClick.AddListener(() => SwitchMode(true));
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
            if (!_levels.BenchActive || !_levels.CurrentLevel) return;
            Cancel();
            _view.Reset();
            _hud.ShowHelp(false, _levels.CurrentLevel);
            _hintUntil = 0;
            _total = 0;
            foreach (var item in _levels.CurrentLevel.Stage1) _total += item.count;
            _navigation.Clear();
            _feedback.Clear();
            _hud.SetLevel(_levels.CurrentLevel, WirePiece);
            _navigation.Add(_hud.Transfer);
            _navigation.Add(_hud.Levels);
            _navigation.Add(_hud.Help);
            _navigation.Add(_hud.Reset);
            _navigation.Add(_hud.Close);
            _navigation.Add(_hud.Explore);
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
            _fromRoom = !_levels.BenchActive;
            if (_fromRoom) SetBenchActive(true);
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
            SetBenchActive(!_fromRoom);
            if (replay) _bench.Restart();
            else _bench.Next();
        }

        private void SwitchMode(bool bench)
        {
            Cancel();
            _hud.ShowHelp(false, _levels.CurrentLevel);
            SetBenchActive(bench);
            _bench.Restart();
        }

        private void SetBenchActive(bool bench)
        {
            _hud.EnableBench(bench);
            _view.Reset();
            _view.SetActive(bench);
            room.enabled = !bench;
            _roomCamera.enabled = !bench;
            _levels.BenchActive = bench;
            _bench.enabled = bench;
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void ToggleHelp()
        {
            Cancel();
            _hud.ShowHelp(!_hud.Modal, _levels.CurrentLevel);
            Select(_hud.Modal ? _hud.Close : Primary());
        }

        private void OpenLevelSelection()
        {
            if (_hud.Modal || SceneFadeManager.IsTransitioning) return;
            Cancel();
            EventSystem.current?.SetSelectedGameObject(null);
            SceneFadeManager.LoadScene("LevelSelection");
        }

        private Button Primary() => _completion.Visible ? _completion.Next :
            _bench.Ready ? _hud.Transfer : _hud.Tile(_bench.Needed);

        private static void Select(Button button)
        {
            if (button && button.isActiveAndEnabled && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        private void WirePiece(BenchPiece button, ElementSO element)
        {
            if (element) _navigation.Add(button);
            button.Press = position =>
            {
                _down = _hud.Point(position);
                BeginPick(element);
            };
            button.Release = position =>
            {
                if (!Holding) return;
                Vector2 point = _hud.Point(position);
                if (Valid(point)) Commit();
                else if (Vector2.Distance(point, _down) > 12) Cancel();
                else _clickPick = true;
            };
            button.onClick.AddListener(() =>
            {
                if (BeginPick(element)) Commit();
            });
        }

        private bool BeginPick(ElementSO element)
        {
            Cancel();
            if (SceneFadeManager.IsTransitioning || !_levels.BenchActive || _hud.Modal || _bench.Completed || _bench.Busy)
                return false;
            _hintUntil = 0;
            _preview = element ? new Vector2(530,400) : new Vector2(780,444);
            if (!element)
            {
                if (!_bench.Ready) return false;
                _movingGroup = true;
                _view.Hold(_bench.Placed, true);
            }
            else
            {
                if (_bench.Ready || element != _bench.Needed)
                {
                    _hint = _bench.Ready ? _moveCue : _bench.Placed.Count == 0
                        ? $"Try {_bench.Needed?.Symbol} first." : $"Try {_bench.Needed?.Symbol} next.";
                    _hintUntil = Time.unscaledTime + 1.6f;
                    return false;
                }
                _heldAtom = element;
                _view.Hold(new[] { element }, false);
            }
            return true;
        }

        private bool Valid(Vector2 p) => BenchHud.Zone(_movingGroup).Contains(p);

        private static bool Cancelling => Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
            Mouse.current?.rightButton.wasPressedThisFrame == true;

        private void Commit()
        {
            if (!Holding) return;
            if (Cancelling || (!Application.isFocused && !Application.isBatchMode))
            {
                Cancel();
                return;
            }
            var element = _heldAtom;
            bool transfer = _movingGroup;
            var atoms = transfer ? new List<ElementSO>(_bench.Placed) : null;
            Cancel();
            bool accepted = transfer ? _bench.TryStage() : _bench.TryPlace(element);
            if (accepted && transfer) _view.Stage(atoms, _total);
            if (!accepted)
            {
                _hint = "Try that drop again.";
                _hintUntil = Time.unscaledTime + 1.3f;
            }
            _dirty = true;
        }

        private void Cancel()
        {
            _clickPick = false;
            _heldAtom = null;
            _movingGroup = false;
            _view?.Release();
            if (_hud != null) _hud.Drop.gameObject.SetActive(false);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Cancel();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Cancel();
        }

        private void Refresh()
        {
            _last = (_bench.Placed.Count, _bench.Ready, _bench.Busy, _bench.Completed);
            _dirty = false;
            _hud.Refresh(_bench);
            _view.ShowSmall(_bench);
            if (_bench.Needed)
            {
                var next = _bench.Needed;
                _pickCue = _bench.Placed.Count == 0
                    ? $"Pick {next.Symbol} for {next.ElementName.ToLowerInvariant()}"
                    : $"Pick {next.Symbol} to keep building {BenchRecipe.Formula(_bench.Target.Formula)}";
            }
            if (_bench.Ready)
                _moveCue = $"Move {BenchRecipe.Formula(_bench.Target.Formula)} to the Reaction Chamber";
            if (!_hud.Modal) Select(Primary());
        }

        private void LateUpdate()
        {
            // Frame the bench and show the first cue while the new scene fades in.
            var keyboard = Keyboard.current;
            bool input = !SceneFadeManager.IsTransitioning && Application.isFocused && keyboard != null;
            if (_completion.Visible)
            {
                _view.Tick(Vector2.zero, 0, true);
                _completion.Tick();
                if (input)
                {
                    if (keyboard.rKey.wasPressedThisFrame) LeaveResult(true);
                    else Navigate(keyboard, Mouse.current);
                }
                return;
            }
            if (!_levels.BenchActive)
            {
                if (input && keyboard.bKey.wasPressedThisFrame) SwitchMode(true);
                return;
            }
            if (!_levels.CurrentLevel) return;
            if (_dirty || _last != (_bench.Placed.Count, _bench.Ready, _bench.Busy, _bench.Completed))
                Refresh();

            var mouse = Mouse.current;
            Vector2 p = mouse != null ? _hud.Point(mouse.position.ReadValue()) : new Vector2(836,470);
            if (input)
            {
                if (keyboard.yKey.wasPressedThisFrame || (_hud.Modal && keyboard.escapeKey.wasPressedThisFrame))
                    ToggleHelp();
                else if (!_hud.Modal && keyboard.rKey.wasPressedThisFrame)
                    _bench.Restart();
                else if (Cancelling)
                    Cancel();
                Navigate(keyboard, mouse);
            }
            int target = Holding && Valid(p) ? (_movingGroup ? 2 : 1) : 0;
            // Preview a valid drop in the open space above the pad, clear of earlier atoms.
            Vector2 destination = target switch
            {
                1 => new Vector2(876, 339),
                2 => new Vector2(1380, 342),
                _ => new Vector2(Mathf.Clamp(p.x, 525, 1470), Mathf.Clamp(p.y, 313, 650))
            };
            _preview = Vector2.Lerp(_preview, destination, 1 - Mathf.Exp(-21 * Time.unscaledDeltaTime));
            _view.Tick(_preview, target, false);
            Guide(_preview, target != 0);
        }

        private void Guide(Vector2 pointer, bool canDrop)
        {
            bool error = Time.unscaledTime < _hintUntil;
            string cue = _pickCue;
            Vector2 aim = Vector2.zero;
            if (_bench.Completed || _bench.Busy) cue = _levels.Stage1Complete ? "Making the products..." : "Joining the atoms...";
            else if (_movingGroup || _bench.Ready)
            {
                aim = new Vector2(1383, 457);
                cue = _moveCue;
                if (_movingGroup && canDrop)
                {
                    aim = Vector2.zero;
                    cue = Remaining() == 1
                        ? (_clickPick ? "Click to start the reaction" : "Release to start the reaction")
                        : (_clickPick ? "Click to add this ingredient" : "Release to add this ingredient");
                }
            }
            else if (_heldAtom)
            {
                aim = new Vector2(859,491);
                cue = "Move to the Small Molecule Chamber";
                if (canDrop)
                    cue = _bench.Placed.Count > 0
                        ? (_clickPick ? "Click to join the atoms" : "Release to join the atoms")
                        : (_clickPick ? "Click to place the atom" : "Release to place the atom");
            }
            else if (_hud.Tile(_bench.Needed) is Button button)
            {
                var pos = ((RectTransform)button.transform).anchoredPosition;
                aim = new Vector2(pos.x, -pos.y + 118);
            }
            _hud.Guide(error ? _hint : cue, aim, pointer, Holding, _movingGroup, error);
        }

        private int Remaining()
        {
            int remaining = _total;
            foreach (var entry in _levels.Built) remaining -= entry.Value;
            return remaining;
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
                Vector3 scale = Vector3.one * (focused ? 1.035f : 1);
                if (button.transform.localScale != scale) button.transform.localScale = scale;
            }
        }
    }
}
