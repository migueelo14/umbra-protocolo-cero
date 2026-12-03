using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static Umbra.EditorTools.BuilderUtil;

namespace Umbra.EditorTools
{
    /// <summary>
    /// Genera las tres escenas de la entrega: Menu, Nivel1 (Sector de Contención, paleta fría)
    /// y Nivel2 (Laboratorio del Núcleo, paleta roja, más difícil y con el Boss).
    /// </summary>
    public static class UmbraScenes
    {
        private static readonly Color Cyan = new Color(0.35f, 0.9f, 1f);
        private static readonly Color Red = new Color(0.95f, 0.2f, 0.15f);
        private static readonly Color Amber = new Color(1f, 0.75f, 0.2f);

        /// <summary>Todo lo que comparten las escenas de nivel mientras se construyen.</summary>
        private sealed class Ctx
        {
            public UmbraAssets.Mats M;
            public TMP_FontAsset Font;
            public Sprite Circle, Panel;
            public Transform Env;
            public bool Cold;
        }

        private static Ctx Begin(bool cold)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene descarga assets no referenciados: volver a cargarlos aquí.
            var ctx = new Ctx
            {
                M = new UmbraAssets.Mats(),
                Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UmbraAssets.FontAsset),
                Circle = AssetDatabase.LoadAssetAtPath<Sprite>(UmbraAssets.CircleSprite),
                Panel = AssetDatabase.LoadAssetAtPath<Sprite>(UmbraAssets.PanelSprite),
                Cold = cold,
            };
            Lighting(cold);
            ctx.Env = new GameObject("Environment").transform;
            return ctx;
        }

        private static void Lighting(bool cold)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = cold ? new Color(0.16f, 0.2f, 0.27f) : new Color(0.24f, 0.09f, 0.08f);
            RenderSettings.fog = false;
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = cold ? new Color(0.7f, 0.82f, 1f) : new Color(1f, 0.55f, 0.45f);
            sun.intensity = cold ? 0.9f : 0.7f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        }

        // ================================================================ geometría

        private static void Floor(Ctx c, float w, float d)
        {
            Box("Suelo", c.Env, new Vector3(w / 2f, -0.25f, d / 2f), new Vector3(w, 0.5f, d), c.Cold ? c.M.FloorCold : c.M.FloorRed, GameLayers.Ground);
        }

        /// <summary>Pared recta entre dos puntos del suelo (alineada a X o a Z).</summary>
        private static GameObject Wall(Ctx c, string name, Vector2 a, Vector2 b, float height, Material mat, float thickness = 0.5f)
        {
            Vector3 center = new Vector3((a.x + b.x) / 2f, height / 2f, (a.y + b.y) / 2f);
            Vector3 size = Mathf.Abs(a.x - b.x) > Mathf.Abs(a.y - b.y)
                ? new Vector3(Mathf.Abs(a.x - b.x) + thickness, height, thickness)
                : new Vector3(thickness, height, Mathf.Abs(a.y - b.y) + thickness);
            return Box(name, c.Env, center, size, mat, GameLayers.Environment);
        }

        private static void Crate(Ctx c, float x, float z, float size)
        {
            Box($"Caja_{x}_{z}", c.Env, new Vector3(x, size / 2f, z), Vector3.one * size, c.M.Crate, GameLayers.Environment);
        }

        private static void Tank(Ctx c, float x, float z, Material glass)
        {
            var t = Prim(PrimitiveType.Cylinder, $"Tanque_{x}_{z}", c.Env, new Vector3(x, 1.3f, z), new Vector3(1.8f, 1.3f, 1.8f), glass, GameLayers.Environment, collider: true);
            GameObjectUtility.SetStaticEditorFlags(t, StaticEditorFlags.BatchingStatic);
            Deco(PrimitiveType.Cylinder, "Base", t.transform, new Vector3(0f, -0.95f, 0f), new Vector3(1.15f, 0.08f, 1.15f), c.M.Metal);
            Deco(PrimitiveType.Cylinder, "Tapa", t.transform, new Vector3(0f, 0.95f, 0f), new Vector3(1.15f, 0.08f, 1.15f), c.M.Metal);
        }

        private static void Stripe(Ctx c, Vector3 pos, Vector3 size)
        {
            Deco(PrimitiveType.Cube, "Franja", c.Env, pos + Vector3.up * 0.01f, new Vector3(size.x, 0.02f, size.z), c.M.Hazard);
        }

        private static void PointLight(Ctx c, Vector3 pos, Color color, float intensity, float range, bool pulse = false)
        {
            var l = new GameObject("Luz").AddComponent<Light>();
            l.transform.SetParent(c.Env, false);
            l.transform.position = pos;
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            if (pulse)
            {
                var p = l.gameObject.AddComponent<LightPulse>();
                Float(p, "minIntensity", intensity * 0.4f);
                Float(p, "maxIntensity", intensity * 1.4f);
                Float(p, "speed", 0.8f);
            }
        }

        private static void Sign(Ctx c, string text, Vector3 pos, float yaw, Color color, float size = 5f)
        {
            var go = new GameObject($"Cartel_{text}");
            go.transform.SetParent(c.Env, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = c.Font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(12f, 2f);
            tmp.fontStyle = FontStyles.Bold;
        }

        private static void BakeNavMesh(Ctx c, string sceneName)
        {
            Physics.SyncTransforms();
            var surface = c.Env.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = GameLayers.Mask(GameLayers.Ground, GameLayers.Environment);
            surface.BuildNavMesh();
            string path = $"Assets/Scenes/{sceneName}_NavMesh.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surface.navMeshData, path);
        }

        // ================================================================ piezas comunes de nivel

        private static CameraFollow BuildCamera(Transform target, Vector2 min, Vector2 max, Color background)
        {
            var go = new GameObject("MainCamera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            go.AddComponent<AudioListener>();
            var follow = go.AddComponent<CameraFollow>();
            Ref(follow, "target", target);
            Vec2(follow, "boundsMin", min);
            Vec2(follow, "boundsMax", max);
            // Colocación inicial ya en el Editor (la vista de escena coincide con el juego).
            var rot = Quaternion.Euler(40f, 45f, 0f);
            Vector3 focus = new Vector3(Mathf.Clamp(target.position.x, min.x, max.x), 0f, Mathf.Clamp(target.position.z, min.y, max.y));
            go.transform.SetPositionAndRotation(focus - rot * Vector3.forward * 30f, rot);
            return follow;
        }

        private static (GameController gc, AudioManager audio) BuildControllers(string label, string next, GameState initial, string music)
        {
            var gcGo = new GameObject("GameController");
            var gc = gcGo.AddComponent<GameController>();
            Enum(gc, "initialState", (int)initial);
            Str(gc, "levelLabel", label);
            Str(gc, "nextScene", next);
            Ref(gc, "pauseSfx", Sfx("sfx_ui_pause"));
            Ref(gc, "resumeSfx", Sfx("sfx_ui_resume"));

            var audioGo = new GameObject("AudioManager");
            var audio = audioGo.AddComponent<AudioManager>();
            Ref(audio, "screenMusic", Music(music));
            Ref(audio, "bossMusic", Music("music_boss"));
            Ref(audio, "victoryMusic", Music("music_victory"));
            Ref(audio, "gameOverMusic", Music("music_gameover"));
            return (gc, audio);
        }

        private static EnemySpawner BuildSpawner(Vector2[] points, string[] prefabs, int maxAlive, float interval,
            float hpMul, float fireMul, float speedMul)
        {
            var go = new GameObject("EnemySpawner");
            var spawner = go.AddComponent<EnemySpawner>();
            var ts = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var p = Empty($"SpawnPoint_{(char)('A' + i)}", go.transform, new Vector3(points[i].x, 0f, points[i].y));
                ts[i] = p;
            }
            var objs = new Object[prefabs.Length];
            for (int i = 0; i < prefabs.Length; i++) objs[i] = LoadPrefab(prefabs[i]);
            Refs(spawner, "spawnPoints", ts);
            Refs(spawner, "enemyPrefabs", objs);
            Int(spawner, "maxEnemiesAlive", maxAlive);
            Float(spawner, "spawnInterval", interval);
            Float(spawner, "minDistanceToPlayer", 7f);
            Float(spawner, "maxDistanceToPlayer", 22f);
            Float(spawner, "healthMultiplier", hpMul);
            Float(spawner, "fireRateMultiplier", fireMul);
            Float(spawner, "speedMultiplier", speedMul);
            Ref(spawner, "spawnVfx", LoadPrefab(UmbraAssets.VfxSpawn));
            Ref(spawner, "spawnSfx", Sfx("sfx_infected_attack"));
            return spawner;
        }

        private static Transform Pickups(Vector2[] health, Vector2[] ammo)
        {
            var root = new GameObject("Pickups").transform;
            foreach (var p in health) Instance(UmbraAssets.HealthPickupPrefab, root, new Vector3(p.x, 0f, p.y));
            foreach (var p in ammo) Instance(UmbraAssets.AmmoPickupPrefab, root, new Vector3(p.x, 0f, p.y));
            return root;
        }

        // ================================================================ UI

        private static RectTransform UI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static Image Img(RectTransform rt, Color color, Sprite sprite = null, bool raycast = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            img.raycastTarget = raycast;
            return img;
        }

        private static TextMeshProUGUI Txt(Ctx c, Transform parent, string name, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
        {
            var rt = UI(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = c.Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        private static Button Btn(Ctx c, Transform parent, string name, string label, Vector2 pos, Vector2 size, UnityAction action, AudioClip click,
            Color? color = null, Vector2? anchor = null)
        {
            var rt = Place(UI(name, parent), anchor ?? new Vector2(0.5f, 0.5f), pos, size);
            var img = Img(rt, color ?? new Color(0.12f, 0.14f, 0.17f, 0.95f), c.Panel, raycast: true);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.85f, 0.85f);
            colors.pressedColor = new Color(1f, 0.5f, 0.45f);
            button.colors = colors;
            var t = Txt(c, rt, "Texto", label, 42f, Color.white, style: FontStyles.Bold);
            Stretch(t.rectTransform);
            UnityEventTools.AddPersistentListener(button.onClick, action);
            var sound = rt.gameObject.AddComponent<UIButtonSound>();
            Ref(sound, "clickSfx", click);
            return button;
        }

        private static Canvas Canvas(string name)
        {
            var go = new GameObject(name) { layer = 5 };
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void EventSystemObject()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        /// <summary>Barra: fondo + relleno que se ajusta con anchorMax.x.</summary>
        private static RectTransform Bar(Ctx c, Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color fill)
        {
            var bg = Place(UI(name, parent), anchor, pos, size);
            Img(bg, new Color(0f, 0f, 0f, 0.65f), c.Panel);
            var fillRt = UI("Relleno", bg);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(4f, 4f);
            fillRt.offsetMax = new Vector2(-4f, -4f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            Img(fillRt, fill, c.Panel);
            return fillRt;
        }

        private static GameObject EndPanel(Ctx c, Transform parent, string name, string title, Color titleColor, string subtitle,
            params (string label, UnityAction action, AudioClip sfx)[] buttons)
        {
            var rt = UI(name, parent);
            Stretch(rt);
            Img(rt, new Color(0.02f, 0.02f, 0.03f, 0.82f), raycast: true);
            var t = Txt(c, rt, "Titulo", title, 120f, titleColor, style: FontStyles.Bold);
            Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(1400f, 170f));
            var s = Txt(c, rt, "Subtitulo", subtitle, 38f, new Color(0.85f, 0.85f, 0.85f));
            Place(s.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(1400f, 120f));
            for (int i = 0; i < buttons.Length; i++)
                Btn(c, rt, $"Boton_{buttons[i].label}", buttons[i].label, new Vector2(0f, 10f - i * 120f), new Vector2(520f, 96f), buttons[i].action, buttons[i].sfx);
            rt.gameObject.SetActive(false);
            return rt.gameObject;
        }

        private const string ControlsText =
            "<b>PC</b>  WASD / flechas: mover · Ratón: apuntar · J o clic: disparar · R: recargar · Esc: pausa\n" +
            "<b>Android</b>  Joystick: mover (apuntado asistido) · DISPARAR · RECARGAR · II: pausa";

        private static HUD BuildHud(Ctx c, GameController gc, PlayerHealth player, PlayerWeapon weapon, BossController boss)
        {
            var canvas = Canvas("HUD");
            var root = canvas.transform;
            var click = Sfx("sfx_ui_click");
            var start = Sfx("sfx_ui_start");

            // Vida y munición (arriba izquierda)
            var box = Place(UI("PanelJugador", root), new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(560f, 190f));
            Img(box, new Color(0f, 0f, 0f, 0.45f), c.Panel);
            var lifeLabel = Txt(c, box, "EtiquetaVida", "VIDA", 30f, new Color(0.9f, 0.9f, 0.9f), TextAlignmentOptions.Left, FontStyles.Bold);
            Place(lifeLabel.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(200f, 40f));
            var healthFill = Bar(c, box, "BarraVida", new Vector2(0f, 1f), new Vector2(24f, -58f), new Vector2(510f, 44f), new Color(0.85f, 0.12f, 0.1f));
            var healthText = Txt(c, healthFill.parent, "TextoVida", "100 / 100", 30f, Color.white, style: FontStyles.Bold);
            Stretch(healthText.rectTransform);
            var ammoLabel = Txt(c, box, "EtiquetaMunicion", "MUNICIÓN", 30f, new Color(0.9f, 0.9f, 0.9f), TextAlignmentOptions.Left, FontStyles.Bold);
            Place(ammoLabel.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -118f), new Vector2(200f, 50f));
            var ammoText = Txt(c, box, "TextoMunicion", "12 / 36", 46f, Amber, TextAlignmentOptions.Left, FontStyles.Bold);
            Place(ammoText.rectTransform, new Vector2(0f, 1f), new Vector2(210f, -110f), new Vector2(200f, 60f));
            var ammoHint = Txt(c, box, "AvisoMunicion", "", 26f, new Color(1f, 0.5f, 0.4f), TextAlignmentOptions.Left, FontStyles.Bold);
            Place(ammoHint.rectTransform, new Vector2(0f, 1f), new Vector2(370f, -118f), new Vector2(190f, 50f));

            // Nivel (arriba centro)
            var level = Txt(c, root, "TextoNivel", gc.LevelLabel, 40f, c.Cold ? Cyan : Red, style: FontStyles.Bold);
            Place(level.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1000f, 60f));

            // Boss (barra grande, solo cuando aparece)
            var bossPanel = Place(UI("PanelBoss", root), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(1000f, 110f));
            var bossText = Txt(c, bossPanel, "NombreBoss", "NÚCLEO MUTADO", 36f, new Color(1f, 0.6f, 0.4f), style: FontStyles.Bold);
            Place(bossText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(1000f, 50f));
            var bossFill = Bar(c, bossPanel, "BarraBoss", new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(1000f, 46f), new Color(0.95f, 0.35f, 0.08f));

            // Controles táctiles (solo Android / pantalla táctil)
            var touch = UI("TouchControls", root);
            Stretch(touch);
            var joyArea = Place(UI("Joystick", touch), new Vector2(0f, 0f), new Vector2(270f, 260f), new Vector2(330f, 330f), new Vector2(0.5f, 0.5f));
            Img(joyArea, new Color(1f, 1f, 1f, 0.12f), c.Circle, raycast: true);
            var knob = Place(UI("Pomo", joyArea), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 140f));
            Img(knob, new Color(1f, 1f, 1f, 0.4f), c.Circle);
            var joystick = joyArea.gameObject.AddComponent<TouchJoystick>();
            Ref(joystick, "area", joyArea);
            Ref(joystick, "knob", knob);
            TouchBtn(c, touch, "BotonDisparar", "DISPARAR", TouchAction.Fire, new Vector2(-230f, 240f), 250f);
            TouchBtn(c, touch, "BotonRecargar", "RECARGAR", TouchAction.Reload, new Vector2(-480f, 150f), 180f);
            var pauseBtn = Btn(c, touch, "BotonPausa", "II", new Vector2(-40f, -40f), new Vector2(120f, 110f), gc.TogglePause, click,
                new Color(0.12f, 0.14f, 0.17f, 0.7f), new Vector2(1f, 1f));
            pauseBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);

            // Paneles
            var pause = EndPanel(c, root, "PanelPausa", "PAUSA", Color.white, ControlsText,
                ("Continuar", gc.Resume, click), ("Reiniciar", gc.Restart, start), ("Menú", gc.GoToMenu, click));
            var gameOver = EndPanel(c, root, "PanelGameOver", "GAME OVER", Red, "La contaminación te ha alcanzado.",
                ("Reiniciar", gc.Restart, start), ("Menú", gc.GoToMenu, click));
            var victory = EndPanel(c, root, "PanelVictory", "VICTORIA", new Color(0.4f, 1f, 0.5f), "El Núcleo Mutado ha sido destruido. Protocolo Cero completado.",
                ("Volver a jugar", gc.Restart, start), ("Menú", gc.GoToMenu, click));
            Ref(gc, "pausePanel", pause);
            Ref(gc, "gameOverPanel", gameOver);
            Ref(gc, "victoryPanel", victory);

            var hud = canvas.gameObject.AddComponent<HUD>();
            Ref(hud, "playerHealth", player);
            Ref(hud, "weapon", weapon);
            Ref(hud, "boss", boss);
            Ref(hud, "healthFill", healthFill);
            Ref(hud, "healthText", healthText);
            Ref(hud, "ammoText", ammoText);
            Ref(hud, "ammoHint", ammoHint);
            Ref(hud, "levelText", level);
            Ref(hud, "bossPanel", bossPanel.gameObject);
            Ref(hud, "bossFill", bossFill);
            Ref(hud, "bossText", bossText);

            var touchControls = canvas.gameObject.AddComponent<TouchControls>();
            Ref(touchControls, "root", touch.gameObject);

            EventSystemObject();
            return hud;
        }

        private static void TouchBtn(Ctx c, Transform parent, string name, string label, TouchAction action, Vector2 pos, float size)
        {
            var rt = Place(UI(name, parent), new Vector2(1f, 0f), pos, new Vector2(size, size), new Vector2(0.5f, 0.5f));
            var img = Img(rt, new Color(1f, 1f, 1f, 0.22f), c.Circle, raycast: true);
            var t = Txt(c, rt, "Texto", label, size * 0.15f, Color.white, style: FontStyles.Bold);
            Stretch(t.rectTransform);
            var b = rt.gameObject.AddComponent<TouchButton>();
            Enum(b, "action", (int)action);
            Ref(b, "background", img);
        }

        // ================================================================ escena: Menu

        public static void BuildMenu()
        {
            var c = Begin(cold: false);
            Lighting(cold: true); // segunda luz fría: contraste rojo/azul en el diorama
            Box("Suelo", c.Env, new Vector3(0f, -0.25f, 2f), new Vector3(22f, 0.5f, 18f), c.M.FloorCold, GameLayers.Ground);
            Box("ParedNorte", c.Env, new Vector3(0f, 2f, 11f), new Vector3(22f, 4f, 0.5f), c.M.WallRed, GameLayers.Environment);
            Box("ParedEste", c.Env, new Vector3(11f, 2f, 2f), new Vector3(0.5f, 4f, 18f), c.M.WallCold, GameLayers.Environment);
            Tank(c, -6f, 8f, c.M.GlassCyan);
            Tank(c, 8f, -2f, c.M.GlassCyan);
            Crate(c, -3f, -2f, 1.4f);
            Stripe(c, new Vector3(0f, 0f, 4f), new Vector3(10f, 0f, 0.4f));
            PointLight(c, new Vector3(4f, 4f, 6f), Red, 6f, 12f, pulse: true);
            PointLight(c, new Vector3(-4f, 3f, 0f), Cyan, 3f, 10f);
            Sign(c, "CUARENTENA", new Vector3(4f, 3f, 10.7f), 0f, Amber, 4f);

            var boss = Instance(UmbraAssets.BossPrefab, null, new Vector3(5f, 0f, 6f), "Boss_Decorado");
            boss.transform.rotation = Quaternion.Euler(0f, 210f, 0f);
            var player = Instance(UmbraAssets.PlayerPrefab, null, new Vector3(-1f, 0f, 0f), "Player_Decorado");
            player.transform.Find("Visual").rotation = Quaternion.Euler(0f, 40f, 0f);

            var camGo = new GameObject("MainCamera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.02f, 0.03f);
            camGo.AddComponent<AudioListener>();
            var rot = Quaternion.Euler(35f, 45f, 0f);
            camGo.transform.SetPositionAndRotation(new Vector3(-1.5f, 1.5f, 3f) - rot * Vector3.forward * 30f, rot);

            var (gc, _) = BuildControllers("", "", GameState.Menu, "music_menu");

            var canvas = Canvas("MenuUI");
            var root = canvas.transform;
            var shade = Place(UI("Sombra", root), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1100f, 1080f), new Vector2(0f, 0.5f));
            Img(shade, new Color(0f, 0f, 0f, 0.62f));
            var title = Txt(c, root, "Titulo", "UMBRA", 190f, Red, TextAlignmentOptions.Left, FontStyles.Bold);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(110f, -90f), new Vector2(950f, 230f), new Vector2(0f, 1f));
            var sub = Txt(c, root, "Subtitulo", "PROTOCOLO CERO", 64f, Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
            Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(116f, -305f), new Vector2(950f, 90f), new Vector2(0f, 1f));
            var tag = Txt(c, root, "Lema", "Shooter de horror industrial con vista isométrica.\nAtraviesa dos sectores contaminados y destruye al Núcleo Mutado.", 30f,
                new Color(0.8f, 0.8f, 0.8f), TextAlignmentOptions.Left);
            Place(tag.rectTransform, new Vector2(0f, 1f), new Vector2(118f, -400f), new Vector2(900f, 100f), new Vector2(0f, 1f));
            var play = Btn(c, root, "BotonJugar", "JUGAR", new Vector2(118f, -560f), new Vector2(520f, 110f), gc.StartGame, Sfx("sfx_ui_start"),
                new Color(0.55f, 0.08f, 0.06f, 0.95f), new Vector2(0f, 1f));
            play.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
            var quit = Btn(c, root, "BotonSalir", "SALIR", new Vector2(118f, -690f), new Vector2(520f, 90f), gc.QuitGame, Sfx("sfx_ui_click"),
                null, new Vector2(0f, 1f));
            quit.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
            var controls = Txt(c, root, "Controles", ControlsText, 24f, new Color(0.75f, 0.75f, 0.75f), TextAlignmentOptions.BottomLeft);
            Place(controls.rectTransform, new Vector2(0f, 0f), new Vector2(118f, 40f), new Vector2(1500f, 90f), new Vector2(0f, 0f));
            var credits = Txt(c, root, "Creditos", "Modelos, texturas, SFX y música generados por código · ver GDD.md", 22f,
                new Color(0.6f, 0.6f, 0.6f), TextAlignmentOptions.BottomRight);
            Place(credits.rectTransform, new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(900f, 40f), new Vector2(1f, 0f));
            EventSystemObject();

            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), UmbraSetup.BuildScenes[0]);
        }

        // ================================================================ escena: Nivel1

        public static void BuildNivel1()
        {
            var c = Begin(cold: true);
            const float W = 60f, D = 24f;
            Floor(c, W, D);
            // Paredes del fondo altas (lejos de la cámara) y las cercanas bajas: el Player nunca queda tapado.
            Wall(c, "ParedNorte", new Vector2(0f, D), new Vector2(W, D), 3.5f, c.M.WallCold);
            Wall(c, "ParedEste_A", new Vector2(W, 0f), new Vector2(W, 18f), 3.5f, c.M.WallCold);
            Wall(c, "ParedEste_B", new Vector2(W, 22f), new Vector2(W, D), 3.5f, c.M.WallCold);
            Wall(c, "ParedSur", new Vector2(0f, 0f), new Vector2(W, 0f), 0.8f, c.M.WallLow);
            Wall(c, "ParedOeste", new Vector2(0f, 0f), new Vector2(0f, D), 0.8f, c.M.WallLow);
            // Tabiques interiores bajos con puertas.
            Wall(c, "Tabique1_A", new Vector2(20f, 0f), new Vector2(20f, 9f), 1.2f, c.M.WallLow);
            Wall(c, "Tabique1_B", new Vector2(20f, 15f), new Vector2(20f, D), 1.2f, c.M.WallLow);
            Wall(c, "Tabique2_A", new Vector2(40f, 0f), new Vector2(40f, 4f), 1.2f, c.M.WallLow);
            Wall(c, "Tabique2_B", new Vector2(40f, 10f), new Vector2(40f, D), 1.2f, c.M.WallLow);
            foreach (var p in new[] { (8f, 8f, 1.5f), (12f, 17f, 1.2f), (28f, 6f, 1.5f), (30f, 17f, 1.2f), (34f, 11f, 1f), (48f, 14f, 1.5f), (52f, 6f, 1.2f), (50f, 20f, 1f) })
                Crate(c, p.Item1, p.Item2, p.Item3);
            Tank(c, 4f, 21f, c.M.GlassCyan);
            Tank(c, 25f, 21.5f, c.M.GlassCyan);
            Tank(c, 45f, 21.5f, c.M.GlassCyan);
            Stripe(c, new Vector3(20f, 0f, 12f), new Vector3(2.5f, 0f, 6f));
            Stripe(c, new Vector3(40f, 0f, 7f), new Vector3(2.5f, 0f, 6f));
            for (int i = 0; i < 6; i++)
                Deco(PrimitiveType.Cube, "FranjaLuz", c.Env, new Vector3(5f + i * 10f, 3.1f, D - 0.3f), new Vector3(6f, 0.12f, 0.1f), c.M.PanelCyan);
            Sign(c, "CUARENTENA", new Vector3(12f, 2.2f, D - 0.3f), 0f, Amber);
            Sign(c, "SECTOR 01", new Vector3(32f, 2.2f, D - 0.3f), 0f, Cyan);
            Sign(c, "CUARENTENA", new Vector3(52f, 2.2f, D - 0.3f), 0f, Amber);
            PointLight(c, new Vector3(10f, 3.5f, 12f), Cyan, 2.5f, 15f);
            PointLight(c, new Vector3(30f, 3.5f, 12f), Cyan, 2.5f, 15f);
            PointLight(c, new Vector3(50f, 3.5f, 12f), Cyan, 2.5f, 15f);

            // Salida: puerta verde en la pared este con su trigger delante.
            Box("Puerta", c.Env, new Vector3(W + 0.1f, 1.6f, 20f), new Vector3(0.4f, 3.2f, 4f), c.M.ExitGreen, GameLayers.Environment);
            Sign(c, "SALIDA", new Vector3(W - 0.3f, 3.6f, 20f), 90f, new Color(0.4f, 1f, 0.5f), 4f);
            PointLight(c, new Vector3(W - 1.5f, 2.5f, 20f), new Color(0.3f, 1f, 0.5f), 3f, 7f, pulse: true);
            Stripe(c, new Vector3(W - 1.5f, 0f, 20f), new Vector3(2.5f, 0f, 4f));
            BakeNavMesh(c, "Nivel1");

            var exit = new GameObject("LevelExit");
            exit.transform.position = new Vector3(W - 1.2f, 1f, 20f);
            var exitCol = exit.AddComponent<BoxCollider>();
            exitCol.size = new Vector3(1.6f, 2f, 4f);
            var exitComp = exit.AddComponent<LevelExit>();
            Ref(exitComp, "exitSfx", Sfx("sfx_door_exit"));

            var player = Instance(UmbraAssets.PlayerPrefab, null, new Vector3(4f, 0f, 12f), "Player");
            var cam = BuildCamera(player.transform, new Vector2(6f, 4f), new Vector2(W - 6f, D - 4f), new Color(0.03f, 0.05f, 0.08f));
            var (gc, _) = BuildControllers("NIVEL 1 · SECTOR DE CONTENCIÓN", GameController.Level2Scene, GameState.Playing, "music_level1");
            var spawner = BuildSpawner(
                new[] { new Vector2(14f, 3f), new Vector2(14f, 21f), new Vector2(26f, 3f), new Vector2(33f, 20f), new Vector2(36f, 5f),
                        new Vector2(46f, 3f), new Vector2(52f, 17f), new Vector2(56f, 9f) },
                new[] { UmbraAssets.ChaserPrefab, UmbraAssets.ChaserPrefab, UmbraAssets.ShooterPrefab },
                maxAlive: 3, interval: 3.5f, hpMul: 1f, fireMul: 1f, speedMul: 1f);
            Pickups(new[] { new Vector2(17f, 21f), new Vector2(44f, 7f) }, new[] { new Vector2(9f, 4f), new Vector2(30f, 12f), new Vector2(54f, 14f) });

            WireLevel(c, gc, player, spawner, null);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), UmbraSetup.BuildScenes[1]);
            _ = cam;
        }

        // ================================================================ escena: Nivel2

        public static void BuildNivel2()
        {
            var c = Begin(cold: false);
            const float W = 74f, D = 26f, Gate = 44f;
            Floor(c, W, D);
            Wall(c, "ParedNorte", new Vector2(0f, D), new Vector2(W, D), 3.8f, c.M.WallRed);
            Wall(c, "ParedEste", new Vector2(W, 0f), new Vector2(W, D), 3.8f, c.M.WallRed);
            Wall(c, "ParedSur", new Vector2(0f, 0f), new Vector2(W, 0f), 0.8f, c.M.WallLow);
            Wall(c, "ParedOeste", new Vector2(0f, 0f), new Vector2(0f, D), 0.8f, c.M.WallLow);
            Wall(c, "Mampara_A", new Vector2(Gate, 0f), new Vector2(Gate, 10f), 1.4f, c.M.WallLow);
            Wall(c, "Mampara_B", new Vector2(Gate, 16f), new Vector2(Gate, D), 1.4f, c.M.WallLow);

            // Reactor central y máquinas: composición distinta a Nivel1.
            var reactor = Prim(PrimitiveType.Cylinder, "Reactor", c.Env, new Vector3(22f, 1.8f, 13f), new Vector3(5f, 1.8f, 5f), c.M.GlassRed, GameLayers.Environment, collider: true);
            GameObjectUtility.SetStaticEditorFlags(reactor, StaticEditorFlags.BatchingStatic);
            Deco(PrimitiveType.Cylinder, "ReactorBase", c.Env, new Vector3(22f, 0.15f, 13f), new Vector3(7.5f, 0.15f, 7.5f), c.M.Metal);
            Deco(PrimitiveType.Cylinder, "ReactorAro", c.Env, new Vector3(22f, 3.7f, 13f), new Vector3(5.6f, 0.15f, 5.6f), c.M.Metal);
            PointLight(c, new Vector3(22f, 4.5f, 13f), Red, 5f, 16f, pulse: true);
            foreach (var p in new[] { new Vector2(9f, 4f), new Vector2(9f, 22f), new Vector2(34f, 4f), new Vector2(34f, 22f) })
            {
                Box($"Maquina_{p.x}_{p.y}", c.Env, new Vector3(p.x, 1f, p.y), new Vector3(3f, 2f, 2f), c.M.Metal, GameLayers.Environment);
                Deco(PrimitiveType.Cube, "Pantalla", c.Env, new Vector3(p.x, 1.4f, p.y - 1.01f), new Vector3(2f, 0.6f, 0.02f), c.M.PanelRed);
            }
            Crate(c, 15f, 18f, 1.2f);
            Crate(c, 29f, 8f, 1.2f);
            for (int i = 0; i < 7; i++)
                Deco(PrimitiveType.Cylinder, "Tuberia", c.Env, new Vector3(5f + i * 10f, 3f, D - 0.6f), new Vector3(0.4f, 5f, 0.4f), c.M.Metal, new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 7; i++)
                Deco(PrimitiveType.Cube, "FranjaLuz", c.Env, new Vector3(5f + i * 10f, 3.6f, D - 0.3f), new Vector3(6f, 0.12f, 0.1f), c.M.PanelRed);
            Sign(c, "LABORATORIO DEL NÚCLEO", new Vector3(20f, 2.2f, D - 0.3f), 0f, Amber, 4f);
            Sign(c, "PELIGRO · NÚCLEO", new Vector3(60f, 2.2f, D - 0.3f), 0f, Red, 5f);
            Stripe(c, new Vector3(Gate - 1.5f, 0f, 13f), new Vector3(2.5f, 0f, 6f));
            PointLight(c, new Vector3(8f, 3.5f, 13f), Red, 2.2f, 14f);
            PointLight(c, new Vector3(36f, 3.5f, 13f), Red, 2.2f, 14f);
            PointLight(c, new Vector3(56f, 4f, 7f), new Color(1f, 0.4f, 0.2f), 2.5f, 15f);
            PointLight(c, new Vector3(56f, 4f, 19f), new Color(1f, 0.4f, 0.2f), 2.5f, 15f);
            PointLight(c, new Vector3(68f, 4f, 13f), Red, 3f, 14f, pulse: true);

            // Compuerta de la arena (se cierra al entrar). Desactivada al hornear el NavMesh.
            // Baja como las mamparas: en vista isométrica no tapa al Player.
            var gate = Box("Compuerta", c.Env, new Vector3(Gate, 0.8f, 13f), new Vector3(0.6f, 1.6f, 6.2f), c.M.Gate, GameLayers.Environment);
            GameObjectUtility.SetStaticEditorFlags(gate, (StaticEditorFlags)0);
            var obstacle = gate.AddComponent<NavMeshObstacle>();
            obstacle.carving = true;
            gate.SetActive(false);
            BakeNavMesh(c, "Nivel2");

            var player = Instance(UmbraAssets.PlayerPrefab, null, new Vector3(3f, 0f, 13f), "Player");
            var cam = BuildCamera(player.transform, new Vector2(6f, 4f), new Vector2(W - 6f, D - 4f), new Color(0.07f, 0.02f, 0.02f));
            var (gc, _) = BuildControllers("NIVEL 2 · LABORATORIO DEL NÚCLEO", "", GameState.Playing, "music_level2");
            var spawner = BuildSpawner(
                new[] { new Vector2(6f, 4f), new Vector2(6f, 22f), new Vector2(16f, 3f), new Vector2(16f, 23f), new Vector2(28f, 3f),
                        new Vector2(28f, 23f), new Vector2(38f, 7f), new Vector2(38f, 19f), new Vector2(41f, 13f) },
                new[] { UmbraAssets.ChaserPrefab, UmbraAssets.ShooterPrefab, UmbraAssets.ShooterPrefab },
                maxAlive: 5, interval: 2.4f, hpMul: 1.5f, fireMul: 1.4f, speedMul: 1.15f);
            var pickups = Pickups(new[] { new Vector2(15f, 22f), new Vector2(71f, 3f), new Vector2(71f, 23f) },
                new[] { new Vector2(28f, 4f), new Vector2(40f, 21f) });
            // Cajas de munición de la arena: reaparecen (nunca te quedas sin balas contra el Boss).
            foreach (var p in new[] { new Vector2(50f, 4f), new Vector2(50f, 22f) })
            {
                var ammo = Instance(UmbraAssets.AmmoPickupPrefab, pickups, new Vector3(p.x, 0f, p.y), "Pickup_Municion_Arena");
                Float(ammo.GetComponent<PickupAmmo>(), "respawnTime", 10f);
            }

            var bossGo = Instance(UmbraAssets.BossPrefab, null, new Vector3(66f, 0f, 13f), "Boss");
            bossGo.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            var boss = bossGo.GetComponent<BossController>();
            Ref(boss, "spawner", spawner);
            Vec2(boss, "arenaMin", new Vector2(Gate + 0.5f, 0.5f));
            Vec2(boss, "arenaMax", new Vector2(W - 0.5f, D - 0.5f));

            var arena = new GameObject("BossArenaTrigger");
            arena.transform.position = new Vector3(Gate + 4f, 1f, 13f);
            arena.AddComponent<BoxCollider>().size = new Vector3(2f, 2f, D - 1f);
            var trigger = arena.AddComponent<BossArenaTrigger>();
            Ref(trigger, "boss", boss);
            Ref(trigger, "spawner", spawner);
            Ref(trigger, "gate", gate);
            Ref(trigger, "cameraFollow", cam);
            Vec2(trigger, "cameraBoundsMin", new Vector2(Gate + 8f, 6f));
            Vec2(trigger, "cameraBoundsMax", new Vector2(W - 8f, D - 6f));
            Ref(trigger, "gateSfx", Sfx("sfx_gate_slam"));

            WireLevel(c, gc, player, spawner, boss);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), UmbraSetup.BuildScenes[2]);
        }

        private static void WireLevel(Ctx c, GameController gc, GameObject player, EnemySpawner spawner, BossController boss)
        {
            var health = player.GetComponent<PlayerHealth>();
            var weapon = player.GetComponent<PlayerWeapon>();
            Ref(gc, "spawner", spawner);
            Ref(gc, "player", health);
            Ref(gc, "playerWeapon", weapon);
            Ref(player.GetComponent<PlayerController>(), "cameraTransform", Object.FindAnyObjectByType<CameraFollow>().transform);
            BuildHud(c, gc, health, weapon, boss);
        }
    }
}
