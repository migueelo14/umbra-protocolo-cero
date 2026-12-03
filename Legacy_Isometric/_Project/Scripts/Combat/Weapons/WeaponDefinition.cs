using UnityEngine;

namespace Umbra.Combat.Weapons
{
    public enum FireMode
    {
        /// <summary>Un disparo por pulsación.</summary>
        SemiAuto,
        /// <summary>Dispara mientras se mantiene el botón.</summary>
        Auto,
    }

    /// <summary>
    /// Parámetros de un arma (datos, no lógica). Un asset por arma en ScriptableObjects/Weapons.
    /// </summary>
    [CreateAssetMenu(fileName = "WD_NewWeapon", menuName = "UMBRA/Weapons/Weapon Definition")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [Header("Identidad")]
        public string displayName = "Pistola";

        [Header("Disparo")]
        public FireMode fireMode = FireMode.SemiAuto;
        [Min(1f)] public float damage = 25f;
        [Tooltip("Cadencia máxima en disparos por minuto.")]
        [Min(1f)] public float roundsPerMinute = 300f;
        [Tooltip("Alcance del hitscan en metros.")]
        [Min(1f)] public float range = 40f;
        [Tooltip("Desviación aleatoria máxima en grados (plano XZ).")]
        [Range(0f, 20f)] public float spreadDegrees = 0.6f;
        [Tooltip("Capas que puede impactar el disparo (nunca la del jugador).")]
        public LayerMask hitMask = ~0;
        [Tooltip("Una pulsación hecha hasta este tiempo (s) antes de que acabe la cadencia sale en cuanto el arma está lista; antes, se ignora.")]
        [Range(0f, 0.3f)] public float inputBufferTime = 0.12f;

        [Header("Munición")]
        [Min(1)] public int magazineSize = 12;
        [Min(0.05f)] public float reloadTime = 1.1f;
        [Tooltip("Al apretar el gatillo sin balas: clic en vacío y recarga automática.")]
        public bool autoReloadOnEmpty = true;

        [Header("Impacto")]
        [Tooltip("Retroceso aplicado al objetivo en metros.")]
        [Min(0f)] public float knockback = 0.35f;

        [Header("Feedback")]
        [Range(0f, 1f)] public float cameraShakePerShot = 0.12f;
        public AudioClip shotClip;
        public AudioClip dryFireClip;
        public AudioClip reloadStartClip;
        public AudioClip reloadEndClip;
        public AudioClip impactEnvironmentClip;
        public AudioClip impactFleshClip;

        /// <summary>Segundos mínimos entre disparos.</summary>
        public float ShotInterval => 60f / roundsPerMinute;
    }
}
