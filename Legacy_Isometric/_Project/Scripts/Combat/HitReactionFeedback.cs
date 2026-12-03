using Umbra.Core;
using UnityEngine;

namespace Umbra.Combat
{
    /// <summary>
    /// Presentación del daño recibido: destello, sonido y sacudida de cámara opcional.
    /// Escucha a Health; no contiene reglas de juego.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HitReactionFeedback : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private RendererTint tint;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip hurtClip;
        [SerializeField] private AudioClip deathClip;
        [SerializeField] private Color flashColor = Color.white;
        [Min(0f)] [SerializeField] private float flashDuration = 0.1f;
        [Tooltip("Sacudida de cámara al recibir daño (0 = ninguna). Se usa en el jugador.")]
        [Min(0f)] [SerializeField] private float cameraShake;
        [SerializeField] private IsometricCameraRig cameraRig;

        private void Awake()
        {
            if (health == null) health = GetComponent<Health>();
            if (tint == null) tint = GetComponent<RendererTint>();
        }

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        private void OnDamaged(DamageInfo info)
        {
            if (tint != null) tint.Flash(flashColor, flashDuration);
            if (health.IsAlive && hurtClip != null) Play(hurtClip);
            if (cameraShake > 0f && cameraRig != null) cameraRig.AddShake(cameraShake);
        }

        private void OnDied(DamageInfo info)
        {
            if (deathClip != null) Play(deathClip);
        }

        private void Play(AudioClip clip)
        {
            if (audioSource == null) return;
            audioSource.pitch = Random.Range(0.93f, 1.07f);
            audioSource.PlayOneShot(clip);
        }
    }
}
