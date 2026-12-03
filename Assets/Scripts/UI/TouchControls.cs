using UnityEngine;
using UnityEngine.InputSystem;

namespace Umbra
{
    /// <summary>
    /// Muestra los controles táctiles en Android (o si hay pantalla táctil) y los oculta
    /// cuando la partida no está en juego (pausa, Game Over, Victory).
    /// </summary>
    public sealed class TouchControls : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [Tooltip("Forzar los controles en PC (para probarlos con el ratón).")]
        [SerializeField] private bool showOnDesktop;

        private bool available;

        private void Start()
        {
            available = showOnDesktop || Application.isMobilePlatform || Touchscreen.current != null;
            Refresh();
        }

        private void Update() => Refresh();

        private void Refresh()
        {
            bool show = available && GameController.IsPlaying;
            if (root != null && root.activeSelf != show) root.SetActive(show);
        }

        public void SetShowOnDesktop(bool value)
        {
            showOnDesktop = value;
            available = showOnDesktop || Application.isMobilePlatform || Touchscreen.current != null;
        }
    }
}
