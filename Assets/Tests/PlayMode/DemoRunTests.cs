using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Umbra.Demo;

namespace Umbra.Tests
{
    /// <summary>
    /// Ensayo del guion del vídeo (sin grabar): el bot debe completar la partida y el guion
    /// debe caber en su tiempo. Son lentas, así que solo se ejecutan a propósito:
    ///   -testFilter "Umbra.Tests.DemoRunTests"
    /// </summary>
    [Explicit, Category("Demo")]
    public class DemoRunTests
    {
        [TearDown]
        public void TearDown()
        {
            if (DemoDirector.Instance != null) Object.Destroy(DemoDirector.Instance.gameObject);
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            MobileInput.Clear();
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Pmdm_ScriptCompletesWithinFourMinutes() => Run("pmdm", DemoDirector.PmdmFrames);

        [UnityTest, Timeout(1200000)]
        public IEnumerator Ddi_ScriptCompletesWithinTwoMinutes() => Run("ddi", DemoDirector.DdiFrames);

        private static IEnumerator Run(string mode, int frames)
        {
            SceneManager.LoadScene(GameController.MenuScene);
            yield return null;
            var director = DemoDirector.Launch(mode);
            float realStart = Time.realtimeSinceStartup;
            while (!director.Finished && Time.realtimeSinceStartup - realStart < 1500f) yield return null;
            Debug.Log($"[UMBRA demo {mode}]\n{director.Log}");
            Assert.IsTrue(director.Finished, "El guion no terminó");
            Assert.AreEqual(frames, director.FinalFrames, "Duración del guion");
            StringAssert.DoesNotContain("aviso", director.Log, director.Log);
        }
    }
}
