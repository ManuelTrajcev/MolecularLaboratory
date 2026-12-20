using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolecularLab.UI
{
    // Pointer input supports a continuous drag or a pick followed by a second click.
    // Submit uses Button.onClick for a direct, keyboard-accessible placement.
    internal sealed class BenchPiece : Button
    {
        internal Action<Vector2> Press;
        internal Action<Vector2> Release;

        public override void OnPointerDown(PointerEventData data)
        {
            base.OnPointerDown(data);
            if (IsInteractable() && data.button == PointerEventData.InputButton.Left)
                Press?.Invoke(data.position);
        }

        public override void OnPointerUp(PointerEventData data)
        {
            base.OnPointerUp(data);
            if (data.button == PointerEventData.InputButton.Left)
                Release?.Invoke(data.position);
        }

        public override void OnPointerClick(PointerEventData data) { }
    }
}
