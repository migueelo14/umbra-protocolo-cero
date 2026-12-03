using UnityEngine;

namespace Umbra
{
    /// <summary>Botiquín: suma vida sin superar VidaMax.</summary>
    public sealed class PickupHealth : Pickup
    {
        [SerializeField] private int amount = 25;

        protected override bool TryApply(Collider player)
        {
            var health = player.GetComponentInParent<PlayerHealth>();
            return health != null && health.Heal(amount);
        }
    }
}
