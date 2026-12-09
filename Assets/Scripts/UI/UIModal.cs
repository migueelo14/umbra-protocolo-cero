using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Umbra
{
    /// <summary>
    /// Ventanas que se abren encima de otra (Opciones, Récords, «¿Volver al menú?»).
    /// Al abrir una se oculta la de debajo y, al cerrarla (Volver, Escape o Atrás en Android),
    /// se vuelve exactamente a la pantalla desde la que se abrió, con su botón seleccionado.
    /// </summary>
    public abstract class UIModal : MonoBehaviour
    {
        private static readonly List<UIModal> Stack = new List<UIModal>();

        /// <summary>La ventana de arriba, o null si no hay ninguna abierta.</summary>
        public static UIModal Top => Stack.Count > 0 ? Stack[Stack.Count - 1] : null;

        private GameObject returnTo;
        private GameObject returnSelection;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>Abre la ventana encima de <paramref name="from"/> (que se oculta).</summary>
        public void Open(GameObject from)
        {
            if (IsOpen) return;
            returnTo = from;
            returnSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (returnTo != null) returnTo.SetActive(false);
            gameObject.SetActive(true);
            Stack.Add(this);
            OnOpened();
            PanelFocus.SelectFirst(gameObject);
        }

        /// <summary>Cierra y vuelve a la pantalla anterior.</summary>
        public void Close()
        {
            if (!IsOpen) return;
            Stack.Remove(this);
            gameObject.SetActive(false);
            var focus = returnTo != null ? returnTo.GetComponent<PanelFocus>() : null;
            if (focus != null)
            {
                focus.PreferNext = returnSelection;
                returnTo.SetActive(true);
            }
            else if (returnTo != null) returnTo.SetActive(true);
            if (focus == null && EventSystem.current != null)
            {
                if (returnSelection != null && returnSelection.activeInHierarchy) EventSystem.current.SetSelectedGameObject(returnSelection);
                else if (returnTo != null) PanelFocus.SelectFirst(returnTo);
            }
        }

        /// <summary>Escape / Atrás: por defecto, cerrar.</summary>
        public virtual void Back() => Close();

        protected virtual void OnOpened() { }

        protected virtual void OnDestroy() => Stack.Remove(this);

        /// <summary>Al cambiar de escena no queda ninguna ventana abierta.</summary>
        public static void ClearAll() => Stack.Clear();
    }
}
