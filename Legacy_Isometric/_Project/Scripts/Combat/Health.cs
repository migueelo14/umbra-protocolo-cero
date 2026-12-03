using System;
using UnityEngine;

namespace Umbra.Combat
{
    /// <summary>
    /// Salud reutilizable para jugador y enemigos. Solo datos y eventos de hechos
    /// (Damaged / Died); la presentación y la IA escuchan esos eventos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Health : MonoBehaviour, IDamageable
    {
        [Min(1f)] [SerializeField] private float maxHealth = 100f;

        private float current;
        private bool dead;

        public float Max => maxHealth;
        public float Current => current;
        public float Normalized => maxHealth > 0f ? current / maxHealth : 0f;
        public bool IsAlive => !dead;

        /// <summary>Daño recibido (también el golpe que mata).</summary>
        public event Action<DamageInfo> Damaged;

        /// <summary>La salud llegó a 0. Se lanza una sola vez hasta el siguiente reset.</summary>
        public event Action<DamageInfo> Died;

        private void Awake() => current = maxHealth;

        /// <summary>Restaura la salud (pooling / reinicio). Opcionalmente cambia el máximo.</summary>
        public void ResetHealth(float newMax = -1f)
        {
            if (newMax > 0f) maxHealth = newMax;
            current = maxHealth;
            dead = false;
        }

        public void TakeDamage(in DamageInfo info)
        {
            if (dead || info.Amount <= 0f) return;
            current = Mathf.Max(0f, current - info.Amount);
            Damaged?.Invoke(info);
            if (current <= 0f)
            {
                dead = true;
                Died?.Invoke(info);
            }
        }
    }
}
