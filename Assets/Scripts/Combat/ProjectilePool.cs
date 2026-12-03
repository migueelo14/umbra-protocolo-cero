using System.Collections.Generic;
using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Reciclaje de balas: en vez de Instantiate/Destroy en cada disparo se desactivan y se reutilizan
    /// (menos basura y mejor rendimiento en Android). Se crea solo la primera vez que se dispara.
    /// </summary>
    public sealed class ProjectilePool : MonoBehaviour
    {
        private static ProjectilePool instance;
        private readonly Dictionary<Projectile, Stack<Projectile>> free = new Dictionary<Projectile, Stack<Projectile>>();

        /// <summary>Balas activas ahora mismo (para pruebas y depuración).</summary>
        public static int ActiveCount { get; private set; }

        public static Projectile Spawn(Projectile prefab, Vector3 position, Quaternion rotation)
        {
            if (instance == null)
            {
                instance = new GameObject("ProjectilePool").AddComponent<ProjectilePool>();
                ActiveCount = 0;
            }

            if (!instance.free.TryGetValue(prefab, out var stack))
                instance.free[prefab] = stack = new Stack<Projectile>();

            Projectile p;
            if (stack.Count > 0)
            {
                p = stack.Pop();
                p.transform.SetPositionAndRotation(position, rotation);
                p.gameObject.SetActive(true);
            }
            else
            {
                p = Instantiate(prefab, position, rotation, instance.transform);
                p.SourcePrefab = prefab;
            }
            ActiveCount++;
            return p;
        }

        public static void Release(Projectile p)
        {
            if (p == null || !p.gameObject.activeSelf) return;
            ActiveCount = Mathf.Max(0, ActiveCount - 1);
            if (instance == null || p.SourcePrefab == null)
            {
                Destroy(p.gameObject);
                return;
            }
            p.gameObject.SetActive(false);
            instance.free[p.SourcePrefab].Push(p);
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
                ActiveCount = 0;
            }
        }
    }
}
