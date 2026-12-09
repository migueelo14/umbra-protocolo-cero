using UnityEngine;
using UnityEngine.Events;

namespace Umbra
{
    /// <summary>
    /// Ventana «¿Volver al menú?» desde la pausa: se pierde la partida, así que se pide
    /// confirmación. El foco empieza en «Seguir jugando» (la opción segura) y Escape / Atrás
    /// equivale a «Seguir jugando».
    /// </summary>
    public sealed class ConfirmPanel : UIModal
    {
        [SerializeField] private UnityEvent onConfirm = new UnityEvent();

        public UnityEvent OnConfirm => onConfirm;

        public void Confirm()
        {
            Close();
            onConfirm.Invoke();
        }

        public void Cancel() => Close();
    }
}
