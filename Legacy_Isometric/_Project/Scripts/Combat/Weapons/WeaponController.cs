using System;
using Umbra.Player;
using UnityEngine;

namespace Umbra.Combat.Weapons
{
    public enum SurfaceKind
    {
        None,
        Environment,
        Damageable,
    }

    /// <summary>Resultado de un disparo, para presentación (VFX/SFX) y pruebas.</summary>
    public readonly struct ShotResult
    {
        public readonly Vector3 Muzzle;
        public readonly Vector3 End;
        public readonly Vector3 Normal;
        public readonly SurfaceKind Surface;
        public readonly bool Killed;

        public ShotResult(Vector3 muzzle, Vector3 end, Vector3 normal, SurfaceKind surface, bool killed)
        {
            Muzzle = muzzle;
            End = end;
            Normal = normal;
            Surface = surface;
            Killed = killed;
        }
    }

    /// <summary>
    /// Lógica de disparo del jugador: lee la intención (InputReader), consulta WeaponRuntime
    /// y resuelve el hitscan. No reproduce efectos: emite eventos que escucha WeaponFeedback.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WeaponController : MonoBehaviour
    {
        [SerializeField] private WeaponDefinition definition;
        [SerializeField] private InputReader input;
        [SerializeField] private AimController aim;
        [Tooltip("Punta del arma: origen visual de trazadora y fogonazo.")]
        [SerializeField] private Transform muzzle;
        [Tooltip("Altura del rayo de impacto sobre los pies (pecho). El rayo sale del centro del jugador para no empezar dentro de un enemigo pegado.")]
        [SerializeField] private float shotHeight = 1.05f;

        private WeaponRuntime runtime;
        private float fireRequestTime = float.NegativeInfinity;

        public WeaponRuntime Runtime => runtime;
        public WeaponDefinition Definition => definition;

        public event Action<ShotResult> Fired;
        public event Action DryFired;
        public event Action ReloadStarted;
        public event Action ReloadFinished;

        private void Awake()
        {
            if (input == null) input = GetComponent<InputReader>();
            if (aim == null) aim = GetComponent<AimController>();
            if (definition == null)
            {
                Debug.LogError($"[{nameof(WeaponController)}] Falta WeaponDefinition en {name}.", this);
                enabled = false;
                return;
            }
            runtime = new WeaponRuntime(definition);
            runtime.ReloadCompleted += () => ReloadFinished?.Invoke();
        }

        private void OnEnable()
        {
            if (input == null) return;
            input.FirePressed += OnFirePressed;
            input.ReloadPressed += OnReloadPressed;
        }

        private void OnDisable()
        {
            if (input == null) return;
            input.FirePressed -= OnFirePressed;
            input.ReloadPressed -= OnReloadPressed;
        }

        private void OnFirePressed() => fireRequestTime = Time.time;

        private void OnReloadPressed()
        {
            if (runtime.StartReload()) ReloadStarted?.Invoke();
        }

        private void Update()
        {
            runtime.Tick(Time.deltaTime);

            bool auto = definition.fireMode == FireMode.Auto;
            bool wants = auto ? input != null && input.FireHeld : !float.IsNegativeInfinity(fireRequestTime);
            if (!wants) return;

            switch (runtime.TryConsumeShot(Time.time))
            {
                case ShotGate.Fired:
                    fireRequestTime = float.NegativeInfinity;
                    Fired?.Invoke(ResolveShot());
                    break;
                case ShotGate.Empty:
                    fireRequestTime = float.NegativeInfinity;
                    DryFired?.Invoke();
                    if (definition.autoReloadOnEmpty && runtime.StartReload()) ReloadStarted?.Invoke();
                    break;
                case ShotGate.Reloading:
                    fireRequestTime = float.NegativeInfinity;
                    break;
                case ShotGate.Cooldown:
                    // Buffer: la pulsación se recuerda solo si se hizo poco antes de que el arma esté lista.
                    if (runtime.NextShotTime - fireRequestTime > definition.inputBufferTime)
                        fireRequestTime = float.NegativeInfinity;
                    break;
            }
        }

        /// <summary>Dirección horizontal de disparo hacia el punto apuntado (o el frente del personaje).</summary>
        public Vector3 AimDirection()
        {
            Vector3 dir = transform.forward;
            if (aim != null && aim.HasAimPoint)
            {
                Vector3 to = aim.AimPoint - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 1f) dir = to; // con el cursor encima del jugador, dispara al frente
            }
            dir.y = 0f;
            return dir.normalized;
        }

        private ShotResult ResolveShot()
        {
            Vector3 dir = AimDirection();
            if (definition.spreadDegrees > 0f)
                dir = Quaternion.AngleAxis(UnityEngine.Random.Range(-definition.spreadDegrees, definition.spreadDegrees), Vector3.up) * dir;

            Vector3 origin = transform.position + Vector3.up * shotHeight;
            Vector3 muzzlePos = muzzle != null ? muzzle.position : origin;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, definition.range, definition.hitMask, QueryTriggerInteraction.Ignore))
            {
                var target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    target.TakeDamage(new DamageInfo(definition.damage, hit.point, hit.normal, dir, gameObject, definition.knockback));
                    return new ShotResult(muzzlePos, hit.point, hit.normal, SurfaceKind.Damageable, !target.IsAlive);
                }
                return new ShotResult(muzzlePos, hit.point, hit.normal, SurfaceKind.Environment, false);
            }
            return new ShotResult(muzzlePos, origin + dir * definition.range, -dir, SurfaceKind.None, false);
        }
    }
}
