using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Umbra
{
    /// <summary>
    /// Estado «Selected» (foco del teclado) que no depende solo del color: muestra un marco
    /// blanco de 4 px alrededor del control y lo agranda un 5 %. Al perder el foco, desaparece.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public sealed class FocusFrame : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private GameObject frame;
        [SerializeField] private float scale = 1.05f;

        private Vector3 baseScale = Vector3.one;

        private void Awake()
        {
            baseScale = transform.localScale;
            Show(false);
        }

        private void OnDisable() => Show(false);

        public void OnSelect(BaseEventData eventData) => Show(true);
        public void OnDeselect(BaseEventData eventData) => Show(false);

        private void Show(bool on)
        {
            if (frame != null) frame.SetActive(on);
            transform.localScale = on ? baseScale * scale : baseScale;
        }
    }
}
