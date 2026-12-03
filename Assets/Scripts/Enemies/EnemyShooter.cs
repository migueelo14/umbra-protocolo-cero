using UnityEngine;
using UnityEngine.AI;

namespace Umbra
{
    /// <summary>
    /// Enemy1 · Tirador: mantiene la distancia con el Player (se acerca o se aleja por el NavMesh),
    /// siempre le mira y le dispara con cadencia controlada. Avisa antes de disparar (brillo amarillo).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class EnemyShooter : MonoBehaviour
    {
        [SerializeField] private EnemyHealth health;
        [SerializeField] private HitFlash hitFlash;

        [Header("Distancia")]
        [SerializeField] private float preferredDistance = 7f;
        [SerializeField] private float distanceTolerance = 1.5f;
        [SerializeField] private float moveSpeed = 2.6f;

        [Header("Disparo")]
        [SerializeField] private Projectile bulletPrefab;
        [SerializeField] private Transform muzzle;
        [SerializeField] private float fireRange = 12f;
        [Tooltip("Segundos entre disparos (cadencia).")]
        [SerializeField] private float fireInterval = 2f;
        [Tooltip("Aviso antes de disparar (s).")]
        [SerializeField] private float telegraphTime = 0.4f;
        [SerializeField] private float bulletSpeed = 10f;
        [SerializeField] private int damage = 10;
        [SerializeField] private AudioClip shotSfx;
        [SerializeField] private AudioClip telegraphSfx;

        private NavMeshAgent agent;
        private Transform target;
        private float fireTimer;
        private float currentInterval;
        private bool telegraphing;

        public float FireInterval => currentInterval;
        public Projectile BulletPrefab => bulletPrefab;
        public int ShotsFired { get; private set; }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.speed = moveSpeed;
            agent.updateRotation = false;
            if (health == null) health = GetComponent<EnemyHealth>();
            currentInterval = fireInterval;
            fireTimer = Random.Range(0f, fireInterval * 0.5f); // no disparan todos a la vez
        }

        private void Start()
        {
            var player = FindAnyObjectByType<PlayerHealth>();
            if (player != null) target = player.transform;
        }

        /// <summary>Dificultad del nivel: multiplicador &gt; 1 = dispara más a menudo.</summary>
        public void ApplyDifficulty(float fireRateMultiplier) => currentInterval = fireInterval / Mathf.Max(0.1f, fireRateMultiplier);

        private void Update()
        {
            bool active = GameController.IsPlaying && target != null && health.IsAlive;
            if (agent.isOnNavMesh) agent.isStopped = !active;
            if (!active)
            {
                if (telegraphing && hitFlash != null) hitFlash.Clear();
                telegraphing = false;
                return;
            }

            Vector3 toPlayer = target.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            if (distance > 0.01f) transform.rotation = Quaternion.LookRotation(toPlayer);

            KeepDistance(toPlayer, distance);
            TickFire(distance);
        }

        private void KeepDistance(Vector3 toPlayer, float distance)
        {
            if (!agent.isOnNavMesh) return;
            if (distance > preferredDistance + distanceTolerance)
            {
                agent.SetDestination(target.position);
            }
            else if (distance < preferredDistance - distanceTolerance)
            {
                Vector3 away = transform.position - toPlayer.normalized * 3f;
                if (NavMesh.SamplePosition(away, out NavMeshHit hit, 2f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
            }
            else if (agent.hasPath)
            {
                agent.ResetPath();
            }
        }

        private void TickFire(float distance)
        {
            if (distance > fireRange)
            {
                fireTimer = Mathf.Min(fireTimer, currentInterval - telegraphTime - 0.05f);
                if (telegraphing && hitFlash != null) hitFlash.Clear();
                telegraphing = false;
                return;
            }

            fireTimer += Time.deltaTime;
            if (!telegraphing && fireTimer >= currentInterval - telegraphTime)
            {
                telegraphing = true;
                if (hitFlash != null) hitFlash.Hold(new Color(1f, 0.85f, 0.2f));
                AudioManager.PlaySfx(telegraphSfx, 0.35f);
            }
            if (fireTimer >= currentInterval)
            {
                fireTimer = 0f;
                telegraphing = false;
                if (hitFlash != null) hitFlash.Clear();
                Fire();
            }
        }

        /// <summary>Dispara una bala hacia el Player.</summary>
        public void Fire()
        {
            if (bulletPrefab == null || target == null) return;
            Vector3 origin = muzzle != null ? muzzle.position : transform.position + transform.forward * 0.6f;
            origin.y = Projectile.FlightHeight;
            Vector3 dir = target.position - origin;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = transform.forward;

            var bullet = ProjectilePool.Spawn(bulletPrefab, origin, Quaternion.LookRotation(dir));
            bullet.Launch(dir, bulletSpeed, damage, Team.Enemy);
            AudioManager.PlaySfx(shotSfx, 0.7f);
            ShotsFired++;
        }
    }
}
