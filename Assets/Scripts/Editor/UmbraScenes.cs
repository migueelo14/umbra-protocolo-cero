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
            public TMP_FontAsset Font, Numbers;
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
                Numbers = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UmbraAssets.NumberFontAsset),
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
        // Lienzo: Scale With Screen Size, referencia 1920×1080, Match = 1 (alto). En 20:9 el lienzo
        // mide 2400×1080: el HUD conserva su tamaño y el ancho extra queda para ver más escenario.
        // Zona segura: 100 px a izquierda y derecha para el HUD y los botones; los fondos llegan al borde.

        private const float Safe = 100f;
        private static readonly Color TextMain = new Color(0.94f, 0.94f, 0.94f);
        private static readonly Color TextSoft = new Color(0.78f, 0.80f, 0.82f);
        private static readonly Color Graphite = new Color(0.12f, 0.14f, 0.17f, 0.96f);
        private static readonly Color ButtonRed = new Color(0.55f, 0.08f, 0.06f, 0.96f);
        private static readonly Color Backdrop = new Color(0.02f, 0.02f, 0.03f, 0.88f);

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
            TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal, bool numbers = false)
        {
            if (size < 32f) throw new System.ArgumentException($"[UMBRA] Texto «{name}» de {size} px: el mínimo es 32 px a 1920×1080.");
            var rt = UI(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = numbers && c.Numbers != null ? c.Numbers : c.Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        /// <summary>Marco de foco (estado «Selected»): 4 barras blancas de 4 px por fuera del control.</summary>
        private static void AddFocusFrame(Selectable target)
        {
            var frame = UI("MarcoFoco", target.transform);
            Stretch(frame);
            frame.offsetMin = new Vector2(-10f, -10f);
            frame.offsetMax = new Vector2(10f, 10f);
            (Vector2 min, Vector2 max, Vector2 size)[] bars =
            {
                (new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 4f)),
                (new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 4f)),
                (new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(4f, 0f)),
                (new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(4f, 0f)),
            };
            foreach (var (min, max, size) in bars)
            {
                var b = UI("Barra", frame);
                b.anchorMin = min;
                b.anchorMax = max;
                b.pivot = new Vector2(min.x == max.x ? min.x : 0.5f, min.y == max.y ? min.y : 0.5f);
                b.anchoredPosition = Vector2.zero;
                b.sizeDelta = size;
                Img(b, TextMain);
            }
            var focus = target.gameObject.AddComponent<FocusFrame>();
            Ref(focus, "frame", frame.gameObject);
        }

        public const string ButtonPrefab = "Assets/UmbraUI/BotonUmbra.prefab";
        public const string ButtonSecondaryPrefab = "Assets/UmbraUI/BotonUmbra_Secundario.prefab";
        public const string TouchButtonPrefab = "Assets/Prefabs/UI/BotonTactil.prefab";

        /// <summary>
        /// Prefabs de la interfaz (tarea 007). BotonUmbra: botón principal, rojo, la acción más
        /// importante de la pantalla. BotonUmbra_Secundario: variante grafito. Estados: Normal,
        /// Highlighted (ratón encima), Pressed, Selected (foco del teclado: marco blanco y 5 % más
        /// grande) y Disabled (gris y medio transparente). BotonTactil: círculo para Android.
        /// Cada pantalla usa instancias: si cambias el prefab, cambian todos los botones.
        /// </summary>
        public static void BuildUiPrefabs()
        {
            var c = new Ctx
            {
                Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UmbraAssets.FontAsset),
                Circle = AssetDatabase.LoadAssetAtPath<Sprite>(UmbraAssets.CircleSprite),
                Panel = AssetDatabase.LoadAssetAtPath<Sprite>(UmbraAssets.PanelSprite),
            };

            // Botón principal.
            var rt = UI("BotonUmbra", null);
            rt.sizeDelta = new Vector2(560f, 96f);
            var img = Img(rt, ButtonRed, c.Panel, raycast: true);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            // Multiplicador 2: Normal = color del botón; Highlighted, un 33 % más claro; Pressed, un 30 % más oscuro.
            colors.colorMultiplier = 2f;
            colors.normalColor = new Color(0.5f, 0.5f, 0.5f);
            colors.highlightedColor = new Color(0.67f, 0.67f, 0.67f);
            colors.pressedColor = new Color(0.35f, 0.35f, 0.35f);
            colors.selectedColor = new Color(0.5f, 0.5f, 0.5f);
            colors.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.225f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            var t = Txt(c, rt, "Texto", "JUGAR", 44f, Color.white, style: FontStyles.Bold);
            Stretch(t.rectTransform);
            var bu = rt.gameObject.AddComponent<BotonUmbra>();
            Ref(bu, "etiqueta", t);
            Str(bu, "texto", "JUGAR");
            Ref(rt.gameObject.AddComponent<BotonSonido>(), "clic", Sfx("sfx_ui_click"));
            AddFocusFrame(button);
            var primary = SavePrefab(rt.gameObject, ButtonPrefab);

            // Variante secundaria: solo cambian el color y el tamaño del texto.
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(primary);
            inst.name = "BotonUmbra_Secundario";
            inst.GetComponent<Image>().color = Graphite;
            var it = inst.GetComponentInChildren<TextMeshProUGUI>(true);
            it.text = "OPCIONES";
            Str(inst.GetComponent<BotonUmbra>(), "texto", "OPCIONES");
            it.fontSize = 40f;
            PrefabUtility.SaveAsPrefabAsset(inst, ButtonSecondaryPrefab);
            Object.DestroyImmediate(inst);

            // Botón táctil: círculo con borde claro; los hijos se estiran con el tamaño de cada uso.
            var trt = UI("BotonTactil", null);
            trt.sizeDelta = new Vector2(240f, 240f);
            var timg = Img(trt, new Color(0f, 0f, 0f, 0f), c.Circle, raycast: true);
            var ring = UI("Borde", trt);
            Stretch(ring);
            Img(ring, new Color(1f, 1f, 1f, 0.35f), c.Circle);
            var inner = UI("Interior", trt);
            Stretch(inner);
            inner.offsetMin = new Vector2(4f, 4f);
            inner.offsetMax = new Vector2(-4f, -4f);
            Img(inner, new Color(0.12f, 0.14f, 0.17f, 0.9f), c.Circle);
            var tt = Txt(c, trt, "Texto", "DISPARAR", 40f, Color.white, style: FontStyles.Bold);
            Stretch(tt.rectTransform);
            tt.textWrappingMode = TextWrappingModes.NoWrap;
            var tb = trt.gameObject.AddComponent<TouchButton>();
            Ref(tb, "background", inner.GetComponent<Image>());
            Col(tb, "normalColor", new Color(0.12f, 0.14f, 0.17f, 0.9f));
            Col(tb, "pressedColor", new Color(0.55f, 0.08f, 0.06f, 0.95f));
            timg.color = new Color(0f, 0f, 0f, 0f);
            SavePrefab(trt.gameObject, TouchButtonPrefab);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Guarda como overrides los cambios hechos por código en las instancias de prefabs de la escena.</summary>
        private static void RecordInstanceChanges()
        {
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var comp in root.GetComponentsInChildren<Component>(true))
                    if (comp != null && PrefabUtility.IsPartOfPrefabInstance(comp))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(comp);
        }

        /// <summary>Instancia del prefab BotonUmbra (o su variante): cada uso solo cambia texto, posición, tamaño y On Click.</summary>
        private static Button Btn(Ctx c, Transform parent, string name, string label, Vector2 pos, Vector2 size, UnityAction action, AudioClip click,
            bool primary = false, Vector2? anchor = null, Vector2? pivot = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab(primary ? ButtonPrefab : ButtonSecondaryPrefab), parent);
            go.name = name;
            var rt = Place((RectTransform)go.transform, anchor ?? new Vector2(0.5f, 0.5f), pos, size, pivot);
            var button = go.GetComponent<Button>();
            var t = go.GetComponentInChildren<TextMeshProUGUI>(true);
            t.text = label;
            Str(go.GetComponent<BotonUmbra>(), "texto", label);
            if (action != null) UnityEventTools.AddPersistentListener(button.onClick, action);
            var sound = go.GetComponent<BotonSonido>();
            if (click != null && click != sound.Clic) Ref(sound, "clic", click);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rt);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            PrefabUtility.RecordPrefabInstancePropertyModifications(button);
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
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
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
            Img(bg, new Color(0f, 0f, 0f, 0.7f), c.Panel);
            var fillRt = UI("Relleno", bg);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(4f, 4f);
            fillRt.offsetMax = new Vector2(-4f, -4f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            Img(fillRt, fill, c.Panel);
            return fillRt;
        }

        private static PanelFocus Focus(GameObject panel, Selectable first, float inputLock = 0f)
        {
            var f = panel.AddComponent<PanelFocus>();
            Ref(f, "first", first);
            Float(f, "inputLock", inputLock);
            return f;
        }

        /// <summary>Pantalla a pantalla completa: fondo oscuro de borde a borde, título y subtítulo.</summary>
        private static RectTransform FullPanel(Ctx c, Transform parent, string name, string title, Color titleColor, string subtitle, float subtitleSize = 40f)
        {
            var rt = UI(name, parent);
            Stretch(rt);
            Img(rt, Backdrop, raycast: true);
            var t = Txt(c, rt, "Titulo", title, 110f, titleColor, style: FontStyles.Bold);
            Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 340f), new Vector2(1500f, 150f));
            if (!string.IsNullOrEmpty(subtitle))
            {
                var s = Txt(c, rt, "Subtitulo", subtitle, subtitleSize, TextSoft);
                Place(s.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 225f), new Vector2(1720f, 110f));
            }
            return rt;
        }

        /// <summary>Columna de botones centrada (24 px entre botones); el primero es el principal.</summary>
        private static Button[] Column(Ctx c, Transform parent, float topY, params (string label, UnityAction action, AudioClip sfx)[] buttons)
        {
            var result = new Button[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
                result[i] = Btn(c, parent, $"Boton_{buttons[i].label}", buttons[i].label, new Vector2(0f, topY - i * 120f), new Vector2(560f, 96f),
                    buttons[i].action, buttons[i].sfx, primary: i == 0);
            return result;
        }

        /// <summary>Línea de puntos y «¡Nuevo récord!» de Game Over y Victoria.</summary>
        private static void EndInfo(Ctx c, RectTransform panel)
        {
            var stats = Txt(c, panel, "TextoPartida", "0 puntos · 0:00 · 0 enemigos", 40f, TextMain, numbers: true);
            Place(stats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1500f, 60f));
            var record = Txt(c, panel, "TextoRecord", "¡Nuevo récord!", 52f, Amber, style: FontStyles.Bold);
            Place(record.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 82f), new Vector2(1200f, 70f));
            record.gameObject.SetActive(false);
            var info = panel.gameObject.AddComponent<EndPanelInfo>();
            Ref(info, "stats", stats);
            Ref(info, "record", record);
        }

        private const string ControlsText =
            "<b>PC</b>  WASD: mover · Ratón: apuntar · J/clic: disparar · R: recargar · Espacio: saltar · Esc: pausa\n" +
            "<b>Android</b>  Joystick: mover · DISPARAR · RECARGAR · SALTAR · II o Atrás: pausa";

        // ------------------------------------------------------------ ventanas compartidas

        /// <summary>Pantalla Opciones: 4 filas (etiqueta · control · valor) y Volver.</summary>
        private static OptionsPanel BuildOptions(Ctx c, Transform root)
        {
            var click = Sfx("sfx_ui_click");
            var rt = FullPanel(c, root, "PanelOpciones", "OPCIONES", TextMain, null);
            var panel = rt.gameObject.AddComponent<OptionsPanel>();
            Ref(panel, "previewSfx", click);

            Slider SliderRow(string name, string label, float y, string valueField, string sliderField)
            {
                var row = Row(c, rt, "Fila" + name, label, y);
                var srt = Place(UI("Deslizador" + name, row), new Vector2(0f, 0.5f), new Vector2(560f, 0f), new Vector2(480f, 104f), new Vector2(0f, 0.5f));
                Img(srt, new Color(0f, 0f, 0f, 0f), raycast: true); // toda la fila es zona táctil
                var track = UI("Fondo", srt);
                track.anchorMin = new Vector2(0f, 0.5f);
                track.anchorMax = new Vector2(1f, 0.5f);
                track.sizeDelta = new Vector2(0f, 20f);
                Img(track, new Color(0.32f, 0.34f, 0.38f), c.Panel);
                var fillArea = UI("ZonaRelleno", srt);
                fillArea.anchorMin = new Vector2(0f, 0.5f);
                fillArea.anchorMax = new Vector2(1f, 0.5f);
                fillArea.sizeDelta = new Vector2(0f, 20f);
                var fill = UI("Relleno", fillArea);
                Stretch(fill);
                Img(fill, Cyan, c.Panel);
                var handleArea = UI("ZonaPomo", srt);
                handleArea.anchorMin = new Vector2(0f, 0.5f);
                handleArea.anchorMax = new Vector2(1f, 0.5f);
                handleArea.sizeDelta = new Vector2(-60f, 60f);
                var handle = UI("Pomo", handleArea);
                handle.sizeDelta = new Vector2(60f, 0f);
                var handleImg = Img(handle, TextMain, c.Circle, raycast: true);
                var s = srt.gameObject.AddComponent<Slider>();
                s.fillRect = fill;
                s.handleRect = handle;
                s.targetGraphic = handleImg;
                s.direction = Slider.Direction.LeftToRight;
                s.minValue = 0f;
                s.maxValue = 1f;
                s.value = 0.8f;
                var colors = s.colors;
                colors.highlightedColor = new Color(1f, 0.82f, 0.8f);
                colors.selectedColor = Color.white;
                s.colors = colors;
                AddFocusFrame(s);
                var value = Txt(c, row, "Valor", "80 %", 44f, TextMain, TextAlignmentOptions.Right, FontStyles.Bold, numbers: true);
                Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(200f, 60f), new Vector2(1f, 0.5f));
                Ref(panel, sliderField, s);
                Ref(panel, valueField, value);
                return s;
            }

            Toggle ToggleRow(string name, string label, float y, string stateField, string toggleField)
            {
                var row = Row(c, rt, "Fila" + name, label, y);
                var trt = Place(UI("Interruptor" + name, row), new Vector2(0f, 0.5f), new Vector2(560f, 0f), new Vector2(480f, 104f), new Vector2(0f, 0.5f));
                Img(trt, new Color(0f, 0f, 0f, 0f), raycast: true);
                var box = Place(UI("Caja", trt), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(140f, 72f), new Vector2(0f, 0.5f));
                var boxImg = Img(box, new Color(0.32f, 0.34f, 0.38f), c.Panel);
                var mark = Place(UI("Marca", box), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(64f, 56f), new Vector2(1f, 0.5f));
                var markImg = Img(mark, Cyan, c.Panel);
                var t = trt.gameObject.AddComponent<Toggle>();
                t.targetGraphic = boxImg;
                t.graphic = markImg;
                t.isOn = true;
                var colors = t.colors;
                colors.highlightedColor = new Color(1f, 0.82f, 0.8f);
                colors.selectedColor = Color.white;
                colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.45f);
                t.colors = colors;
                trt.gameObject.AddComponent<ToggleArrows>();
                AddFocusFrame(t);
                var state = Txt(c, trt, "Estado", "SÍ", 44f, TextMain, TextAlignmentOptions.Left, FontStyles.Bold);
                Place(state.rectTransform, new Vector2(0f, 0.5f), new Vector2(170f, 0f), new Vector2(380f, 60f), new Vector2(0f, 0.5f));
                Ref(panel, toggleField, t);
                Ref(panel, stateField, state);
                return t;
            }

            var music = SliderRow("Musica", "Volumen de la música", 200f, "musicValue", "music");
            var sfx = SliderRow("Efectos", "Volumen de los efectos", 80f, "sfxValue", "sfx");
            var touch = ToggleRow("Tactiles", "Mostrar botones táctiles", -40f, "touchState", "touch");
            var full = ToggleRow("PantallaCompleta", "Pantalla completa", -160f, "fullscreenState", "fullscreen");
            var back = Btn(c, rt, "Boton_Volver", "Volver", new Vector2(0f, -300f), new Vector2(560f, 96f), panel.Close, click, primary: true);
            var hint = Txt(c, rt, "Ayuda", "Flechas: elegir y cambiar · Intro: aceptar · Esc: volver", 32f, TextSoft);
            Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -410f), new Vector2(1500f, 50f));

            // Navegación con flechas: arriba/abajo entre filas; izquierda/derecha cambian el valor.
            Selectable[] order = { music, sfx, touch, full, back };
            for (int i = 0; i < order.Length; i++)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                nav.selectOnUp = order[(i + order.Length - 1) % order.Length];
                nav.selectOnDown = order[(i + 1) % order.Length];
                order[i].navigation = nav;
            }
            Focus(rt.gameObject, music);
            rt.gameObject.SetActive(false);
            return panel;
        }

        /// <summary>Fila de Opciones: panel de 1300×104 con la etiqueta a la izquierda.</summary>
        private static RectTransform Row(Ctx c, RectTransform parent, string name, string label, float y)
        {
            var row = Place(UI(name, parent), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1300f, 104f));
            Img(row, Graphite, c.Panel);
            var l = Txt(c, row, "Etiqueta", label, 40f, TextMain, TextAlignmentOptions.Left);
            Place(l.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(500f, 60f), new Vector2(0f, 0.5f));
            return row;
        }

        /// <summary>Pantalla Récords: cabecera + 5 filas (Puesto, Puntos, Tiempo, Resultado, Fecha).</summary>
        private static RecordsPanel BuildRecords(Ctx c, Transform root)
        {
            var click = Sfx("sfx_ui_click");
            var rt = FullPanel(c, root, "PanelRecords", "RÉCORDS", Amber, null);
            var panel = rt.gameObject.AddComponent<RecordsPanel>();
            float[] widths = { 180f, 300f, 220f, 380f, 320f };
            string[] heads = { "Puesto", "Puntos", "Tiempo", "Resultado", "Fecha" };
            bool[] mono = { true, true, true, false, true };

            void Cells(RectTransform row, string[] texts, float size, Color color, FontStyles style, TMP_Text[] into, int offset)
            {
                float x = 0f;
                for (int i = 0; i < 5; i++)
                {
                    var t = Txt(c, row, heads[i], texts[i], size, color, i == 3 ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, style, numbers: mono[i] && into != null);
                    Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(x + (i == 3 ? 30f : 0f), 0f), new Vector2(widths[i] - (i == 3 ? 30f : 0f), size + 16f), new Vector2(0f, 0.5f));
                    if (into != null) into[offset + i] = t;
                    x += widths[i];
                }
            }

            var header = Place(UI("Cabecera", rt), new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1400f, 64f));
            Cells(header, heads, 36f, TextSoft, FontStyles.Bold, null, 0);

            var cells = new TMP_Text[RecordBook.Capacity * 5];
            var rows = new GameObject[RecordBook.Capacity];
            for (int r = 0; r < RecordBook.Capacity; r++)
            {
                var row = Place(UI($"FilaRecord{r + 1}", rt), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f - r * 92f), new Vector2(1400f, 80f));
                Img(row, r % 2 == 0 ? Graphite : new Color(0.08f, 0.09f, 0.11f, 0.96f), c.Panel);
                Cells(row, new[] { $"{r + 1}", "0", "0:00", "Victoria", "01/01/2026" }, 40f, TextMain, FontStyles.Normal, cells, r * 5);
                rows[r] = row.gameObject;
            }
            Refs(panel, "cells", cells);
            Refs(panel, "rows", rows);

            var empty = Txt(c, rt, "SinRecords", "Aún no hay récords. ¡Juega una partida!", 44f, TextSoft);
            Place(empty.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1400f, 70f));
            Ref(panel, "emptyText", empty);

            var back = Btn(c, rt, "Boton_Volver", "Volver", new Vector2(-300f, -360f), new Vector2(560f, 96f), panel.Close, click, primary: true);
            var clear = Btn(c, rt, "Boton_BorrarRecords", "Borrar récords", new Vector2(300f, -360f), new Vector2(560f, 96f), panel.ClearRecords, click);
            Ref(panel, "clearButton", clear);
            Ref(panel, "clearLabel", clear.GetComponentInChildren<TMP_Text>());
            Focus(rt.gameObject, back);
            rt.gameObject.SetActive(false);
            return panel;
        }

        /// <summary>«¿Volver al menú?» desde la pausa. Foco por defecto en Cancelar (la opción segura).</summary>
        private static ConfirmPanel BuildConfirm(Ctx c, Transform root, GameController gc)
        {
            var click = Sfx("sfx_ui_click");
            var rt = UI("PanelConfirmarMenu", root);
            Stretch(rt);
            Img(rt, new Color(0f, 0f, 0f, 0.6f), raycast: true);
            var box = Place(UI("Ventana", rt), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 500f));
            Img(box, Graphite, c.Panel);
            var title = Txt(c, box, "Titulo", "¿Volver al menú?", 72f, TextMain, style: FontStyles.Bold);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1000f, 100f));
            var body = Txt(c, box, "Texto", "Se perderá esta partida.", 40f, TextSoft);
            Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1000f, 60f));
            var panel = rt.gameObject.AddComponent<ConfirmPanel>();
            var cancel = Btn(c, box, "Boton_Cancelar", "Cancelar", new Vector2(-250f, 90f), new Vector2(440f, 96f), panel.Cancel, click,
                anchor: new Vector2(0.5f, 0f));
            Btn(c, box, "Boton_SalirAlMenu", "Salir al menú", new Vector2(250f, 90f), new Vector2(440f, 96f), panel.Confirm, click,
                primary: true, anchor: new Vector2(0.5f, 0f));
            UnityEventTools.AddPersistentListener(panel.OnConfirm, gc.GoToMenu);
            Focus(rt.gameObject, cancel);
            rt.gameObject.SetActive(false);
            return panel;
        }

        // ------------------------------------------------------------ HUD

        private static HUD BuildHud(Ctx c, GameController gc, PlayerHealth player, PlayerWeapon weapon, BossController boss)
        {
            var canvas = Canvas("HUD");
            var root = canvas.transform;
            var click = Sfx("sfx_ui_click");
            var start = Sfx("sfx_ui_start");

            var game = UI("HudJuego", root);
            Stretch(game);

            // Vida y munición (arriba izquierda, dentro de la zona segura).
            var box = Place(UI("PanelJugador", game), new Vector2(0f, 1f), new Vector2(Safe, -40f), new Vector2(600f, 200f));
            Img(box, new Color(0f, 0f, 0f, 0.55f), c.Panel);
            var lifeLabel = Txt(c, box, "EtiquetaVida", "VIDA", 32f, TextSoft, TextAlignmentOptions.Left, FontStyles.Bold);
            Place(lifeLabel.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -12f), new Vector2(240f, 44f));
            var healthFill = Bar(c, box, "BarraVida", new Vector2(0f, 1f), new Vector2(24f, -58f), new Vector2(552f, 56f), new Color(0.85f, 0.12f, 0.1f));
            var healthText = Txt(c, healthFill.parent, "TextoVida", "100 / 100", 38f, Color.white, style: FontStyles.Bold, numbers: true);
            Stretch(healthText.rectTransform);
            var ammoLabel = Txt(c, box, "EtiquetaMunicion", "MUNICIÓN", 32f, TextSoft, TextAlignmentOptions.Left, FontStyles.Bold);
            Place(ammoLabel.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -132f), new Vector2(240f, 50f));
            var ammoText = Txt(c, box, "TextoMunicion", "12 / 36", 60f, Amber, TextAlignmentOptions.Left, FontStyles.Bold, numbers: true);
            Place(ammoText.rectTransform, new Vector2(0f, 1f), new Vector2(260f, -122f), new Vector2(320f, 72f));

            // Avisos (debajo, solo cuando hay alguno).
            var alerts = Place(UI("PanelAvisos", game), new Vector2(0f, 1f), new Vector2(Safe, -256f), new Vector2(600f, 60f));
            Img(alerts, new Color(0f, 0f, 0f, 0.7f), c.Panel);
            var layout = alerts.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 10, 10);
            layout.spacing = 4f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = alerts.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var lowHealth = Txt(c, alerts, "AvisoVida", "¡Vida baja! Busca un botiquín", 36f, new Color(1f, 0.36f, 0.3f), TextAlignmentOptions.Left, FontStyles.Bold);
            lowHealth.gameObject.SetActive(false);
            var ammoHint = Txt(c, alerts, "AvisoMunicion", "", 36f, Amber, TextAlignmentOptions.Left, FontStyles.Bold);
            ammoHint.gameObject.SetActive(false);
            alerts.gameObject.SetActive(false);

            // Nivel (arriba centro).
            // «NIVEL 2» grande y el nombre del sector debajo, más pequeño (no invade el panel del jugador).
            var level = Txt(c, game, "TextoNivel", HUD.FormatLevel(gc.LevelLabel), 44f, c.Cold ? Cyan : Red, style: FontStyles.Bold);
            Place(level.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(560f, 110f));
            level.textWrappingMode = TextWrappingModes.NoWrap;
            level.lineSpacing = -10f;

            // Pausa (arriba derecha): siempre visible, 120×120.
            var pauseBtn = Btn(c, game, "BotonPausa", "", new Vector2(-Safe, -40f), new Vector2(120f, 120f), gc.TogglePause, click,
                anchor: new Vector2(1f, 1f));
            foreach (float x in new[] { -18f, 18f })
            {
                var bar = Place(UI("Icono", pauseBtn.transform), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(18f, 56f));
                Img(bar, Color.white);
            }
            pauseBtn.navigation = new Navigation { mode = Navigation.Mode.None };

            // Boss (abajo centro, solo en su zona).
            var bossPanel = Place(UI("PanelBoss", game), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(700f, 120f));
            Img(bossPanel, new Color(0f, 0f, 0f, 0.55f), c.Panel);
            var bossText = Txt(c, bossPanel, "NombreBoss", "NÚCLEO MUTADO", 36f, Amber, style: FontStyles.Bold);
            Place(bossText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(660f, 48f));
            var bossFill = Bar(c, bossPanel, "BarraBoss", new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(660f, 48f), new Color(1f, 0.55f, 0.1f));

            // Controles táctiles: ≥120×120 px, 24 px entre ellos, 40 px del borde inferior, dentro de la zona segura.
            var touch = UI("TouchControls", root);
            Stretch(touch);
            var joyArea = Place(UI("Joystick", touch), new Vector2(0f, 0f), new Vector2(Safe + 160f, 40f + 160f), new Vector2(320f, 320f), new Vector2(0.5f, 0.5f));
            Img(joyArea, new Color(0.12f, 0.14f, 0.17f, 0.55f), c.Circle, raycast: true);
            var knob = Place(UI("Pomo", joyArea), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 140f));
            Img(knob, new Color(0.94f, 0.94f, 0.94f, 0.75f), c.Circle);
            var joystick = joyArea.gameObject.AddComponent<TouchJoystick>();
            Ref(joystick, "area", joyArea);
            Ref(joystick, "knob", knob);
            TouchBtn(c, touch, "BotonDisparar", "DISPARAR", TouchAction.Fire, new Vector2(-(Safe + 120f), 40f + 120f), 240f, 40f);
            TouchBtn(c, touch, "BotonSaltar", "SALTAR", TouchAction.Jump, new Vector2(-(Safe + 240f + 24f + 105f), 40f + 105f), 210f, 34f);
            TouchBtn(c, touch, "BotonRecargar", "RECARGAR", TouchAction.Reload, new Vector2(-(Safe + 120f), 40f + 240f + 24f + 105f), 210f, 32f);

            // Pantallas.
            var pause = FullPanel(c, root, "PanelPausa", "PAUSA", TextMain, ControlsText, 32f);
            var pauseButtons = Column(c, pause, 60f, ("Continuar", gc.Resume, click), ("Opciones", gc.OpenOptions, click),
                ("Reiniciar", gc.Restart, start), ("Menú", gc.AskGoToMenu, click));
            Focus(pause.gameObject, pauseButtons[0]);
            pause.gameObject.SetActive(false);

            var gameOver = FullPanel(c, root, "PanelGameOver", "GAME OVER", Red, "Te alcanzó la contaminación.");
            EndInfo(c, gameOver);
            var goButtons = Column(c, gameOver, -40f, ("Reiniciar", gc.Restart, start), ("Menú", gc.GoToMenu, click));
            Focus(gameOver.gameObject, goButtons[0], 1f);
            gameOver.gameObject.SetActive(false);

            var victory = FullPanel(c, root, "PanelVictory", "VICTORIA", Cyan, "Núcleo destruido. ¡Sector limpio!");
            EndInfo(c, victory);
            var vButtons = Column(c, victory, -40f, ("Volver a jugar", gc.Restart, start), ("Récords", gc.OpenRecords, click), ("Menú", gc.GoToMenu, click));
            Focus(victory.gameObject, vButtons[0], 1f);
            victory.gameObject.SetActive(false);

            Ref(gc, "pausePanel", pause.gameObject);
            Ref(gc, "gameOverPanel", gameOver.gameObject);
            Ref(gc, "victoryPanel", victory.gameObject);
            Ref(gc, "optionsPanel", BuildOptions(c, root));
            Ref(gc, "recordsPanel", BuildRecords(c, root));
            Ref(gc, "confirmMenuPanel", BuildConfirm(c, root, gc));

            var hud = canvas.gameObject.AddComponent<HUD>();
            Ref(hud, "playerHealth", player);
            Ref(hud, "weapon", weapon);
            Ref(hud, "boss", boss);
            Ref(hud, "healthFill", healthFill);
            Ref(hud, "healthText", healthText);
            Ref(hud, "lowHealthText", lowHealth);
            Ref(hud, "alertsPanel", alerts.gameObject);
            Ref(hud, "gameplayGroup", game.gameObject);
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

        private static void TouchBtn(Ctx c, Transform parent, string name, string label, TouchAction action, Vector2 pos, float size, float labelSize)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab(TouchButtonPrefab), parent);
            go.name = name;
            var rt = Place((RectTransform)go.transform, new Vector2(1f, 0f), pos, new Vector2(size, size), new Vector2(0.5f, 0.5f));
            var t = go.GetComponentInChildren<TextMeshProUGUI>(true);
            t.text = label;
            t.fontSize = labelSize;
            var b = go.GetComponent<TouchButton>();
            Enum(b, "action", (int)action);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rt);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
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
            var click = Sfx("sfx_ui_click");

            var canvas = Canvas("MenuUI");
            var root = canvas.transform;
            var menu = UI("MenuPrincipal", root);
            Stretch(menu);
            // Franja oscura desde el borde izquierdo (los fondos llegan al borde; el texto, dentro de la zona segura).
            var shade = Place(UI("Sombra", menu), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1100f, 1080f), new Vector2(0f, 0.5f));
            shade.anchorMin = new Vector2(0f, 0f);
            shade.anchorMax = new Vector2(0f, 1f);
            shade.sizeDelta = new Vector2(1100f, 0f);
            Img(shade, new Color(0f, 0f, 0f, 0.66f));
            float x = Safe + 18f;
            var title = Txt(c, menu, "Titulo", "UMBRA", 190f, Red, TextAlignmentOptions.Left, FontStyles.Bold);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(x - 8f, -70f), new Vector2(950f, 230f), new Vector2(0f, 1f));
            var sub = Txt(c, menu, "Subtitulo", "PROTOCOLO CERO", 64f, Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
            Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(x - 2f, -285f), new Vector2(950f, 90f), new Vector2(0f, 1f));
            var tag = Txt(c, menu, "Lema", "Shooter de horror industrial con vista isométrica.\nCruza dos sectores y destruye al Núcleo Mutado.", 32f,
                TextSoft, TextAlignmentOptions.Left);
            Place(tag.rectTransform, new Vector2(0f, 1f), new Vector2(x, -385f), new Vector2(940f, 96f), new Vector2(0f, 1f));
            var unlock = Txt(c, menu, "Desbloqueado", "Visor de veterano desbloqueado", 32f, Amber, TextAlignmentOptions.Right, FontStyles.Bold);
            Place(unlock.rectTransform, new Vector2(1f, 1f), new Vector2(-Safe, -40f), new Vector2(700f, 60f), new Vector2(1f, 1f));
            Ref(menu.gameObject.AddComponent<UnlockLabel>(), "label", unlock.gameObject);

            var pivot = new Vector2(0f, 1f);
            var play = Btn(c, menu, "BotonJugar", "JUGAR", new Vector2(x, -505f), new Vector2(560f, 104f), gc.StartGame, Sfx("sfx_ui_start"),
                primary: true, anchor: pivot, pivot: pivot);
            Btn(c, menu, "BotonOpciones", "OPCIONES", new Vector2(x, -633f), new Vector2(560f, 88f), gc.OpenOptions, click, anchor: pivot, pivot: pivot);
            Btn(c, menu, "BotonRecords", "RÉCORDS", new Vector2(x, -745f), new Vector2(560f, 88f), gc.OpenRecords, click, anchor: pivot, pivot: pivot);
            Btn(c, menu, "BotonSalir", "SALIR", new Vector2(x, -857f), new Vector2(560f, 88f), gc.QuitGame, click, anchor: pivot, pivot: pivot);
            var controls = Txt(c, menu, "Controles", ControlsText, 32f, TextSoft, TextAlignmentOptions.BottomLeft);
            Place(controls.rectTransform, new Vector2(0f, 0f), new Vector2(x, 36f), new Vector2(1720f, 90f), new Vector2(0f, 0f));
            controls.textWrappingMode = TextWrappingModes.NoWrap;
            Focus(menu.gameObject, play);

            Ref(gc, "menuPanel", menu.gameObject);
            Ref(gc, "optionsPanel", BuildOptions(c, root));
            Ref(gc, "recordsPanel", BuildRecords(c, root));
            EventSystemObject();

            RecordInstanceChanges();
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
            RecordInstanceChanges();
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

            var hud = WireLevel(c, gc, player, spawner, boss);
            Ref(trigger, "intro", BuildBossIntro(c, hud.transform, cam));
            RecordInstanceChanges();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), UmbraSetup.BuildScenes[2]);
        }

        /// <summary>Cinemática «Presentación del Boss»: franjas negras, nombre, «¡Prepárate!» y cómo saltarla.</summary>
        private static BossIntro BuildBossIntro(Ctx c, Transform hudRoot, CameraFollow cam)
        {
            var root = hudRoot.GetComponentInParent<Canvas>().transform;
            var panel = UI("Cinematica_PresentacionBoss", root);
            Stretch(panel);
            var top = Place(UI("FranjaSuperior", panel), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 140f), new Vector2(0.5f, 1f));
            top.anchorMin = new Vector2(0f, 1f);
            top.anchorMax = new Vector2(1f, 1f);
            Img(top, Color.black);
            var bottom = Place(UI("FranjaInferior", panel), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 140f), new Vector2(0.5f, 0f));
            bottom.anchorMin = new Vector2(0f, 0f);
            bottom.anchorMax = new Vector2(1f, 0f);
            Img(bottom, Color.black);
            var name = Txt(c, panel, "NombreBoss", "NÚCLEO MUTADO", 110f, new Color(1f, 0.75f, 0.2f), style: FontStyles.Bold);
            Place(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1400f, 150f));
            var ready = Txt(c, panel, "Preparate", "¡Prepárate!", 72f, TextMain, style: FontStyles.Bold);
            Place(ready.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), new Vector2(1000f, 110f));
            var hint = Txt(c, panel, "AyudaSaltar", "Saltar: Esc o toque", 32f, TextSoft, TextAlignmentOptions.Right);
            Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(-Safe, 40f), new Vector2(600f, 60f), new Vector2(1f, 0f));

            // El componente va en un objeto propio siempre activo (el panel se apaga).
            var intro = new GameObject("BossIntro").AddComponent<BossIntro>();
            Ref(intro, "panel", panel.gameObject);
            Ref(intro, "barTop", top);
            Ref(intro, "barBottom", bottom);
            Ref(intro, "nameText", name);
            Ref(intro, "readyText", ready);
            Ref(intro, "cameraFollow", cam);
            Ref(intro, "introSfx", Sfx("sfx_boss_charge_warn"));
            panel.gameObject.SetActive(false);
            return intro;
        }

        private static HUD WireLevel(Ctx c, GameController gc, GameObject player, EnemySpawner spawner, BossController boss)
        {
            var health = player.GetComponent<PlayerHealth>();
            var weapon = player.GetComponent<PlayerWeapon>();
            Ref(gc, "spawner", spawner);
            Ref(gc, "player", health);
            Ref(gc, "playerWeapon", weapon);
            Ref(player.GetComponent<PlayerController>(), "cameraTransform", Object.FindAnyObjectByType<CameraFollow>().transform);
            return BuildHud(c, gc, health, weapon, boss);
        }
    }
}
