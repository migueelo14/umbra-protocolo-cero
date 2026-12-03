using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Umbra.Player
{
    /// <summary>
    /// Única puerta de entrada del Input System para el jugador.
    /// Lee el mapa "Player" del asset UMBRA_InputActions y expone valores ya listos.
    /// El resto de componentes no conoce teclas ni dispositivos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string moveActionName = "Move";
        [SerializeField] private string aimActionName = "Aim";
        [SerializeField] private string fireActionName = "Fire";
        [SerializeField] private string reloadActionName = "Reload";

        private InputActionAsset runtimeActions;
        private InputActionMap map;
        private InputAction move;
        private InputAction aim;
        private InputAction fire;
        private InputAction reload;

        /// <summary>Se lanza al pulsar disparo (flanco de bajada). Útil para semiautomáticas y buffer de entrada.</summary>
        public event Action FirePressed;

        /// <summary>Se lanza al pulsar recarga.</summary>
        public event Action ReloadPressed;

        /// <summary>True mientras el botón de disparo esté mantenido (automáticas).</summary>
        public bool FireHeld => fire != null && fire.IsPressed();

        /// <summary>Dirección WASD en espacio de pantalla (x = derecha, y = arriba), magnitud ≤ 1.</summary>
        public Vector2 Move => move != null ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f) : Vector2.zero;

        /// <summary>Posición del puntero en píxeles de pantalla.</summary>
        public Vector2 PointerScreenPosition => aim != null ? aim.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>True si hay un dispositivo que alimenta el apuntado.</summary>
        public bool HasPointer => aim != null && aim.controls.Count > 0;

        private void Awake()
        {
            if (actions == null)
            {
                Debug.LogError($"[{nameof(InputReader)}] Falta asignar el InputActionAsset en {name}.", this);
                enabled = false;
                return;
            }

            // Copia propia en runtime: el asset del proyecto no guarda estado de partida
            // y cada jugador/escena empieza con acciones limpias.
            runtimeActions = Instantiate(actions);
            map = runtimeActions.FindActionMap(actionMapName, throwIfNotFound: true);
            move = map.FindAction(moveActionName, throwIfNotFound: true);
            aim = map.FindAction(aimActionName, throwIfNotFound: true);
            fire = map.FindAction(fireActionName, throwIfNotFound: true);
            reload = map.FindAction(reloadActionName, throwIfNotFound: true);
        }

        private void OnEnable()
        {
            if (map == null) return;
            fire.performed += OnFirePerformed;
            reload.performed += OnReloadPerformed;
            map.Enable();
        }

        private void OnDisable()
        {
            if (map == null) return;
            fire.performed -= OnFirePerformed;
            reload.performed -= OnReloadPerformed;
            map.Disable();
        }

        private void OnFirePerformed(InputAction.CallbackContext _) => FirePressed?.Invoke();

        private void OnReloadPerformed(InputAction.CallbackContext _) => ReloadPressed?.Invoke();

        private void OnDestroy()
        {
            if (runtimeActions != null) Destroy(runtimeActions);
        }
    }
}
