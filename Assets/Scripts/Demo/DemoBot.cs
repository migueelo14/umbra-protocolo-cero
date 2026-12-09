using UnityEngine;
using UnityEngine.AI;

namespace Umbra.Demo
{
    /// <summary>
    /// Jugador automático del modo demo. Usa los mismos controles que una persona
    /// (MobileInput: joystick, DISPARAR y RECARGAR), así que el juego no sabe que es un bot.
    /// Se mueve por el NavMesh hacia el objetivo que le marca DemoDirector, combate a distancia
    /// y recoge vida o munición cuando le hace falta.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class DemoBot : MonoBehaviour
    {
        [Tooltip("Combate a los enemigos que ve.")]
        public bool Fight = true;
        [Tooltip("Recarga sola al vaciar el cargador.")]
        public bool AutoReload = true;
        [Tooltip("Va a por vida o munición cuando le falta.")]
        public bool AutoPickups = true;
        [Tooltip("No se defiende y camina hacia los enemigos (para mostrar el Game Over).")]
        public bool Passive;
        [Tooltip("null = automático; true/false = el director controla el gatillo.")]
        public bool? FireOverride;
        [Tooltip("Sigue avanzando hacia el objetivo mientras dispara (solo se aparta si un enemigo está encima).")]
        public bool Advance;
        [Tooltip("Por debajo de esta vida va a por un pickup de vida.")]
        public int HealthPickupBelow = 45;

        public float ArriveDistance = 0.9f;
        public float TargetRange = 11f;

        public bool AtGoal { get; private set; }
        public bool HasTarget { get; private set; }
        public float NearestDistance { get; private set; }
        public Vector3? Goal { get; private set; }

        /// <summary>Opcional (DDI): mueve el pomo del joystick y pinta el botón DISPARAR.</summary>
        public RectTransform Knob;
        public TouchButton FireButton;

        private PlayerController controller;
        private PlayerWeapon weapon;
        private PlayerHealth health;
        private Transform cam;
        private BossController boss;
        private NavMeshPath path;
        private float repathAt;
        private Vector3 pathFor;
        private float strafeSign = 1f;
        private float strafeFlipAt;
        private bool releaseReload;
        private Vector3? pickupGoal;
        private EnemyHealth currentTarget, lastTarget;
        private float fireAllowedAt;
        private Vector3 aimPoint, aimVelocity;
        private bool aimReady;
        private Vector2 heldKeys;
        private float heldSince;

        private void Awake()
        {
            path = new NavMeshPath();
            controller = GetComponent<PlayerController>();
            weapon = GetComponent<PlayerWeapon>();
            health = GetComponent<PlayerHealth>();
            var follow = FindAnyObjectByType<CameraFollow>();
            cam = follow != null ? follow.transform : (Camera.main != null ? Camera.main.transform : null);
            boss = FindAnyObjectByType<BossController>();
        }

        private void OnDisable()
        {
            MobileInput.Move = Vector2.zero;
            SetFire(false);
            MobileInput.SetHeld(TouchAction.Reload, false);
            if (controller != null)
            {
                controller.AimOverride = null;
                controller.AimPoint = null;
            }
            if (Knob != null) Knob.anchoredPosition = Vector2.zero;
        }

        public void SetGoal(Vector3? goal)
        {
            Goal = goal;
            AtGoal = false;
            repathAt = 0f;
        }

        public void SetGoal(float x, float z) => SetGoal(new Vector3(x, 0f, z));

        /// <summary>Pulsa RECARGAR una vez (como la tecla R).</summary>
        public void PressReload()
        {
            MobileInput.SetHeld(TouchAction.Reload, true);
            releaseReload = true;
        }

        private void Update()
        {
            if (releaseReload)
            {
                MobileInput.SetHeld(TouchAction.Reload, false);
                releaseReload = false;
            }

            if (!GameController.IsPlaying || health == null || !health.IsAlive)
            {
                MobileInput.Move = Vector2.zero;
                SetFire(false);
                HasTarget = false;
                return;
            }

            Vector3 pos = Flat(transform.position);
            UpdatePickupGoal(pos);
            Vector3 goalDir = DirectionTo(pickupGoal ?? Goal, pos, pickupGoal == null);
            Vector3 move;
            Vector3? aim = null;
            bool fire = false;

            if (Passive)
            {
                var near = Nearest(pos, 40f, needSight: false);
                move = near != null ? DirectionTo(near.transform.position, pos, false) : goalDir;
                if (move.sqrMagnitude > 0.01f) aim = move;
                HasTarget = false;
                currentTarget = null;
            }
            else
            {
                var target = Fight ? Nearest(pos, TargetRange, needSight: true) : null;
                HasTarget = target != null;
                currentTarget = target;
                if (target != null)
                {
                    Vector3 to = Flat(target.transform.position) - pos;
                    float d = Mathf.Max(0.01f, to.magnitude);
                    NearestDistance = d;
                    Vector3 dir = to / d;
                    aim = dir;
                    fire = true;

                    bool isBoss = boss != null && target == boss.Health;
                    float desired = isBoss ? 11f : 6.5f;
                    Vector3 radial = Vector3.zero;
                    if (d < 3.2f) radial = -dir * 1.6f;
                    else if (d < desired - 1.5f) radial = -dir * 0.7f;
                    else if (d > desired + 2.5f) radial = dir * 0.6f;

                    // Contra el Boss gira siempre en el mismo sentido (los abanicos apuntan a donde estaba);
                    // contra enemigos normales cambia de lado de vez en cuando.
                    if (Time.time >= strafeFlipAt)
                    {
                        strafeSign = isBoss ? strafeSign : -strafeSign;
                        strafeFlipAt = Time.time + (isBoss ? 999f : Random.Range(1.3f, 2.4f));
                    }
                    Vector3 tangent = new Vector3(-dir.z, 0f, dir.x) * strafeSign;
                    if (Blocked(pos, tangent, isBoss ? 2.2f : 1.4f))
                    {
                        strafeSign = -strafeSign;
                        tangent = -tangent;
                        strafeFlipAt = Time.time + 1.5f;
                    }

                    if (isBoss)
                    {
                        move = (tangent + radial * 0.6f).normalized;
                    }
                    else
                    {
                        move = radial + tangent * 0.75f;
                        if (pickupGoal != null && goalDir != Vector3.zero) move = goalDir + tangent * 0.3f;
                        else if (Advance && goalDir != Vector3.zero) move = goalDir + (d < 3.2f ? radial : tangent * 0.25f);
                        else if (goalDir != Vector3.zero && d > desired) move += goalDir * 0.6f;
                    }
                    if (pickupGoal != null && isBoss && goalDir != Vector3.zero) move = (goalDir + tangent * 0.4f).normalized;
                    if (move.sqrMagnitude > 0.01f && Blocked(pos, move.normalized) && goalDir != Vector3.zero) move = goalDir;
                }
                else
                {
                    move = goalDir;
                    if (goalDir.sqrMagnitude > 0.01f) aim = goalDir;
                }
            }

            // Mano humana: la mira va un poco por detrás del objetivo, tiembla algo y se tarda
            // un instante en reaccionar a cada enemigo nuevo. Solo dispara con la mira encima.
            bool touch = Knob != null && Knob.gameObject.activeInHierarchy;
            if (!aimReady)
            {
                aimPoint = pos + controller.Facing * 3f;
                aimReady = true;
            }
            Vector3 aimGoal = currentTarget != null
                ? Flat(currentTarget.transform.position)
                : pos + (aim ?? controller.Facing) * 4f;
            float n = Time.time * 1.4f;
            aimGoal += new Vector3(Mathf.PerlinNoise(n, 3.1f) - 0.5f, 0f, Mathf.PerlinNoise(7.7f, n) - 0.5f) * 0.7f;
            aimPoint = Vector3.SmoothDamp(aimPoint, aimGoal, ref aimVelocity, currentTarget != null ? 0.08f : 0.18f, 80f, Time.deltaTime);
            if (currentTarget != lastTarget)
            {
                lastTarget = currentTarget;
                if (currentTarget != null) fireAllowedAt = Time.time + Random.Range(0.15f, 0.3f);
            }
            if (fire && currentTarget != null)
            {
                Vector3 onAim = aimPoint - pos, onTarget = Flat(currentTarget.transform.position) - pos;
                if (Time.time < fireAllowedAt || Vector3.Angle(onAim, onTarget) > 22f) fire = false;
            }

            if (FireOverride.HasValue) fire = FireOverride.Value;
            else if (weapon.Magazine == 0) fire = false;
            else if (fire && HasTarget && !(boss != null && boss.IsActive) && NearestDistance > 9f) fire = false; // no gasta balas de lejos

            if (AutoReload && !weapon.IsReloading && weapon.Reserve > 0 &&
                (weapon.Magazine == 0 || (!HasTarget && weapon.Magazine < weapon.MagazineSize / 2)))
                PressReload();

            if (touch)
            {
                // Con los controles táctiles en pantalla no hay ratón: se apunta hacia donde se mira.
                Vector3 d = aimPoint - pos;
                controller.AimPoint = null;
                controller.AimOverride = d.sqrMagnitude > 0.04f ? d : controller.Facing;
            }
            else
            {
                controller.AimOverride = null;
                controller.AimPoint = aimPoint;
            }
            Vector2 input = ToInput(Vector3.ClampMagnitude(move, 1f));
            MobileInput.Move = touch ? input : Keys(input);
            SetFire(fire);
            if (Knob != null && Knob.gameObject.activeInHierarchy) Knob.anchoredPosition = MobileInput.Move * 110f;
        }

        /// <summary>
        /// WASD: solo 8 direcciones, y cada combinación de teclas se mantiene un momento
        /// (no se cambia de tecla en cada frame). Hay histéresis para no ir dando bandazos.
        /// </summary>
        private Vector2 Keys(Vector2 v)
        {
            if (v.sqrMagnitude < 0.09f)
            {
                heldKeys = Vector2.zero;
                return Vector2.zero;
            }
            float angle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            if (heldKeys != Vector2.zero)
            {
                float current = Mathf.Atan2(heldKeys.y, heldKeys.x) * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(current, angle)) < 34f || Time.time - heldSince < 0.1f) return heldKeys;
            }
            float snapped = Mathf.Round(angle / 45f) * 45f * Mathf.Deg2Rad;
            heldKeys = new Vector2(Mathf.Cos(snapped), Mathf.Sin(snapped));
            heldSince = Time.time;
            return heldKeys;
        }

        private void SetFire(bool fire)
        {
            if (FireButton != null && FireButton.isActiveAndEnabled) FireButton.SetPressed(fire);
            else MobileInput.SetHeld(TouchAction.Fire, fire);
        }

        private void UpdatePickupGoal(Vector3 pos)
        {
            if (!AutoPickups || Passive)
            {
                pickupGoal = null;
                return;
            }
            System.Type want = null;
            if (health.Current < HealthPickupBelow) want = typeof(PickupHealth);
            else if (weapon.Magazine + weapon.Reserve <= 14) want = typeof(PickupAmmo);
            if (want == null)
            {
                pickupGoal = null;
                return;
            }

            Pickup best = null;
            float bestDist = 30f;
            foreach (var p in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
            {
                if (!p.IsAvailable || p.GetType() != want) continue;
                float d = Vector3.Distance(pos, Flat(p.transform.position));
                if (d < bestDist && Reachable(pos, Flat(p.transform.position)))
                {
                    best = p;
                    bestDist = d;
                }
            }
            pickupGoal = best != null ? Flat(best.transform.position) : (Vector3?)null;
        }

        private bool Reachable(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out var a, 2f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(to, out var b, 2f, NavMesh.AllAreas)) return false;
            var p = new NavMeshPath();
            return NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, p) && p.status == NavMeshPathStatus.PathComplete;
        }

        private Vector3 DirectionTo(Vector3? goal, Vector3 pos, bool marksArrival)
        {
            if (goal == null) return Vector3.zero;
            Vector3 g = Flat(goal.Value);
            if (Vector3.Distance(pos, g) <= ArriveDistance)
            {
                if (marksArrival) AtGoal = true;
                return Vector3.zero;
            }

            if (Time.time >= repathAt || (pathFor - g).sqrMagnitude > 0.01f)
            {
                repathAt = Time.time + 0.3f;
                pathFor = g;
                path.ClearCorners();
                if (NavMesh.SamplePosition(pos, out var a, 2f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(g, out var b, 2f, NavMesh.AllAreas))
                    NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
            }

            // corners[0] es el punto de partida de la ruta (donde estaba al calcularla): se salta.
            var corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                Vector3 c = Flat(corners[i]);
                if (Vector3.Distance(pos, c) > 0.4f) return (c - pos).normalized;
            }
            return (g - pos).normalized;
        }

        private EnemyHealth Nearest(Vector3 pos, float range, bool needSight)
        {
            EnemyHealth best = null;
            float bestDist = range;
            int mask = GameLayers.Mask(GameLayers.Environment);
            foreach (var e in EnemyHealth.Alive)
            {
                if (e == null || !e.IsAlive) continue;
                if (boss != null && e == boss.Health && !boss.IsActive) continue;
                Vector3 p = Flat(e.transform.position);
                float d = Vector3.Distance(pos, p);
                if (d > bestDist) continue;
                if (needSight && Physics.Linecast(pos + Vector3.up * Projectile.FlightHeight, p + Vector3.up * Projectile.FlightHeight, mask)) continue;
                best = e;
                bestDist = d;
            }
            return best;
        }

        private static bool Blocked(Vector3 pos, Vector3 dir, float distance = 1.4f)
        {
            if (dir.sqrMagnitude < 0.01f) return false;
            return NavMesh.Raycast(pos, pos + dir.normalized * distance, out _, NavMesh.AllAreas);
        }

        private Vector2 ToInput(Vector3 move)
        {
            Vector3 f = cam != null ? cam.forward : Vector3.forward;
            f.y = 0f;
            if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            f.Normalize();
            Vector3 r = new Vector3(f.z, 0f, -f.x);
            return new Vector2(Vector3.Dot(move, r), Vector3.Dot(move, f));
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>Estado para el registro del director (depuración del guion).</summary>
        public string Debug =>
            $"pos ({transform.position.x:F1},{transform.position.z:F1}) objetivo {(Goal.HasValue ? $"({Goal.Value.x:F0},{Goal.Value.z:F0})" : "-")} " +
            $"ruta {path?.status} {path?.corners.Length} esquinas, enemigo {(HasTarget ? NearestDistance.ToString("F1") : "-")}, pickup {(pickupGoal.HasValue ? "sí" : "no")}";
    }
}
