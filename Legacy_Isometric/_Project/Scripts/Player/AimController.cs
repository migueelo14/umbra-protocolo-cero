using UnityEngine;

namespace Umbra.Player
{
    /// <summary>
    /// Apuntado con ratón: Ray desde Camera.ScreenPointToRay contra un plano horizontal
    /// a la altura de los pies del jugador. El personaje rota solo en Y hacia ese punto.
    /// Se ejecuta en LateUpdate después de la cámara para usar su posición del frame actual.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class AimController : MonoBehaviour
    {
        [SerializeField] private PlayerMovementConfig config;
        [SerializeField] private InputReader input;
        [Tooltip("Cámara desde la que se lanza el rayo. Si está vacío se usa Camera.main.")]
        [SerializeField] private Camera aimCamera;
        [Tooltip("Marcador opcional que se coloca en el punto de apuntado (placeholder).")]
        [SerializeField] private Transform aimCursor;

        /// <summary>Último punto del suelo bajo el cursor.</summary>
        public Vector3 AimPoint { get; private set; }

        /// <summary>True si el rayo del cursor intersecta el plano del suelo.</summary>
        public bool HasAimPoint { get; private set; }

        private void Awake()
        {
            if (input == null) input = GetComponent<InputReader>();
            if (aimCamera == null) aimCamera = Camera.main;

            if (config == null)
            {
                Debug.LogError($"[{nameof(AimController)}] Falta PlayerMovementConfig en {name}.", this);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (aimCamera == null || input == null || !input.HasPointer) return;

            Vector3 feet = transform.position;
            Plane ground = new Plane(Vector3.up, feet);
            Ray ray = aimCamera.ScreenPointToRay(input.PointerScreenPosition);

            HasAimPoint = ground.Raycast(ray, out float distance);
            if (!HasAimPoint) return;

            AimPoint = ray.GetPoint(distance);

            Vector3 toTarget = AimPoint - feet;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > config.minAimDistance * config.minAimDistance)
            {
                Quaternion target = Quaternion.LookRotation(toTarget, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, config.turnSpeed * Time.deltaTime);
            }

            if (aimCursor != null)
                aimCursor.position = AimPoint + Vector3.up * 0.02f;
        }
    }
}
