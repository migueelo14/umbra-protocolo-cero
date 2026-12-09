using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Entrada a la arena del Boss (Nivel2): despierta al Boss, detiene el respawn normal,
    /// cierra la compuerta detrás del Player y limita la cámara a la arena.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class BossArenaTrigger : MonoBehaviour
    {
        [SerializeField] private BossController boss;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private GameObject gate;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private Vector2 cameraBoundsMin;
        [SerializeField] private Vector2 cameraBoundsMax;
        [SerializeField] private AudioClip gateSfx;
        [Tooltip("Cinemática de presentación (opcional). Sin ella, el Boss despierta al momento.")]
        [SerializeField] private BossIntro intro;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (gate != null) gate.SetActive(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!GameController.IsPlaying || other.GetComponentInParent<PlayerHealth>() == null) return;

            if (spawner != null) spawner.StopSpawning();
            if (gate != null) gate.SetActive(true);
            AudioManager.PlaySfx(gateSfx);
            if (cameraFollow != null) cameraFollow.SetBounds(cameraBoundsMin, cameraBoundsMax);
            if (intro != null && boss != null) intro.Play(boss);
            else if (boss != null) boss.Activate();
            gameObject.SetActive(false);
        }
    }
}
