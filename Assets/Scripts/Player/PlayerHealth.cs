using System;
using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Vida del Player (VidaMax y vida actual). Recibe daño de balas enemigas y contactos,
    /// se cura con pickups sin pasar de VidaMax y, al llegar a 0, llama a GameController.GameOver() una vez.
    /// </summary>
    public sealed class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 100;
        [Tooltip("Tiempo invulnerable tras un golpe (evita perder toda la vida en un contacto).")]
        [SerializeField] private float invulnerableTime = 0.6f;
        [SerializeField] private float knockbackForce = 7f;

        [Header("Referencias")]
        [SerializeField] private PlayerController controller;
        [SerializeField] private PlayerWeapon weapon;
        [SerializeField] private HitFlash hitFlash;
        [SerializeField] private Transform visual;

        [Header("Sonido")]
        [SerializeField] private AudioClip hurtSfx;
        [SerializeField] private AudioClip deathSfx;

        private float invulnerableUntil;
        private bool deathReported;

        public int Max => maxHealth;
        public int Current { get; private set; }
        public bool IsAlive => Current > 0;
        /// <summary>Saltando: las balas enemigas no le dan (sí el contacto con los enemigos).</summary>
        public bool IsAirborne => controller != null && controller.IsAirborne;
        public float Normalized => maxHealth > 0 ? (float)Current / maxHealth : 0f;

        /// <summary>(actual, máximo)</summary>
        public event Action<int, int> Changed;
        public event Action Died;

        private void Awake()
        {
            Current = PlayerSession.HasData ? Mathf.Clamp(PlayerSession.Health, 1, maxHealth) : maxHealth;
        }

        public void TakeDamage(int amount, Vector3 sourcePosition)
        {
            if (!GameController.IsPlaying || !IsAlive || amount <= 0) return;
            if (Time.time < invulnerableUntil) return;

            Current = Mathf.Max(0, Current - amount);
            invulnerableUntil = Time.time + invulnerableTime;
            Changed?.Invoke(Current, maxHealth);

            if (hitFlash != null) hitFlash.Flash(new Color(1f, 0.15f, 0.1f), 0.12f);
            if (controller != null) controller.Knockback(transform.position - sourcePosition, knockbackForce);
            var follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (follow != null) follow.Shake(0.35f);

            if (Current == 0) Die();
            else AudioManager.PlaySfx(hurtSfx);
        }

        /// <summary>Suma vida sin superar VidaMax. Devuelve false si ya estaba llena.</summary>
        public bool Heal(int amount)
        {
            if (!IsAlive || amount <= 0 || Current >= maxHealth) return false;
            Current = Mathf.Min(maxHealth, Current + amount);
            Changed?.Invoke(Current, maxHealth);
            return true;
        }

        private void Die()
        {
            if (deathReported) return;
            deathReported = true;
            AudioManager.PlaySfx(deathSfx);
            if (controller != null) controller.enabled = false;
            if (weapon != null) weapon.enabled = false;
            if (visual != null) visual.localRotation *= Quaternion.Euler(-80f, 0f, 0f);
            Died?.Invoke();
            if (GameController.Instance != null) GameController.Instance.GameOver();
        }
    }
}
