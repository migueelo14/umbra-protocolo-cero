using UnityEngine;

namespace Umbra
{
    /// <summary>Caja de munición: suma balas a la reserva sin superar MunicionMax.</summary>
    public sealed class PickupAmmo : Pickup
    {
        [SerializeField] private int amount = 18;

        protected override bool TryApply(Collider player)
        {
            var weapon = player.GetComponentInParent<PlayerWeapon>();
            return weapon != null && weapon.AddAmmo(amount);
        }
    }
}
