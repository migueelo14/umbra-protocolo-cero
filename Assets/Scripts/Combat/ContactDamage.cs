using System;
using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Daño por contacto: mientras el Player toca esta zona (trigger) recibe daño.
    /// La invulnerabilidad breve del Player limita el ritmo de golpes.
    /// </summary>
    public sealed class ContactDamage : MonoBehaviour
    {
        [SerializeField] private int damage = 10;
        [Tooltip("Si el dueño está muerto no hace daño.")]
        [SerializeField] private EnemyHealth owner;

        public int Damage { get => damage; set => damage = value; }

        /// <summary>Se ha golpeado al Player (el Boss lo usa para cortar la embestida).</summary>
        public event Action HitPlayer;

        private void OnTriggerStay(Collider other) => TryHit(other);

        private void TryHit(Collider other)
        {
            if (!enabled || (owner != null && !owner.IsAlive)) return;
            var player = other.GetComponentInParent<PlayerHealth>();
            if (player == null || !player.IsAlive) return;

            int before = player.Current;
            player.TakeDamage(damage, transform.position);
            if (player.Current < before) HitPlayer?.Invoke();
        }
    }
}
