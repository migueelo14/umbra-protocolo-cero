using UnityEngine;

namespace Umbra
{
    /// <summary>Puerta de salida de Nivel1: al entrar el Player se carga Nivel2.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class LevelExit : MonoBehaviour
    {
        [SerializeField] private AudioClip exitSfx;

        private void Awake() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerHealth>() == null || GameController.Instance == null) return;
            if (!GameController.IsPlaying) return;
            AudioManager.PlaySfx(exitSfx);
            GameController.Instance.LoadNextLevel();
        }
    }
}
