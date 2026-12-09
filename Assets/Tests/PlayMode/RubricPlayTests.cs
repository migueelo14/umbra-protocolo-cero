using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Umbra.Tests
{
    /// <summary>
    /// Pruebas en Play de la rúbrica 005_PMYDM_Shooter sobre las escenas reales (Menu, Nivel1, Nivel2).
    /// El teclado es virtual (InputTestFixture): no hace falta tocar el PC.
    /// </summary>
    public class RubricPlayTests : InputTestFixture
    {
        private Keyboard keyboard;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            PlayerSession.Reset();
            MobileInput.Clear();
            Time.timeScale = 1f;
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            MobileInput.Clear();
            base.TearDown();
        }

        // ------------------------------------------------------------ utilidades

        private static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, float timeout, string what)
        {
            float t = 0f;
            while (!condition() && t < timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsTrue(condition(), "Tiempo agotado esperando: " + what);
        }

        private static PlayerHealth Player => Object.FindAnyObjectByType<PlayerHealth>();
        private static PlayerWeapon Weapon => Object.FindAnyObjectByType<PlayerWeapon>();
        private static EnemySpawner Spawner => Object.FindAnyObjectByType<EnemySpawner>();

        private static void Teleport(Component c, Vector3 pos)
        {
            var rb = c.GetComponent<Rigidbody>();
            rb.position = pos;
            c.transform.position = pos;
        }

        private static IEnumerator Physics(int steps = 3)
        {
            for (int i = 0; i < steps; i++) yield return new WaitForFixedUpdate();
            yield return null;
        }

        private static GameObject EnemyPrefab<T>() where T : Component =>
            Spawner.EnemyPrefabs.First(p => p.GetComponent<T>() != null);

        private static GameObject ActiveByName(string name) => GameObject.Find(name);

        // ------------------------------------------------------------ 6. Menú

        [UnityTest]
        public IEnumerator Menu_ShowsNameAndPlay_PlayLoadsNivel1()
        {
            yield return Load("Menu");
            StringAssert.EndsWith("Menu.unity", SceneUtility.GetScenePathByBuildIndex(0));
            Assert.AreEqual(GameState.Menu, GameController.Instance.State);
            StringAssert.Contains("UMBRA", ActiveByName("Titulo").GetComponent<TMP_Text>().text);
            var menuMusic = AudioManager.Instance.CurrentMusic;
            Assert.IsNotNull(menuMusic, "El menú no tiene música");

            ActiveByName("BotonJugar").GetComponent<Button>().onClick.Invoke();
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Nivel1", 5f, "carga de Nivel1");
            yield return null;
            Assert.AreEqual(GameState.Playing, GameController.Instance.State);
            Assert.IsNotNull(AudioManager.Instance.CurrentMusic);
            Assert.AreNotEqual(menuMusic, AudioManager.Instance.CurrentMusic);
        }

        // ------------------------------------------------------------ 2. Movimiento y cámara

        [UnityTest]
        public IEnumerator Player_MovesOnTheFloorPlane_AndCameraKeepsHimVisible()
        {
            yield return Load("Nivel1");
            Spawner.StopSpawning();
            var p = Player;
            var controller = p.GetComponent<PlayerController>();
            Vector3 start = p.transform.position;
            Assert.Greater(controller.Facing.x, 0.9f, "Dirección inicial: +X");

            Press(keyboard.dKey);
            yield return new WaitForSeconds(0.6f);
            Release(keyboard.dKey);
            yield return Physics();

            Vector3 end = p.transform.position;
            Assert.Greater(end.x, start.x + 1f, "D mueve a la derecha de la pantalla (+X)");
            Assert.Less(end.z, start.z - 1f, "D mueve a la derecha de la pantalla (-Z)");
            Assert.AreEqual(start.y, end.y, 0.001f, "El Player no sale del plano del suelo");
            Assert.Less(Quaternion.Angle(Quaternion.identity, p.transform.rotation), 0.1f, "El Rigidbody no gira");
            Assert.Greater(Vector3.Dot(controller.Facing, new Vector3(1f, 0f, -1f).normalized), 0.95f, "Mira hacia donde se mueve");

            // Recorrido largo: la cámara nunca lo pierde y la pared lo frena.
            Press(keyboard.wKey);
            Press(keyboard.dKey);
            var cam = Camera.main;
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                Vector3 vp = cam.WorldToViewportPoint(p.transform.position);
                Assert.IsTrue(vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f, $"Player fuera de cámara: {vp}");
                yield return null;
            }
            Release(keyboard.wKey);
            Release(keyboard.dKey);

            Press(keyboard.aKey);
            Press(keyboard.sKey);
            yield return new WaitForSeconds(2.5f);
            Release(keyboard.aKey);
            Release(keyboard.sKey);
            yield return Physics();
            Assert.Greater(p.transform.position.x, 0f, "La pared oeste frena al Player");
            Vector3 vpEnd = cam.WorldToViewportPoint(p.transform.position);
            Assert.IsTrue(vpEnd.x > 0f && vpEnd.x < 1f && vpEnd.y > 0f && vpEnd.y < 1f);
        }

        // ------------------------------------------------------------ 3. Disparo, munición y recarga

        [UnityTest]
        public IEnumerator Shooting_J_UsesLimitedAmmo_AndR_ReloadsFromReserve()
        {
            yield return Load("Nivel1");
            Spawner.StopSpawning();
            var w = Weapon;
            Assert.AreEqual(12, w.Magazine);
            Assert.AreEqual(36, w.Reserve);

            PressAndRelease(keyboard.jKey);
            yield return null;
            yield return null;
            Assert.AreEqual(11, w.Magazine, "J dispara");
            Assert.GreaterOrEqual(ProjectilePool.ActiveCount, 1, "Sale una bala");

            Press(keyboard.jKey);
            yield return new WaitForSeconds(3f);
            Release(keyboard.jKey);
            yield return null;
            Assert.AreEqual(0, w.Magazine, "Mantener J vacía el cargador");
            Assert.AreEqual(36, w.Reserve);

            yield return new WaitForSeconds(0.3f);
            PressAndRelease(keyboard.jKey);
            yield return null;
            yield return null;
            Assert.AreEqual(0, w.Magazine, "Sin munición no dispara");
            Assert.AreEqual("sfx_dry_fire", AudioManager.Instance.LastSfx.name, "Suena el clic en vacío");

            PressAndRelease(keyboard.rKey);
            yield return null;
            yield return null;
            Assert.IsTrue(w.IsReloading, "R recarga");
            yield return new WaitForSeconds(1.3f);
            Assert.AreEqual(12, w.Magazine);
            Assert.AreEqual(24, w.Reserve, "La recarga sale de la reserva");
        }

        // ------------------------------------------------------------ 3. Pickups

        [UnityTest]
        public IEnumerator Pickups_AddWithoutPassingMax_AndDisappear()
        {
            yield return Load("Nivel1");
            Spawner.StopSpawning();
            var h = Player;
            var w = Weapon;
            h.TakeDamage(30, h.transform.position + Vector3.left);
            Assert.AreEqual(70, h.Current);

            var healthPickups = Object.FindObjectsByType<PickupHealth>().ToList();
            Assert.AreEqual(2, healthPickups.Count);
            Teleport(h, healthPickups[0].transform.position);
            yield return Physics(5);
            Assert.AreEqual(95, h.Current);
            Assert.IsTrue(healthPickups[0] == null, "El pickup desaparece");

            Teleport(h, healthPickups[1].transform.position);
            yield return Physics(5);
            Assert.AreEqual(h.Max, h.Current, "No supera VidaMax");
            Assert.IsTrue(healthPickups[1] == null);

            var ammo = Object.FindObjectsByType<PickupAmmo>().ToList();
            Assert.AreEqual(3, ammo.Count);
            for (int i = 0; i < 3; i++)
            {
                Teleport(h, ammo[i].transform.position);
                yield return Physics(5);
            }
            Assert.AreEqual(w.MaxReserve, w.Reserve, "No supera MunicionMax");
            Assert.IsTrue(ammo[0] == null && ammo[1] == null, "Se recogen hasta llenar");
            Assert.IsTrue(ammo[2] != null, "Con la reserva llena el pickup se queda");
        }

        // ------------------------------------------------------------ 3/6. Muerte, Game Over y reinicio

        [UnityTest]
        public IEnumerator PlayerDeath_CallsGameOverOnce_StopsGameplay_AndRestartResets()
        {
            yield return Load("Nivel1");
            var gc = GameController.Instance;
            int gameOvers = 0;
            gc.StateChanged += s => { if (s == GameState.GameOver) gameOvers++; };
            var h = Player;

            h.TakeDamage(60, h.transform.position + Vector3.left);
            yield return new WaitForSeconds(0.7f);
            h.TakeDamage(60, h.transform.position + Vector3.left);
            yield return null;
            Assert.AreEqual(0, h.Current);
            h.TakeDamage(60, h.transform.position);
            gc.GameOver();
            yield return null;

            Assert.AreEqual(1, gameOvers, "GameOver una sola vez");
            Assert.AreEqual(GameState.GameOver, gc.State);
            Assert.IsNotNull(ActiveByName("PanelGameOver"), "Panel de Game Over visible");
            Assert.IsFalse(Spawner.IsSpawning, "El spawner se para");
            Assert.IsFalse(Weapon.TryFire(), "No se dispara tras morir");
            Assert.AreEqual("music_gameover", AudioManager.Instance.CurrentMusic.name);

            ActiveByName("PanelGameOver").transform.Find("Boton_Reiniciar").GetComponent<Button>().onClick.Invoke();
            yield return WaitUntil(() => GameController.Instance != null && GameController.Instance != gc, 5f, "reinicio");
            yield return null;
            Assert.AreEqual("Nivel1", SceneManager.GetActiveScene().name);
            Assert.AreEqual(Player.Max, Player.Current, "Reiniciar restablece la vida");
            Assert.AreEqual(12, Weapon.Magazine);
            Assert.AreEqual(GameState.Playing, GameController.Instance.State);
        }

        // ------------------------------------------------------------ 4. Enemigos

        [UnityTest]
        public IEnumerator Shooter_FiresAtPlayer_AndBothEnemiesTakeDamageAndDie()
        {
            yield return Load("Nivel1");
            Spawner.StopSpawning();
            var h = Player;
            Vector3 pp = h.transform.position;

            var shooter = Object.Instantiate(EnemyPrefab<EnemyShooter>(), pp + new Vector3(7f, 0f, 0f), Quaternion.identity).GetComponent<EnemyShooter>();
            yield return WaitUntil(() => shooter.ShotsFired > 0, 5f, "disparo del Tirador");
            yield return WaitUntil(() => h.Current < h.Max, 3f, "bala enemiga golpea al Player");

            var shooterHealth = shooter.GetComponent<EnemyHealth>();
            int before = shooterHealth.Current;
            h.GetComponent<PlayerController>().SetFacing(shooter.transform.position - h.transform.position);
            Assert.IsTrue(Weapon.TryFire());
            yield return WaitUntil(() => shooterHealth.Current < before, 2f, "BalaPlayer daña al Tirador");

            bool died = false;
            shooterHealth.Died += _ => died = true;
            shooterHealth.TakeDamage(999, h.transform.position);
            yield return null;
            Assert.IsTrue(died && shooterHealth == null, "El Tirador muere y desaparece");

            // Corredor: tiene vida, recibe BalaPlayer y NO recibe balas enemigas.
            var chaserGo = Object.Instantiate(EnemyPrefab<EnemyChaser>(), pp + new Vector3(4f, 0f, 2.5f), Quaternion.identity);
            chaserGo.GetComponent<EnemyChaser>().enabled = false;
            var chaser = chaserGo.GetComponent<EnemyHealth>();
            yield return null;
            int hp = chaser.Current;
            var enemyBulletPrefab = EnemyPrefab<EnemyShooter>().GetComponent<EnemyShooter>().BulletPrefab;
            Vector3 origin = chaser.transform.position + new Vector3(-2f, Projectile.FlightHeight, 0f);
            ProjectilePool.Spawn(enemyBulletPrefab, origin, Quaternion.identity).Launch(Vector3.right, 10f, 10, Team.Enemy);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(hp, chaser.Current, "Las balas enemigas no dañan a enemigos");

            ProjectilePool.Spawn(Weapon.BulletPrefab, origin, Quaternion.identity).Launch(Vector3.right, 20f, 10, Team.Player);
            yield return WaitUntil(() => chaser.Current < hp, 1f, "BalaPlayer daña al Corredor");
            chaser.TakeDamage(999, h.transform.position);
            yield return null;
            Assert.IsTrue(chaser == null);
        }

        [UnityTest]
        public IEnumerator Chaser_DamagesPlayerByContact()
        {
            yield return Load("Nivel1");
            Spawner.StopSpawning();
            var h = Player;
            Object.Instantiate(EnemyPrefab<EnemyChaser>(), h.transform.position + new Vector3(3f, 0f, 0f), Quaternion.identity);
            yield return WaitUntil(() => h.Current < h.Max, 4f, "daño por contacto del Corredor");
        }

        [UnityTest]
        public IEnumerator Spawner_UsesRandomPoints_RespectsMaxAlive_AndStopsAtGameOver()
        {
            yield return Load("Nivel1");
            var s = Spawner;
            s.StopSpawning();
            var points = s.SpawnPoints.Select(t => t.position).ToList();
            var usedPoints = new HashSet<int>();
            var usedTypes = new HashSet<string>();

            for (int round = 0; round < 6; round++)
            {
                for (int i = 0; i < 10; i++) s.Spawn();
                Assert.AreEqual(s.MaxEnemiesAlive, s.AliveCount, "Respeta MaxEnemiesAlive");
                foreach (var e in EnemyHealth.Alive.ToList())
                {
                    int idx = points.FindIndex(p => Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(e.transform.position.x, 0f, e.transform.position.z)) < 2.1f);
                    Assert.GreaterOrEqual(idx, 0, "Aparece en un SpawnPoint");
                    usedPoints.Add(idx);
                    usedTypes.Add(e.name);
                    e.TakeDamage(999, e.transform.position);
                }
                yield return null;
            }
            Assert.GreaterOrEqual(usedPoints.Count, 2, "Varios puntos distintos");
            Assert.AreEqual(2, usedTypes.Count, "Salen los dos tipos de enemigo");

            s.StartSpawning();
            GameController.Instance.GameOver();
            Assert.IsFalse(s.IsSpawning);
        }

        // ------------------------------------------------------------ 5. Niveles y Boss

        [UnityTest]
        public IEnumerator Exit_LoadsNivel2_KeepsHealthAndAmmo_AndNivel2IsHarder()
        {
            yield return Load("Nivel1");
            var s1 = Spawner;
            s1.StopSpawning();
            int max1 = s1.MaxEnemiesAlive;
            float interval1 = s1.SpawnInterval;
            string label1 = GameController.Instance.LevelLabel;
            var h = Player;
            h.TakeDamage(20, h.transform.position + Vector3.left);
            Assert.IsTrue(Weapon.TryFire());
            yield return null;

            var exit = Object.FindAnyObjectByType<LevelExit>();
            Teleport(h, new Vector3(exit.transform.position.x, 0f, exit.transform.position.z));
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Nivel2", 5f, "carga de Nivel2");
            yield return null;
            yield return null;

            Assert.AreEqual(80, Player.Current, "La vida se conserva");
            Assert.AreEqual(11, Weapon.Magazine, "La munición se conserva");
            Assert.AreNotEqual(label1, GameController.Instance.LevelLabel);
            var s2 = Spawner;
            Assert.Greater(s2.MaxEnemiesAlive, max1);
            Assert.Less(s2.SpawnInterval, interval1);
            Assert.Greater(s2.HealthMultiplier, 1f);
            Assert.Greater(s2.FireRateMultiplier, 1f);
        }

        [UnityTest]
        public IEnumerator Boss_AppearsWithBar_ChangesPhaseAt50_AndDeathGivesVictory()
        {
            yield return Load("Nivel2");
            var spawner = Spawner;
            var boss = Object.FindAnyObjectByType<BossController>();
            Assert.IsFalse(boss.IsActive);
            Assert.IsNull(ActiveByName("PanelBoss"), "La barra del Boss no se ve antes de tiempo");

            var trigger = Object.FindAnyObjectByType<BossArenaTrigger>();
            Teleport(Player, new Vector3(trigger.transform.position.x, 0f, trigger.transform.position.z));
            yield return WaitUntil(() => boss.IsActive, 8f, "activación del Boss (tras la cinemática)");
            yield return null;
            Assert.IsFalse(spawner.IsSpawning, "Se detienen los spawns normales");
            Assert.IsNotNull(ActiveByName("Compuerta"), "La compuerta se cierra");
            Assert.IsNotNull(ActiveByName("PanelBoss"), "Barra del Boss visible");
            Assert.AreEqual("music_boss", AudioManager.Instance.CurrentMusic.name);

            var body = boss.transform.Find("Visual/Cuerpo").GetComponent<Renderer>();
            Assert.AreEqual("M_Boss_Flesh", body.sharedMaterial.name);
            boss.Health.TakeDamage(boss.Health.Max / 2, boss.transform.position);
            yield return null;
            Assert.IsTrue(boss.IsPhase2, "Fase 2 al 50 %");
            Assert.AreEqual("M_Boss_Fase2", body.sharedMaterial.name, "Cambia de material");

            boss.Health.TakeDamage(9999, boss.transform.position);
            yield return null;
            Assert.AreEqual(GameState.Victory, GameController.Instance.State);
            Assert.IsNotNull(ActiveByName("PanelVictory"));
            Assert.AreEqual("music_victory", AudioManager.Instance.CurrentMusic.name);
            Assert.IsFalse(spawner.IsSpawning);
        }

        [UnityTest]
        public IEnumerator Boss_FiresFanAndCharges()
        {
            yield return Load("Nivel2");
            Spawner.StopSpawning();
            var boss = Object.FindAnyObjectByType<BossController>();
            var trigger = Object.FindAnyObjectByType<BossArenaTrigger>();
            Teleport(Player, new Vector3(trigger.transform.position.x, 0f, trigger.transform.position.z));
            var h = Player;
            yield return WaitUntil(() => boss.IsActive, 8f, "activación del Boss (tras la cinemática)");
            // El Player se cura cada frame para que la prueba no acabe en Game Over.
            yield return WaitUntil(() => { h.Heal(100); return ProjectilePool.ActiveCount >= 5; }, 3f, "abanico de balas");
            yield return WaitUntil(() => { h.Heal(100); return boss.State == BossController.BossState.Telegraph; }, 6f, "aviso de embestida");
            yield return WaitUntil(() => { h.Heal(100); return boss.State == BossController.BossState.Charging || boss.State == BossController.BossState.Recover; }, 2f, "embestida");
        }

        // ------------------------------------------------------------ pausa y táctil

        [UnityTest]
        public IEnumerator Esc_PausesAndResumes()
        {
            yield return Load("Nivel1");
            PressAndRelease(keyboard.escapeKey);
            yield return null;
            yield return null;
            Assert.AreEqual(GameState.Paused, GameController.Instance.State);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsNotNull(ActiveByName("PanelPausa"));
            Assert.IsFalse(Weapon.TryFire(), "En pausa no se dispara");
            PressAndRelease(keyboard.escapeKey);
            yield return null;
            yield return null;
            Assert.AreEqual(GameState.Playing, GameController.Instance.State);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator TouchControls_MoveFireAndReload()
        {
            yield return Load("Nivel1");
            Spawner.StopSpawning();
            Object.FindAnyObjectByType<TouchControls>().SetShowOnDesktop(true);
            yield return null;
            yield return null;
            var fire = ActiveByName("BotonDisparar").GetComponent<TouchButton>();
            var reload = ActiveByName("BotonRecargar").GetComponent<TouchButton>();
            Assert.IsNotNull(ActiveByName("BotonPausa"), "Botón táctil de pausa");

            fire.SetPressed(true);
            yield return null;
            yield return null;
            fire.SetPressed(false);
            Assert.Less(Weapon.Magazine, 12, "Botón DISPARAR");

            reload.SetPressed(true);
            yield return null;
            yield return null;
            reload.SetPressed(false);
            Assert.IsTrue(Weapon.IsReloading, "Botón RECARGAR");

            Vector3 start = Player.transform.position;
            MobileInput.Move = new Vector2(0f, 1f);
            yield return new WaitForSeconds(0.5f);
            MobileInput.Move = Vector2.zero;
            Assert.Greater(Vector3.Distance(start, Player.transform.position), 1f, "Joystick mueve al Player");
        }
    }
}
