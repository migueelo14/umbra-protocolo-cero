using System;

namespace Umbra.Combat.Weapons
{
    public enum ShotGate
    {
        Fired,
        Cooldown,
        Empty,
        Reloading,
    }

    /// <summary>
    /// Estado de un arma en partida (cargador, cadencia, recarga). C# puro, sin MonoBehaviour:
    /// se prueba en EditMode y no sabe nada de input, raycasts ni efectos.
    /// La pistola tiene reserva infinita; la munición limitada llegará con la economía (Hito 3).
    /// </summary>
    public sealed class WeaponRuntime
    {
        private readonly WeaponDefinition definition;
        private float nextShotTime;
        private float reloadRemaining;

        public WeaponRuntime(WeaponDefinition definition)
        {
            this.definition = definition ?? throw new ArgumentNullException(nameof(definition));
            AmmoInMagazine = definition.magazineSize;
        }

        public WeaponDefinition Definition => definition;
        public int AmmoInMagazine { get; private set; }
        public int MagazineSize => definition.magazineSize;
        public bool IsReloading { get; private set; }

        /// <summary>Instante (s) a partir del cual la cadencia permite el siguiente disparo.</summary>
        public float NextShotTime => nextShotTime;

        /// <summary>0..1 durante la recarga; 1 si no recarga.</summary>
        public float ReloadProgress => IsReloading ? 1f - reloadRemaining / definition.reloadTime : 1f;

        public event Action ReloadCompleted;

        /// <summary>Intenta gastar una bala en el instante <paramref name="now"/> (segundos).</summary>
        public ShotGate TryConsumeShot(float now)
        {
            if (IsReloading) return ShotGate.Reloading;
            if (now < nextShotTime) return ShotGate.Cooldown;
            if (AmmoInMagazine <= 0) return ShotGate.Empty;
            AmmoInMagazine--;
            nextShotTime = now + definition.ShotInterval;
            return ShotGate.Fired;
        }

        /// <summary>Empieza a recargar si hace falta. Devuelve false si ya recarga o el cargador está lleno.</summary>
        public bool StartReload()
        {
            if (IsReloading || AmmoInMagazine >= definition.magazineSize) return false;
            IsReloading = true;
            reloadRemaining = definition.reloadTime;
            return true;
        }

        /// <summary>Avanza la recarga.</summary>
        public void Tick(float deltaTime)
        {
            if (!IsReloading) return;
            reloadRemaining -= deltaTime;
            if (reloadRemaining > 0f) return;
            IsReloading = false;
            reloadRemaining = 0f;
            AmmoInMagazine = definition.magazineSize;
            ReloadCompleted?.Invoke();
        }
    }
}
