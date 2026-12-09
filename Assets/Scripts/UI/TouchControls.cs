using UnityEngine;
using UnityEngine.InputSystem;

namespace Umbra
{
    /// <summary>
    /// Muestra los controles táctiles según el ajuste «Mostrar botones táctiles» de Opciones
    /// (por defecto: sí en Android o con pantalla táctil, no en PC) y los oculta cuando la
    /// partida no está en juego (pausa, Game Over, Victory).
    /// </summary>
    public sealed class TouchControls : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [Tooltip("Forzar los controles en PC (para probarlos con el ratón).")]
        [SerializeField] private bool showOnDesktop;

        private bool available;

        private void Start()
        {
            available = showOnDesktop || GameSettings.ShowTouchControls;
            GameSettings.Changed += OnSettings;
            Refresh();
        }

        private void OnDestroy() => GameSettings.Changed -= OnSettings;

        private void OnSettings() => available = showOnDesktop || GameSettings.ShowTouchControls;

        private void Update() => Refresh();

        private void Refresh()
        {
            bool show = available && GameController.IsPlaying;
            if (root != null && root.activeSelf != show) root.SetActive(show);
        }

        public void SetShowOnDesktop(bool value)
        {
            showOnDesktop = value;
            available = showOnDesktop || GameSettings.ShowTouchControls;
        }
    }
}
