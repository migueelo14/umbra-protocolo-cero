using Umbra.Combat;
using Umbra.Enemies;
using UnityEngine;

namespace Umbra.Dev
{
    /// <summary>
    /// SOLO PARA Test_Combat: mantiene N infectados vivos para probar el combate.
    /// No es el WaveDirector (Hito 3): sin oleadas, escalado ni descansos.
    /// </summary>
    public sealed class EnemyTestSpawner : MonoBehaviour
    {
        [SerializeField] private EnemyPool pool;
        [SerializeField] private Transform player;
        [SerializeField] private Health playerHealth;
        [SerializeField] private Transform[] spawnPoints;
        [Min(0)] [SerializeField] private int maxAlive = 5;
        [Min(0f)] [SerializeField] private float initialDelay = 2f;
        [Min(0f)] [SerializeField] private float spawnInterval = 1.5f;
        [Tooltip("No usar puntos de aparición más cerca del jugador que esto (m).")]
        [Min(0f)] [SerializeField] private float minDistanceToPlayer = 9f;

        private float timer;
        private int alive;

        public bool AutoSpawn { get; set; } = true;
        public int Alive => alive;
        public int Kills { get; private set; }
        public EnemyPool Pool => pool;

        private void Awake() => timer = initialDelay;

        private void OnEnable() => pool.EnemyDied += OnEnemyDied;

        private void OnDisable() => pool.EnemyDied -= OnEnemyDied;

        private void OnEnemyDied(EnemyBrain e)
        {
            alive = Mathf.Max(0, alive - 1);
            Kills++;
        }

        private void Update()
        {
            if (!AutoSpawn || playerHealth == null || !playerHealth.IsAlive) return;
            timer -= Time.deltaTime;
            if (timer > 0f || alive >= maxAlive) return;
            timer = spawnInterval;

            Transform point = PickSpawnPoint();
            if (point != null) SpawnAt(point.position);
        }

        /// <summary>Aparece un infectado en <paramref name="position"/> (también usado por los tests).</summary>
        public EnemyBrain SpawnAt(Vector3 position)
        {
            var e = pool.Spawn(position, player, playerHealth);
            if (e != null) alive++;
            return e;
        }

        /// <summary>Quita todos los enemigos sin contarlos como bajas.</summary>
        public void DespawnAll()
        {
            pool.ReleaseAll();
            alive = 0;
        }

        private Transform PickSpawnPoint()
        {
            if (spawnPoints == null || spawnPoints.Length == 0) return null;
            int start = Random.Range(0, spawnPoints.Length);
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                var p = spawnPoints[(start + i) % spawnPoints.Length];
                if (p != null && (p.position - player.position).sqrMagnitude >= minDistanceToPlayer * minDistanceToPlayer) return p;
            }
            return null;
        }
    }
}
