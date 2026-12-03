using UnityEngine;

namespace Umbra.Player
{
    /// <summary>
    /// Datos ajustables de movimiento y giro del jugador (Hito 1).
    /// Asset: Assets/_Project/ScriptableObjects/Balance/SO_PlayerMovement.asset
    /// No guarda progreso del jugador: solo parámetros de diseño.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_PlayerMovement", menuName = "UMBRA/Balance/Player Movement Config")]
    public sealed class PlayerMovementConfig : ScriptableObject
    {
        [Header("Movimiento (plano XZ)")]
        [Tooltip("Velocidad máxima en m/s.")]
        [Min(0f)] public float moveSpeed = 6f;

        [Tooltip("Aceleración hacia la velocidad objetivo (m/s²). Alto = respuesta inmediata.")]
        [Min(0f)] public float acceleration = 60f;

        [Tooltip("Frenado al soltar las teclas (m/s²).")]
        [Min(0f)] public float deceleration = 80f;

        [Tooltip("Gravedad aplicada al CharacterController (m/s², negativa).")]
        public float gravity = -25f;

        [Header("Apuntado")]
        [Tooltip("Velocidad de giro hacia el cursor en grados/segundo.")]
        [Min(0f)] public float turnSpeed = 1080f;

        [Tooltip("Distancia mínima en XZ entre jugador y cursor para girar (evita giros bruscos con el cursor encima).")]
        [Min(0f)] public float minAimDistance = 0.35f;
    }
}
