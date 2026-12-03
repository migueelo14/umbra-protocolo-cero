using Umbra.Combat;
using UnityEngine;

namespace Umbra.Enemies
{
    /// <summary>
    /// Ataque cuerpo a cuerpo en tres fases: telegrafiado → golpe → recuperación.
    /// No tiene Update propio: lo avanza EnemyBrain para que el orden sea explícito.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyMeleeAttack : MonoBehaviour
    {
        private enum Phase { Idle, Windup, Recover }

        [SerializeField] private RendererTint tint;
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Visual que se hincha durante el telegrafiado.")]
        [SerializeField] private Transform visual;

        private EnemyDefinition definition;
        private Phase phase;
        private float timer;
        private Vector3 visualBaseScale = Vector3.one;

        public bool IsBusy => phase != Phase.Idle;
        public bool IsWindingUp => phase == Phase.Windup;

        private void Awake()
        {
            if (tint == null) tint = GetComponent<RendererTint>();
            if (visual != null) visualBaseScale = visual.localScale;
        }

        public void Configure(EnemyDefinition def) => definition = def;

        public void Begin()
        {
            phase = Phase.Windup;
            timer = definition.attackWindup;
            Play(definition.windupClip);
        }

        public void Cancel()
        {
            phase = Phase.Idle;
            if (tint != null) tint.SetTelegraph(0f);
            if (visual != null) visual.localScale = visualBaseScale;
        }

        /// <summary>Avanza el ataque. Devuelve true mientras siga ocupado.</summary>
        public bool Tick(float dt, Transform self, Transform target, IDamageable targetHealth)
        {
            if (phase == Phase.Idle) return false;
            timer -= dt;

            if (phase == Phase.Windup)
            {
                float k = definition.attackWindup > 0f ? 1f - Mathf.Clamp01(timer / definition.attackWindup) : 1f;
                if (tint != null) tint.SetTelegraph(k);
                if (visual != null) visual.localScale = visualBaseScale * (1f + 0.15f * k);
                if (timer > 0f) return true;

                Strike(self, target, targetHealth);
                if (tint != null) tint.SetTelegraph(0f);
                if (visual != null) visual.localScale = visualBaseScale;
                phase = Phase.Recover;
                timer = definition.attackRecover;
                return true;
            }

            if (timer <= 0f) phase = Phase.Idle;
            return phase != Phase.Idle;
        }

        private void Strike(Transform self, Transform target, IDamageable targetHealth)
        {
            Play(definition.attackClip);
            if (target == null || targetHealth == null || !targetHealth.IsAlive) return;

            Vector3 to = target.position - self.position;
            to.y = 0f;
            bool inRange = to.magnitude <= definition.attackRange + definition.attackHitLeeway;
            bool inFront = to.sqrMagnitude < 0.01f || Vector3.Dot(self.forward, to.normalized) > 0.3f;
            if (!inRange || !inFront) return; // el jugador se apartó a tiempo

            Vector3 point = target.position + Vector3.up;
            targetHealth.TakeDamage(new DamageInfo(definition.attackDamage, point, -to.normalized, to, gameObject));
        }

        private void Play(AudioClip clip)
        {
            if (clip == null || audioSource == null) return;
            audioSource.pitch = Random.Range(0.9f, 1.1f);
            audioSource.PlayOneShot(clip);
        }
    }
}
