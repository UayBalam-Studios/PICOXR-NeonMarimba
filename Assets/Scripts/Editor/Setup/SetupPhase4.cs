using System;
using System.Linq;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static UayBalam.NeonMarimba.Editor.Setup.ScenarioSetupUtils;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 4: scenario switching, ambience and reverb. Assigns the generated placeholder ambience beds; adds
    /// ScenarioService, ScenarioQuickSwitch, AmbiencePlayer and the reverb zone to Bootstrap (SetupPhase6 adds the title
    /// card). Objects update in place by name. Idempotent. (Phase 4 also built v1's Bioluminescent Abyss and Crystal
    /// Cavern, removed from the project with the other v1 worlds.)
    /// </summary>
    public static class SetupPhase4
    {
        const string ConfigFolder = "Assets/Config";
        const string UIConfigPath = ConfigFolder + "/UIConfig.asset";
        const string AudioConfigPath = ConfigFolder + "/AudioConfig.asset";
        const string ComfortConfigPath = ConfigFolder + "/ComfortConfig.asset";
        const string FeedbackConfigPath = ConfigFolder + "/FeedbackConfig.asset";
        const string CatalogPath = ConfigFolder + "/ScenarioCatalog.asset";
        const string InputActionsPath = "Assets/Input/NeonInput.inputactions";

        [MenuItem("Tools/NeonMarimba/Setup/Phase 4 - Switching & Ambience")]
        public static void Run()
        {
            SetupUtils.EnsureAsset<UIConfig>(UIConfigPath);
            var audio = AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath);
            if (audio != null) EditorUtility.SetDirty(audio); // new ambience and reverb fields

            AssignAmbience();
            AssetDatabase.SaveAssets();
            BuildBootstrapScene();

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 4 complete.");
        }

        static ScenarioDefinition Definition(ScenarioId id) =>
            AssetDatabase.LoadAssetAtPath<ScenarioDefinition>($"{ConfigFolder}/Scenarios/{id}.asset");

        /// <summary>Every definition gets its PH_Amb clip when it has one (the worlds' own beds replace them later:
        /// Selva's night bed in Phase 10, the crypt's in Phase 16).</summary>
        static void AssignAmbience()
        {
            foreach (ScenarioId id in Enum.GetValues(typeof(ScenarioId)))
            {
                ScenarioDefinition definition = Definition(id);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AmbienceGenerator.ClipPath(id));
                if (definition == null || clip == null || definition.AmbienceClip != null) continue;

                var serialized = new SerializedObject(definition);
                serialized.FindProperty(nameof(ScenarioDefinition.AmbienceClip)).objectReferenceValue = clip;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ---------------------------------------------------------------- Bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);

            var audio = AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath);
            var comfort = AssetDatabase.LoadAssetAtPath<ComfortConfig>(ComfortConfigPath);
            var feedback = AssetDatabase.LoadAssetAtPath<FeedbackConfig>(FeedbackConfigPath);
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);

            XROrigin origin = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XROrigin>(true)).First(o => o != null);
            Camera camera = origin.Camera;
            ScreenFade fade = camera.GetComponentInChildren<ScreenFade>(true);

            // Reverb zone on the XR Origin, large enough that the listener is always inside (AUD-02).
            GameObject reverbGo = SetupUtils.EnsureChild(origin.gameObject, "Reverb");
            reverbGo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            AudioReverbZone zone = SetupUtils.EnsureComponent<AudioReverbZone>(reverbGo);
            zone.minDistance = audio.ReverbZoneMinDistance;
            zone.maxDistance = audio.ReverbZoneMaxDistance;
            zone.reverbPreset = AudioReverbPreset.Off;
            ReverbController reverb = SetupUtils.EnsureComponent<ReverbController>(reverbGo);
            SetupUtils.Wire(reverb, "_zone", zone);

            // Ambience: Bootstrap/Audio/Ambience (its two sources are created at boot).
            GameObject audioRoot = SetupUtils.EnsureRootObject(scene, "Audio");
            GameObject ambienceGo = SetupUtils.EnsureChild(audioRoot, "Ambience");
            AmbiencePlayer ambience = SetupUtils.EnsureComponent<AmbiencePlayer>(ambienceGo);
            SetupUtils.Wire(ambience, "_config", audio);

            // Scenario service and quick switch. Its title card (UI-09) is built and wired by SetupPhase6.
            GameObject scenarios = SetupUtils.EnsureRootObject(scene, "Scenarios");
            ScenarioService service = SetupUtils.EnsureComponent<ScenarioService>(scenarios);
            SetupUtils.Wire(service, "_catalog", catalog);
            SetupUtils.Wire(service, "_comfort", comfort);
            SetupUtils.Wire(service, "_fade", fade);
            SetupUtils.Wire(service, "_ambience", ambience);
            SetupUtils.Wire(service, "_reverb", reverb);

            ScenarioQuickSwitch quickSwitch = SetupUtils.EnsureComponent<ScenarioQuickSwitch>(scenarios);
            SetupUtils.Wire(quickSwitch, "_comfort", comfort);
            SetupUtils.Wire(quickSwitch, "_feedback", feedback);
            SetupUtils.Wire(quickSwitch, "_previous", ActionReference("ScenarioPrev"));
            SetupUtils.Wire(quickSwitch, "_next", ActionReference("ScenarioNext"));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static InputActionReference ActionReference(string actionName)
        {
            InputActionReference reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.action.name == actionName);
            if (reference == null) throw new InvalidOperationException($"[Setup] No InputActionReference for '{actionName}'.");
            return reference;
        }
    }
}
