using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Umbra.EditorTools
{
    /// <summary>
    /// Paso 5 del vídeo de la 007, grabado por el propio editor (sin capturar la pantalla):
    /// abre BotonUmbra, le cambia el color y el color del texto guardando el prefab en cada
    /// frame, y renderiza el menú y la pausa, cuyos botones cambian a la vez. Al terminar deja
    /// el prefab como estaba. Frames en Builds/Video007/editor/ (1280 × 720, 30 fps).
    /// </summary>
    public static class UmbraVideo007
    {
        private const string Out = "Builds/Video007/editor";
        private const int W = 1280, H = 720, Fps = 30;
        private static int frame;

        public static void RecordFromCommandLine()
        {
            var root = PrefabUtility.LoadPrefabContents(UmbraScenes.ButtonPrefab);
            var img = root.GetComponent<Image>();
            var txt = root.GetComponentInChildren<TextMeshProUGUI>(true);
            Color red = img.color, white = txt.color;
            try
            {
                if (Directory.Exists(Out)) Directory.Delete(Out, true);
                Directory.CreateDirectory(Out);
                frame = 0;
                var blue = new Color(0.1f, 0.35f, 0.75f, red.a);
                var amber = new Color(1f, 0.75f, 0.2f);

                var menu = Open(UmbraSetup.BuildScenes[0], null,
                    "<b>Paso 5 · En Unity</b>: el prefab <b>BotonUmbra</b> (Assets/UmbraUI). Todos los botones del juego son instancias suyas.");
                Shoot(menu, 2.5f);
                Caption(menu, "Abro BotonUmbra y cambio <b>Image › Color</b>: de rojo #8C140F a azul. Guardo el prefab…");
                for (int i = 0; i <= 45; i++)
                {
                    img.color = Color.Lerp(red, blue, i / 45f);
                    Save(root);
                    Shoot(menu, 1f / Fps);
                }
                Caption(menu, "…y JUGAR cambia sin tocar la escena. Ahora el color del <b>texto</b>, que también usa la variante gris:");
                Shoot(menu, 2f);
                for (int i = 0; i <= 30; i++)
                {
                    txt.color = Color.Lerp(white, amber, i / 30f);
                    Save(root);
                    Shoot(menu, 1f / Fps);
                }
                Caption(menu, "Cambian <b>todos</b> los botones del menú a la vez.");
                Shoot(menu, 2.5f);

                var pause = Open(UmbraSetup.BuildScenes[1], "PanelPausa",
                    "Y también los de la <b>pausa</b> (otra escena): mismo prefab, mismo cambio.");
                Shoot(pause, 3f);
                Caption(pause, "Vuelvo a dejar el prefab como estaba (rojo y texto blanco).");
                img.color = red;
                txt.color = white;
                Save(root);
                Shoot(pause, 2.5f);
                Debug.Log($"[UMBRA] Vídeo 007, paso 5: {frame} frames en {Out}");
            }
            finally
            {
                img.color = red;
                txt.color = white;
                Save(root);
                PrefabUtility.UnloadPrefabContents(root);
            }
            EditorApplication.Exit(0);
        }

        private sealed class Shot
        {
            public Camera Cam;
            public TextMeshProUGUI Caption;
        }

        private static void Save(GameObject root) => PrefabUtility.SaveAsPrefabAsset(root, UmbraScenes.ButtonPrefab);

        /// <summary>Abre la escena sin guardarla y pasa sus Canvas a Screen Space - Camera para poder renderizarlos.</summary>
        private static Shot Open(string scenePath, string showPanel, string caption)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var cam = Camera.main;
            var roots = scene.GetRootGameObjects();
            if (showPanel != null)
            {
                var panel = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).First(t => t.name == showPanel);
                panel.gameObject.SetActive(true);
                var hud = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "HudJuego");
                if (hud != null) hud.gameObject.SetActive(false);
            }
            foreach (var canvas in roots.SelectMany(r => r.GetComponentsInChildren<Canvas>(true)).Where(c => c.isRootCanvas))
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = cam.nearClipPlane + 0.5f;
            }
            var main = roots.SelectMany(r => r.GetComponentsInChildren<Canvas>(true)).First(c => c.isRootCanvas);

            // Rótulo del vídeo (solo en este render; la escena no se guarda).
            var bar = new GameObject("RotuloVideo", typeof(RectTransform)) { layer = 5 };
            bar.transform.SetParent(main.transform, false);
            var brt = (RectTransform)bar.transform;
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.sizeDelta = new Vector2(0f, 150f);
            bar.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.82f);
            var t = new GameObject("Texto", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(bar.transform, false);
            var trt = t.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(60f, 10f);
            trt.offsetMax = new Vector2(-60f, -10f);
            t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UmbraAssets.FontAsset);
            t.fontSize = 40f;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.Center;
            t.text = caption;
            return new Shot { Cam = cam, Caption = t };
        }

        private static void Caption(Shot s, string text) => s.Caption.text = text;

        /// <summary>Renderiza la cámara de la escena (UI incluida) y repite el frame lo que dure.</summary>
        private static void Shoot(Shot s, float seconds)
        {
            Canvas.ForceUpdateCanvases();
            var rt = RenderTexture.GetTemporary(W, H, 24);
            var old = s.Cam.targetTexture;
            s.Cam.targetTexture = rt;
            s.Cam.aspect = (float)W / H;
            var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(s.Cam, request)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(s.Cam, request);
            else s.Cam.Render();
            s.Cam.targetTexture = old;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt);
            var png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Fps));
            for (int i = 0; i < n; i++) File.WriteAllBytes($"{Out}/f{frame++:D4}.png", png);
        }
    }
}
