using UnityEngine;
using UnityEngine.AI;

namespace Umbra
{
    /// <summary>
    /// Enemy2 · Corredor: persigue al Player por el NavMesh y le hace daño por contacto
    /// (ContactDamage en su zona de contacto).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class EnemyChaser : MonoBehaviour
    {
        [SerializeField] private EnemyHealth health;
        [SerializeField] private float speed = 3.6f;
        [Tooltip("Cada cuánto recalcula el camino (no cada frame: más barato).")]
        [SerializeField] private float repathInterval = 0.25f;

        private NavMeshAgent agent;
        private Transform target;
        private float repathTimer;

        public float Speed => agent != null ? agent.speed : speed;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.speed = speed;
            if (health == null) health = GetComponent<EnemyHealth>();
        }

        private void Start()
        {
            var player = FindAnyObjectByType<PlayerHealth>();
            if (player != null) target = player.transform;
        }

        /// <summary>Dificultad del nivel (Nivel2 más rápido).</summary>
        public void ApplyDifficulty(float speedMultiplier) => agent.speed = speed * speedMultiplier;

        private void Update()
        {
            if (!agent.isOnNavMesh) return;

            bool active = GameController.IsPlaying && target != null && health.IsAlive;
            agent.isStopped = !active;
            if (!active) return;

            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f)
            {
                agent.SetDestination(target.position);
                repathTimer = repathInterval;
            }
        }
    }
}
