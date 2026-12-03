using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Umbra.Tests
{
    /// <summary>Comprobaciones de configuración de la rúbrica 005_PMYDM_Shooter (sin entrar en Play).</summary>
    public class RubricSetupTests
    {
        private static GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{name}.prefab");

        [Test]
        public void BuildScenes_AreMenuNivel1Nivel2_WithMenuFirst()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            CollectionAssert.AreEqual(new[] { "Assets/Scenes/Menu.unity", "Assets/Scenes/Nivel1.unity", "Assets/Scenes/Nivel2.unity" }, scenes);
        }

        [Test]
        public void RequiredFolders_Exist()
        {
            foreach (var f in new[] { "Scenes", "Scripts", "Prefabs", "Materials", "Audio", "Fonts", "Models", "Textures", "UI", "VFX" })
                Assert.IsTrue(AssetDatabase.IsValidFolder("Assets/" + f), "Falta Assets/" + f);
        }

        [Test]
        public void Player_HasRigidbody_WithFrozenRotationAndHeight()
        {
            var rb = Prefab("Player").GetComponent<Rigidbody>();
            Assert.IsNotNull(rb);
            Assert.IsTrue((rb.constraints & RigidbodyConstraints.FreezeRotation) == RigidbodyConstraints.FreezeRotation);
            Assert.IsTrue((rb.constraints & RigidbodyConstraints.FreezePositionY) != 0);
        }

        [Test]
        public void Boss_IsAtLeastTwiceThePlayerHeight()
        {
            float player = Prefab("Player").GetComponent<CapsuleCollider>().height;
            float boss = Prefab("Boss_NucleoMutado").GetComponent<CapsuleCollider>().height;
            Assert.GreaterOrEqual(boss / player, 2f);
            Assert.LessOrEqual(boss / player, 3f);
        }

        [Test]
        public void Pickups_AreTriggers()
        {
            Assert.IsTrue(Prefab("Pickup_Vida").GetComponent<Collider>().isTrigger);
            Assert.IsTrue(Prefab("Pickup_Municion").GetComponent<Collider>().isTrigger);
        }

        [Test]
        public void EnemyBullets_DoNotCollideWithEnemies()
        {
            Assert.IsTrue(Physics.GetIgnoreLayerCollision(GameLayers.EnemyBullet, GameLayers.Enemy));
            Assert.IsTrue(Physics.GetIgnoreLayerCollision(GameLayers.PlayerBullet, GameLayers.Player));
            Assert.IsFalse(Physics.GetIgnoreLayerCollision(GameLayers.PlayerBullet, GameLayers.Enemy));
            Assert.IsFalse(Physics.GetIgnoreLayerCollision(GameLayers.EnemyBullet, GameLayers.Player));
        }

        [Test]
        public void EveryAudioClipField_InPrefabs_IsAssigned()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    var so = new SerializedObject(mb);
                    var it = so.GetIterator();
                    while (it.NextVisible(true))
                    {
                        if (it.propertyType != SerializedPropertyType.ObjectReference || !it.type.Contains("AudioClip")) continue;
                        Assert.IsNotNull(it.objectReferenceValue, $"{go.name}/{mb.GetType().Name}.{it.name} sin sonido");
                    }
                }
            }
        }

        [Test]
        public void Android_IsLandscape_WithIconAndOwnName()
        {
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortraitUpsideDown);
            Assert.AreEqual("UMBRA Protocolo Cero", PlayerSettings.productName);
            Assert.AreEqual("com.umbra.protocolocero", PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android));
            var icons = PlayerSettings.GetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, IconKind.Any);
            Assert.IsTrue(icons.Length > 0 && icons[0] != null, "Sin icono propio");
        }
    }
}
