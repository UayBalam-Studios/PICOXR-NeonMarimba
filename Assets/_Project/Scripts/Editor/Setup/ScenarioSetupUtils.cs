using System;
using UayBalam.NeonMarimba.Scenarios.MeshGen;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>Shared helpers for the scenario setup scripts: generated meshes, NM materials and scene objects (TECH-06).</summary>
    public static class ScenarioSetupUtils
    {
        public const string PlaceholderFolder = "Assets/_Project/Art/Placeholder";
        public const string MeshFolder = PlaceholderFolder + "/Meshes";

        public const string NeonUnlit = "NeonMarimba/NM_NeonUnlit";
        public const string RippleSurface = "NeonMarimba/NM_RippleSurface";
        public const string NeonSky = "NeonMarimba/NM_NeonSky";
        public const string Glow = "NeonMarimba/NM_Glow";
        public const string Sun = "NeonMarimba/NM_Sun";
        public const string Nebula = "NeonMarimba/NM_Nebula";

        public static string MeshPath(string assetName) => $"{MeshFolder}/{assetName}.asset";

        public static string MaterialPath(string assetName) => $"{PlaceholderFolder}/{assetName}.mat";

        /// <summary>Saves the buffers as the mesh asset <paramref name="assetName"/>, overwriting in place.</summary>
        public static Mesh SaveMesh(MeshData data, string assetName)
        {
            Mesh mesh = data.ToMesh(assetName);
            Mesh saved = SetupUtils.SaveMeshAsset(mesh, MeshPath(assetName));
            if (saved != mesh) Object.DestroyImmediate(mesh);
            return saved;
        }

        public static Mesh LoadMesh(string assetName) => AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath(assetName));

        public static Material LoadMaterial(string assetName) => AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(assetName));

        public static Material EnsureMaterial(string assetName, string shader)
        {
            Material material = SetupUtils.EnsureMaterial(MaterialPath(assetName), shader);
            if (material == null) throw new InvalidOperationException($"[Setup] Shader '{shader}' is missing.");
            return material;
        }

        public static void SetFloat(Material material, string property, float value)
        {
            if (Mathf.Approximately(material.GetFloat(property), value)) return;

            material.SetFloat(property, value);
            EditorUtility.SetDirty(material);
        }

        public static void SetColor(Material material, string property, Color value)
        {
            if (material.GetColor(property) == value) return;

            material.SetColor(property, value);
            EditorUtility.SetDirty(material);
        }

        public static void SetKeyword(Material material, string toggleProperty, string keyword, bool on)
        {
            SetFloat(material, toggleProperty, on ? 1f : 0f);
            if (material.IsKeywordEnabled(keyword) == on) return;

            if (on) material.EnableKeyword(keyword);
            else material.DisableKeyword(keyword);
            EditorUtility.SetDirty(material);
        }

        public static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color color)) throw new ArgumentException($"Bad color {hex}");
            return color;
        }

        /// <summary>The named child with a MeshFilter and an unlit MeshRenderer, updated in place.</summary>
        public static GameObject MeshObject(GameObject parent, string name, Vector3 localPosition, Quaternion localRotation, Mesh mesh,
            Material material)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.transform.SetLocalPositionAndRotation(localPosition, localRotation);
            go.transform.localScale = Vector3.one;
            SetupUtils.EnsureComponent<MeshFilter>(go).sharedMesh = mesh;
            SetupUtils.ConfigureUnlitRenderer(SetupUtils.EnsureComponent<MeshRenderer>(go), material);
            return go;
        }

        public static GameObject StaticMeshObject(GameObject parent, string name, Vector3 localPosition, Quaternion localRotation, Mesh mesh,
            Material material)
        {
            GameObject go = MeshObject(parent, name, localPosition, localRotation, mesh, material);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        public static void WireArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloatProperty(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Deletes children of <paramref name="parent"/> whose names aren't expected (rebuilding a Generated root).</summary>
        public static void RemoveUnexpectedChildren(GameObject parent, System.Collections.Generic.ICollection<string> expected)
        {
            for (int i = parent.transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.transform.GetChild(i).gameObject;
                if (!expected.Contains(child.name)) Object.DestroyImmediate(child);
            }
        }
    }
}
