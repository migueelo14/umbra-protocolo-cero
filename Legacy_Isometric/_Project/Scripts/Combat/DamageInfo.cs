using UnityEngine;

namespace Umbra.Combat
{
    /// <summary>Hecho de daño: cuánto, dónde, desde qué dirección y quién lo causa.</summary>
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly Vector3 Point;
        public readonly Vector3 Normal;
        /// <summary>Dirección del golpe en XZ (normalizada), útil para retroceso.</summary>
        public readonly Vector3 Direction;
        public readonly GameObject Source;
        /// <summary>Retroceso en metros que el golpe intenta aplicar (cada receptor lo escala).</summary>
        public readonly float Knockback;

        public DamageInfo(float amount, Vector3 point, Vector3 normal, Vector3 direction, GameObject source, float knockback = 0f)
        {
            Knockback = knockback;
            Amount = amount;
            Point = point;
            Normal = normal;
            direction.y = 0f;
            Direction = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.zero;
            Source = source;
        }
    }

    /// <summary>Cualquier cosa que pueda recibir daño (jugador, enemigos y, más adelante, objetos).</summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(in DamageInfo info);
    }
}
