using MolecularLab.Chemistry;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolecularLab.UI
{
    internal sealed class ElementTile : Button, IPointerMoveHandler
    {
        internal ElementSO Element { get; set; }

        // A moving panel can pass under a stationary mouse. Only follow intentional pointer movement.
        public void OnPointerMove(PointerEventData data)
        {
            if (IsInteractable() && data.delta.sqrMagnitude > 0 && !EventSystem.current.alreadySelecting)
                Select();
        }
    }
}
