using System;
using System.Collections;
using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Boss «Núcleo Mutado». Duerme hasta que el Player entra en su arena.
    /// Fase 1 (&gt;50 % HP): abanico de balas lento y embestida telegrafiada, con ventanas para disparar.
    /// Fase 2 (≤50 % HP): cambia de material, abanico más rápido y ancho, embestidas más seguidas
    /// y un ataque nuevo (anillo de balas). Al morir: SFX, se para el spawner y Victory.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public sealed class BossController : MonoBehaviour
    {
        public enum BossState { Dormant, Fighting, Telegraph, Charging, Recover, Dead }

        [Header("Referencias")]
        [SerializeField] private EnemyHealth health;
        [SerializeField] private Transform visual;
        [SerializeField] private Transform muzzle;
        [SerializeField] private Projectile bulletPrefab;
        [SerializeField] private ContactDamage contact;
        [SerializeField] private HitFlash hitFlash;
        [SerializeField] private EnemySpawner spawner;

        [Header("Arena (XZ)")]
        [SerializeField] private Vector2 arenaMin = new Vector2(-10f, -10f);
        [SerializeField] private Vector2 arenaMax = new Vector2(10f, 10f);
        [SerializeField] private float bodyRadius = 1.6f;

        [Header("Movimiento")]
        [SerializeField] private float moveSpeed = 1.6f;
        [SerializeField] private float preferredDistance = 7f;

        [Header("Abanico de balas")]
        [SerializeField] private float bulletSpeed = 8.5f;
        [SerializeField] private int bulletDamage = 12;
        [SerializeField] private float fanSpread = 60f;
        [SerializeField] private float phase1FanInterval = 2.6f;
        [SerializeField] private int phase1FanCount = 5;
        [SerializeField] private float phase2FanInterval = 1.5f;
        [SerializeField] private int phase2FanCount = 7;

        [Header("Embestida")]
        [SerializeField] private float telegraphTime = 1f;
        [SerializeField] private float chargeSpeed = 14f;
        [SerializeField] private float chargeMaxDistance = 15f;
        [SerializeField] private float recoverTime = 1.2f;
        [SerializeField] private float phase1ChargeCooldown = 7f;
        [SerializeField] private float phase2ChargeCooldown = 4.5f;
        [SerializeField] private int contactDamage = 15;
        [SerializeField] private int chargeDamage = 25;

        [Header("Fase 2")]
        [SerializeField] private Renderer[] phaseRenderers;
        [SerializeField] private Material phase2Material;
        [SerializeField] private GameObject phaseVfx;
        [SerializeField] private float ringInterval = 5f;
        [SerializeField] private int ringCount = 12;

        [Header("Sonido")]
        [SerializeField] private AudioClip roarSfx;
        [SerializeField] private AudioClip fanSfx;
        [SerializeField] private AudioClip chargeWarnSfx;
        [SerializeField] private AudioClip chargeSfx;
        [SerializeField] private AudioClip ringSfx;
        [SerializeField] private AudioClip phaseSfx;

        private Transform player;
        private CameraFollow cameraFollow;
        private BossState state = BossState.Dormant;
        private float stateTimer;
        private float fanTimer;
        private float chargeTimer;
        private float ringTimer;
        private Vector3 chargeDirection;
        private float chargeTravelled;

        public BossState State => state;
        public bool IsActive => state != BossState.Dormant;
        public bool IsPhase2 { get; private set; }
        public EnemyHealth Health => health;
        public string DisplayName => "NÚCLEO MUTADO";

        public event Action Activated;
        public event Action PhaseChanged;

        private void Awake()
        {
            if (health == null) health = GetComponent<EnemyHealth>();
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            if (contact != null)
            {
                contact.Damage = contactDamage;
                contact.HitPlayer += OnContactHit;
                contact.enabled = false;
            }
        }

        private void Start()
        {
            var p = FindAnyObjectByType<PlayerHealth>();
            if (p != null) player = p.transform;
            if (Camera.main != null) cameraFollow = Camera.main.GetComponent<CameraFollow>();
        }

        /// <summary>Despierta al Boss (lo llama BossArenaTrigger).</summary>
        public void Activate()
        {
            if (state != BossState.Dormant) return;
            SetState(BossState.Fighting);
            fanTimer = 1.5f;
            chargeTimer = phase1ChargeCooldown * 0.6f;
            ringTimer = ringInterval;
            if (contact != null) contact.enabled = true;
            AudioManager.PlaySfx(roarSfx);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayBossMusic();
            if (cameraFollow != null) cameraFollow.Shake(0.5f);
            Activated?.Invoke();
        }

        private void SetState(BossState next)
        {
            state = next;
            stateTimer = 0f;
        }

        private void Update()
        {
            if (state == BossState.Dormant || state == BossState.Dead || player == null) return;
            if (!GameController.IsPlaying) return;

            float dt = Time.deltaTime;
            stateTimer += dt;
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;

            switch (state)
            {
                case BossState.Fighting:
                    Face(toPlayer);
                    if (toPlayer.magnitude > preferredDistance) Move(toPlayer.normalized * moveSpeed * dt);
                    TickAttacks(dt, toPlayer);
                    break;

                case BossState.Telegraph:
                    Face(toPlayer);
                    chargeDirection = toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : transform.forward;
                    if (cameraFollow != null) cameraFollow.Shake(0.6f * dt);
                    if (stateTimer >= telegraphTime) BeginCharge();
                    break;

                case BossState.Charging:
                    float step = chargeSpeed * dt;
                    bool blocked = !Move(chargeDirection * step);
                    chargeTravelled += step;
                    if (blocked || chargeTravelled >= chargeMaxDistance) EndCharge();
                    break;

                case BossState.Recover:
                    if (stateTimer >= recoverTime) SetState(BossState.Fighting);
                    break;
            }
        }

        private void TickAttacks(float dt, Vector3 toPlayer)
        {
            fanTimer -= dt;
            if (fanTimer <= 0f)
            {
                FireFan(toPlayer, IsPhase2 ? phase2FanCount : phase1FanCount);
                fanTimer = IsPhase2 ? phase2FanInterval : phase1FanInterval;
            }

            if (IsPhase2)
            {
                ringTimer -= dt;
                if (ringTimer <= 0f)
                {
                    FireRing(ringCount);
                    ringTimer = ringInterval;
                }
            }

            chargeTimer -= dt;
            if (chargeTimer <= 0f)
            {
                chargeTimer = IsPhase2 ? phase2ChargeCooldown : phase1ChargeCooldown;
                SetState(BossState.Telegraph);
                if (hitFlash != null) hitFlash.Hold(new Color(1f, 0.45f, 0.05f));
                AudioManager.PlaySfx(chargeWarnSfx);
            }
        }

        private void BeginCharge()
        {
            if (hitFlash != null) hitFlash.Clear();
            if (contact != null) contact.Damage = chargeDamage;
            chargeTravelled = 0f;
            AudioManager.PlaySfx(chargeSfx);
            SetState(BossState.Charging);
        }

        private void EndCharge()
        {
            if (contact != null) contact.Damage = contactDamage;
            if (cameraFollow != null) cameraFollow.Shake(0.4f);
            SetState(BossState.Recover); // ventana para dispararle
        }

        private void OnContactHit()
        {
            if (state == BossState.Charging) EndCharge();
        }

        /// <summary>Abanico de balas centrado en el Player.</summary>
        public void FireFan(Vector3 toPlayer, int count)
        {
            Vector3 baseDir = toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : transform.forward;
            float step = count > 1 ? fanSpread / (count - 1) : 0f;
            float start = -fanSpread * 0.5f;
            for (int i = 0; i < count; i++)
                Shoot(Quaternion.Euler(0f, start + step * i, 0f) * baseDir);
            AudioManager.PlaySfx(fanSfx);
        }

        /// <summary>Fase 2: anillo de balas en todas las direcciones.</summary>
        public void FireRing(int count)
        {
            for (int i = 0; i < count; i++)
                Shoot(Quaternion.Euler(0f, 360f / count * i, 0f) * Vector3.forward);
            AudioManager.PlaySfx(ringSfx);
        }

        private void Shoot(Vector3 dir)
        {
            if (bulletPrefab == null) return;
            Vector3 origin = (muzzle != null ? muzzle.position : transform.position) + dir * bodyRadius;
            origin.y = Projectile.FlightHeight;
            var b = ProjectilePool.Spawn(bulletPrefab, origin, Quaternion.LookRotation(dir));
            b.Launch(dir, bulletSpeed, bulletDamage, Team.Enemy);
        }

        private void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 180f * Time.deltaTime);
        }

        /// <summary>Mueve dentro de la arena. Devuelve false si ha chocado con el borde.</summary>
        private bool Move(Vector3 delta)
        {
            Vector3 p = transform.position + delta;
            Vector3 clamped = p;
            clamped.x = Mathf.Clamp(p.x, arenaMin.x + bodyRadius, arenaMax.x - bodyRadius);
            clamped.z = Mathf.Clamp(p.z, arenaMin.y + bodyRadius, arenaMax.y - bodyRadius);
            transform.position = clamped;
            return (clamped - p).sqrMagnitude < 0.0001f;
        }

        private void OnDamaged(int current, int max)
        {
            if (!IsPhase2 && health.Normalized <= 0.5f && health.IsAlive) EnterPhase2();
        }

        private void EnterPhase2()
        {
            IsPhase2 = true;
            if (phase2Material != null && phaseRenderers != null)
                foreach (var r in phaseRenderers)
                    if (r != null) r.sharedMaterial = phase2Material;
            if (phaseVfx != null) Instantiate(phaseVfx, transform.position + Vector3.up * 2f, Quaternion.identity);
            AudioManager.PlaySfx(phaseSfx);
            if (cameraFollow != null) cameraFollow.Shake(0.7f);
            fanTimer = 0.8f;
            ringTimer = 1.5f;
            PhaseChanged?.Invoke();
        }

        private void OnDied(EnemyHealth _)
        {
            SetState(BossState.Dead);
            if (contact != null) contact.enabled = false;
            if (hitFlash != null) hitFlash.Clear();
            if (spawner != null) spawner.StopSpawning();
            if (cameraFollow != null) cameraFollow.Shake(1f);
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            if (GameController.Instance != null) GameController.Instance.Victory();
            StartCoroutine(Sink());
        }

        private IEnumerator Sink()
        {
            Vector3 start = transform.position;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                transform.position = start + Vector3.down * (t * 1.5f);
                if (visual != null) visual.localRotation = Quaternion.Euler(Mathf.Sin(t * 40f) * 4f * (2f - t), 0f, 0f);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDied;
            }
        }
    }
}
