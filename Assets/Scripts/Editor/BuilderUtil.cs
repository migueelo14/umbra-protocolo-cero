using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Umbra.EditorTools
{
    /// <summary>Utilidades del generador de contenido: primitivas, prefabs y asignación de campos privados.</summary>
    public static class BuilderUtil
    {
        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, int layer = 0, bool collider = false, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Caja con collider (suelo, paredes, cajas). Marca estática para batching.</summary>
        public static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material mat, int layer)
        {
            var go = Prim(PrimitiveType.Cube, name, parent, center, size, mat, layer, collider: true);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        /// <summary>Pieza decorativa sin collider y sin sombras.</summary>
        public static GameObject Deco(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3? euler = null)
        {
            var go = Prim(type, name, parent, pos, scale, mat, 0, false, euler);
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        public static Transform Empty(string name, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        public static GameObject SavePrefab(GameObject go, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        public static GameObject LoadPrefab(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) throw new System.Exception($"[UMBRA] Falta el prefab {path}");
            return go;
        }

        public static T LoadPrefab<T>(string path) where T : Component
        {
            var c = LoadPrefab(path).GetComponent<T>();
            if (c == null) throw new System.Exception($"[UMBRA] Prefab sin {typeof(T).Name}: {path}");
            return c;
        }

        public static GameObject Instance(string prefabPath, Transform parent, Vector3 pos, string name = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab(prefabPath));
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            if (name != null) go.name = name;
            return go;
        }

        public static AudioClip Sfx(string name) => Clip($"Assets/Audio/SFX/{name}.wav");
        public static AudioClip Music(string name) => Clip($"Assets/Audio/Music/{name}.wav");

        private static AudioClip Clip(string path)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (c == null) throw new System.Exception($"[UMBRA] Falta el audio {path}");
            return c;
        }

        // ------------------------------------------------------------ campos serializados

        private static SerializedProperty Prop(SerializedObject so, string field)
        {
            var p = so.FindProperty(field);
            if (p == null) throw new System.Exception($"[UMBRA] Campo '{field}' no encontrado en {so.targetObject.GetType().Name}");
            return p;
        }

        private static void Edit(Object target, string field, System.Action<SerializedProperty> set)
        {
            var so = new SerializedObject(target);
            set(Prop(so, field));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Ref(Object t, string f, Object v) => Edit(t, f, p => p.objectReferenceValue = v);
        public static void Float(Object t, string f, float v) => Edit(t, f, p => p.floatValue = v);
        public static void Int(Object t, string f, int v) => Edit(t, f, p => p.intValue = v);
        public static void Bool(Object t, string f, bool v) => Edit(t, f, p => p.boolValue = v);
        public static void Str(Object t, string f, string v) => Edit(t, f, p => p.stringValue = v);
        public static void Enum(Object t, string f, int v) => Edit(t, f, p => p.enumValueIndex = v);
        public static void Vec2(Object t, string f, Vector2 v) => Edit(t, f, p => p.vector2Value = v);
        public static void Vec3(Object t, string f, Vector3 v) => Edit(t, f, p => p.vector3Value = v);
        public static void Col(Object t, string f, Color v) => Edit(t, f, p => p.colorValue = v);

        public static void Refs(Object t, string f, params Object[] values) => Edit(t, f, p =>
        {
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        });
    }
}
