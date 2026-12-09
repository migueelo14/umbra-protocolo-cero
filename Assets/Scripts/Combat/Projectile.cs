using UnityEngine;

namespace Umbra
{
    public enum Team { Player, Enemy }

    /// <summary>
    /// Bala: avanza en línea recta, hace daño al primer objetivo del otro bando y desaparece
    /// al chocar o cuando se acaba su tiempo. Se recicla con ProjectilePool (no se destruye).
    /// Las balas enemigas no dañan a enemigos y las del Player no dañan al Player.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Projectile : MonoBehaviour
    {
        /// <summary>Altura a la que vuelan todas las balas (pecho de los personajes).</summary>
        public const float FlightHeight = 1.1f;

        [SerializeField] private float lifetime = 2f;
        [SerializeField] private GameObject impactVfx;
        [SerializeField] private AudioClip impactSfx;

        private Rigidbody rb;
        private Vector3 velocity;
        private int damage;
        private float despawnTime;

        public Team Team { get; private set; }
        public int Damage => damage;
        /// <summary>Prefab del que salió (lo usa el pool para reciclarlo).</summary>
        public Projectile SourcePrefab { get; set; }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public void Launch(Vector3 direction, float speed, int damageAmount, Team team)
        {
            direction.y = 0f;
            velocity = direction.normalized * speed;
            damage = damageAmount;
            Team = team;
            despawnTime = Time.time + lifetime;
            rb.position = transform.position;
            transform.rotation = Quaternion.LookRotation(velocity);
        }

        private void FixedUpdate()
        {
            if (Time.time >= despawnTime)
            {
                ProjectilePool.Release(this);
                return;
            }
            rb.MovePosition(rb.position + velocity * Time.fixedDeltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.isTrigger) return; // zonas de contacto, pickups...

            var target = other.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                // Mismo bando: la bala lo atraviesa.
                if (Team == Team.Enemy && target is EnemyHealth) return;
                if (Team == Team.Player && target is PlayerHealth) return;
                // El Player saltando: la bala le pasa por debajo.
                if (Team == Team.Enemy && target is PlayerHealth jumper && jumper.IsAirborne) return;
                if (target.IsAlive) target.TakeDamage(damage, transform.position - velocity.normalized);
            }

            if (impactVfx != null) Instantiate(impactVfx, transform.position, Quaternion.LookRotation(-velocity));
            if (target == null) AudioManager.PlaySfx(impactSfx, 0.5f);
            ProjectilePool.Release(this);
        }
    }
}
