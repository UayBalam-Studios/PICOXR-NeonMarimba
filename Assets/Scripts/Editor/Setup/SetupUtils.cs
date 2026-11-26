using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>Idempotent helpers shared by the setup scripts (TECH-06).</summary>
    public static class SetupUtils
    {
        /// <summary>The game's input actions (5.4, map "Play"), built by <see cref="SetupXrRig"/>.</summary>
        public const string InputActionsPath = "Assets/Input/NeonInput.inputactions";

        /// <summary>Creates an Assets/... folder (and its parents) if missing.</summary>
        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        /// <summary>Opens the scene at path (single mode), creating an empty one if it doesn't exist.</summary>
        public static Scene OpenOrCreateScene(string path)
        {
            if (File.Exists(path)) return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            EnsureFolder(Path.GetDirectoryName(path));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, path);
            return scene;
        }

        /// <summary>Returns the root GameObject with this name in the scene, creating it if missing.</summary>
        public static GameObject EnsureRootObject(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root;
            }

            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        /// <summary>Returns the direct child with this name, creating it if missing.</summary>
        public static GameObject EnsureChild(GameObject parent, string name)
        {
            Transform child = parent.transform.Find(name);
            if (child != null) return child.gameObject;

            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        public static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        /// <summary>Loads the asset at path, creating a ScriptableObject of type T there if missing.</summary>
        public static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            EnsureFolder(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Adds a user layer with this name to the first free slot (8–31). Returns its index, or -1 if full.</summary>
        public static int EnsureLayer(string name)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0) return existing;

            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(layer.stringValue)) continue;

                layer.stringValue = name;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }

            Debug.LogError($"[Setup] No free layer slot for '{name}'.");
            return -1;
        }

        /// <summary>Replaces Build Settings with these scenes, in order, all enabled.</summary>
        public static void SetBuildScenes(params string[] paths)
        {
            var scenes = new EditorBuildSettingsScene[paths.Length];
            for (int i = 0; i < paths.Length; i++) scenes[i] = new EditorBuildSettingsScene(paths[i], true);
            EditorBuildSettings.scenes = scenes;
        }

        /// <summary>Finds exactly one asset matching an AssetDatabase filter; logs an error and returns null otherwise.</summary>
        public static T FindSingleAsset<T>(string filter) where T : Object
        {
            string[] guids = AssetDatabase.FindAssets(filter);
            var matches = new List<T>();
            foreach (string guid in guids)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) matches.Add(asset);
            }

            if (matches.Count == 1) return matches[0];
            Debug.LogError($"[Setup] Expected 1 asset for '{filter}' ({typeof(T).Name}), found {matches.Count}.");
            return null;
        }

        /// <summary>The XR Origin in the scene (Bootstrap's rig, <see cref="SetupXrRig"/>); throws if there is none.</summary>
        public static XROrigin FindOrigin(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var origin = root.GetComponentInChildren<XROrigin>(true);
                if (origin != null) return origin;
            }

            throw new InvalidOperationException($"[Setup] {scene.name} has no XR Origin: run SetupXrRig first.");
        }

        /// <summary>The InputActionReference of Play/<paramref name="actionName"/> in NeonInput; throws if it's missing.</summary>
        public static InputActionReference ActionReference(string actionName)
        {
            InputActionReference reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.action.name == actionName);
            if (reference == null) throw new InvalidOperationException($"[Setup] No InputActionReference for '{actionName}' in {InputActionsPath}.");
            return reference;
        }

        public static void ClearChildren(GameObject root)
        {
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            }
        }

        /// <summary>Sets a serialized object-reference field; logs an error if the field doesn't exist.</summary>
        public static void Wire(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"[Setup] {target.GetType().Name} has no serialized field '{field}'.");
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Sets an enum field by its value (an enum with gaps, like ScenarioId, has no index for it).</summary>
        public static void WireEnum(Object target, string field, int value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"[Setup] {target.GetType().Name} has no serialized field '{field}'.");
                return;
            }

            property.intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Configures a renderer for the unlit NM shaders: no shadows, probes or motion vectors.</summary>
        public static void ConfigureUnlitRenderer(Renderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        /// <summary>Saves the mesh as an asset at path, overwriting an existing mesh asset in place.</summary>
        public static Mesh SaveMeshAsset(Mesh mesh, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, existing);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>Loads the material at path, creating it with the given shader if missing, and enforces the shader.</summary>
        public static Material EnsureMaterial(string path, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"[Setup] Shader '{shaderName}' not found.");
                return null;
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                EnsureFolder(Path.GetDirectoryName(path));
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
                EditorUtility.SetDirty(material);
            }

            return material;
        }
    }
}
