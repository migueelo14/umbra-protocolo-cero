using System.Collections;
using NUnit.Framework;
using Umbra.Combat;
using Umbra.Combat.Weapons;
using Umbra.Dev;
using Umbra.Enemies;
using Umbra.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Umbra.Tests
{
    /// <summary>
    /// Criterios de aceptación del Hito 2 en la escena real Test_Combat:
    /// pistola semiautomática, recarga, impacto y muerte del infectado, ataque telegrafiado y muerte del jugador.
    /// </summary>
    public sealed class Hito2CombatTests : InputTestFixture
    {
        private Keyboard keyboard;
        private Mouse mouse;
        private Camera cam;
        private GameObject player;
        private WeaponController weapon;
        private Health playerHealth;
        private EnemyTestSpawner spawner;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadCombat()
        {
            SceneManager.LoadScene("Test_Combat");
            yield return null;
            spawner = Object.FindAnyObjectByType<EnemyTestSpawner>();
            Assert.IsNotNull(spawner, "Test_Combat debe tener EnemyTestSpawner");
            spawner.AutoSpawn = false; // los tests controlan cada aparición
            yield return null;
            cam = Camera.main;
            weapon = Object.FindAnyObjectByType<WeaponController>();
            Assert.IsNotNull(weapon, "El jugador debe tener WeaponController");
            player = weapon.gameObject;
            playerHealth = player.GetComponent<Health>();
            AimAt(player.transform.position + Vector3.right * 6f);
            yield return null;
        }

        private void AimAt(Vector3 world) => Set(mouse.position, (Vector2)cam.WorldToScreenPoint(world));

        private IEnumerator Click()
        {
            Press(mouse.leftButton);
            yield return null;
            Release(mouse.leftButton);
            yield return null;
        }

        private static IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.deltaTime; yield return null; }
        }

        [UnityTest]
        public IEnumerator Pistol_IsSemiAuto_OneShotPerClick()
        {
            yield return LoadCombat();
            int start = weapon.Runtime.AmmoInMagazine;
            int shots = 0;
            weapon.Fired += _ => shots++;

            Press(mouse.leftButton);
            yield return Wait(1f); // mantener pulsado no dispara en ráfaga
            Release(mouse.leftButton);
            Assert.AreEqual(1, shots, "Semiautomática: un disparo por pulsación");

            for (int i = 0; i < 3; i++)
            {
                yield return Click();
                yield return Wait(weapon.Definition.ShotInterval + 0.05f);
            }
            Assert.AreEqual(4, shots);
            Assert.AreEqual(start - 4, weapon.Runtime.AmmoInMagazine);
        }

        [UnityTest]
        public IEnumerator Clicks_JustBeforeReady_AreBuffered_EarlierOnesIgnored()
        {
            yield return LoadCombat();
            int shots = 0;
            weapon.Fired += _ => shots++;
            float interval = weapon.Definition.ShotInterval;
            float buffer = weapon.Definition.inputBufferTime;

            Press(mouse.leftButton);
            yield return null;                          // disparo 1 en este frame
            Assert.AreEqual(1, shots);
            Release(mouse.leftButton);
            Press(mouse.leftButton);                    // misma marca de tiempo: falta toda la cadencia → se ignora
            yield return null;
            Release(mouse.leftButton);
            yield return Wait(interval + 0.05f);
            Assert.AreEqual(1, shots, "Una pulsación muy anterior a la cadencia no se acumula");

            yield return Click();                       // disparo 2
            yield return Wait(interval - buffer * 0.5f); // pulsar justo antes de estar lista...
            yield return Click();
            yield return Wait(buffer);                  // ...sale en cuanto acaba la cadencia
            Assert.AreEqual(3, shots, "La pulsación dentro del buffer no se pierde");
        }

        [UnityTest]
        public IEnumerator EmptyTrigger_DryFires_AutoReloads_AndManualReloadWorks()
        {
            yield return LoadCombat();
            var def = weapon.Definition;
            int dry = 0, reloadsDone = 0;
            weapon.DryFired += () => dry++;
            weapon.ReloadFinished += () => reloadsDone++;

            while (weapon.Runtime.AmmoInMagazine > 0)
            {
                yield return Click();
                yield return Wait(def.ShotInterval + 0.03f);
            }
            yield return Click();
            Assert.AreEqual(1, dry, "Gatillo sin balas = clic en vacío");
            Assert.IsTrue(weapon.Runtime.IsReloading, "Recarga automática al apretar vacío");

            int shotsDuringReload = 0;
            weapon.Fired += _ => shotsDuringReload++;
            yield return Click();
            Assert.AreEqual(0, shotsDuringReload, "No se dispara durante la recarga");

            yield return Wait(def.reloadTime + 0.1f);
            Assert.AreEqual(1, reloadsDone);
            Assert.AreEqual(def.magazineSize, weapon.Runtime.AmmoInMagazine);

            // Recarga manual con R tras gastar una bala.
            yield return Click();
            yield return Wait(0.05f);
            PressAndRelease(keyboard.rKey);
            yield return null;
            Assert.IsTrue(weapon.Runtime.IsReloading, "R inicia la recarga");
            yield return Wait(def.reloadTime + 0.1f);
            Assert.AreEqual(def.magazineSize, weapon.Runtime.AmmoInMagazine);
        }

        [UnityTest]
        public IEnumerator Shooting_DamagesAndKills_Infected_ThenReturnsToPool()
        {
            yield return LoadCombat();
            var enemy = spawner.SpawnAt(player.transform.position + Vector3.right * 7f);
            Assert.IsNotNull(enemy, "Debe haber NavMesh en Test_Combat");
            yield return null;

            int died = 0;
            enemy.Died += _ => died++;
            float hp = enemy.Health.Current;
            int needed = Mathf.CeilToInt(enemy.Definition.maxHealth / weapon.Definition.damage);

            for (int i = 0; i < needed && enemy.IsAlive; i++)
            {
                AimAt(enemy.transform.position);
                yield return null;
                yield return Click();
                Assert.Less(enemy.Health.Current, hp, $"El disparo {i + 1} debe dañar al infectado");
                hp = enemy.Health.Current;
                yield return Wait(weapon.Definition.ShotInterval + 0.05f);
            }

            Assert.IsFalse(enemy.IsAlive, $"{needed} disparos deben matar al infectado");
            Assert.AreEqual(1, died, "Died se lanza una sola vez");
            Assert.AreEqual(1, spawner.Kills);
            Assert.AreEqual(EnemyBrain.State.Dead, enemy.CurrentState);
            Assert.IsFalse(enemy.GetComponent<Collider>().enabled, "El cadáver no bloquea balas");

            yield return Wait(enemy.Definition.corpseTime + 0.2f);
            Assert.IsFalse(enemy.gameObject.activeSelf, "El cadáver vuelve al pool");
            Assert.AreEqual(0, spawner.Pool.CountActive);
        }

        [UnityTest]
        public IEnumerator Infected_ChasesTelegraphsAndHitsPlayer()
        {
            yield return LoadCombat();
            var enemy = spawner.SpawnAt(player.transform.position + new Vector3(5f, 0f, -5f));
            Assert.IsNotNull(enemy);
            var attack = enemy.GetComponent<EnemyMeleeAttack>();

            float timeout = 8f, t = 0f;
            bool sawWindup = false;
            while (t < timeout && Mathf.Approximately(playerHealth.Current, playerHealth.Max))
            {
                sawWindup |= attack.IsWindingUp;
                t += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(sawWindup, "El ataque debe telegrafiarse antes del golpe");
            Assert.AreEqual(playerHealth.Max - enemy.Definition.attackDamage, playerHealth.Current, 0.01f, "Un golpe del infectado");
        }

        [UnityTest]
        public IEnumerator Dodging_TheTelegraph_AvoidsDamage()
        {
            yield return LoadCombat();
            var enemy = spawner.SpawnAt(player.transform.position + new Vector3(4f, 0f, 0f));
            var attack = enemy.GetComponent<EnemyMeleeAttack>();

            float t = 0f;
            while (t < 6f && !attack.IsWindingUp) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(attack.IsWindingUp, "El infectado debe llegar a telegrafiar");

            // Apartarse en cuanto se ve el aviso (A = izquierda en pantalla, lejos del enemigo).
            Press(keyboard.aKey);
            yield return Wait(enemy.Definition.attackWindup + 0.1f);
            Release(keyboard.aKey);
            Assert.AreEqual(playerHealth.Max, playerHealth.Current, 0.01f, "Esquivar el telegrafiado evita el daño");
        }

        [UnityTest]
        public IEnumerator PlayerDeath_DisablesControl_AndEnemiesStop()
        {
            yield return LoadCombat();
            var enemy = spawner.SpawnAt(player.transform.position + new Vector3(8f, 0f, 0f));
            yield return Wait(0.3f);

            playerHealth.TakeDamage(new DamageInfo(1000f, player.transform.position, Vector3.up, Vector3.forward, null));
            yield return null;
            Assert.IsFalse(playerHealth.IsAlive);
            Assert.IsFalse(player.GetComponent<PlayerMotor>().enabled, "Sin movimiento al morir");
            Assert.IsFalse(weapon.enabled, "Sin disparo al morir");

            Vector3 p = player.transform.position;
            Press(keyboard.wKey);
            yield return Wait(0.5f);
            Release(keyboard.wKey);
            Assert.Less(Vector3.Distance(p, player.transform.position), 0.01f);
            Assert.AreEqual(EnemyBrain.State.Idle, enemy.CurrentState, "Los enemigos dejan de perseguir a un jugador muerto");
        }
    }
}
