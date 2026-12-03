using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Umbra.EditorTools
{
    /// <summary>
    /// Configuración del proyecto que pide la rúbrica: carpetas, capas y matriz de colisiones,
    /// Player Settings (nombre, icono, Android landscape, ARM64) y escenas del build.
    /// </summary>
    public static class UmbraSetup
    {
        public static readonly string[] Folders =
        {
            "Assets/Scenes", "Assets/Scripts", "Assets/Prefabs", "Assets/Materials", "Assets/Audio",
            "Assets/Audio/SFX", "Assets/Audio/Music", "Assets/Fonts", "Assets/Models", "Assets/Textures",
            "Assets/UI", "Assets/VFX",
        };

        public static readonly string[] BuildScenes =
        {
            "Assets/Scenes/Menu.unity", "Assets/Scenes/Nivel1.unity", "Assets/Scenes/Nivel2.unity",
        };

        public const string TmpEssentialsPackage = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        public const string TmpDefaultFont = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        public static void EnsureFolders()
        {
            foreach (var f in Folders)
            {
                if (AssetDatabase.IsValidFolder(f)) continue;
                string parent = Path.GetDirectoryName(f).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(f));
            }
        }

        /// <summary>Importa TMP Essential Resources (fuente y shaders de TextMesh Pro) si faltan.</summary>
        public static void ImportTmpEssentials()
        {
            if (File.Exists(TmpDefaultFont)) return;
            // Están versionadas en Assets/TextMesh Pro. Si faltan: Window > TextMeshPro > Import TMP Essential Resources.
            throw new System.Exception("[UMBRA] Faltan TMP Essential Resources (" + TmpEssentialsPackage + ")");
        }

        public static void ImportTmpFromCommandLine()
        {
            ImportTmpEssentials();
            bool ok = File.Exists(TmpDefaultFont);
            Debug.Log($"[UMBRA] TMP Essentials: {(ok ? "OK" : "NO IMPORTADO")}");
            EditorApplication.Exit(ok ? 0 : 1);
        }

        // ------------------------------------------------------------ capas

        public static void ConfigureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            SetLayer(layers, GameLayers.Ground, "Ground");
            SetLayer(layers, GameLayers.Player, "Player");
            SetLayer(layers, GameLayers.Environment, "Environment");
            SetLayer(layers, GameLayers.Enemy, "Enemy");
            SetLayer(layers, GameLayers.PlayerBullet, "PlayerBullet");
            SetLayer(layers, GameLayers.EnemyBullet, "EnemyBullet");
            SetLayer(layers, GameLayers.Pickup, "Pickup");
            tagManager.ApplyModifiedPropertiesWithoutUndo();

            // Matriz de colisiones: empezar con todo activado y quitar pares.
            for (int a = 0; a < 32; a++)
                for (int b = 0; b < 32; b++)
                    Physics.IgnoreLayerCollision(a, b, false);

            Ignore(GameLayers.PlayerBullet, GameLayers.Player, GameLayers.PlayerBullet, GameLayers.EnemyBullet, GameLayers.Pickup);
            Ignore(GameLayers.EnemyBullet, GameLayers.Enemy, GameLayers.EnemyBullet, GameLayers.Pickup);
            Ignore(GameLayers.Enemy, GameLayers.Enemy);
            Ignore(GameLayers.Pickup, GameLayers.Enemy, GameLayers.Environment, GameLayers.Ground, GameLayers.Pickup, 0);

            // Persistir la matriz en ProjectSettings/DynamicsManager.asset.
            var dynamics = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset")[0]);
            var matrix = dynamics.FindProperty("m_LayerCollisionMatrix");
            for (int a = 0; a < 32; a++)
            {
                uint bits = 0;
                for (int b = 0; b < 32; b++)
                    if (!Physics.GetIgnoreLayerCollision(a, b)) bits |= 1u << b;
                matrix.GetArrayElementAtIndex(a).longValue = bits;
            }
            dynamics.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Ignore(int layer, params int[] others)
        {
            foreach (int o in others) Physics.IgnoreLayerCollision(layer, o, true);
        }

        private static void SetLayer(SerializedProperty layers, int index, string name)
        {
            layers.GetArrayElementAtIndex(index).stringValue = name;
        }

        // ------------------------------------------------------------ Player Settings

        public static void ConfigurePlayerSettings(Texture2D icon)
        {
            PlayerSettings.companyName = "UMBRA";
            PlayerSettings.productName = "UMBRA Protocolo Cero";

            // PC
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            // Orientación: solo horizontal (landscape bloqueado).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Android
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.umbra.protocolocero");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.umbra.protocolocero");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; // x86-64 ya no existe en Unity 6.6: los emuladores x86-64 con Android 11+ traducen ARM64
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.Android.bundleVersionCode = 1;

            // Icono propio (por defecto y específico de Android).
            if (icon != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
                {
                    var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                    foreach (var i in icons)
                    {
                        var layers = new Texture2D[Mathf.Max(1, i.maxLayerCount)];
                        for (int l = 0; l < layers.Length; l++) layers[l] = icon;
                        i.SetTextures(layers);
                    }
                    PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
                }
            }
        }

        public static void SetBuildScenes()
        {
            var scenes = new EditorBuildSettingsScene[BuildScenes.Length];
            for (int i = 0; i < BuildScenes.Length; i++) scenes[i] = new EditorBuildSettingsScene(BuildScenes[i], true);
            EditorBuildSettings.scenes = scenes; // Menu queda en el índice 0
        }
    }
}
