using UnityEngine;

namespace Umbra.Enemies
{
    /// <summary>
    /// Parámetros de un tipo de enemigo. Variantes (corredor, hinchado...) = otro asset
    /// y, si hace falta, otro componente de comportamiento; nunca copiar scripts.
    /// </summary>
    [CreateAssetMenu(fileName = "ED_NewEnemy", menuName = "UMBRA/Enemies/Enemy Definition")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        public string displayName = "Infectado";

        [Header("Vida")]
        [Min(1f)] public float maxHealth = 75f;
        [Tooltip("Parón breve al recibir un golpe mientras persigue (s).")]
        [Range(0f, 1f)] public float hitStunDuration = 0.12f;
        [Tooltip("Multiplicador del retroceso que recibe (0 = inamovible).")]
        [Range(0f, 2f)] public float knockbackScale = 1f;
        [Tooltip("Tiempo que el cadáver permanece antes de volver al pool (s).")]
        [Min(0f)] public float corpseTime = 1.2f;

        [Header("Movimiento (NavMeshAgent)")]
        [Min(0.1f)] public float moveSpeed = 2.2f;
        [Min(0.1f)] public float acceleration = 12f;
        [Min(1f)] public float angularSpeed = 540f;
        [Tooltip("Cada cuánto recalcula el destino (s). La biblia pide 0.2-0.4 s, no cada frame.")]
        [Range(0.05f, 1f)] public float repathInterval = 0.3f;
        [Tooltip("Recalcula antes si el objetivo se ha movido más de esta distancia (m).")]
        [Min(0f)] public float repathDistance = 0.75f;

        [Header("Ataque cuerpo a cuerpo")]
        [Tooltip("Distancia en XZ a la que empieza el ataque.")]
        [Min(0.1f)] public float attackRange = 1.4f;
        [Tooltip("Margen extra al resolver el golpe: esquivar a tiempo funciona, rozar no.")]
        [Min(0f)] public float attackHitLeeway = 0.25f;
        [Min(0f)] public float attackDamage = 15f;
        [Tooltip("Telegrafiado antes del golpe (s): el jugador debe poder leerlo y apartarse.")]
        [Min(0f)] public float attackWindup = 0.5f;
        [Tooltip("Recuperación tras el golpe (ventana de castigo).")]
        [Min(0f)] public float attackRecover = 0.6f;

        [Header("Audio")]
        public AudioClip windupClip;
        public AudioClip attackClip;
        public AudioClip hurtClip;
        public AudioClip deathClip;
    }
}
