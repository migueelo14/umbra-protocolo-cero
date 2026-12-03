using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Umbra
{
    /// <summary>Botón táctil que se puede mantener pulsado (DISPARAR, RECARGAR).</summary>
    public sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private TouchAction action;
        [SerializeField] private Image background;
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.22f);
        [SerializeField] private Color pressedColor = new Color(1f, 1f, 1f, 0.5f);

        public TouchAction Action => action;

        public void OnPointerDown(PointerEventData eventData) => SetPressed(true);
        public void OnPointerUp(PointerEventData eventData) => SetPressed(false);
        private void OnDisable() => SetPressed(false);

        /// <summary>Público para poder probarlo sin pantalla táctil.</summary>
        public void SetPressed(bool pressed)
        {
            MobileInput.SetHeld(action, pressed);
            if (background != null) background.color = pressed ? pressedColor : normalColor;
        }
    }
}
