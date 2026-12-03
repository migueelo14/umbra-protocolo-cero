using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Base de los pickups: collider IsTrigger, gira para verse, y al recogerlo suena y desaparece.
    /// Si el Player ya está al máximo no se recoge (se queda en el suelo).
    /// Con respawnTime &gt; 0 reaparece pasado ese tiempo (caja de munición del Boss).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public abstract class Pickup : MonoBehaviour
    {
        [SerializeField] private AudioClip pickupSfx;
        [SerializeField] private Transform visual;
        [SerializeField] private float spinSpeed = 90f;
        [Tooltip("0 = no reaparece.")]
        [SerializeField] private float respawnTime;

        private Collider trigger;
        private float baseY;
        private float respawnAt = -1f;

        public bool IsAvailable => trigger.enabled;

        protected virtual void Awake()
        {
            trigger = GetComponent<Collider>();
            trigger.isTrigger = true;
            if (visual != null) baseY = visual.localPosition.y;
        }

        /// <summary>Aplica el efecto. Devuelve false si no se puede (p. ej. vida llena).</summary>
        protected abstract bool TryApply(Collider player);

        private void OnTriggerEnter(Collider other)
        {
            if (!GameController.IsPlaying || !IsAvailable) return;
            if (other.GetComponentInParent<PlayerHealth>() == null) return;
            if (!TryApply(other)) return;

            AudioManager.PlaySfx(pickupSfx);
            if (respawnTime > 0f)
            {
                SetVisible(false);
                respawnAt = Time.time + respawnTime;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            if (respawnAt > 0f && Time.time >= respawnAt)
            {
                respawnAt = -1f;
                SetVisible(true);
            }
            if (visual != null)
            {
                visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
                var p = visual.localPosition;
                p.y = baseY + Mathf.Sin(Time.time * 3f) * 0.08f;
                visual.localPosition = p;
            }
        }

        private void SetVisible(bool value)
        {
            trigger.enabled = value;
            if (visual != null) visual.gameObject.SetActive(value);
        }
    }
}
