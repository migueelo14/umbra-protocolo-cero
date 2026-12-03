using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Umbra
{
    /// <summary>
    /// Pistola del Player: dispara con J (o clic izquierdo / botón táctil), cargador + reserva,
    /// recarga con R o botón táctil. Sin balas en el cargador no dispara (suena «clic»).
    /// La reserva nunca supera MunicionMax.
    /// </summary>
    public sealed class PlayerWeapon : MonoBehaviour
    {
        [Header("Disparo")]
        [SerializeField] private Projectile bulletPrefab;
        [SerializeField] private Transform muzzle;
        [SerializeField] private PlayerController controller;
        [SerializeField] private int damage = 10;
        [SerializeField] private float bulletSpeed = 24f;
        [Tooltip("Segundos entre disparos (cadencia). Mantener pulsado dispara a este ritmo.")]
        [SerializeField] private float fireInterval = 0.2f;

        [Header("Munición")]
        [SerializeField] private int magazineSize = 12;
        [Tooltip("MunicionMax: máximo de balas en la reserva.")]
        [SerializeField] private int maxReserve = 60;
        [SerializeField] private int startReserve = 36;
        [SerializeField] private float reloadTime = 1.1f;

        [Header("Efectos")]
        [SerializeField] private GameObject muzzleFlashPrefab;
        [SerializeField] private AudioClip shotSfx;
        [SerializeField] private AudioClip dryFireSfx;
        [SerializeField] private AudioClip reloadSfx;
        [SerializeField] private AudioClip reloadEndSfx;

        private float nextShotTime;
        private float reloadEndTime;

        public int Magazine { get; private set; }
        public int Reserve { get; private set; }
        public int MagazineSize => magazineSize;
        public Projectile BulletPrefab => bulletPrefab;
        public int MaxReserve => maxReserve;
        public bool IsReloading { get; private set; }
        public float ReloadProgress => IsReloading ? 1f - Mathf.Clamp01((reloadEndTime - Time.time) / reloadTime) : 0f;

        public event Action AmmoChanged;
        public event Action Fired;

        private void Awake()
        {
            if (PlayerSession.HasData)
            {
                Magazine = Mathf.Clamp(PlayerSession.Magazine, 0, magazineSize);
                Reserve = Mathf.Clamp(PlayerSession.Reserve, 0, maxReserve);
            }
            else
            {
                Magazine = magazineSize;
                Reserve = Mathf.Clamp(startReserve, 0, maxReserve);
            }
        }

        private void Update()
        {
            if (!GameController.IsPlaying) return;

            if (IsReloading && Time.time >= reloadEndTime) FinishReload();

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            bool mouseOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool mouseFire = mouse != null && !Application.isMobilePlatform && !mouseOverUi;

            bool reloadPressed = (kb != null && kb.rKey.wasPressedThisFrame) | MobileInput.ConsumePress(TouchAction.Reload);
            bool touchFirePressed = MobileInput.ConsumePress(TouchAction.Fire);
            bool firePressed = (kb != null && kb.jKey.wasPressedThisFrame)
                               || (mouseFire && mouse.leftButton.wasPressedThisFrame)
                               || touchFirePressed;
            bool fireHeld = (kb != null && kb.jKey.isPressed)
                            || (mouseFire && mouse.leftButton.isPressed)
                            || MobileInput.IsHeld(TouchAction.Fire);

            if (reloadPressed) StartReload();
            if (fireHeld || firePressed) TryFire(firePressed);
        }

        /// <summary>Intenta disparar. Devuelve true si ha salido una bala.</summary>
        public bool TryFire(bool newPress = true)
        {
            if (!GameController.IsPlaying || IsReloading || Time.time < nextShotTime) return false;

            if (Magazine <= 0)
            {
                if (newPress) AudioManager.PlaySfx(dryFireSfx);
                return false;
            }

            Magazine--;
            nextShotTime = Time.time + fireInterval;

            bool aimAssist = controller != null && !controller.UsingMouseAim;
            Vector3 dir = controller != null ? controller.GetShotDirection(aimAssist) : transform.forward;
            Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up;
            origin.y = Projectile.FlightHeight;

            if (bulletPrefab != null)
            {
                var bullet = ProjectilePool.Spawn(bulletPrefab, origin, Quaternion.LookRotation(dir));
                bullet.Launch(dir, bulletSpeed, damage, Team.Player);
            }
            if (muzzleFlashPrefab != null) Instantiate(muzzleFlashPrefab, origin, Quaternion.LookRotation(dir));
            AudioManager.PlaySfx(shotSfx, 0.8f);

            AmmoChanged?.Invoke();
            Fired?.Invoke();
            return true;
        }

        /// <summary>Empieza a recargar si hace falta y hay reserva.</summary>
        public bool StartReload()
        {
            if (!GameController.IsPlaying || IsReloading || Magazine >= magazineSize || Reserve <= 0) return false;
            IsReloading = true;
            reloadEndTime = Time.time + reloadTime;
            AudioManager.PlaySfx(reloadSfx);
            AmmoChanged?.Invoke();
            return true;
        }

        private void FinishReload()
        {
            int needed = magazineSize - Magazine;
            int moved = Mathf.Min(needed, Reserve);
            Magazine += moved;
            Reserve -= moved;
            IsReloading = false;
            AudioManager.PlaySfx(reloadEndSfx);
            AmmoChanged?.Invoke();
        }

        /// <summary>Pickup de munición: suma a la reserva sin pasar de MunicionMax.</summary>
        public bool AddAmmo(int amount)
        {
            if (amount <= 0 || Reserve >= maxReserve) return false;
            Reserve = Mathf.Min(maxReserve, Reserve + amount);
            AmmoChanged?.Invoke();
            return true;
        }
    }
}
