using System;
using System.Collections.Generic;
using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Vida de cualquier enemigo (Tirador, Corredor y también el Boss).
    /// Recibe daño de las balas del Player; al morir avisa (evento Died), suena, suelta a veces
    /// un pickup y se destruye (el Boss no se destruye: lo gestiona BossController).
    /// </summary>
    public sealed class EnemyHealth : MonoBehaviour, IDamageable
    {
        /// <summary>Enemigos vivos en la escena (ayuda de apuntado y pruebas).</summary>
        public static readonly List<EnemyHealth> Alive = new List<EnemyHealth>();

        [SerializeField] private int maxHealth = 30;
        [SerializeField] private HitFlash hitFlash;

        [Header("Muerte")]
        [SerializeField] private bool destroyOnDeath = true;
        [SerializeField] private GameObject deathVfx;
        [SerializeField] private GameObject[] dropPrefabs;
        [Range(0f, 1f)] [SerializeField] private float dropChance = 0.3f;

        [Header("Sonido")]
        [SerializeField] private AudioClip hurtSfx;
        [SerializeField] private AudioClip deathSfx;

        public int Max => maxHealth;
        public int Current { get; private set; }
        public bool IsAlive => Current > 0;
        public float Normalized => maxHealth > 0 ? (float)Current / maxHealth : 0f;

        /// <summary>(actual, máximo)</summary>
        public event Action<int, int> Damaged;
        public event Action<EnemyHealth> Died;
        /// <summary>Cualquier enemigo (o el Boss) muere: lo usa GameController para los puntos.</summary>
        public static event Action<EnemyHealth> AnyDied;

        private void Awake() => Current = maxHealth;
        private void OnEnable() { if (IsAlive && !Alive.Contains(this)) Alive.Add(this); }
        private void OnDisable() => Alive.Remove(this);

        /// <summary>Cambia la vida máxima (el spawner la sube en Nivel2) y la rellena.</summary>
        public void SetMaxHealth(int value)
        {
            maxHealth = Mathf.Max(1, value);
            Current = maxHealth;
        }

        public void TakeDamage(int amount, Vector3 sourcePosition)
        {
            if (!GameController.IsPlaying || !IsAlive || amount <= 0) return;

            Current = Mathf.Max(0, Current - amount);
            if (hitFlash != null) hitFlash.Flash(Color.white, 0.08f);
            Damaged?.Invoke(Current, maxHealth);

            if (Current == 0) Die();
            else AudioManager.PlaySfx(hurtSfx, 0.7f);
        }

        private void Die()
        {
            Alive.Remove(this);
            AudioManager.PlaySfx(deathSfx);
            if (deathVfx != null) Instantiate(deathVfx, transform.position + Vector3.up, Quaternion.identity);

            if (dropPrefabs != null && dropPrefabs.Length > 0 && UnityEngine.Random.value < dropChance)
            {
                var drop = dropPrefabs[UnityEngine.Random.Range(0, dropPrefabs.Length)];
                if (drop != null) Instantiate(drop, new Vector3(transform.position.x, 0f, transform.position.z), Quaternion.identity);
            }

            Died?.Invoke(this);
            AnyDied?.Invoke(this);
            if (destroyOnDeath) Destroy(gameObject);
        }
    }
}
