using Umbra.Combat;
using UnityEngine;

namespace Umbra.Player
{
    /// <summary>
    /// Al morir: desactiva control (movimiento, apuntado, arma) y tumba el placeholder.
    /// El reinicio de partida pertenece a RunFlow (hito posterior); en Test_Combat lo hace el overlay de desarrollo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerDeathHandler : MonoBehaviour
    {
        [SerializeField] private Health health;
        [Tooltip("Componentes que se desactivan al morir (motor, apuntado, arma...).")]
        [SerializeField] private Behaviour[] disableOnDeath;
        [SerializeField] private Transform visual;

        private float deadTime = -1f;
        private Quaternion visualBase;

        private void Awake()
        {
            if (health == null) health = GetComponent<Health>();
            if (visual != null) visualBase = visual.localRotation;
        }

        private void OnEnable() => health.Died += OnDied;

        private void OnDisable() => health.Died -= OnDied;

        private void OnDied(DamageInfo info)
        {
            foreach (var b in disableOnDeath)
                if (b != null) b.enabled = false;
            deadTime = Time.time;
        }

        private void Update()
        {
            if (deadTime < 0f || visual == null) return;
            float t = Mathf.Clamp01((Time.time - deadTime) / 0.35f);
            visual.localRotation = visualBase * Quaternion.Euler(-80f * t, 0f, 0f);
        }
    }
}
