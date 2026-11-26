using System;
using System.Collections.Generic;
using System.Linq;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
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
    /// The worlds' switching, ambience and reverb: in Bootstrap the ScenarioService (booting the first shipping world),
    /// ScenarioQuickSwitch, AmbiencePlayer and the reverb zone (SetupInterface adds the title card); GameBootstrap gets the
    /// catalog, so world select and switching follow how many worlds ship, and ReactiveGlobals SelvaConfig as the default
    /// world look. Each world's setup gives its definition its config and ambience and puts its scene in Build Settings
    /// (<see cref="ApplyBuildScenes"/>). Objects update in place by name. Idempotent.
    /// </summary>
    public static class SetupScenarios
    {
        const string ConfigFolder = "Assets/Config";
        const string UIConfigPath = ConfigFolder + "/UIConfig.asset";
        const string AudioConfigPath = ConfigFolder + "/AudioConfig.asset";
        const string ComfortConfigPath = ConfigFolder + "/ComfortConfig.asset";
        const string FeedbackConfigPath = ConfigFolder + "/FeedbackConfig.asset";
        const string CatalogPath = ConfigFolder + "/ScenarioCatalog.asset";
        const string SelvaConfigPath = ConfigFolder + "/SelvaConfig.asset";

        [MenuItem("Tools/NeonMarimba/Setup/Scenarios")]
        public static void Run()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            if (catalog == null) throw new InvalidOperationException($"[Setup] Missing {CatalogPath}. Run SetupReactive first.");

            ScenarioDefinition[] shipping = catalog.Scenarios.Where(d => d != null && d.Shipping).ToArray();
            if (shipping.Length == 0) throw new InvalidOperationException("[Setup] No shipping scenario in the catalog.");

            SetupUtils.EnsureAsset<UIConfig>(UIConfigPath);
            SetupUtils.EnsureAsset<SelvaConfig>(SelvaConfigPath);
            AssetDatabase.SaveAssets();
            BuildBootstrapScene(shipping[0].Id);
            ApplyBuildScenes(catalog);

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Scenarios complete.");
        }

        /// <summary>Build Settings: Bootstrap, then each shipping world's scene that has been built, in catalog order.</summary>
        public static void ApplyBuildScenes(ScenarioCatalog catalog)
        {
            var scenes = new List<string> { SetupProject.BootstrapScenePath };
            scenes.AddRange(catalog.Scenarios.Where(d => d != null && d.Shipping).Select(d => $"Assets/Scenes/{d.SceneName}.unity")
                .Where(System.IO.File.Exists));
            SetupUtils.SetBuildScenes(scenes.ToArray());
        }

        /// <summary>A world definition's config (its fog and key light follow it, GM-18).</summary>
        public static void SetWorld(ScenarioDefinition definition, ScriptableObject world)
        {
            if (definition == null || definition.World == world) return;

            var serialized = new SerializedObject(definition);
            serialized.FindProperty(nameof(ScenarioDefinition.World)).objectReferenceValue = world;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A world definition's ambience bed (AUD-03).</summary>
        public static void SetAmbience(ScenarioDefinition definition, AudioClip clip)
        {
            if (definition == null || definition.AmbienceClip == clip) return;

            var serialized = new SerializedObject(definition);
            serialized.FindProperty(nameof(ScenarioDefinition.AmbienceClip)).objectReferenceValue = clip;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Bootstrap

        static void BuildBootstrapScene(ScenarioId boot)
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupProject.BootstrapScenePath);

            // Load assets only now: opening a scene in Single mode unloads unreferenced assets.
            var audio = AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath);
            var comfort = AssetDatabase.LoadAssetAtPath<ComfortConfig>(ComfortConfigPath);
            var feedback = AssetDatabase.LoadAssetAtPath<FeedbackConfig>(FeedbackConfigPath);
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            var selva = AssetDatabase.LoadAssetAtPath<SelvaConfig>(SelvaConfigPath);

            XROrigin origin = SetupUtils.FindOrigin(scene);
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

            // Scenario service and quick switch. Its title card (UI-09) is built and wired by SetupInterface.
            GameObject scenarios = SetupUtils.EnsureRootObject(scene, "Scenarios");
            ScenarioService service = SetupUtils.EnsureComponent<ScenarioService>(scenarios);
            SetupUtils.Wire(service, "_catalog", catalog);
            SetupUtils.Wire(service, "_comfort", comfort);
            SetupUtils.Wire(service, "_fade", fade);
            SetupUtils.Wire(service, "_ambience", ambience);
            SetupUtils.Wire(service, "_reverb", reverb);
            SetupUtils.WireEnum(service, "_bootScenario", (int)boot);

            ScenarioQuickSwitch quickSwitch = SetupUtils.EnsureComponent<ScenarioQuickSwitch>(scenarios);
            SetupUtils.Wire(quickSwitch, "_comfort", comfort);
            SetupUtils.Wire(quickSwitch, "_feedback", feedback);
            SetupUtils.Wire(quickSwitch, "_previous", ActionReference("ScenarioPrev"));
            SetupUtils.Wire(quickSwitch, "_next", ActionReference("ScenarioNext"));

            SetupUtils.Wire(SetupUtils.EnsureRootObject(scene, "GameServices").GetComponent<GameBootstrap>(), "_scenarios", catalog);
            ReactiveGlobals globals = SetupUtils.EnsureRootObject(scene, "Reactive").GetComponent<ReactiveGlobals>();
            SetupUtils.Wire(globals, "_startScenario", catalog.Get(boot));
            SetupUtils.Wire(globals, "_defaultWorld", selva);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static InputActionReference ActionReference(string actionName) => SetupUtils.ActionReference(actionName);
    }
}
