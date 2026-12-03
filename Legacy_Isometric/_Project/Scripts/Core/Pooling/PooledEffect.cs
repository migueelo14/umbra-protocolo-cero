using System;
using UnityEngine;

namespace Umbra.Core.Pooling
{
    /// <summary>
    /// Efecto visual reutilizable (muzzle flash, impactos, trazadoras). Reinicia sus partículas
    /// y luz al activarse y se devuelve solo a su pool al terminar <see cref="lifetime"/>.
    /// </summary>
    public class PooledEffect : MonoBehaviour
    {
        [Min(0.01f)] [SerializeField] private float lifetime = 0.3f;
        [Tooltip("Luz opcional que se apaga linealmente durante la vida del efecto.")]
        [SerializeField] private Light flashLight;

        private ParticleSystem[] particles;
        private float baseLightIntensity;
        private float age;
        private Action<PooledEffect> release;

        protected float Lifetime => lifetime;
        protected float Age01 => Mathf.Clamp01(age / lifetime);

        protected virtual void Awake()
        {
            particles = GetComponentsInChildren<ParticleSystem>(true);
            if (flashLight != null) baseLightIntensity = flashLight.intensity;
        }

        internal void Bind(Action<PooledEffect> releaseCallback) => release = releaseCallback;

        /// <summary>Llamado por el pool justo después de colocar y activar el efecto.</summary>
        public virtual void Play()
        {
            age = 0f;
            foreach (var ps in particles)
            {
                ps.Clear(true);
                ps.Play(true);
            }
            if (flashLight != null)
            {
                flashLight.intensity = baseLightIntensity;
                flashLight.enabled = true;
            }
        }

        protected virtual void Update()
        {
            age += Time.deltaTime;
            if (flashLight != null) flashLight.intensity = baseLightIntensity * (1f - Age01);
            if (age >= lifetime) release?.Invoke(this);
        }
    }
}
