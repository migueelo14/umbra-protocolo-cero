using UnityEngine;
using UnityEngine.InputSystem;

namespace Umbra
{
    /// <summary>
    /// Movimiento del Player en el suelo (plano XZ) con vista isométrica.
    /// PC: WASD o flechas, se apunta con el ratón. Android: joystick virtual y el Player mira
    /// hacia donde se mueve (con ayuda de apuntado al disparar).
    /// Rigidbody con Freeze Position Y y Freeze Rotation: no cae ni vuelca; las paredes lo frenan.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Movimiento")]
        [SerializeField] private float moveSpeed = 5.5f;
        [SerializeField] private Transform cameraTransform;

        [Header("Dirección")]
        [Tooltip("Pieza visual que gira hacia donde mira el Player (lleva el arma).")]
        [SerializeField] private Transform visual;
        [Tooltip("Dirección inicial al empezar el nivel.")]
        [SerializeField] private Vector3 initialFacing = new Vector3(1f, 0f, 0f);
        [SerializeField] private float turnSpeed = 900f;
        [SerializeField] private bool aimWithMouse = true;
        [Tooltip("Marcador del suelo bajo el ratón (opcional).")]
        [SerializeField] private Transform aimCursor;

        [Header("Salto (Espacio / botón SALTAR)")]
        [Tooltip("Altura máxima del salto (solo se eleva el modelo; el Rigidbody sigue en el suelo).")]
        [SerializeField] private float jumpHeight = 1.3f;
        [SerializeField] private float jumpTime = 0.55f;
        [SerializeField] private float jumpCooldown = 0.15f;
        [SerializeField] private AudioClip jumpSfx;

        [Header("Ayuda de apuntado (táctil)")]
        [SerializeField] private float aimAssistRange = 10f;
        [SerializeField] private float aimAssistAngle = 70f;

        private Rigidbody rb;
        private Vector3 moveDirection;
        private Vector3 knockback;
        private bool jumping;
        private float jumpStart, nextJumpAt;
        private Vector3 visualRest;

        /// <summary>En el aire: las balas enemigas le pasan por debajo.</summary>
        public bool IsAirborne => jumping;

        /// <summary>Dirección hacia la que mira y dispara (XZ, normalizada).</summary>
        public Vector3 Facing { get; private set; }
        public Vector3 MoveDirection => moveDirection;
        public bool UsingMouseAim => AimOverride == null && AimPoint == null && aimWithMouse && Mouse.current != null && !Application.isMobilePlatform;

        /// <summary>Dirección de mirada impuesta por código (modo demo). Null = ratón o movimiento.</summary>
        public Vector3? AimOverride { get; set; }

