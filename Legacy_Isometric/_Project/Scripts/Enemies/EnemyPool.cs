using System;
using Umbra.Combat;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Pool;

namespace Umbra.Enemies
{
    /// <summary>Pool de un tipo de enemigo. Reenvía el hecho EnemyDied a quien lo escuche.</summary>
    public sealed class EnemyPool : MonoBehaviour
    {
        [SerializeField] private EnemyBrain prefab;
        [Min(1)] [SerializeField] private int defaultCapacity = 8;
        [Min(1)] [SerializeField] private int maxSize = 40;

        private ObjectPool<EnemyBrain> pool;

        public int CountActive => pool?.CountActive ?? 0;

        /// <summary>Un enemigo de este pool ha muerto.</summary>
        public event Action<EnemyBrain> EnemyDied;

        private void Awake()
        {
            pool = new ObjectPool<EnemyBrain>(Create, _ => { }, e => e.gameObject.SetActive(false),
                e => Destroy(e.gameObject), collectionCheck: false, defaultCapacity, maxSize);
        }

        private EnemyBrain Create()
        {
            var e = Instantiate(prefab, transform);
            e.gameObject.SetActive(false);
            e.BindRelease(Release);
            e.Died += OnEnemyDied;
            return e;
        }

        private void OnEnemyDied(EnemyBrain e) => EnemyDied?.Invoke(e);

        private void Release(EnemyBrain e)
        {
            if (e.gameObject.activeSelf) pool.Release(e);
        }

        /// <summary>Coloca un enemigo sobre el NavMesh cerca de <paramref name="position"/>. Null si no hay NavMesh ahí.</summary>
        public EnemyBrain Spawn(Vector3 position, Transform target, IDamageable targetHealth)
        {
            if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                Debug.LogWarning($"[{nameof(EnemyPool)}] Sin NavMesh cerca de {position}; spawn cancelado.", this);
                return null;
            }

            var e = pool.Get();
            Vector3 look = target != null ? target.position - hit.position : Vector3.forward;
            look.y = 0f;
            e.transform.SetPositionAndRotation(hit.position, look.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(look) : Quaternion.identity);
            e.gameObject.SetActive(true);
            e.Activate(hit.position, target, targetHealth);
            return e;
        }

        /// <summary>Devuelve al pool todos los enemigos activos (reinicio / pruebas).</summary>
        public void ReleaseAll()
        {
            foreach (var e in GetComponentsInChildren<EnemyBrain>(false)) Release(e);
        }
    }
}
