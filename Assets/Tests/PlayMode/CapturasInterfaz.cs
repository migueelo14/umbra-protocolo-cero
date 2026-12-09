using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Umbra.Demo;

namespace Umbra.Tests
{
    /// <summary>
    /// Capturas de las pantallas reales para el GDD (apartado «diseñado vs construido»):
    /// 8 pantallas a 1920×1080 (16:9) y menú + partida con botones táctiles a 2400×1080 (20:9).
    /// Se juega una partida de verdad (Nivel 1 → Nivel 2 → Boss) y se fotografía cada pantalla.
    /// Lenta y solo a propósito:  -testFilter "Umbra.Tests.CapturasInterfaz"
    /// Salida: Builds/Capturas/*.png
    /// </summary>
    [Explicit, Category("Capturas")]
    public class CapturasInterfaz
    {
        private static readonly string Dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Capturas"));

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            MobileInput.Clear();
            GameSettings.ResetAll();
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator CapturarPantallas()
        {
            Directory.CreateDirectory(Dir);
            GameSettings.ResetAll();
            GameSettings.ShowTouchControls = false;
            RecordBook.Clear();
            Unlocks.Clear();
            // Partidas anteriores de la sesión de pruebas (para que la tabla de récords tenga filas).
            RecordBook.Submit(3150, 291f, "Nivel 2");
            RecordBook.Submit(1400, 160f, "Nivel 1");
            RecordBook.Submit(600, 75f, "Nivel 1");

            // ---- 1. Inicio (16:9 y 20:9)
            SceneManager.LoadScene(GameController.MenuScene);
            yield return Wait(2f);
            yield return Shot("01_inicio_16x9", 1920, 1080);
            yield return Shot("09_inicio_20x9", 2400, 1080);
            yield return StatesShot();
            GameController.Instance.OpenOptions();
            yield return Wait(0.5f);
            yield return Shot("05b_opciones_desde_inicio_16x9", 1920, 1080);
            GameController.Instance.Back();
            yield return Wait(0.3f);

            // ---- 2. Nivel 1 jugando de verdad
            GameController.Instance.StartGame();
            yield return WaitScene(GameController.Level1Scene);
            yield return MapShot("14_mapa_nivel1");
            var bot = Bot();
            bot.SetGoal(30f, 12f);
            yield return WaitFor(() => RunStats.Kills >= 1, 40f);
            yield return WaitFor(() => bot.HasTarget && EnemyHealth.Alive.Count >= 2, 30f);
            yield return Wait(0.4f);
            yield return Shot("02_nivel1_16x9", 1920, 1080);

            // Botones táctiles (solo en 20:9).
            GameSettings.ShowTouchControls = true;
            yield return Wait(0.3f);
            yield return Shot("10_nivel1_tactil_20x9", 2400, 1080);
            GameSettings.ShowTouchControls = false;
            yield return Wait(0.2f);

            // ---- 3. Pausa, Opciones y confirmación
            var gc = GameController.Instance;
            gc.Pause();
            yield return WaitReal(0.6f);
            yield return Shot("04_pausa_16x9", 1920, 1080);
            gc.OpenOptions();
            yield return WaitReal(0.5f);
            yield return Shot("05_opciones_16x9", 1920, 1080);
            gc.Back();
            yield return WaitReal(0.3f);
            gc.AskGoToMenu();
            yield return WaitReal(0.5f);
            yield return Shot("12_confirmar_menu_16x9", 1920, 1080);
            gc.Back();
            yield return WaitReal(0.3f);
            gc.Resume();
            yield return Wait(0.3f);

            // ---- Avisos del HUD (vida baja y sin balas)
            var health = Object.FindAnyObjectByType<PlayerHealth>();
            var weapon = Object.FindAnyObjectByType<PlayerWeapon>();
            bot.Fight = false;
            bot.AutoReload = false;
            bot.AutoPickups = false;
            int guard = 0;
            while (weapon.Magazine > 0 && guard++ < 200)
            {
                weapon.TryFire();
                yield return new WaitForSeconds(0.2f);
            }
            if (health.Current > health.Max / 5) health.TakeDamage(health.Current - health.Max / 5, health.transform.position + Vector3.forward);
            yield return Wait(0.4f);
            yield return Shot("11_avisos_hud_16x9", 1920, 1080);
            health.Heal(health.Max);
            weapon.StartReload();
            bot.Fight = true;
            bot.AutoReload = true;
            bot.AutoPickups = true;
            yield return Wait(2f);

            // ---- 4. Nivel 2 y Boss
            GameController.Instance.LoadNextLevel();
            yield return WaitScene(GameController.Level2Scene);
            yield return MapShot("15_mapa_nivel2");
            yield return Wait(1f);
            var trigger = Object.FindAnyObjectByType<BossArenaTrigger>();
            var boss = Object.FindAnyObjectByType<BossController>();
            var player = Object.FindAnyObjectByType<PlayerController>();
            var rb = player.GetComponent<Rigidbody>();
            var p = new Vector3(trigger.transform.position.x, 0f, trigger.transform.position.z);
            rb.position = p;
            player.transform.position = p;
            bot = Bot();
            // Cinemática «Presentación del Boss»: tres viñetas del storyboard.
            yield return WaitFor(() => BossIntro.Current != null, 3f);
            var intro = BossIntro.Current;
            yield return WaitFor(() => intro.Elapsed >= 0.9f, 3f);
            yield return Shot("13_cine_1", 1920, 1080);
            yield return WaitFor(() => intro.Elapsed >= 2.3f, 3f);
            yield return Shot("13_cine_2", 1920, 1080);
            yield return WaitFor(() => intro.Elapsed >= 3.9f, 3f);
            yield return Shot("13_cine_3", 1920, 1080);
            yield return WaitFor(() => boss.IsActive, 5f);
            yield return Wait(3f);
            yield return Shot("03_nivel2_boss_16x9", 1920, 1080);

            // ---- 5. Victoria y Récords
            Object.FindAnyObjectByType<PlayerHealth>().Heal(999);
            boss.Health.TakeDamage(boss.Health.Max * 2, boss.transform.position);
            yield return WaitFor(() => GameController.Instance.State == GameState.Victory, 5f);
            yield return WaitReal(1.4f);
            yield return Shot("06_victoria_16x9", 1920, 1080);
            GameController.Instance.OpenRecords();
            yield return WaitReal(0.5f);
            yield return Shot("08_records_16x9", 1920, 1080);
            GameController.Instance.Back();
            yield return WaitReal(0.3f);

            // ---- 6. Game Over (otra partida: Volver a jugar → Nivel 1)
            var won = GameController.Instance;
            won.Restart();
            yield return WaitFor(() => GameController.Instance != null && GameController.Instance != won
                && SceneManager.GetActiveScene().name == GameController.Level1Scene, 8f);
            yield return Wait(0.5f);
            bot = Bot();
            bot.SetGoal(30f, 12f);
            yield return WaitFor(() => RunStats.Kills >= 1, 30f);
            var h = Object.FindAnyObjectByType<PlayerHealth>();
            h.TakeDamage(h.Max * 2, h.transform.position + Vector3.forward);
            yield return WaitFor(() => GameController.Instance.State == GameState.GameOver, 5f);
            yield return WaitReal(1.4f);
            yield return Shot("07_gameover_16x9", 1920, 1080);

            Debug.Log("[UMBRA capturas] " + string.Join(", ", Directory.GetFiles(Dir, "*.png").Select(Path.GetFileName)));
        }

