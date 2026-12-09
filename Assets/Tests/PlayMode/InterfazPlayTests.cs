using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Umbra.Tests
{
    /// <summary>
    /// Pruebas de la interfaz de la tarea 006 (flujo de pantallas, opciones, récords,
    /// confirmación, salto, avisos del HUD) sobre las escenas reales.
    /// </summary>
    public class InterfazPlayTests : InputTestFixture
    {
        private Keyboard keyboard;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            PlayerSession.Reset();
            RunStats.Reset();
            MobileInput.Clear();
            GameSettings.ResetAll();
            RecordBook.Clear();
            Time.timeScale = 1f;
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            MobileInput.Clear();
            GameSettings.ResetAll();
            RecordBook.Clear();
            base.TearDown();
        }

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

        private static GameObject Active(string name) => GameObject.Find(name);

        private static void Click(string panel, string button)
        {
            var p = Active(panel);
            Assert.IsNotNull(p, "Panel visible: " + panel);
            var b = p.GetComponentsInChildren<Button>().FirstOrDefault(x => x.name == button);
            Assert.IsNotNull(b, $"Botón {button} en {panel}");
            b.onClick.Invoke();
        }

        private static IEnumerator Frames(int n = 2)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        private IEnumerator StartLevel(string scene)
        {
            yield return Load(scene);
            Object.FindAnyObjectByType<EnemySpawner>().StopSpawning();
            foreach (var e in EnemyHealth.Alive.ToArray()) Object.Destroy(e.gameObject);
            yield return null;
        }

        // ------------------------------------------------------------ flujo

        [UnityTest]
        public IEnumerator Menu_OptionsAndRecords_ReturnToMenu()
        {
            yield return Load("Menu");
            Assert.IsNotNull(Active("BotonOpciones"));
            Assert.IsNotNull(Active("BotonRecords"));

            Click("MenuPrincipal", "BotonOpciones");
            yield return Frames();
            Assert.IsNotNull(Active("PanelOpciones"), "Se abre Opciones");
            Assert.IsNull(Active("MenuPrincipal"), "El menú se oculta");
            PressAndRelease(keyboard.escapeKey);
            yield return Frames();
            Assert.IsNull(Active("PanelOpciones"), "Esc cierra Opciones");
            Assert.IsNotNull(Active("MenuPrincipal"), "Vuelve al menú");

            Click("MenuPrincipal", "BotonRecords");
            yield return Frames();
            Assert.IsNotNull(Active("PanelRecords"));
            Assert.IsNotNull(Active("SinRecords"), "Sin récords: mensaje de lista vacía");
            Assert.IsFalse(Active("Boton_BorrarRecords").GetComponent<Button>().interactable, "Borrar récords, desactivado sin récords");
            Click("PanelRecords", "Boton_Volver");
            yield return Frames();
            Assert.IsNotNull(Active("MenuPrincipal"));
        }

        [UnityTest]
        public IEnumerator Pause_Options_ReturnsToPause_GameStaysFrozen()
        {
            yield return StartLevel("Nivel1");
            PressAndRelease(keyboard.escapeKey);
            yield return Frames();
            Assert.AreEqual(GameState.Paused, GameController.Instance.State);

            Click("PanelPausa", "Boton_Opciones");
            yield return Frames();
            Assert.IsNotNull(Active("PanelOpciones"));
            Assert.IsNull(Active("PanelPausa"));
            Assert.AreEqual(0f, Time.timeScale, "Con Opciones abierta el juego sigue congelado");

            PressAndRelease(keyboard.escapeKey);
            yield return Frames();
            Assert.IsNull(Active("PanelOpciones"));
            Assert.IsNotNull(Active("PanelPausa"), "Vuelve a la pausa, no a la partida");
            Assert.AreEqual(GameState.Paused, GameController.Instance.State);
            Assert.AreEqual(0f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Pause_Menu_AsksConfirmation()
        {
            yield return StartLevel("Nivel1");
            GameController.Instance.Pause();
            yield return Frames();

            Click("PanelPausa", "Boton_Menú");
            yield return Frames();
            Assert.IsNotNull(Active("PanelConfirmarMenu"), "Pide confirmación");
            Assert.AreEqual("Nivel1", SceneManager.GetActiveScene().name);

            PressAndRelease(keyboard.escapeKey);
            yield return Frames();
            Assert.IsNull(Active("PanelConfirmarMenu"), "Esc = Cancelar");
            Assert.IsNotNull(Active("PanelPausa"));

            Click("PanelPausa", "Boton_Menú");
            yield return Frames();
            Click("PanelConfirmarMenu", "Boton_SalirAlMenu");
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Menu", 5f, "menú");
        }

        [UnityTest]
        public IEnumerator GameOver_LocksButtons_ThenRestartGoesToNivel1()
        {
            yield return StartLevel("Nivel2");
            GameController.Instance.GameOver();
            yield return Frames();
            var panel = Active("PanelGameOver");
            Assert.IsNotNull(panel);
            Assert.IsTrue(panel.GetComponent<PanelFocus>().Locked, "Botones bloqueados al aparecer");
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsFalse(panel.GetComponent<PanelFocus>().Locked, "Se desbloquean al segundo");
            Assert.AreEqual("Boton_Reiniciar", UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.name, "Foco en Reiniciar");

            var old = GameController.Instance;
            Click("PanelGameOver", "Boton_Reiniciar");
            yield return WaitUntil(() => GameController.Instance != null && GameController.Instance != old, 5f, "reinicio");
            yield return null;
            Assert.AreEqual("Nivel1", SceneManager.GetActiveScene().name, "Reiniciar va al Nivel 1 sin pasar por el menú");
        }

        // ------------------------------------------------------------ opciones

        [UnityTest]
        public IEnumerator Options_ApplyImmediately_AndAreSaved()
        {
            yield return StartLevel("Nivel1");
            Assert.IsNull(Active("BotonSaltar"), "En PC los botones táctiles empiezan ocultos");

            GameController.Instance.Pause();
            GameController.Instance.OpenOptions();
            yield return Frames();
            var opts = Active("PanelOpciones");
            var music = opts.GetComponentsInChildren<Slider>().First(s => s.name == "DeslizadorMusica");
            Assert.AreEqual(GameSettings.DefaultMusic, music.value, 0.001f);
            music.value = 0.3f;
            Assert.AreEqual(0.3f, PlayerPrefs.GetFloat("umbra.musica"), 0.001f, "Se guarda con PlayerPrefs");

            var touch = opts.GetComponentsInChildren<Toggle>().First(t => t.name == "InterruptorTactiles");
            touch.isOn = true;
            Assert.IsTrue(GameSettings.ShowTouchControls);
            Assert.AreEqual("SÍ", touch.GetComponentsInChildren<TMP_Text>().First(t => t.name == "Estado").text, "Estado escrito, no solo color");

            GameController.Instance.Back();
            yield return Frames();
            GameController.Instance.Resume();
            yield return Frames(3);
            Assert.IsNotNull(Active("BotonSaltar"), "Al activar la opción aparecen los botones táctiles");
            Assert.IsNotNull(Active("BotonDisparar"));
        }

        // ------------------------------------------------------------ récords y avisos

        [UnityTest]
        public IEnumerator Records_NewRecordShownAndSaved()
        {
            yield return StartLevel("Nivel1");
            RunStats.AddKill(false);
            RunStats.AddKill(false);
            GameController.Instance.GameOver();
            yield return Frames();
            var info = Active("PanelGameOver").GetComponent<EndPanelInfo>();
            StringAssert.Contains("¡Nuevo récord!", info.RecordText);
            StringAssert.Contains("200 puntos", info.StatsText);
            Assert.AreEqual(1, RecordBook.Entries.Count);
            Assert.AreEqual("Nivel 1", RecordBook.Entries[0].result);

            Assert.AreEqual(1, RecordBook.Submit(500, 10f, "Victoria"), "Más puntos = puesto 1");
            Assert.AreEqual(2, RecordBook.Entries.Count);
            for (int i = 0; i < 6; i++) RecordBook.Submit(50 + i, 99f, "Nivel 1");
            Assert.AreEqual(RecordBook.Capacity, RecordBook.Entries.Count, "Solo se guardan 5");
        }

        [UnityTest]
        public IEnumerator Hud_LowHealthWarning_Below25Percent()
        {
            yield return StartLevel("Nivel1");
            var hud = Object.FindAnyObjectByType<HUD>();
            var player = Object.FindAnyObjectByType<PlayerHealth>();
            Assert.IsFalse(hud.LowHealthShown);
            player.TakeDamage(player.Max - player.Max / 5, player.transform.position + Vector3.right);
            yield return Frames();
            Assert.IsTrue(hud.LowHealthShown, "Aviso de vida baja");
            Assert.IsNotNull(Active("PanelAvisos"));
        }

        [UnityTest]
        public IEnumerator Jump_DodgesEnemyBullets()
        {
            yield return StartLevel("Nivel1");
            var player = Object.FindAnyObjectByType<PlayerHealth>();
            var controller = player.GetComponent<PlayerController>();
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            var shooterPrefab = spawner.EnemyPrefabs.First(p => p.GetComponent<EnemyShooter>() != null);
            var bulletPrefab = shooterPrefab.GetComponent<EnemyShooter>().BulletPrefab;
            yield return new WaitForSeconds(1.6f); // fin de la invulnerabilidad inicial, si la hay

            PressAndRelease(keyboard.spaceKey);
            yield return null;
            Assert.IsTrue(controller.IsAirborne, "Espacio = saltar");
            int hp = player.Current;
            Vector3 origin = player.transform.position + new Vector3(-1.5f, Projectile.FlightHeight, 0f);
            ProjectilePool.Spawn(bulletPrefab, origin, Quaternion.identity).Launch(Vector3.right, 20f, 10, Team.Enemy);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(hp, player.Current, "En el aire la bala pasa por debajo");

            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(controller.IsAirborne, "El salto dura poco");
            ProjectilePool.Spawn(bulletPrefab, origin, Quaternion.identity).Launch(Vector3.right, 20f, 10, Team.Enemy);
            yield return new WaitForSeconds(0.3f);
            Assert.Less(player.Current, hp, "En el suelo la bala sí daña");
        }

        [UnityTest]
        public IEnumerator BossIntro_FreezesGame_EscSkips_ThenBossFights()
        {
            yield return Load("Nivel2"); // sin StartLevel: borraría también al Boss
            Object.FindAnyObjectByType<EnemySpawner>().StopSpawning();
            var boss = Object.FindAnyObjectByType<BossController>();
            var trigger = Object.FindAnyObjectByType<BossArenaTrigger>();
            var player = Object.FindAnyObjectByType<PlayerHealth>();
            var p = new Vector3(trigger.transform.position.x, 0f, trigger.transform.position.z);
            player.GetComponent<Rigidbody>().position = p;
            player.transform.position = p;
            yield return WaitUntil(() => BossIntro.Current != null, 2f, "empieza la cinemática");
            Assert.AreEqual(GameState.Cinematic, GameController.Instance.State);
            Assert.IsFalse(boss.IsActive, "El Boss espera a que acabe la cinemática");
            Assert.IsNotNull(Active("Cinematica_PresentacionBoss"));
            int hp = player.Current;
            player.TakeDamage(10, p);
            Assert.AreEqual(hp, player.Current, "Nadie recibe daño durante la cinemática");

            yield return new WaitForSeconds(0.6f);
            PressAndRelease(keyboard.escapeKey);
            yield return Frames(3);
            Assert.IsNull(BossIntro.Current, "Esc la salta");
            Assert.AreEqual(GameState.Playing, GameController.Instance.State, "Esc no abre la pausa: solo salta");
            Assert.IsTrue(boss.IsActive, "Al saltarla el Boss empieza a luchar");
            Assert.IsNull(Active("Cinematica_PresentacionBoss"));
        }

        [UnityTest]
        public IEnumerator Victory_UnlocksVeteranVisor_Remembered()
        {
            Unlocks.Clear();
            yield return StartLevel("Nivel1");
            Assert.IsFalse(Object.FindAnyObjectByType<VeteranVisor>().Applied);
            GameController.Instance.Victory();
            Assert.IsTrue(Unlocks.Veteran, "Ganar desbloquea el visor de veterano");
            yield return Load("Menu");
            yield return Frames(2);
            Assert.IsNotNull(Active("Desbloqueado"), "El menú lo anuncia");
            yield return StartLevel("Nivel1");
            Assert.IsTrue(Object.FindAnyObjectByType<VeteranVisor>().Applied, "El visor sale en ámbar en la siguiente partida");
            Unlocks.Clear();
        }
    }
}
