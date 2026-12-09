using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Cámara isométrica ortográfica (ángulo fijo, estilo «survival» visto desde arriba en diagonal).
    /// Sigue al Player con suavizado en LateUpdate, con límites del nivel, y nunca lo pierde:
    /// si el Player sale del margen de pantalla la cámara salta hasta él.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;

        [Header("Ángulo fijo")]
        [Range(30f, 60f)] [SerializeField] private float pitch = 40f;
        [SerializeField] private float yaw = 45f;
        [Min(1f)] [SerializeField] private float distance = 30f;
        [Tooltip("Mitad de la altura visible en metros (zoom).")]
        [Min(1f)] [SerializeField] private float orthographicSize = 8f;

        [Header("Seguimiento")]
        [Min(0f)] [SerializeField] private float smoothTime = 0.15f;
        [Tooltip("Si el Player sale de este margen de pantalla (0-0.5), la cámara salta.")]
        [Range(0f, 0.45f)] [SerializeField] private float safeMargin = 0.06f;

        [Header("Límites del foco (XZ)")]
        [SerializeField] private Vector2 boundsMin = new Vector2(-10f, -10f);
        [SerializeField] private Vector2 boundsMax = new Vector2(10f, 10f);

        [Header("Sacudida")]
        [Min(0f)] [SerializeField] private float shakeMaxOffset = 0.35f;
        [Min(0.1f)] [SerializeField] private float shakeDecay = 2.5f;

        private Camera cam;
        private Vector3 focus;
        private Vector3 focusVelocity;
        private float trauma;

        public Quaternion ViewRotation => Quaternion.Euler(pitch, yaw, 0f);

        /// <summary>Punto al que mira la cámara en una cinemática (null = sigue al Player).</summary>
        public Vector3? FocusOverride { get; set; }

        /// <summary>Punto que seguiría la cámara ahora mismo (Player dentro de los límites).</summary>
        public Vector3 TargetFocus => target != null ? Clamp(target.position) : focus;
        public Transform Target => target;
        public Camera Camera => cam != null ? cam : cam = GetComponent<Camera>();

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthographicSize;
            SnapToTarget();
        }

        public void SetBounds(Vector2 min, Vector2 max)
        {
            boundsMin = min;
            boundsMax = max;
        }

        /// <summary>Sacudida (0..1), p. ej. al recibir daño o en la embestida del Boss.</summary>
        public void Shake(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        public void SnapToTarget()
        {
            focus = target != null ? Clamp(target.position) : transform.position + transform.forward * distance;
            focusVelocity = Vector3.zero;
            ApplyPose(Vector3.zero);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            bool cinematic = FocusOverride.HasValue;
            Vector3 desired = Clamp(cinematic ? FocusOverride.Value : target.position);
            focus = Vector3.SmoothDamp(focus, desired, ref focusVelocity, cinematic ? 0.45f : smoothTime);
            ApplyPose(Vector3.zero);

            // Garantía: el Player siempre a la vista (salvo en una cinemática).
            Vector3 vp = Camera.WorldToViewportPoint(target.position);
            if (!cinematic && (vp.x < safeMargin || vp.x > 1f - safeMargin || vp.y < safeMargin || vp.y > 1f - safeMargin))
            {
                focus = target.position;
                focusVelocity = Vector3.zero;
            }

            Vector3 shake = Vector3.zero;
            if (trauma > 0f)
            {
                trauma = Mathf.Max(0f, trauma - shakeDecay * Time.deltaTime);
                float k = trauma * trauma * shakeMaxOffset;
                shake = ViewRotation * new Vector3(Random.Range(-k, k), Random.Range(-k, k), 0f);
            }
            ApplyPose(shake);
        }

        private Vector3 Clamp(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, boundsMin.x, boundsMax.x);
            p.z = Mathf.Clamp(p.z, boundsMin.y, boundsMax.y);
            p.y = 0f;
            return p;
        }

        private void ApplyPose(Vector3 offset)
        {
            Quaternion rot = ViewRotation;
            transform.SetPositionAndRotation(focus - rot * Vector3.forward * distance + offset, rot);
        }

        /// <summary>Convierte entrada 2D de pantalla (x derecha, y arriba) en dirección XZ isométrica.</summary>
        public static Vector3 ScreenToWorldDirection(Vector2 input, Transform cameraTransform)
        {
            Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            return Vector3.ClampMagnitude(right * input.x + forward * input.y, 1f);
        }
    }
}
