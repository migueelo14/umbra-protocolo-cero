using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Umbra
{
    /// <summary>
    /// Con el teclado, flecha derecha = SÍ y flecha izquierda = NO en un interruptor de Opciones
    /// (igual que en los deslizadores, donde izquierda/derecha cambian el volumen).
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public sealed class ToggleArrows : MonoBehaviour, IMoveHandler
    {
        public void OnMove(AxisEventData eventData)
        {
            var toggle = GetComponent<Toggle>();
            if (!toggle.IsInteractable()) return;
            if (eventData.moveDir == MoveDirection.Right) toggle.isOn = true;
            else if (eventData.moveDir == MoveDirection.Left) toggle.isOn = false;
        }
    }
}
