using MolecularLab.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolecularLab.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string levelSelectionSceneName = "LevelSelection";
        [SerializeField] private GameObject instructionsPanel;
        [SerializeField] private Button enterLabButton;
        [SerializeField] private Button instructionsButton;
        [SerializeField] private Button exitButton;
        [SerializeField] private Button closeInstructionsButton;

        private Button[] _menuButtons;
        private bool[] _menuButtonStates;
        private MenuButtonFeedback[] _menuFeedback;
        private MenuButtonFeedback _closeFeedback;
        private Button _menuSelection;
        private bool _showKeyboardFocus;
        private bool _startingLab;

        private bool InstructionsOpen => instructionsPanel != null && instructionsPanel.activeSelf;

        private void Start()
        {
            ShowCursor();

#if UNITY_WEBGL && !UNITY_EDITOR
            if (exitButton != null)
                exitButton.gameObject.SetActive(false);
#endif
            _menuButtons = System.Array.FindAll(new[] { enterLabButton, instructionsButton, exitButton },
                button => button != null && button.gameObject.activeInHierarchy);
            _menuButtonStates = new bool[_menuButtons.Length];
            _menuFeedback = new MenuButtonFeedback[_menuButtons.Length];
            ConfigureKeyboardNavigation();
            if (instructionsPanel != null)
                instructionsPanel.SetActive(false);

            if (enterLabButton != null)
                enterLabButton.onClick.AddListener(OnEnterLab);
            if (instructionsButton != null)
                instructionsButton.onClick.AddListener(OnShowInstructions);
            if (exitButton != null)
                exitButton.onClick.AddListener(OnExit);
            if (closeInstructionsButton != null)
                closeInstructionsButton.onClick.AddListener(OnCloseInstructions);

            SelectButton(enterLabButton);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused)
                ShowCursor();
        }

        private static void ShowCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void LateUpdate()
        {
            var events = EventSystem.current;
            if (events == null || !Application.isFocused || _startingLab)
                return;

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue() != Vector2.zero || mouse.leftButton.wasPressedThisFrame))
                _showKeyboardFocus = false;

            if (keyboard != null && (keyboard.tabKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame
                || keyboard.downArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame
                || keyboard.sKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            {
                _showKeyboardFocus = true;
            }

            if (InstructionsOpen)
            {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                    OnCloseInstructions();
                else
                    SelectButton(closeInstructionsButton);

                UpdateFocusAppearance(events);
                return;
            }

            int selectedIndex = -1;
            for (int i = 0; i < _menuButtons.Length; i++)
            {
                if (_menuButtons[i] != null && _menuButtons[i].gameObject == events.currentSelectedGameObject)
                {
                    _menuSelection = _menuButtons[i];
                    selectedIndex = i;
                    break;
                }
            }

            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
            {
                int direction = keyboard.shiftKey.isPressed ? -1 : 1;
                if (selectedIndex < 0 && direction < 0)
                    selectedIndex = 0;

                for (int i = 0; i < _menuButtons.Length; i++)
                {
                    selectedIndex = (selectedIndex + direction + _menuButtons.Length) % _menuButtons.Length;
                    if (SelectButton(_menuButtons[selectedIndex]))
                    {
                        _menuSelection = _menuButtons[selectedIndex];
                        break;
                    }
                }
            }
            else if (selectedIndex < 0 && !SelectButton(_menuSelection))
            {
                SelectButton(enterLabButton);
            }

            UpdateFocusAppearance(events);
        }

        private void UpdateFocusAppearance(EventSystem events)
        {
            GameObject selected = _showKeyboardFocus ? events.currentSelectedGameObject : null;
            for (int i = 0; i < _menuButtons.Length; i++)
                _menuFeedback[i].ShowFocus(_menuButtons[i].gameObject == selected);

            if (_closeFeedback != null)
                _closeFeedback.ShowFocus(InstructionsOpen && closeInstructionsButton.gameObject == selected);
        }

        private void ConfigureKeyboardNavigation()
        {
            for (int i = 0; i < _menuButtons.Length; i++)
            {
                var button = _menuButtons[i];
                button.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = _menuButtons[(i + _menuButtons.Length - 1) % _menuButtons.Length],
                    selectOnDown = _menuButtons[(i + 1) % _menuButtons.Length],
                };
                _menuFeedback[i] = MenuButtonFeedback.Attach(button);
            }

            if (closeInstructionsButton != null)
            {
                closeInstructionsButton.navigation = new Navigation { mode = Navigation.Mode.Explicit };
                _closeFeedback = MenuButtonFeedback.Attach(closeInstructionsButton);
            }
        }

        private static bool SelectButton(Button button)
        {
            var events = EventSystem.current;
            if (events == null || button == null || !button.IsActive() || !button.IsInteractable())
                return false;

            if (events.currentSelectedGameObject != button.gameObject)
                events.SetSelectedGameObject(button.gameObject);

            return true;
        }

        private void OnEnterLab()
        {
            if (InstructionsOpen || _startingLab || SceneFadeManager.IsTransitioning)
                return;

            // Let the scene loader report a missing scene without locking the menu.
            _startingLab = Application.CanStreamedLevelBeLoaded(levelSelectionSceneName);
            LabAudio.Play(LabCue.Click);
            SceneFadeManager.LoadScene(levelSelectionSceneName);
        }

        private void OnShowInstructions()
        {
            if (instructionsPanel == null || InstructionsOpen || _startingLab)
                return;

            for (int i = 0; i < _menuButtons.Length; i++)
            {
                var button = _menuButtons[i];
                if (button == null)
                    continue;

                _menuButtonStates[i] = button.interactable;
                button.interactable = false;
            }

            instructionsPanel.SetActive(true);
            LabAudio.Play(LabCue.Open);
            SelectButton(closeInstructionsButton);
        }

        private void OnCloseInstructions()
        {
            if (!InstructionsOpen)
                return;

            instructionsPanel.SetActive(false);
            LabAudio.Play(LabCue.Back);
            for (int i = 0; i < _menuButtons.Length; i++)
            {
                if (_menuButtons[i] != null)
                    _menuButtons[i].interactable = _menuButtonStates[i];
            }

            _menuSelection = instructionsButton;
            SelectButton(_menuSelection);
        }

        private void OnExit()
        {
            if (InstructionsOpen || _startingLab || SceneFadeManager.IsTransitioning)
                return;

            LabAudio.Play(LabCue.Back);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDestroy()
        {
            if (enterLabButton != null)
                enterLabButton.onClick.RemoveListener(OnEnterLab);
            if (instructionsButton != null)
                instructionsButton.onClick.RemoveListener(OnShowInstructions);
            if (exitButton != null)
                exitButton.onClick.RemoveListener(OnExit);
            if (closeInstructionsButton != null)
                closeInstructionsButton.onClick.RemoveListener(OnCloseInstructions);
        }
    }
}
