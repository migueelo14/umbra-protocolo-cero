using UnityEngine;

namespace Umbra
{
    /// <summary>Todo lo que puede recibir daño: Player, enemigos y Boss.</summary>
    public interface IDamageable
    {
        bool IsAlive { get; }

        /// <param name="amount">Puntos de vida que se restan.</param>
        /// <param name="sourcePosition">Desde dónde viene el golpe (para el retroceso).</param>
        void TakeDamage(int amount, Vector3 sourcePosition);
    }
}
