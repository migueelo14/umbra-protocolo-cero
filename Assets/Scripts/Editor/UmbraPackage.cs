using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Umbra.EditorTools
{
    /// <summary>
    /// Exporta el prefab de botón como paquete (tarea 007): lo mismo que Assets › Export Package
    /// sobre la carpeta Assets/UmbraUI con «Include dependencies» marcado.
    /// </summary>
    public static class UmbraPackage
    {
        public const string Folder = "Assets/UmbraUI";
        public const string Output = "Builds/Paquete/007_DDI_UI_Shooter_Redondo_Orillan_Miguel.unitypackage";
        private const string FontLicense = "Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt";

        [MenuItem("UMBRA/Exportar paquete del botón (007)")]
        public static void Export()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            var roots = new[] { Folder, FontLicense };
            var all = AssetDatabase.GetDependencies(AssetDatabase.FindAssets("", new[] { Folder })
                    .Select(AssetDatabase.GUIDToAssetPath).Concat(roots).ToArray(), true)
                .Where(p => p.StartsWith("Assets/")).Distinct().OrderBy(p => p).ToArray();
            AssetDatabase.ExportPackage(roots, Output, ExportPackageOptions.Recurse | ExportPackageOptions.IncludeDependencies);
            File.WriteAllLines(Path.ChangeExtension(Output, ".contenido.txt"), all);
            Debug.Log($"[UMBRA] Paquete {Output} ({new FileInfo(Output).Length / 1024} KB):\n  " + string.Join("\n  ", all));
        }

        public static void ExportFromCommandLine()
        {
            try
            {
                Export();
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
