using System;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 16 — Tumba de Pakal: motion, Surge and polish (PRD GM-30, XR-06, AUD-03, TECH-10). Idempotent:
    /// - AUD-03: the crypt's own bed (<see cref="PakalBedGenerator"/>, generated once) becomes Tumba de Pakal's ambience,
    ///   replacing Phase 14's placeholder PH_Amb_Pakal.
    /// - The crypt's motion, drift, Surge and screens are part of the world <see cref="PakalWorldBuilder"/> builds (Phase 15's
    ///   BuildWorld): the mask's pivot, the scanner's, the slides, the motes and smoke, the lords' pump, the Ascension, the
    ///   scope. Run alone, this phase rebuilds the world when the scene doesn't have them yet.
    /// </summary>
    public static class SetupPhase16
    {
        public const string DefinitionPath = "Assets/Config/Scenarios/Pakal.asset";

        /// <summary>The Ascension's column: present once the world has Phase 16's pieces.</summary>
        const string MotionMarker = SetupPhase15.WorldRoot + "/Stair/PakalMotion_Ascent";

        [MenuItem("Tools/NeonMarimba/Setup/Phase 16 - Tumba de Pakal Motion")]
        public static void Run()
        {
            BuildBed();
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase14.PakalScenePath);
            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            if (root.transform.Find(MotionMarker) == null) SetupPhase15.BuildWorld();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 16 complete.");
        }

        /// <summary>AUD-03: the crypt bed (generated once) is Tumba de Pakal's ambience.</summary>
        static void BuildBed()
        {
            PakalBedGenerator.GenerateIfMissing();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(PakalBedGenerator.Path);
            var definition = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(DefinitionPath);
            if (clip == null || definition == null) throw new InvalidOperationException($"[Setup] Missing {PakalBedGenerator.Path} or {DefinitionPath}.");
            if (definition.AmbienceClip == clip) return;
            var serialized = new SerializedObject(definition);
            serialized.FindProperty(nameof(ScenarioDefinition.AmbienceClip)).objectReferenceValue = clip;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Setup] Tumba de Pakal's ambience is the crypt bed.");
        }
    }
}
