using UnityEditor;
using UnityEngine;

namespace Umbra.EditorTools
{
    /// <summary>
    /// Punto de entrada: regenera todo el contenido del juego desde código
    /// (configuración, audio, materiales, prefabs y escenas Menu/Nivel1/Nivel2).
    /// Menú UMBRA &gt; Reconstruir todo, o en batchmode con -executeMethod ...BuildFromCommandLine.
    /// </summary>
    public static class UmbraContentBuilder
    {
        [MenuItem("UMBRA/Reconstruir todo")]
        public static void BuildFromMenu()
        {
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(UmbraSetup.BuildScenes[1]);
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
            UmbraSetup.EnsureFolders();
            UmbraSetup.ImportTmpEssentials();
            UmbraSetup.ConfigureLayers();

            ProceduralSfx.EnsureAll("Assets/Audio/SFX");
            ProceduralMusic.EnsureAll("Assets/Audio/Music");

            var icon = UmbraAssets.EnsureIcon();
            UmbraSetup.ConfigurePlayerSettings(icon);
            UmbraAssets.EnsureUiSprites();
            UmbraAssets.EnsureFont();
            UmbraAssets.EnsureNumberFont();
            var mesh = UmbraAssets.EnsureOctahedron();
            var mats = new UmbraAssets.Mats();
            UmbraAssets.BuildVfx(mats);
            UmbraAssets.BuildPrefabs(mats, mesh);
            UmbraScenes.BuildUiPrefabs();
            AssetDatabase.SaveAssets();

            UmbraScenes.BuildMenu();
            UmbraScenes.BuildNivel1();
            UmbraScenes.BuildNivel2();
            UmbraSetup.SetBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[UMBRA] Contenido regenerado: Menu, Nivel1, Nivel2.");
        }
    }
}
