using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Umbra.EditorTools
{
    /// <summary>Builds de entrega: Windows x64 (Builds/Windows/UMBRA.exe) y APK Android (Builds/Android).</summary>
    public static class UmbraBuild
    {
        public const string OutputPath = "Builds/Windows/UMBRA.exe";
        /// <summary>Renombrar a 005_PMYDM_Apellido1_Apellido2_Nombre.apk antes de entregar.</summary>
        public const string ApkPath = "Builds/Android/UMBRA_ProtocoloCero.apk";

        [MenuItem("UMBRA/Build/Android APK")]
        public static void BuildAndroidMenu() => BuildAndroid();

        public static void BuildAndroidFromCommandLine()
        {
            bool ok = BuildAndroid();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool BuildAndroid()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log($"[UMBRA] Build Android {s.result}: {s.outputPath} · {s.totalSize / (1024f * 1024f):F1} MB · errores {s.totalErrors} · warnings {s.totalWarnings}");
            return s.result == BuildResult.Succeeded;
        }

        public const string DiagApkPath = "Builds/Android/diag/UMBRA_diag.apk";

        /// <summary>
        /// APK de diagnóstico para emuladores con poca GPU: solo GLES3, sin render multihilo y build Development.
        /// Restaura los ajustes del proyecto al terminar.
        /// </summary>
        public static void BuildAndroidDiagnosticFromCommandLine()
        {
            var target = UnityEditor.Build.NamedBuildTarget.Android;
            var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            bool auto = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
            bool mt = PlayerSettings.GetMobileMTRendering(target);
            bool ok = false;
            try
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
                PlayerSettings.SetMobileMTRendering(target, false);
                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                EditorUserBuildSettings.buildAppBundle = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = DiagApkPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.Development,
                });
                var s = report.summary;
                Debug.Log($"[UMBRA] Build Android DIAG {s.result}: {s.outputPath} · {s.totalSize / (1024f * 1024f):F1} MB · errores {s.totalErrors}");
                ok = s.result == BuildResult.Succeeded;
            }
            finally
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, auto);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, apis);
                PlayerSettings.SetMobileMTRendering(target, mt);
                AssetDatabase.SaveAssets();
            }
            EditorApplication.Exit(ok ? 0 : 1);
        }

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
                Debug.LogError("[UMBRA] No hay escenas en Build Settings. Ejecuta UMBRA > Reconstruir todo.");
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
