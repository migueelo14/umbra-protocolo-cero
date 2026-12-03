using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Umbra.EditorTools
{
    /// <summary>Build de Windows x64 en Builds/Windows/UMBRA.exe (fuera de Assets).</summary>
    public static class UmbraBuild
    {
        public const string OutputPath = "Builds/Windows/UMBRA.exe";

        [MenuItem("UMBRA/Build/Windows x64")]
        public static void BuildWindowsMenu() => BuildWindows();

        public static void BuildFromCommandLine()
        {
            bool ok = BuildWindows();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool BuildWindows()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("[UMBRA] No hay escenas en Build Settings. Ejecuta UMBRA > Hito 1 > Reconstruir Run_Sector01.");
                return false;
            }

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            });

            var s = report.summary;
            Debug.Log($"[UMBRA] Build {s.result}: {s.outputPath} · {s.totalSize / (1024f * 1024f):F1} MB · errores {s.totalErrors} · warnings {s.totalWarnings}");
            return s.result == BuildResult.Succeeded;
        }
    }
}
