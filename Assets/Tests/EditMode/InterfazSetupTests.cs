using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Umbra.Tests
{
    /// <summary>Reglas de la guía de estilo (006) comprobadas sobre las escenas guardadas.</summary>
    public class InterfazSetupTests
    {
        private static readonly string[] Scenes =
        {
            "Assets/Scenes/Menu.unity", "Assets/Scenes/Nivel1.unity", "Assets/Scenes/Nivel2.unity",
        };

        [Test]
        public void AllTexts_AreAtLeast32px_AndCanvasMatchesHeight()
        {
            foreach (var path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
                    {
                        if (t is TextMeshPro) continue; // carteles 3D del escenario, no son UI
                        Assert.GreaterOrEqual(t.fontSize, 32f, $"{path}: {t.name} ({t.text}) mide {t.fontSize} px");
                    }
                    foreach (var scaler in root.GetComponentsInChildren<CanvasScaler>(true))
                    {
                        Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
                        Assert.AreEqual(new Vector2(1920f, 1080f), scaler.referenceResolution);
                        Assert.AreEqual(1f, scaler.matchWidthOrHeight, "Match = alto");
                    }
                }
            }
        }

        [Test]
        public void TouchButtons_Size_Spacing_AndSafeZone()
        {
            var scene = EditorSceneManager.OpenScene(Scenes[1], OpenSceneMode.Single);
            var touch = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<RectTransform>(true)).First(r => r.name == "TouchControls");
            var rects = touch.GetComponentsInChildren<RectTransform>(true)
                .Where(r => r.GetComponent<TouchButton>() != null || r.GetComponent<TouchJoystick>() != null).ToArray();
            Assert.AreEqual(4, rects.Length, "Joystick + DISPARAR + SALTAR + RECARGAR");

            const float W = 1920f, H = 1080f;
            Rect ToScreen(RectTransform r)
            {
                Vector2 anchor = new Vector2(r.anchorMin.x * W, r.anchorMin.y * H) + r.anchoredPosition;
                Vector2 min = anchor - Vector2.Scale(r.pivot, r.sizeDelta);
                return new Rect(min, r.sizeDelta);
            }
            var boxes = rects.Select(ToScreen).ToArray();
            foreach (var (b, r) in boxes.Zip(rects, (b, r) => (b, r)))
            {
                Assert.GreaterOrEqual(b.width, 120f, r.name);
                Assert.GreaterOrEqual(b.height, 120f, r.name);
                Assert.GreaterOrEqual(b.xMin, 100f - 0.01f, r.name + ": zona segura izquierda");
                Assert.LessOrEqual(b.xMax, W - 100f + 0.01f, r.name + ": zona segura derecha");
                Assert.GreaterOrEqual(b.yMin, 40f - 0.01f, r.name + ": 40 px del borde");
            }
            for (int i = 0; i < boxes.Length; i++)
            for (int j = i + 1; j < boxes.Length; j++)
            {
                var a = boxes[i];
                var b = boxes[j];
                float gapX = Mathf.Max(b.xMin - a.xMax, a.xMin - b.xMax);
                float gapY = Mathf.Max(b.yMin - a.yMax, a.yMin - b.yMax);
                Assert.GreaterOrEqual(Mathf.Max(gapX, gapY), 24f - 0.01f, $"{rects[i].name} y {rects[j].name}: 24 px de separación");
            }
        }
    }
}