        /// <summary>Punto del suelo al que apuntar, con la mira visible, como el ratón (modo demo).</summary>
        public Vector3? AimPoint { get; set; }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.sleepThreshold = 0f; // nunca «duerme»: los triggers de contacto siempre lo detectan
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            Vector3 f = initialFacing;
            f.y = 0f;
            Facing = f.sqrMagnitude > 0.001f ? f.normalized : Vector3.right;
            if (visual != null) visual.rotation = Quaternion.LookRotation(Facing);
        }

        private void Update()
        {
            if (!GameController.IsPlaying)
            {
                moveDirection = Vector3.zero;
                if (aimCursor != null) aimCursor.gameObject.SetActive(false);
                return;
            }

            moveDirection = CameraFollow.ScreenToWorldDirection(ReadMoveInput(), cameraTransform);
            UpdateJump();

            bool mouseAim = UsingMouseAim && TryAimAtMouse();
            if (AimPoint.HasValue)
            {
                // Apuntado a un punto del suelo (como el ratón), con la mira visible.
                Vector3 p = AimPoint.Value;
                Vector3 to = p - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.04f) Facing = to.normalized;
                if (aimCursor != null) aimCursor.position = new Vector3(p.x, 0.03f, p.z);
                mouseAim = true;
            }
            else if (AimOverride.HasValue)
            {
                Vector3 a = AimOverride.Value;
                a.y = 0f;
                if (a.sqrMagnitude > 0.001f) Facing = a.normalized;
            }
            else if (!mouseAim && moveDirection.sqrMagnitude > 0.01f) Facing = moveDirection.normalized;
            if (aimCursor != null) aimCursor.gameObject.SetActive(mouseAim);

            if (visual != null)
                visual.rotation = Quaternion.RotateTowards(visual.rotation, Quaternion.LookRotation(Facing), turnSpeed * Time.deltaTime);
        }

        private void FixedUpdate()
        {
            Vector3 velocity = moveDirection * moveSpeed + knockback;
            velocity.y = 0f;
            rb.linearVelocity = velocity;
            knockback = Vector3.MoveTowards(knockback, Vector3.zero, 40f * Time.fixedDeltaTime);
        }

        /// <summary>
        /// Salto corto: Espacio en PC o el botón SALTAR en Android. Sube el modelo con una
        /// parábola (el Rigidbody tiene la Y congelada) y mientras está en el aire esquiva las balas.
        /// </summary>
        private void UpdateJump()
        {
            var kb = Keyboard.current;
            bool pressed = (kb != null && kb.spaceKey.wasPressedThisFrame) | MobileInput.ConsumePress(TouchAction.Jump);
            if (pressed && !jumping && Time.time >= nextJumpAt) StartJump();
            if (!jumping || visual == null) return;

            float k = (Time.time - jumpStart) / jumpTime;
            if (k >= 1f)
            {
                jumping = false;
                nextJumpAt = Time.time + jumpCooldown;
                visual.localPosition = visualRest;
                return;
            }
            visual.localPosition = visualRest + Vector3.up * (4f * jumpHeight * k * (1f - k));
        }

        private void OnDisable()
        {
            // Si muere en pleno salto, el modelo vuelve al suelo.
            if (jumping && visual != null) visual.localPosition = visualRest;
            jumping = false;
        }

        public void StartJump()
        {
            if (jumping) return;
            jumping = true;
            jumpStart = Time.time;
            if (visual != null) visualRest = new Vector3(visual.localPosition.x, 0f, visual.localPosition.z);
            AudioManager.PlaySfx(jumpSfx, 0.8f);
        }

        /// <summary>Teclado (WASD / flechas) + joystick táctil, en coordenadas de pantalla.</summary>
        public static Vector2 ReadMoveInput()
        {
            Vector2 v = MobileInput.Move;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1f;
            }
            return Vector2.ClampMagnitude(v, 1f);
        }

        private bool TryAimAtMouse()
        {
            if (cameraTransform == null) return false;
            var cam = cameraTransform.GetComponent<Camera>();
            if (cam == null) return false;

            Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            Plane ground = new Plane(Vector3.up, transform.position);
            if (!ground.Raycast(ray, out float d)) return false;

            Vector3 point = ray.GetPoint(d);
            Vector3 to = point - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.04f) Facing = to.normalized;
            if (aimCursor != null) aimCursor.position = new Vector3(point.x, 0.03f, point.z);
            return true;
        }

        /// <summary>Dirección del disparo. Con ayuda de apuntado busca al enemigo vivo más cercano delante.</summary>
        public Vector3 GetShotDirection(bool useAimAssist)
        {
            if (!useAimAssist) return Facing;

            EnemyHealth best = null;
            float bestDistance = aimAssistRange;
            float minDot = Mathf.Cos(aimAssistAngle * Mathf.Deg2Rad);
            foreach (var enemy in EnemyHealth.Alive)
            {
                Vector3 to = enemy.transform.position - transform.position;
                to.y = 0f;
                float dist = to.magnitude;
                if (dist < 0.01f || dist > bestDistance) continue;
                if (Vector3.Dot(Facing, to / dist) < minDot) continue;
                best = enemy;
                bestDistance = dist;
            }
            if (best == null) return Facing;

            Vector3 dir = best.transform.position - transform.position;
            dir.y = 0f;
            Facing = dir.normalized;
            if (visual != null) visual.rotation = Quaternion.LookRotation(Facing);
            return Facing;
        }

        /// <summary>Empujón al recibir daño.</summary>
        public void Knockback(Vector3 direction, float force)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) return;
            knockback = direction.normalized * force;
        }

        /// <summary>Para pruebas: fija la dirección de mirada.</summary>
        public void SetFacing(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) return;
            Facing = direction.normalized;
            if (visual != null) visual.rotation = Quaternion.LookRotation(Facing);
        }
    }
}
