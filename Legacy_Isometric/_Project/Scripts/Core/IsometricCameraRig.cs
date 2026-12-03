using UnityEngine;

namespace Umbra.Core
{
    /// <summary>
    /// Cámara ortográfica isométrica fija (sin rotación libre) con seguimiento suave del objetivo
    /// y límites en XZ para no perder la arena. Script propio: Cinemachine es opcional según la biblia.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class IsometricCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;

        [Header("Ángulo fijo")]
        [Tooltip("Inclinación hacia el suelo en grados (biblia: 40-50°).")]
        [Range(30f, 60f)] [SerializeField] private float pitch = 45f;
        [Tooltip("Giro alrededor de Y en grados. 45 = vista isométrica clásica.")]
        [SerializeField] private float yaw = 45f;
        [Tooltip("Distancia del foco a la cámara. En ortográfica no cambia el tamaño, solo evita recortes.")]
        [Min(1f)] [SerializeField] private float distance = 30f;
        [Tooltip("Mitad de la altura visible en metros (zoom).")]
        [Min(1f)] [SerializeField] private float orthographicSize = 9f;

        [Header("Seguimiento")]
        [Tooltip("Tiempo de suavizado del seguimiento (s). 0 = rígido.")]
        [Min(0f)] [SerializeField] private float smoothTime = 0.15f;

        [Header("Límites del foco (XZ)")]
        [SerializeField] private bool useBounds = true;
        [SerializeField] private Vector2 boundsMin = new Vector2(-12f, -12f);
        [SerializeField] private Vector2 boundsMax = new Vector2(12f, 12f);

        [Header("Sacudida (game feel)")]
        [Tooltip("Multiplicador global de sacudida. 0 = desactivada (accesibilidad), 1 = normal.")]
        [Range(0f, 1f)] [SerializeField] private float shakeScale = 1f;
        [Tooltip("Desplazamiento máximo en metros con trauma = 1.")]
        [Min(0f)] [SerializeField] private float shakeMaxOffset = 0.35f;
        [Tooltip("Trauma que se pierde por segundo.")]
        [Min(0.1f)] [SerializeField] private float shakeDecay = 2.5f;
        [Min(1f)] [SerializeField] private float shakeFrequency = 28f;

        private Camera cam;
        private float trauma;
        private float shakeSeed;
        private Vector3 focus;
        private Vector3 focusVelocity;

        public Quaternion ViewRotation => Quaternion.Euler(pitch, yaw, 0f);
        public Transform Target => target;

        /// <summary>Multiplicador de sacudida (0..1). Pensado para el menú de opciones.</summary>
        public float ShakeScale
        {
            get => shakeScale;
            set => shakeScale = Mathf.Clamp01(value);
        }

        /// <summary>Añade trauma (0..1). La sacudida es trauma² para que los golpes pequeños sean sutiles.</summary>
        public void AddShake(float amount)
        {
            if (amount <= 0f || shakeScale <= 0f) return;
            trauma = Mathf.Clamp01(trauma + amount);
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            shakeSeed = Random.value * 100f;
            ApplyLens();
            SnapToTarget();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = ClampFocus(target.position);
            focus = smoothTime > 0f
                ? Vector3.SmoothDamp(focus, desired, ref focusVelocity, smoothTime)
                : desired;
            if (trauma > 0f) trauma = Mathf.Max(0f, trauma - shakeDecay * Time.deltaTime);
            ApplyPose();
        }

        /// <summary>Coloca la cámara directamente sobre el objetivo, sin suavizado.</summary>
        public void SnapToTarget()
        {
            focus = target != null ? ClampFocus(target.position) : transform.position + transform.forward * distance;
            focusVelocity = Vector3.zero;
            ApplyPose();
        }

        private Vector3 ClampFocus(Vector3 p)
        {
            if (useBounds)
            {
                p.x = Mathf.Clamp(p.x, boundsMin.x, boundsMax.x);
                p.z = Mathf.Clamp(p.z, boundsMin.y, boundsMax.y);
            }
            return p;
        }

        private void ApplyLens()
        {
            if (cam == null) cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthographicSize;
        }

        private void ApplyPose()
        {
            Quaternion rot = ViewRotation;
            Vector3 offset = Vector3.zero;
            if (trauma > 0f && shakeScale > 0f && Application.isPlaying)
            {
                float t = Time.time * shakeFrequency;
                float k = trauma * trauma * shakeMaxOffset * shakeScale;
                offset = rot * new Vector3((Mathf.PerlinNoise(shakeSeed, t) * 2f - 1f) * k,
                                           (Mathf.PerlinNoise(shakeSeed + 17f, t) * 2f - 1f) * k, 0f);
            }
            transform.SetPositionAndRotation(focus - rot * Vector3.forward * distance + offset, rot);
        }

        private void OnValidate()
        {
            if (boundsMax.x < boundsMin.x) boundsMax.x = boundsMin.x;
            if (boundsMax.y < boundsMin.y) boundsMax.y = boundsMin.y;
            ApplyLens();
            if (!Application.isPlaying && target != null)
            {
                focus = ClampFocus(target.position);
                ApplyPose();
            }
        }
    }
}
