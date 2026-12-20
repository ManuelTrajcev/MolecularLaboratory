using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolecularLab.UI
{
    [DisallowMultipleComponent]
    public sealed class MenuButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Button _button;
        private Graphic _graphic;
        private TextMeshProUGUI _label;
        private Color _artColor;
        private FontStyles _labelStyle;

        public static MenuButtonFeedback Attach(Button button)
        {
            var feedback = button.gameObject.AddComponent<MenuButtonFeedback>();
            feedback._button = button;
            feedback._graphic = button.targetGraphic;
            feedback._label = button.GetComponentInChildren<TextMeshProUGUI>(true);

            if (feedback._graphic != null)
                feedback._artColor = feedback._graphic.color;
            if (feedback._label != null)
                feedback._labelStyle = feedback._label.fontStyle;

            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.selectedColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.79f, 0.79f, 0.79f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            return feedback;
        }

        public void ShowFocus(bool show)
        {
            if (_label == null)
                return;

            FontStyles style = show ? _labelStyle | FontStyles.Underline : _labelStyle;
            if (_label.fontStyle != style)
                _label.fontStyle = style;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_graphic == null || !_button.IsInteractable())
                return;

            _graphic.color = _artColor * new Color(0.93f, 0.95f, 0.95f);
        }

        public void OnPointerExit(PointerEventData eventData) => ResetHover();

        private void OnDisable() => ResetHover();

        private void ResetHover()
        {
            if (_graphic != null)
                _graphic.color = _artColor;
        }
    }
}
