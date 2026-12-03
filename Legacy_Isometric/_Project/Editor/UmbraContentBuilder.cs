using System.Collections.Generic;
using System.IO;
using Umbra.Combat;
using Umbra.Combat.Weapons;
using Umbra.Core;
using Umbra.Core.Pooling;
using Umbra.Dev;
using Umbra.Enemies;
using Umbra.Player;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Umbra.EditorTools
{
    /// <summary>
    /// Genera de forma reproducible todo el contenido placeholder de los hitos 1 y 2:
    /// configuración de proyecto, datos (ScriptableObjects), SFX procedurales, materiales, VFX,
    /// prefabs (jugador, infectado) y escenas (Test_Combat con NavMesh, Run_Sector01).
    /// Los assets de datos solo se crean si no existen: no pisa el tuning hecho en el Inspector.
    /// Menú: UMBRA > Reconstruir contenido. Batchmode: -executeMethod Umbra.EditorTools.UmbraContentBuilder.BuildFromCommandLine
    /// </summary>
    public static class UmbraContentBuilder
    {
        public const string Root = "Assets/_Project";
        public const string RunScenePath = Root + "/Scenes/Run_Sector01.unity";
        public const string TestCombatScenePath = Root + "/Scenes/Test_Combat.unity";
        public const string InputActionsPath = Root + "/Input/UMBRA_InputActions.inputactions";
        public const string MovementConfigPath = Root + "/ScriptableObjects/Balance/SO_PlayerMovement.asset";
        public const string PistolPath = Root + "/ScriptableObjects/Weapons/WD_Pistol.asset";
        public const string InfectedDefPath = Root + "/ScriptableObjects/Enemies/ED_Infected.asset";
        public const string PlayerPrefabPath = Root + "/Prefabs/Player/PF_Player.prefab";
        public const string InfectedPrefabPath = Root + "/Prefabs/Enemies/PF_Infected.prefab";
        private const string MaterialsDir = Root + "/Materials";
        private const string VfxDir = Root + "/VFX";
        private const string SfxDir = Root + "/Audio/SFX/Placeholder";
        private const string GridTexturePath = Root + "/Art/Environment/T_GreyboxGrid.png";
        private const string NavMeshDataPath = Root + "/Scenes/Test_Combat_NavMesh.asset";

        public const int GroundLayer = 6;
        public const int PlayerLayer = 7;
        public const int EnvironmentLayer = 8;
        public const int EnemyLayer = 9;

        private const float ArenaHalf = 20f;   // arena de 40 x 40 m
        private const float WallThickness = 1f;

        private static readonly string[] Folders =
        {
            "Art/Characters", "Art/Enemies", "Art/Weapons", "Art/Environment", "Art/Props", "Art/UI",
            "Audio/Music", "Audio/SFX/Placeholder", "Audio/Ambience",
            "Materials", "Shaders", "VFX",
            "Prefabs/Player", "Prefabs/Enemies", "Prefabs/Weapons", "Prefabs/Pickups", "Prefabs/Interactables", "Prefabs/UI",
            "Scenes",
            "Scripts/Core", "Scripts/Player", "Scripts/Combat/Weapons", "Scripts/Enemies", "Scripts/Waves",
            "Scripts/Upgrades", "Scripts/Economy", "Scripts/UI", "Scripts/Save",
            "ScriptableObjects/Weapons", "ScriptableObjects/Enemies", "ScriptableObjects/Upgrades",
            "ScriptableObjects/Waves", "ScriptableObjects/Balance",
            "Input", "Settings", "Tests/PlayMode", "Tests/EditMode", "ThirdParty",
        };

        [MenuItem("UMBRA/Reconstruir contenido (escenas, prefabs, VFX)")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void Build()
        {
            CleanTemplateContent();
            EnsureFolders();
            ConfigureLayers();
            ConfigurePlayerSettings();

            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (actions == null) throw new System.Exception("No se encuentra " + InputActionsPath);
            InputSystem.actions = actions; // acciones de proyecto = el asset de UMBRA

            var sfx = ProceduralSfx.EnsureAll(SfxDir);
            var movement = LoadOrCreate<PlayerMovementConfig>(MovementConfigPath, null);
            var pistol = LoadOrCreate<WeaponDefinition>(PistolPath, InitPistol);
            AssignPistolClips(pistol, sfx);
            var infected = LoadOrCreate<EnemyDefinition>(InfectedDefPath, null);
            AssignInfectedClips(infected, sfx);

            var mats = new Materials();
            BuildVfxPrefabs(mats);
            BuildPlayerPrefab(actions, movement, pistol, mats, sfx);
            BuildInfectedPrefab(infected, mats, sfx);

            // NewScene(Single) descarga assets sin referencias: las escenas cargan prefabs y materiales por ruta.
            BuildTestCombatScene();
            BuildRunScene();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(TestCombatScenePath, true), // la build arranca en la prueba de combate
                new EditorBuildSettingsScene(RunScenePath, true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[UMBRA] Contenido generado: Test_Combat + Run_Sector01");
        }

        // ================================================================ proyecto

        private static void CleanTemplateContent()
        {
            // Contenido de ejemplo de la plantilla URP. Se comprueba en disco: un asset cuyo script
            // ya no existe (Readme) no se carga, pero sí se borra.
            foreach (var path in new[] { "Assets/Readme.asset", "Assets/TutorialInfo", "Assets/Scenes", "Assets/InputSystem_Actions.inputactions",
                                         "Assets/Settings/SampleSceneProfile.asset", Root + "/Settings/SampleSceneProfile.asset" })
                if (File.Exists(path) || AssetDatabase.IsValidFolder(path))
                    AssetDatabase.DeleteAsset(path);

            // Los assets de URP de la plantilla pasan a _Project/Settings (MoveAsset conserva GUIDs).
            if (AssetDatabase.IsValidFolder("Assets/Settings"))
            {
                EnsureFolder(Root);
                if (!AssetDatabase.IsValidFolder(Root + "/Settings"))
                {
                    string err = AssetDatabase.MoveAsset("Assets/Settings", Root + "/Settings");
                    if (!string.IsNullOrEmpty(err)) throw new System.Exception("MoveAsset Settings: " + err);
                }
            }
        }

        private static void EnsureFolders()
        {
            EnsureFolder(Root);
            foreach (var f in Folders) EnsureFolder(Root + "/" + f);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void ConfigureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            SetLayer(layers, GroundLayer, "Ground");
            SetLayer(layers, PlayerLayer, "Player");
            SetLayer(layers, EnvironmentLayer, "Environment");
            SetLayer(layers, EnemyLayer, "Enemy");
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayer(SerializedProperty layers, int index, string name)
        {
            var p = layers.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(p.stringValue) || p.stringValue == name) p.stringValue = name;
            else Debug.LogWarning($"[UMBRA] La capa {index} ya se llama '{p.stringValue}', no se renombra a '{name}'.");
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "UMBRA";
            PlayerSettings.productName = "UMBRA Protocolo Cero";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
        }

        private static T LoadOrCreate<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void InitPistol(WeaponDefinition w)
        {
            w.displayName = "Pistola";
            w.fireMode = FireMode.SemiAuto;
            w.hitMask = (1 << GroundLayer) | (1 << EnvironmentLayer) | (1 << EnemyLayer);
        }

        private static void AssignPistolClips(WeaponDefinition w, Dictionary<string, AudioClip> sfx)
        {
            if (w.shotClip == null) w.shotClip = sfx["sfx_pistol_shot"];
            if (w.dryFireClip == null) w.dryFireClip = sfx["sfx_dry_fire"];
            if (w.reloadStartClip == null) w.reloadStartClip = sfx["sfx_reload_start"];
            if (w.reloadEndClip == null) w.reloadEndClip = sfx["sfx_reload_end"];
            if (w.impactEnvironmentClip == null) w.impactEnvironmentClip = sfx["sfx_impact_environment"];
            if (w.impactFleshClip == null) w.impactFleshClip = sfx["sfx_impact_flesh"];
            EditorUtility.SetDirty(w);
        }

        private static void AssignInfectedClips(EnemyDefinition e, Dictionary<string, AudioClip> sfx)
        {
            if (e.windupClip == null) e.windupClip = sfx["sfx_infected_windup"];
            if (e.attackClip == null) e.attackClip = sfx["sfx_infected_attack"];
            if (e.deathClip == null) e.deathClip = sfx["sfx_infected_death"];
            EditorUtility.SetDirty(e);
        }

        // ================================================================ materiales

        private sealed class Materials
        {
            public readonly Material Floor, Wall, Barrier, Pillar, Crate, Hazard, Drain, SpawnMark;
            public readonly Material PlayerBody, PlayerVisor, PlayerGun, Cursor;
            public readonly Material InfectedBody, InfectedSkin;
            public readonly Material FlashUnlit, TracerUnlit, SparkParticle, FleshParticle;

            public Materials()
            {
                Texture2D grid = LoadOrCreateGridTexture();
                Floor = Lit("M_Greybox_Floor", new Color(0.30f, 0.31f, 0.32f), 0.15f, grid, new Vector2(ArenaHalf, ArenaHalf));
                Wall = Lit("M_Greybox_Wall", new Color(0.36f, 0.38f, 0.40f), 0.3f);
                Barrier = Lit("M_Greybox_Barrier", new Color(0.26f, 0.27f, 0.28f), 0.3f);
                Pillar = Lit("M_Greybox_Pillar", new Color(0.27f, 0.37f, 0.33f), 0.25f);
                Crate = Lit("M_Greybox_Crate", new Color(0.42f, 0.36f, 0.27f), 0.2f);
                Hazard = Lit("M_Greybox_HazardAmber", new Color(0.85f, 0.55f, 0.08f), 0.3f);
                Drain = Lit("M_Greybox_Drain", new Color(0.08f, 0.08f, 0.09f), 0.6f);
                SpawnMark = Lit("M_Greybox_SpawnMark", new Color(0.35f, 0.05f, 0.04f), 0.3f, emission: new Color(0.5f, 0.03f, 0.02f));
                PlayerBody = Lit("M_Player_Body", new Color(0.86f, 0.88f, 0.90f), 0.4f);
                PlayerVisor = Lit("M_Player_Visor", new Color(0.15f, 0.85f, 1.0f), 0.8f, emission: new Color(0.1f, 0.9f, 1.2f));
                PlayerGun = Lit("M_Player_GunPlaceholder", new Color(0.12f, 0.12f, 0.13f), 0.5f);
                Cursor = Lit("M_AimCursor", new Color(1.0f, 0.65f, 0.1f), 0.2f, emission: new Color(1.4f, 0.8f, 0.1f));
                InfectedBody = Lit("M_Infected_Body", new Color(0.30f, 0.38f, 0.26f), 0.15f);
                InfectedSkin = Lit("M_Infected_Skin", new Color(0.58f, 0.55f, 0.43f), 0.25f);
                FlashUnlit = Unlit("M_VFX_MuzzleFlash", new Color(1f, 0.85f, 0.45f));
                TracerUnlit = Unlit("M_VFX_Tracer", new Color(1f, 0.9f, 0.6f));
                SparkParticle = Particle("M_VFX_Spark", new Color(1f, 0.75f, 0.3f));
                FleshParticle = Particle("M_VFX_Flesh", new Color(0.45f, 0.07f, 0.05f));
            }

            private static Material Get(string name, string shaderName)
            {
                string path = $"{MaterialsDir}/{name}.mat";
                Shader shader = Shader.Find(shaderName);
                if (shader == null) throw new System.Exception($"No se encuentra el shader '{shaderName}': ¿URP activo?");
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = shader;
                return mat;
            }

            private static Material Lit(string name, Color color, float smoothness, Texture2D map = null, Vector2? tiling = null, Color? emission = null)
            {
                var mat = Get(name, "Universal Render Pipeline/Lit");
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", smoothness);
                mat.SetFloat("_Metallic", 0f);
                if (map != null)
                {
                    mat.SetTexture("_BaseMap", map);
                    mat.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
                }
                if (emission.HasValue)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    mat.SetColor("_EmissionColor", emission.Value);
                }
                EditorUtility.SetDirty(mat);
                return mat;
            }

            private static Material Unlit(string name, Color color)
            {
                var mat = Get(name, "Universal Render Pipeline/Unlit");
                mat.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            private static Material Particle(string name, Color color)
            {
                // Opaco y sin textura: partículas cuadradas pequeñas, legibles y baratas (placeholder).
                var mat = Get(name, "Universal Render Pipeline/Particles/Unlit");
                mat.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            private static Texture2D LoadOrCreateGridTexture()
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(GridTexturePath);
                if (tex != null) return tex;

                const int size = 128;
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool line = x < 3 || y < 3;
                    bool mid = x == size / 2 || y == size / 2;
                    byte v = line ? (byte)150 : mid ? (byte)205 : (byte)225;
                    px[y * size + x] = new Color32(v, v, v, 255);
                }
                t.SetPixels32(px);
                t.Apply();
                File.WriteAllBytes(GridTexturePath, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(GridTexturePath);

                var importer = (TextureImporter)AssetImporter.GetAtPath(GridTexturePath);
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(GridTexturePath);
            }
        }

        // ================================================================ VFX

        private const string MuzzleFlashPath = VfxDir + "/VFX_MuzzleFlash.prefab";
        private const string TracerPath = VfxDir + "/VFX_Tracer.prefab";
        private const string ImpactEnvironmentPath = VfxDir + "/VFX_ImpactEnvironment.prefab";
        private const string ImpactFleshPath = VfxDir + "/VFX_ImpactFlesh.prefab";

        private static T LoadPrefab<T>(string path) where T : Component
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var c = go != null ? go.GetComponent<T>() : null;
            if (c == null) throw new System.Exception($"Prefab sin {typeof(T).Name}: {path}");
            return c;
        }

        private static void BuildVfxPrefabs(Materials m)
        {

            // Fogonazo: esfera aplastada sin iluminación + luz puntual muy breve.
            var flash = new GameObject("VFX_MuzzleFlash");
            var core = NoCollider(CreatePrimitive(PrimitiveType.Sphere, "Core", flash.transform, Vector3.forward * 0.08f, new Vector3(0.22f, 0.22f, 0.4f), m.FlashUnlit, 0));
            core.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(flash.transform, false);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.75f, 0.35f);
            light.range = 5f;
            light.intensity = 4f;
            light.shadows = LightShadows.None;
            var flashFx = flash.AddComponent<PooledEffect>();
            SetFloat(flashFx, "lifetime", 0.06f);
            SetRef(flashFx, "flashLight", light);
            SavePrefab(flash, MuzzleFlashPath);

            // Trazadora.
            var tracer = new GameObject("VFX_Tracer");
            var line = tracer.AddComponent<LineRenderer>();
            line.sharedMaterial = m.TracerUnlit;
            line.widthMultiplier = 0.06f;
            line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = 2;
            var tracerFx = tracer.AddComponent<TracerEffect>();
            SetFloat(tracerFx, "lifetime", 0.05f);
            SavePrefab(tracer, TracerPath);

            // Impacto en entorno: chispas ámbar rápidas, con gravedad.
            BuildBurst(ImpactEnvironmentPath, m.SparkParticle, new Color(1f, 0.8f, 0.35f),
                count: 12, speed: new Vector2(3f, 8f), size: new Vector2(0.03f, 0.07f), life: new Vector2(0.12f, 0.3f), gravity: 1.5f, cone: 40f, lifetime: 0.35f);

            // Impacto en infectado: salpicadura estilizada oscura, más lenta y gruesa (distinta de un vistazo).
            BuildBurst(ImpactFleshPath, m.FleshParticle, new Color(0.5f, 0.08f, 0.06f),
                count: 10, speed: new Vector2(1.5f, 4f), size: new Vector2(0.08f, 0.16f), life: new Vector2(0.2f, 0.4f), gravity: 2.5f, cone: 55f, lifetime: 0.45f);
        }

        private static void BuildBurst(string path, Material mat, Color color, int count, Vector2 speed, Vector2 size, Vector2 life, float gravity, float cone, float lifetime)
        {
            var go = new GameObject(Path.GetFileNameWithoutExtension(path));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = lifetime;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count * 2;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = cone;
            shape.radius = 0.02f;
            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var fx = go.AddComponent<PooledEffect>();
            SetFloat(fx, "lifetime", lifetime);
            SavePrefab(go, path);
        }

        // ================================================================ jugador

        private static void BuildPlayerPrefab(InputActionAsset actions, PlayerMovementConfig movement, WeaponDefinition pistol,
            Materials mats, Dictionary<string, AudioClip> sfx)
        {
            var root = new GameObject("Player");
            root.layer = PlayerLayer;

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.skinWidth = 0.05f;
            cc.stepOffset = 0.3f;
            cc.slopeLimit = 45f;

            // Placeholder visual: cuerpo claro + visor cian (+Z = frente) + bloque de arma a la derecha.
            var visual = new GameObject("Visual_Placeholder").transform;
            visual.SetParent(root.transform, false);
            var body = NoCollider(CreatePrimitive(PrimitiveType.Capsule, "Body", visual, new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 0.9f, 0.8f), mats.PlayerBody, PlayerLayer));
            var visor = NoCollider(CreatePrimitive(PrimitiveType.Cube, "Visor", visual, new Vector3(0f, 1.45f, 0.33f), new Vector3(0.55f, 0.18f, 0.2f), mats.PlayerVisor, PlayerLayer));
            var gun = NoCollider(CreatePrimitive(PrimitiveType.Cube, "Gun_Placeholder", visual, new Vector3(0.38f, 1.05f, 0.45f), new Vector3(0.14f, 0.16f, 0.7f), mats.PlayerGun, PlayerLayer));
            var socket = new GameObject("WeaponSocket").transform;
            socket.SetParent(visual, false);
            socket.localPosition = new Vector3(0.38f, 1.05f, 0.85f);

            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;

            var reader = root.AddComponent<InputReader>();
            var motor = root.AddComponent<PlayerMotor>();
            var aim = root.AddComponent<AimController>();
            var health = root.AddComponent<Health>();
            var tint = root.AddComponent<RendererTint>();
            var hit = root.AddComponent<HitReactionFeedback>();
            var weapon = root.AddComponent<WeaponController>();
            var weaponFx = root.AddComponent<WeaponFeedback>();
            var death = root.AddComponent<PlayerDeathHandler>();

            SetRef(reader, "actions", actions);
            SetRef(motor, "config", movement);
            SetRef(motor, "input", reader);
            SetRef(aim, "config", movement);
            SetRef(aim, "input", reader);
            SetFloat(health, "maxHealth", 100f);
            SetRefArray(tint, "renderers", body.GetComponent<Renderer>(), visor.GetComponent<Renderer>(), gun.GetComponent<Renderer>());
            SetRef(hit, "health", health);
            SetRef(hit, "tint", tint);
            SetRef(hit, "audioSource", audio);
            SetRef(hit, "hurtClip", sfx["sfx_player_hurt"]);
            SetColor(hit, "flashColor", new Color(1f, 0.15f, 0.1f));
            SetFloat(hit, "flashDuration", 0.2f);
            SetFloat(hit, "cameraShake", 0.4f);
            SetRef(weapon, "definition", pistol);
            SetRef(weapon, "input", reader);
            SetRef(weapon, "aim", aim);
            SetRef(weapon, "muzzle", socket);
            SetRef(weaponFx, "weapon", weapon);
            SetRef(weaponFx, "audioSource", audio);
            SetRef(death, "health", health);
            SetRef(death, "visual", visual);
            SetRefArray(death, "disableOnDeath", motor, aim, weapon);

            SavePrefab(root, PlayerPrefabPath);
        }

        // ================================================================ infectado

        private static void BuildInfectedPrefab(EnemyDefinition def, Materials mats, Dictionary<string, AudioClip> sfx)
        {
            var root = new GameObject("Infected");
            root.layer = EnemyLayer;

            // Silueta encorvada y verde sucio: distinta del jugador (claro y erguido) desde la cámara alta.
            var visual = new GameObject("Visual_Placeholder").transform;
            visual.SetParent(root.transform, false);
            var torso = new GameObject("Torso").transform;
            torso.SetParent(visual, false);
            torso.localPosition = new Vector3(0f, 0.15f, 0f);
            torso.localRotation = Quaternion.Euler(20f, 0f, 0f);
            var renderers = new List<Renderer>
            {
                NoCollider(CreatePrimitive(PrimitiveType.Capsule, "Body", torso, new Vector3(0f, 0.75f, 0f), new Vector3(0.85f, 0.78f, 0.75f), mats.InfectedBody, EnemyLayer)).GetComponent<Renderer>(),
                NoCollider(CreatePrimitive(PrimitiveType.Sphere, "Head", torso, new Vector3(0.08f, 1.5f, 0.12f), new Vector3(0.42f, 0.4f, 0.42f), mats.InfectedSkin, EnemyLayer)).GetComponent<Renderer>(),
            };
            foreach (float side in new[] { -1f, 1f })
            {
                var arm = NoCollider(CreatePrimitive(PrimitiveType.Cube, side < 0 ? "Arm_L" : "Arm_R", torso, new Vector3(0.38f * side, 1.05f, 0.4f),
                    new Vector3(0.14f, 0.14f, side < 0 ? 0.8f : 0.65f), mats.InfectedSkin, EnemyLayer));
                arm.transform.localRotation = Quaternion.Euler(25f, 8f * side, 0f);
                renderers.Add(arm.GetComponent<Renderer>());
            }

            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.85f, 0f);
            col.height = 1.7f;
            col.radius = 0.42f;
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.42f;
            agent.height = 1.7f;
            agent.baseOffset = 0f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;

            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            audio.volume = 0.7f;

            var health = root.AddComponent<Health>();
            var tint = root.AddComponent<RendererTint>();
            var attack = root.AddComponent<EnemyMeleeAttack>();
            var brain = root.AddComponent<EnemyBrain>();
            var hit = root.AddComponent<HitReactionFeedback>();

            SetFloat(health, "maxHealth", def.maxHealth);
            SetRefArray(tint, "renderers", renderers.ToArray());
            SetRef(attack, "tint", tint);
            SetRef(attack, "audioSource", audio);
            SetRef(attack, "visual", visual);
            SetRef(brain, "definition", def);
            SetRef(brain, "attack", attack);
            SetRef(brain, "tint", tint);
            SetRef(brain, "visual", visual);
            SetRef(hit, "health", health);
            SetRef(hit, "tint", tint);
            SetRef(hit, "audioSource", audio);
            SetRef(hit, "deathClip", def.deathClip);
            SetColor(hit, "flashColor", Color.white);
            SetFloat(hit, "flashDuration", 0.09f);

            SavePrefab(root, InfectedPrefabPath);
        }

        // ================================================================ escenas

        private sealed class CommonScene
        {
            public Scene Scene;
            public Transform Environment;
            public GameObject Player;
            public Camera Camera;
            public Materials Mats;
        }

        /// <summary>Arena + luces + jugador + cámara + cursor + pools de efectos, ya cableados.</summary>
        private static CommonScene BuildCommon()
        {
            var c = new CommonScene { Scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single) };
            var mats = new Materials(); // recargados tras NewScene
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            BuildLighting();
            c.Mats = mats;
            c.Environment = new GameObject("Environment").transform;
            BuildArena(c.Environment, mats);

            c.Player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, c.Scene);
            c.Player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            var cursor = NoCollider(CreatePrimitive(PrimitiveType.Cylinder, "AimCursor", null, Vector3.zero,
                new Vector3(0.45f, 0.01f, 0.45f), mats.Cursor, 0));
            cursor.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            c.Camera = BuildCamera(c.Player.transform);
            var rig = c.Camera.GetComponent<IsometricCameraRig>();

            var pools = new GameObject("Pools").transform;
            EffectPool Pool(string name, PooledEffect prefab, int capacity)
            {
                var p = new GameObject(name).AddComponent<EffectPool>();
                p.transform.SetParent(pools, false);
                SetRef(p, "prefab", prefab);
                SetInt(p, "defaultCapacity", capacity);
                return p;
            }
            var muzzlePool = Pool("Pool_MuzzleFlash", LoadPrefab<PooledEffect>(MuzzleFlashPath), 4);
            var tracerPool = Pool("Pool_Tracer", LoadPrefab<TracerEffect>(TracerPath), 8);
            var envPool = Pool("Pool_ImpactEnvironment", LoadPrefab<PooledEffect>(ImpactEnvironmentPath), 8);
            var fleshPool = Pool("Pool_ImpactFlesh", LoadPrefab<PooledEffect>(ImpactFleshPath), 8);

            // Referencias de escena sobre la instancia del prefab (overrides).
            SetRef(c.Player.GetComponent<PlayerMotor>(), "cameraTransform", c.Camera.transform);
            SetRef(c.Player.GetComponent<AimController>(), "aimCamera", c.Camera);
            SetRef(c.Player.GetComponent<AimController>(), "aimCursor", cursor.transform);
            SetRef(c.Player.GetComponent<HitReactionFeedback>(), "cameraRig", rig);
            var weaponFx = c.Player.GetComponent<WeaponFeedback>();
            SetRef(weaponFx, "cameraRig", rig);
            SetRef(weaponFx, "aimCursor", cursor.transform);
            SetRef(weaponFx, "muzzleFlashPool", muzzlePool);
            SetRef(weaponFx, "tracerPool", tracerPool);
            SetRef(weaponFx, "impactEnvironmentPool", envPool);
            SetRef(weaponFx, "impactFleshPool", fleshPool);
            return c;
        }

        private static void BuildTestCombatScene()
        {
            var c = BuildCommon();
            var mats = c.Mats;

            // NavMesh del entorno (suelo + obstáculos con colisión).
            var surface = c.Environment.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << GroundLayer) | (1 << EnvironmentLayer);
            surface.BuildNavMesh();
            if (surface.navMeshData == null) throw new System.Exception("El bake del NavMesh no produjo datos");
            AssetDatabase.DeleteAsset(NavMeshDataPath);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshDataPath);

            var enemyPool = new GameObject("Pool_Infected").AddComponent<EnemyPool>();
            SetRef(enemyPool, "prefab", LoadPrefab<EnemyBrain>(InfectedPrefabPath));

            // Puntos de aparición en las esquinas (bajo las luces rojas), lejos del centro.
            var spawnRoot = new GameObject("SpawnPoints").transform;
            var points = new List<Transform>();
            float s = ArenaHalf - 3.5f;
            foreach (var p in new[] { new Vector3(s, 0f, s), new Vector3(-s, 0f, s), new Vector3(s, 0f, -s), new Vector3(-s, 0f, -s) })
            {
                var t = new GameObject("SpawnPoint").transform;
                t.SetParent(spawnRoot, false);
                t.localPosition = p;
                points.Add(t);
                NoCollider(CreatePrimitive(PrimitiveType.Cylinder, "Mark", t, new Vector3(0f, 0.006f, 0f), new Vector3(2f, 0.004f, 2f), mats.SpawnMark, 0));
            }

            var dev = new GameObject("Dev_CombatTest");
            var spawner = dev.AddComponent<EnemyTestSpawner>();
            var health = c.Player.GetComponent<Health>();
            SetRef(spawner, "pool", enemyPool);
            SetRef(spawner, "player", c.Player.transform);
            SetRef(spawner, "playerHealth", health);
            SetRefArray(spawner, "spawnPoints", points.ToArray());
            var overlay = dev.AddComponent<CombatDebugOverlay>();
            SetRef(overlay, "playerHealth", health);
            SetRef(overlay, "weapon", c.Player.GetComponent<WeaponController>());
            SetRef(overlay, "spawner", spawner);

            EditorSceneManager.SaveScene(c.Scene, TestCombatScenePath);
        }

        private static void BuildRunScene()
        {
            // Run_Sector01 sigue sin enemigos: llegarán con el WaveDirector (Hito 3). El jugador ya puede disparar.
            var c = BuildCommon();
            EditorSceneManager.SaveScene(c.Scene, RunScenePath);
        }

        private static void BuildLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.22f, 0.25f);
            RenderSettings.fog = false;

            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.85f, 0.90f, 1.0f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            // Luces de emergencia rojas en las esquinas (dirección artística), pocas y sin sombras.
            var lights = new GameObject("EmergencyLights").transform;
            float c = ArenaHalf - 2.5f;
            foreach (var p in new[] { new Vector3(c, 2.6f, c), new Vector3(-c, 2.6f, c), new Vector3(c, 2.6f, -c), new Vector3(-c, 2.6f, -c) })
            {
                var l = new GameObject("RedLight").AddComponent<Light>();
                l.transform.SetParent(lights, false);
                l.transform.localPosition = p;
                l.type = LightType.Point;
                l.color = new Color(1f, 0.12f, 0.08f);
                l.range = 9f;
                l.intensity = 3f;
                l.shadows = LightShadows.None;
            }
        }

        private static void BuildArena(Transform env, Materials m)
        {
            float size = ArenaHalf * 2f;

            Static(CreatePrimitive(PrimitiveType.Cube, "Floor", env, new Vector3(0f, -0.5f, 0f), new Vector3(size, 1f, size), m.Floor, GroundLayer));

            // Muros: altos al fondo (N/E, lejos de la cámara) y barreras bajas delante (S/O)
            // para que nunca tapen al jugador desde la cámara isométrica.
            float o = ArenaHalf + WallThickness * 0.5f;
            float full = size + WallThickness * 2f;
            Static(CreatePrimitive(PrimitiveType.Cube, "Wall_North", env, new Vector3(0f, 1.5f, o), new Vector3(full, 3f, WallThickness), m.Wall, EnvironmentLayer));
            Static(CreatePrimitive(PrimitiveType.Cube, "Wall_East", env, new Vector3(o, 1.5f, 0f), new Vector3(WallThickness, 3f, full), m.Wall, EnvironmentLayer));
            Static(CreatePrimitive(PrimitiveType.Cube, "Barrier_South", env, new Vector3(0f, 0.5f, -o), new Vector3(full, 1f, WallThickness), m.Barrier, EnvironmentLayer));
            Static(CreatePrimitive(PrimitiveType.Cube, "Barrier_West", env, new Vector3(-o, 0.5f, 0f), new Vector3(WallThickness, 1f, full), m.Barrier, EnvironmentLayer));
            Static(CreatePrimitive(PrimitiveType.Cube, "Stripe_South", env, new Vector3(0f, 1.01f, -o), new Vector3(full, 0.02f, WallThickness * 0.4f), m.Hazard, EnvironmentLayer), keepCollider: false);
            Static(CreatePrimitive(PrimitiveType.Cube, "Stripe_West", env, new Vector3(-o, 1.01f, 0f), new Vector3(WallThickness * 0.4f, 0.02f, full), m.Hazard, EnvironmentLayer), keepCollider: false);

            // Columnas: anillo de 4 que deja rutas anchas y dos recorridos alrededor del centro.
            var pillars = new GameObject("Pillars").transform;
            pillars.SetParent(env, false);
            foreach (var p in new[] { new Vector2(8f, 8f), new Vector2(-8f, 8f), new Vector2(8f, -8f), new Vector2(-8f, -8f) })
                Static(CreatePrimitive(PrimitiveType.Cube, "Pillar", pillars, new Vector3(p.x, 1.25f, p.y), new Vector3(1.6f, 2.5f, 1.6f), m.Pillar, EnvironmentLayer));

            // Coberturas bajas (cajas) fuera de las rutas principales.
            var crates = new GameObject("Crates").transform;
            crates.SetParent(env, false);
            var crateSpots = new[]
            {
                new Vector4(14f, 0f, 3f, 0f), new Vector4(15.3f, 0f, 3.2f, 15f), new Vector4(14.6f, 1.2f, 3.1f, 5f),
                new Vector4(-14f, 0f, -4f, 0f), new Vector4(-14f, 0f, -5.4f, 0f),
                new Vector4(3f, 0f, 15f, 30f), new Vector4(-3.5f, 0f, -15f, -20f),
            };
            foreach (var c in crateSpots)
            {
                var crate = CreatePrimitive(PrimitiveType.Cube, "Crate", crates, new Vector3(c.x, c.y + 0.6f, c.z), Vector3.one * 1.2f, m.Crate, EnvironmentLayer);
                crate.transform.rotation = Quaternion.Euler(0f, c.w, 0f);
                Static(crate);
            }

            // Solo visuales, sin colisión.
            Static(CreatePrimitive(PrimitiveType.Cylinder, "Drain_Center", env, new Vector3(0f, 0.005f, 0f), new Vector3(2.5f, 0.005f, 2.5f), m.Drain, GroundLayer), keepCollider: false);
            Static(CreatePrimitive(PrimitiveType.Cube, "DoorMark_North", env, new Vector3(0f, 1.2f, ArenaHalf - 0.01f), new Vector3(3f, 2.4f, 0.02f), m.Hazard, EnvironmentLayer), keepCollider: false);
            Static(CreatePrimitive(PrimitiveType.Cube, "DoorMark_East", env, new Vector3(ArenaHalf - 0.01f, 1.2f, 0f), new Vector3(0.02f, 2.4f, 3f), m.Hazard, EnvironmentLayer), keepCollider: false);
        }

        private static Camera BuildCamera(Transform target)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 9f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.045f, 0.05f);
            go.AddComponent<AudioListener>();
            var rig = go.AddComponent<IsometricCameraRig>();
            SetRef(rig, "target", target);
            rig.SnapToTarget();
            return cam;
        }

        // ================================================================ utilidades

        private static GameObject SavePrefab(GameObject go, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, int layer)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = layer;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject NoCollider(GameObject go)
        {
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void Static(GameObject go, bool keepCollider = true)
        {
            if (!keepCollider) NoCollider(go);
            go.isStatic = true;
        }

        private static SerializedProperty Prop(SerializedObject so, Object target, string field)
        {
            var prop = so.FindProperty(field);
            if (prop == null) throw new System.Exception($"Campo '{field}' no encontrado en {target.GetType().Name}");
            return prop;
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            Prop(so, target, field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetRefArray(Object target, string field, params Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = Prop(so, target, field);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            Prop(so, target, field).floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            Prop(so, target, field).intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetColor(Object target, string field, Color value)
        {
            var so = new SerializedObject(target);
            Prop(so, target, field).colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
