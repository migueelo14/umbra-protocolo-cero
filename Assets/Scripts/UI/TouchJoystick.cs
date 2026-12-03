using UnityEngine;
using UnityEngine.EventSystems;

namespace Umbra
{
    /// <summary>
    /// Joystick virtual para moverse en Android: el pomo sigue al dedo dentro de un círculo
    /// y la dirección resultante (0..1) se guarda en MobileInput.Move.
    /// </summary>
    public sealed class TouchJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform area;
        [SerializeField] private RectTransform knob;
        [Tooltip("Radio de recorrido del pomo en píxeles de referencia.")]
        [SerializeField] private float radius = 110f;
        [Range(0f, 0.5f)] [SerializeField] private float deadZone = 0.15f;

        public void OnPointerDown(PointerEventData e) => OnDrag(e);

        public void OnDrag(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out Vector2 local)) return;
            Vector2 offset = Vector2.ClampMagnitude(local, radius);
            knob.anchoredPosition = offset;
            Vector2 value = offset / radius;
            MobileInput.Move = value.magnitude < deadZone ? Vector2.zero : value;
        }

        public void OnPointerUp(PointerEventData e) => Release();
        private void OnDisable() => Release();

        private void Release()
        {
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            MobileInput.Move = Vector2.zero;
        }
    }
}
