using UnityEngine;

namespace Umbra.Player
{
    /// <summary>
    /// Movimiento del jugador en el plano XZ, relativo a la cámara.
    /// Usa CharacterController: colisiones con paredes sin física rígida, control preciso
    /// y sin empujes inesperados; encaja con un shooter de arena con cámara fija.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private PlayerMovementConfig config;
        [SerializeField] private InputReader input;
        [Tooltip("Cámara de referencia para 'adelante'. Si está vacío se usa Camera.main.")]
        [SerializeField] private Transform cameraTransform;

        private CharacterController controller;
        private Vector3 planarVelocity;
        private float verticalVelocity;

        /// <summary>Velocidad horizontal actual (m/s).</summary>
        public Vector3 PlanarVelocity => planarVelocity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (input == null) input = GetComponent<InputReader>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            if (config == null)
            {
                Debug.LogError($"[{nameof(PlayerMotor)}] Falta PlayerMovementConfig en {name}.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector2 raw = input != null ? input.Move : Vector2.zero;

            Vector3 desired = CameraRelative(raw, cameraTransform) * config.moveSpeed;
            float rate = desired.sqrMagnitude >= planarVelocity.sqrMagnitude ? config.acceleration : config.deceleration;
            planarVelocity = Vector3.MoveTowards(planarVelocity, desired, rate * dt);

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f; // pegado al suelo
            else
                verticalVelocity += config.gravity * dt;

            controller.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);
        }

        /// <summary>
        /// Convierte una entrada 2D (x = derecha, y = arriba en pantalla) en una dirección XZ
        /// alineada con la cámara. Magnitud limitada a 1 (diagonal normalizada).
        /// </summary>
        public static Vector3 CameraRelative(Vector2 input, Transform cam)
        {
            Vector3 forward = cam != null ? cam.forward : Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f && cam != null)
            {
                // Cámara mirando en vertical: usar su "arriba" como adelante.
                forward = cam.up;
                forward.y = 0f;
            }
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            forward.Normalize();

            Vector3 right = new Vector3(forward.z, 0f, -forward.x); // Cross(up, forward)
            Vector3 dir = right * input.x + forward * input.y;
            return Vector3.ClampMagnitude(dir, 1f);
        }
    }
}