        // ------------------------------------------------------------ utilidades

        /// <summary>Vista cenital ortográfica de todo el nivel (mapa del GDD), sin HUD.</summary>
        /// <summary>
        /// Los cinco estados del prefab BotonUmbra, de verdad: cinco copias del botón JUGAR del
        /// menú y a cada una se le manda el evento de su estado (ratón encima, pulsado, foco del
        /// teclado, desactivado).
        /// </summary>
        private static IEnumerator StatesShot()
        {
            var play = GameObject.Find("BotonJugar");
            var canvas = play.GetComponentInParent<Canvas>().rootCanvas;
            var board = new GameObject("EstadosBoton", typeof(RectTransform), typeof(Image));
            board.transform.SetParent(canvas.transform, false);
            var brt = (RectTransform)board.transform;
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            board.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.04f, 1f);
            string[] names = { "Normal", "Highlighted", "Pressed", "Selected", "Disabled" };
            var copies = new Button[5];
            var font = play.GetComponentInChildren<TMP_Text>().font;
            for (int i = 0; i < 5; i++)
            {
                var go = Object.Instantiate(play, board.transform);
                go.name = "Estado_" + names[i];
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(320f, 104f);
                rt.anchoredPosition = new Vector2(-760f + i * 380f, 40f);
                copies[i] = go.GetComponent<Button>();
                var label = new GameObject("Rotulo", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                label.transform.SetParent(board.transform, false);
                label.font = font;
                label.text = names[i];
                label.fontSize = 36f;
                label.color = new Color(0.78f, 0.8f, 0.82f);
                label.alignment = TextAlignmentOptions.Center;
                label.rectTransform.sizeDelta = new Vector2(360f, 60f);
                label.rectTransform.anchoredPosition = new Vector2(-760f + i * 380f, -70f);
            }
            yield return null;
            var ev = EventSystem.current;
            ev.SetSelectedGameObject(copies[3].gameObject);
            var data = new PointerEventData(ev);
            copies[1].OnPointerEnter(data);
            copies[2].navigation = new Navigation { mode = Navigation.Mode.None };
            copies[2].OnPointerEnter(data);
            copies[2].OnPointerDown(data);
            copies[4].interactable = false;
            yield return Wait(0.4f);
            yield return Shot("16_estados_boton", 1920, 1080);
            Object.Destroy(board);
            ev.SetSelectedGameObject(play);
            yield return null;
        }

