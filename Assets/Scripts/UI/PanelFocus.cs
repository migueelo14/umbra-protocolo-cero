using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Umbra
{
    /// <summary>
    /// Al mostrarse un panel, pone el foco del teclado en su primer botón (así se juega
    /// con flechas + Intro sin ratón). Opcionalmente bloquea los botones un momento
    /// (Game Over y Victoria) para no reintentar sin querer con una tecla que se iba a pulsar
    /// en la partida.
    /// </summary>
    public sealed class PanelFocus : MonoBehaviour
    {
        [Tooltip("Botón que recibe el foco. Vacío = el primero activo.")]
        [SerializeField] private Selectable first;
        [Tooltip("Segundos (tiempo real) con los botones desactivados al aparecer.")]
        [SerializeField] private float inputLock;

        private CanvasGroup group;

        public float InputLock => inputLock;

        /// <summary>Al volver de una ventana (Opciones, Récords): foco en el botón que la abrió y sin bloqueo.</summary>
        public GameObject PreferNext { get; set; }
        public bool Locked => group != null && !group.interactable;

        private void OnEnable() => StartCoroutine(Begin());

        private IEnumerator Begin()
        {
            var prefer = PreferNext;
            PreferNext = null;
            if (prefer != null)
            {
                if (group != null) group.interactable = true;
                yield return null;
                if (prefer.activeInHierarchy)
                {
                    Select(prefer);
                    yield break;
                }
            }
            else if (inputLock > 0f)
            {
                if (group == null) group = GetComponent<CanvasGroup>();
                if (group == null) group = gameObject.AddComponent<CanvasGroup>(); // «??» no sirve con objetos de Unity
                group.interactable = false;
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                yield return new WaitForSecondsRealtime(inputLock);
                group.interactable = true;
            }
            else
            {
                yield return null; // el EventSystem ya existe en el siguiente frame
            }
            Select(first != null && first.IsActive() && first.IsInteractable() ? first.gameObject : FirstSelectable(gameObject));
        }

        /// <summary>Pone el foco en el primer control activo dentro de <paramref name="root"/>.</summary>
        public static void SelectFirst(GameObject root)
        {
            var focus = root != null ? root.GetComponent<PanelFocus>() : null;
            if (focus != null && focus.isActiveAndEnabled) return; // ya lo hace él en OnEnable
            Select(FirstSelectable(root));
        }

        private static GameObject FirstSelectable(GameObject root)
        {
            if (root == null) return null;
            foreach (var s in root.GetComponentsInChildren<Selectable>())
                if (s.IsActive() && s.IsInteractable()) return s.gameObject;
            return null;
        }

        private static void Select(GameObject go)
        {
            if (go == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(go);
        }
    }
}
