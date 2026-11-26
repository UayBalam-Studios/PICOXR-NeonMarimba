using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.XR.CoreUtils.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Batch-mode equivalent of Project Settings > XR Plug-in Management > Project Validation > Fix All
    /// for Android: applies every failing rule with an automatic fix, repeating until nothing changes, and
    /// logs each rule so the changes can be recorded in docs/PROGRESS.md.
    /// </summary>
    public static class ProjectValidationFixer
    {
        const int MaxPasses = 5;

        // PICO's keystore/key rules "fix" by opening a documentation URL; signing needs a human-made keystore.
        // The texture compression rule accepts ASTC or ETC2 but its fix picks ETC2; SetupProject sets ASTC (PRD 5.2).
        static readonly string[] k_SkippedRules =
        {
            "Project Keystore needs to be set up.",
            "Project Key needs to be set up.",
            "Using recommended 'Texture compression': ETC2 or ASTC.",
        };

        [MenuItem("Tools/NeonMarimba/Setup/Project Validation - Report")]
        public static void Report()
        {
            OpenBootstrapScene();
            Log("Failing", GetFailures());
        }

        [MenuItem("Tools/NeonMarimba/Setup/Project Validation - Fix All")]
        public static void Run()
        {
            OpenBootstrapScene();

            for (int pass = 1; pass <= MaxPasses; pass++)
            {
                List<BuildValidationRule> fixable = GetFailures().Where(r => r.FixIt != null && r.FixItAutomatic && !k_SkippedRules.Contains(r.Message)).ToList();
                if (fixable.Count == 0) break;

                Log($"Pass {pass} fixing", fixable);
                BuildValidator.FixIssues(fixable);
                MarkRendererDataDirty();
                AssetDatabase.SaveAssets();
            }

            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            Log("Remaining", GetFailures());
        }

        /// <summary>PICO's SSAO fix deactivates renderer features without SetDirty, so the change would not be saved.</summary>
        static void MarkRendererDataDirty()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets" }))
            {
                var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                if (rendererData == null) continue;

                EditorUtility.SetDirty(rendererData);
                foreach (ScriptableRendererFeature feature in rendererData.rendererFeatures)
                {
                    if (feature != null) EditorUtility.SetDirty(feature);
                }
            }
        }

        /// <summary>Scene-only rules validate the open scene, so validate the Bootstrap scene.</summary>
        static void OpenBootstrapScene()
        {
            if (System.IO.File.Exists(SetupProject.BootstrapScenePath))
            {
                EditorSceneManager.OpenScene(SetupProject.BootstrapScenePath, OpenSceneMode.Single);
            }
        }

        /// <summary>Same selection as the Project Validation window (BuildValidator.GetCurrentValidationIssues is internal).</summary>
        static List<BuildValidationRule> GetFailures()
        {
            PropertyInfo platformRules = typeof(BuildValidator).GetProperty("PlatformRules", BindingFlags.NonPublic | BindingFlags.Static);
            var rulesByGroup = platformRules?.GetValue(null) as Dictionary<BuildTargetGroup, List<BuildValidationRule>>;
            if (rulesByGroup == null || !rulesByGroup.TryGetValue(BuildTargetGroup.Android, out List<BuildValidationRule> rules))
            {
                Debug.LogError("[Validation] No Android project validation rules found.");
                return new List<BuildValidationRule>();
            }

            return rules.Where(r => r.IsRuleEnabled() && (r.CheckPredicate == null || !r.CheckPredicate())).ToList();
        }

        static void Log(string label, List<BuildValidationRule> rules)
        {
            Debug.Log($"[Validation] {label}: {rules.Count}");
            foreach (BuildValidationRule rule in rules)
            {
                string kind = rule.Error ? "error" : "warning";
                string fix = rule.FixIt == null ? "no fix" : rule.FixItAutomatic ? "auto fix" : "manual fix";
                Debug.Log($"[Validation]   [{rule.Category}] ({kind}, {fix}) {rule.Message}");
            }
        }
    }
}
