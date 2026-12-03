using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Umbra
{
    /// <summary>
    /// Respawn de enemigos: cada cierto tiempo elige un SpawnPoint y un prefab al azar
    /// (Tirador o Corredor), respetando MaxEnemiesAlive. Se para en Game Over, Victory o al empezar el Boss.
    /// Los multiplicadores hacen Nivel2 más difícil.
    /// </summary>
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private GameObject[] enemyPrefabs;
        [SerializeField] private int maxEnemiesAlive = 4;
        [SerializeField] private float spawnInterval = 3f;
        [SerializeField] private float firstSpawnDelay = 1.5f;
        [Tooltip("No aparece un enemigo a menos de esta distancia del Player (justo encima).")]
        [SerializeField] private float minDistanceToPlayer = 6f;
        [Tooltip("Ni más lejos que esto (si no, aparecería donde no se ve).")]
        [SerializeField] private float maxDistanceToPlayer = 22f;

        [Header("Dificultad")]
        [SerializeField] private float healthMultiplier = 1f;
        [SerializeField] private float fireRateMultiplier = 1f;
        [SerializeField] private float speedMultiplier = 1f;

        [Header("Efectos")]
        [SerializeField] private GameObject spawnVfx;
        [SerializeField] private AudioClip spawnSfx;

        private readonly List<EnemyHealth> alive = new List<EnemyHealth>();
        private readonly List<Transform> candidates = new List<Transform>();
        private Transform player;
        private float timer;

        public bool IsSpawning { get; private set; } = true;
        public int MaxEnemiesAlive => maxEnemiesAlive;
        public float SpawnInterval => spawnInterval;
        public float HealthMultiplier => healthMultiplier;
        public float FireRateMultiplier => fireRateMultiplier;
        public System.Collections.Generic.IReadOnlyList<GameObject> EnemyPrefabs => enemyPrefabs;
        public System.Collections.Generic.IReadOnlyList<Transform> SpawnPoints => spawnPoints;
        public int SpawnedTotal { get; private set; }

        public int AliveCount
        {
            get
            {
                alive.RemoveAll(e => e == null || !e.IsAlive);
                return alive.Count;
            }
        }

        private void Start()
        {
            var p = FindAnyObjectByType<PlayerHealth>();
            if (p != null) player = p.transform;
            timer = spawnInterval - firstSpawnDelay;
        }

        private void Update()
        {
            if (!IsSpawning || !GameController.IsPlaying) return;
            timer += Time.deltaTime;
            if (timer < spawnInterval) return;
            timer = 0f;
            if (AliveCount < maxEnemiesAlive) Spawn();
        }

        /// <summary>Crea un enemigo aleatorio en un punto aleatorio. Devuelve null si está lleno.</summary>
        public EnemyHealth Spawn()
        {
            if (AliveCount >= maxEnemiesAlive || spawnPoints == null || spawnPoints.Length == 0 || enemyPrefabs == null || enemyPrefabs.Length == 0)
                return null;

            Transform point = PickPoint();
            GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
            Vector3 pos = point.position;
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 2f, NavMesh.AllAreas)) pos = hit.position;

            GameObject go = Instantiate(prefab, pos, point.rotation);
            go.name = prefab.name;
            var health = go.GetComponent<EnemyHealth>();
            if (health != null)
            {
                health.SetMaxHealth(Mathf.RoundToInt(health.Max * healthMultiplier));
                alive.Add(health);
            }
            var shooter = go.GetComponent<EnemyShooter>();
            if (shooter != null) shooter.ApplyDifficulty(fireRateMultiplier);
            var chaser = go.GetComponent<EnemyChaser>();
            if (chaser != null) chaser.ApplyDifficulty(speedMultiplier);

            if (spawnVfx != null) Instantiate(spawnVfx, pos, Quaternion.identity);
            AudioManager.PlaySfx(spawnSfx, 0.6f);
            SpawnedTotal++;
            return health;
        }

        /// <summary>Punto aleatorio entre los que están a buena distancia del Player.</summary>
        private Transform PickPoint()
        {
            candidates.Clear();
            if (player != null)
            {
                foreach (var p in spawnPoints)
                {
                    Vector3 d = p.position - player.position;
                    d.y = 0f;
                    float dist = d.magnitude;
                    if (dist >= minDistanceToPlayer && dist <= maxDistanceToPlayer) candidates.Add(p);
                }
            }
            if (candidates.Count == 0) candidates.AddRange(spawnPoints);
            return candidates[Random.Range(0, candidates.Count)];
        }

        public void StopSpawning() => IsSpawning = false;

        public void StartSpawning()
        {
            IsSpawning = true;
            timer = 0f;
        }
    }
}
