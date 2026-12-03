using UnityEngine;
using UnityEngine.Pool;

namespace Umbra.Core.Pooling
{
    /// <summary>
    /// Pool de un tipo de efecto (evita picos de Instantiate/Destroy al disparar).
    /// Vive en la escena (objeto "Pools") y se referencia de forma explícita desde quien lo usa.
    /// </summary>
    public sealed class EffectPool : MonoBehaviour
    {
        [SerializeField] private PooledEffect prefab;
        [Min(1)] [SerializeField] private int defaultCapacity = 8;
        [Min(1)] [SerializeField] private int maxSize = 32;

        private ObjectPool<PooledEffect> pool;

        public int CountActive => pool?.CountActive ?? 0;

        private void Awake()
        {
            pool = new ObjectPool<PooledEffect>(Create, OnGet, OnRelease, e => Destroy(e.gameObject),
                collectionCheck: false, defaultCapacity, maxSize);
        }

        private PooledEffect Create()
        {
            var e = Instantiate(prefab, transform);
            e.gameObject.SetActive(false);
            e.Bind(Release);
            return e;
        }

        private static void OnGet(PooledEffect e) { }

        private static void OnRelease(PooledEffect e) => e.gameObject.SetActive(false);

        private void Release(PooledEffect e)
        {
            if (e.gameObject.activeSelf) pool.Release(e);
        }

        /// <summary>Saca un efecto del pool, lo coloca y lo reproduce.</summary>
        public T Spawn<T>(Vector3 position, Quaternion rotation) where T : PooledEffect
        {
            var e = pool.Get();
            e.transform.SetPositionAndRotation(position, rotation);
            e.gameObject.SetActive(true);
            e.Play();
            return e as T;
        }

        public PooledEffect Spawn(Vector3 position, Quaternion rotation) => Spawn<PooledEffect>(position, rotation);
    }
}
