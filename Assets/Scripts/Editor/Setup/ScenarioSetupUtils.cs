using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>Shared helpers for the world setup scripts: NM material properties and serialized wiring (TECH-06).</summary>
    public static class ScenarioSetupUtils
    {
        public const string Glow = "NeonMarimba/NM_Glow";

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

        /// <summary>Deletes children of <paramref name="parent"/> whose names aren't expected (rebuilding a group in place).</summary>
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
