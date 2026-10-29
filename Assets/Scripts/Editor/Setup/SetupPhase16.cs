using System;
using System.Linq;
using Unity.XR.CoreUtils;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Demo;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEditor;
using UnityEditor.SceneManagement;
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
    /// - GM-31 (the client's request after Phase 16): the demo song (<see cref="DemoSongBuilder"/>: La Cucaracha, traditional,
    ///   our arrangement), its DemoConfig, and Bootstrap's Demo root with the <see cref="DemoService"/> (the pause menu's
    ///   Play demo song row is SetupPhase8's).
    /// </summary>
    public static class SetupPhase16
    {
        public const string DefinitionPath = "Assets/Config/Scenarios/Pakal.asset";
        public const string DemoConfigPath = DemoSongBuilder.Folder + "/DemoConfig.asset";

        /// <summary>The Ascension's column: present once the world has Phase 16's pieces.</summary>
        const string MotionMarker = SetupPhase15.WorldRoot + "/Stair/PakalMotion_Ascent";

        [MenuItem("Tools/NeonMarimba/Setup/Phase 16 - Tumba de Pakal Motion")]
        public static void Run()
        {
            BuildBed();
            BuildDemo();
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase14.PakalScenePath);
            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            if (root.transform.Find(MotionMarker) == null) SetupPhase15.BuildWorld();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 16 complete.");
        }

        /// <summary>GM-31: the demo song, its config, and the DemoService on Bootstrap's Demo root.</summary>
        static void BuildDemo()
        {
            DemoSong song = DemoSongBuilder.Build();
            var config = SetupUtils.EnsureAsset<DemoConfig>(DemoConfigPath);
            if (config.Song != song)
            {
                config.Song = song;
                EditorUtility.SetDirty(config);
            }

            AssetDatabase.SaveAssets();
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);
            // Opening a scene in Single mode unloads unreferenced assets: load the config again before wiring it.
            config = AssetDatabase.LoadAssetAtPath<DemoConfig>(DemoConfigPath);
            XROrigin origin = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XROrigin>(true)).First(o => o != null);
            InstrumentView instrument = origin.GetComponentInChildren<InstrumentView>(true);
            VoicePool voices = SetupUtils.EnsureRootObject(scene, "Audio").GetComponent<VoicePool>();
            if (voices == null || instrument == null) throw new InvalidOperationException("[Setup] Run SetupPhase2 and SetupPhase9 first.");

            DemoService demo = SetupUtils.EnsureComponent<DemoService>(SetupUtils.EnsureRootObject(scene, "Demo"));
            SetupUtils.Wire(demo, "_config", config);
            SetupUtils.Wire(demo, "_voices", voices);
            SetupUtils.Wire(demo, "_instrument", instrument);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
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
