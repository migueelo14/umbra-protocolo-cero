using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Umbra.Tests
{
    /// <summary>
    /// Prefab de botón (tarea 007): todos los botones de las pantallas son instancias de
    /// BotonUmbra (o de su variante) y, si se cambia el prefab, cambian todos a la vez.
    /// </summary>
    public class PrefabBotonTests
    {
        private const string Boton = "Assets/UmbraUI/BotonUmbra.prefab";
        private const string Secundario = "Assets/UmbraUI/BotonUmbra_Secundario.prefab";
        private const string Tactil = "Assets/Prefabs/UI/BotonTactil.prefab";

        private static readonly string[] Scenes =
        {
            "Assets/Scenes/Menu.unity", "Assets/Scenes/Nivel1.unity", "Assets/Scenes/Nivel2.unity",
        };

        [Test]
        public void EveryButton_IsAnInstanceOfBotonUmbra()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Boton);
            Assert.IsNotNull(prefab, "Falta " + Boton);
            Assert.AreEqual(prefab, PrefabUtility.GetCorrespondingObjectFromSource(AssetDatabase.LoadAssetAtPath<GameObject>(Secundario)),
                "El secundario es una variante de BotonUmbra");
            int total = 0;
            foreach (var path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var buttons = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Button>(true)).ToArray();
                Assert.GreaterOrEqual(buttons.Length, 2, path);
                foreach (var b in buttons)
                {
                    var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(b.gameObject);
                    Assert.AreEqual(prefab, source, $"{path}: {b.name} no es una instancia de BotonUmbra");
                    Assert.IsNotNull(b.GetComponent<BotonSonido>(), b.name);
                    Assert.AreEqual(b.GetComponentInChildren<TMPro.TMP_Text>(true).text, b.GetComponent<BotonUmbra>().Texto, b.name);
                    Assert.IsNotNull(b.GetComponent<FocusFrame>(), b.name);
                }
                total += buttons.Length;
            }
            Assert.GreaterOrEqual(total, 20, "Botones con el prefab en las tres escenas");
        }

        [Test]
        public void TouchButtons_AreInstancesOfBotonTactil()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Tactil);
            Assert.IsNotNull(prefab, "Falta " + Tactil);
            var scene = EditorSceneManager.OpenScene(Scenes[1], OpenSceneMode.Single);
            var touch = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TouchButton>(true)).ToArray();
            Assert.AreEqual(3, touch.Length);
            foreach (var t in touch)
                Assert.AreEqual(prefab, PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject), t.name);
        }

        [Test]
        public void ChangingThePrefab_ChangesEveryButton()
        {
            var scene = EditorSceneManager.OpenScene(Scenes[0], OpenSceneMode.Single);
            var buttons = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Button>(true)).ToArray();
            var play = buttons.First(b => b.name == "BotonJugar");

            var root = PrefabUtility.LoadPrefabContents(Boton);
            var img = root.GetComponent<Image>();
            var text = root.GetComponentInChildren<TextMeshProUGUI>(true);
            Color oldColor = img.color, oldText = text.color;
            try
            {
                img.color = Color.blue;
                text.color = Color.yellow;
                PrefabUtility.SaveAsPrefabAsset(root, Boton);

                Assert.AreEqual(Color.blue, play.GetComponent<Image>().color, "El botón principal toma el color nuevo");
                foreach (var b in buttons)
                    Assert.AreEqual(Color.yellow, b.GetComponentInChildren<TextMeshProUGUI>(true).color, $"{b.name}: el texto cambia con el prefab");
            }
            finally
            {
                img.color = oldColor;
                text.color = oldText;
                PrefabUtility.SaveAsPrefabAsset(root, Boton);
                PrefabUtility.UnloadPrefabContents(root);
            }
            Assert.AreEqual(oldColor, play.GetComponent<Image>().color);
        }
    }
}
