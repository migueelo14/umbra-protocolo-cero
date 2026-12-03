using System;
using Umbra.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Umbra.Enemies
{
    /// <summary>
    /// Máquina de estados del enemigo básico: Perseguir → Atacar → (Aturdido) → Muerto.
    /// Pathfinding con NavMeshAgent, recalculando destino cada repathInterval (no cada frame)
    /// y sin obstacle avoidance hasta perfilar (regla de la biblia).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent), typeof(Health))]
    public sealed class EnemyBrain : MonoBehaviour
    {
        public enum State { Inactive, Chase, Attack, Stunned, Idle, Dead }

        [SerializeField] private EnemyDefinition definition;
        [SerializeField] private EnemyMeleeAttack attack;
        [SerializeField] private RendererTint tint;
        [Tooltip("Pieza visual que cae al morir.")]
        [SerializeField] private Transform visual;

        private NavMeshAgent agent;
        private Health health;
        private Collider[] colliders;
        private Transform target;
        private IDamageable targetHealth;
        private Action<EnemyBrain> release;

        private State state = State.Inactive;
        private float repathTimer;
        private Vector3 lastDestination;
        private float stateTimer;
        private Quaternion visualBaseRotation;
        private Vector3 visualBasePosition;

        public State CurrentState => state;
        public Health Health => health;
        public EnemyDefinition Definition => definition;
        public bool IsAlive => health.IsAlive;

        /// <summary>Hecho: este enemigo ha muerto (OnEnemyDied). Lo escuchan pools, oleadas, economía...</summary>
        public event Action<EnemyBrain> Died;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            colliders = GetComponentsInChildren<Collider>(true);
            if (attack == null) attack = GetComponent<EnemyMeleeAttack>();
            if (tint == null) tint = GetComponent<RendererTint>();
            if (visual != null)
            {
                visualBaseRotation = visual.localRotation;
                visualBasePosition = visual.localPosition;
            }
            ApplyDefinition();
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void OnDestroy()
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        private void ApplyDefinition()
        {
            agent.speed = definition.moveSpeed;
            agent.acceleration = definition.acceleration;
            agent.angularSpeed = definition.angularSpeed;
            agent.stoppingDistance = definition.attackRange * 0.8f;
            agent.autoBraking = true;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            attack.Configure(definition);
        }

        internal void BindRelease(Action<EnemyBrain> releaseCallback) => release = releaseCallback;

        /// <summary>Pone al enemigo en juego (desde el pool) persiguiendo a <paramref name="newTarget"/>.</summary>
        public void Activate(Vector3 position, Transform newTarget, IDamageable newTargetHealth)
        {
            target = newTarget;
            targetHealth = newTargetHealth;
            health.ResetHealth(definition.maxHealth);
            if (tint != null) tint.ResetTint();
            attack.Cancel();
            if (visual != null) visual.SetLocalPositionAndRotation(visualBasePosition, visualBaseRotation);
            foreach (var c in colliders) c.enabled = true;

            agent.enabled = true;
            agent.Warp(position);
            agent.isStopped = false;
            repathTimer = 0f;
            SetState(State.Chase);
        }

        private void SetState(State next)
        {
            state = next;
            stateTimer = 0f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            stateTimer += dt;

            switch (state)
            {
                case State.Chase: TickChase(dt); break;
                case State.Attack: TickAttack(dt); break;
                case State.Stunned:
                    if (stateTimer >= definition.hitStunDuration) ResumeChase();
                    break;
                case State.Dead: TickDead(); break;
            }
        }

        private bool TargetAvailable => target != null && targetHealth != null && targetHealth.IsAlive;

        private void TickChase(float dt)
        {
            if (!TargetAvailable)
            {
                agent.isStopped = true;
                SetState(State.Idle);
                return;
            }

            repathTimer -= dt;
            Vector3 targetPos = target.position;
            if (repathTimer <= 0f || (targetPos - lastDestination).sqrMagnitude > definition.repathDistance * definition.repathDistance)
            {
                agent.SetDestination(targetPos);
                lastDestination = targetPos;
                repathTimer = definition.repathInterval;
            }

            if (FlatDistanceToTarget() <= definition.attackRange)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
                attack.Begin();
                SetState(State.Attack);
            }
        }

        private void TickAttack(float dt)
        {
            if (attack.IsWindingUp && target != null) FaceTarget(dt);
            if (!attack.Tick(dt, transform, target, targetHealth)) ResumeChase();
        }

        private void ResumeChase()
        {
            if (!agent.enabled) return;
            agent.isStopped = false;
            repathTimer = 0f;
            SetState(State.Chase);
        }

        private void FaceTarget(float dt)
        {
            Vector3 to = target.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), definition.angularSpeed * dt);
        }

        private float FlatDistanceToTarget()
        {
            Vector3 to = target.position - transform.position;
            to.y = 0f;
            return to.magnitude;
        }

        private void OnDamaged(DamageInfo info)
        {
            if (!health.IsAlive || !agent.enabled) return;

            // Pequeño retroceso: siempre (permite sacar al enemigo de rango y que falle el golpe).
            float push = info.Knockback * definition.knockbackScale;
            if (push > 0f && info.Direction != Vector3.zero) agent.Move(info.Direction * push);

            // Aturdimiento breve solo si persigue: un ataque telegrafiado ya está comprometido.
            if (state == State.Chase && definition.hitStunDuration > 0f)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
                SetState(State.Stunned);
            }
        }

        private void OnDied(DamageInfo info)
        {
            attack.Cancel();
            if (agent.enabled)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
                agent.enabled = false;
            }
            foreach (var c in colliders) c.enabled = false; // las balas atraviesan el cadáver
            SetState(State.Dead);
            Died?.Invoke(this);
        }

        private void TickDead()
        {
            // Cae hacia atrás respecto al golpe en 0.25 s y se hunde al final.
            if (visual != null)
            {
                float fall = Mathf.Clamp01(stateTimer / 0.25f);
                visual.localRotation = visualBaseRotation * Quaternion.Euler(-85f * fall, 0f, 0f);
                float sinkStart = Mathf.Max(0f, definition.corpseTime - 0.4f);
                float sink = Mathf.Clamp01((stateTimer - sinkStart) / 0.4f);
                visual.localPosition = visualBasePosition + Vector3.down * sink;
            }
            if (stateTimer >= definition.corpseTime)
            {
                SetState(State.Inactive);
                release?.Invoke(this);
            }
        }
    }
}