        private static IEnumerator MapShot(string name)
        {
            var cam = Camera.main;
            var follow = cam.GetComponent<CameraFollow>();
            follow.enabled = false;
            var env = GameObject.Find("Environment");
            var rends = (env != null ? env.GetComponentsInChildren<Renderer>() : Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None));
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas).ToList();
            foreach (var c in canvases) c.enabled = false;
            var pos = cam.transform.position;
            var rot = cam.transform.rotation;
            float size = cam.orthographicSize;
            cam.transform.SetPositionAndRotation(new Vector3(b.center.x, 80f, b.center.z), Quaternion.Euler(90f, 0f, 0f));
            cam.orthographicSize = Mathf.Max(b.extents.z, b.extents.x * 1080f / 1920f) + 1f;
            yield return Shot(name, 1920, 1080);
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.orthographicSize = size;
            foreach (var c in canvases) if (c != null) c.enabled = true;
            follow.enabled = true;
        }

        private static DemoBot Bot()
        {
            var pc = Object.FindAnyObjectByType<PlayerController>();
            var bot = pc.GetComponent<DemoBot>();
            return bot != null ? bot : pc.gameObject.AddComponent<DemoBot>();
        }

        private static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSeconds(seconds);
        }

        private static IEnumerator WaitReal(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        private static IEnumerator WaitFor(System.Func<bool> condition, float timeout)
        {
            float t = 0f;
            while (!condition() && t < timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private static IEnumerator WaitScene(string scene)
        {
            yield return WaitFor(() => SceneManager.GetActiveScene().name == scene && GameController.Instance != null, 10f);
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
            yield return null;
        }

        /// <summary>
        /// Renderiza la cámara y la UI a una textura de <paramref name="w"/>×<paramref name="h"/>
        /// (los lienzos pasan un momento a Screen Space - Camera para que el Canvas Scaler use ese tamaño).
        /// </summary>
        private static IEnumerator Shot(string name, int w, int h)
        {
            var cam = Camera.main;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
            var oldTarget = cam.targetTexture;
            cam.targetTexture = rt;
            foreach (var c in canvases)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = cam.nearClipPlane + 0.5f;
            }
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();

            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else cam.Render();

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);

            cam.targetTexture = oldTarget;
            foreach (var c in canvases)
                if (c != null) c.renderMode = RenderMode.ScreenSpaceOverlay;
            rt.Release();
            Object.Destroy(rt);
            yield return null;
        }
    }
}
