using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Umbra
{
    /// <summary>
    /// Opciones de arranque para pruebas automáticas de la build (no afectan a la partida normal):
    ///   -umbraScene Nivel2   → empieza directamente en esa escena.
    ///   -umbraBoss           → en Nivel2, coloca al Player en la entrada de la arena del Boss.
    /// </summary>
    public static class DevLaunchOptions
    {
        private static bool sceneHandled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-umbraScene");
            if (!sceneHandled && i >= 0 && i + 1 < args.Length)
            {
                sceneHandled = true;
                SceneManager.LoadScene(args[i + 1]);
            }
            if (Array.IndexOf(args, "-umbraBoss") >= 0) SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != GameController.Level2Scene) return;
            var trigger = UnityEngine.Object.FindAnyObjectByType<BossArenaTrigger>();
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerHealth>();
            if (trigger == null || player == null) return;
            Vector3 p = trigger.transform.position;
            player.transform.position = new Vector3(p.x, 0f, p.z);
            player.GetComponent<Rigidbody>().position = player.transform.position;
        }
    }
}
