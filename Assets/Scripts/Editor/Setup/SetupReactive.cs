using System;
using System.Linq;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// The reactive engine: ReactiveConfig, LooperConfig (loop scales), the ReactiveMaterialTable (seeded from the demo's
    /// groups while it is empty; the worlds' setups add their rows), the three ScenarioDefinitions and the ScenarioCatalog;
    /// and in Bootstrap ReactiveGlobals, DebugInputRouter and the ReactiveDebugPanel. Objects are updated in place by name,
    /// so reruns change nothing. Idempotent.
    /// </summary>
    public static class SetupReactive
    {
        const string ConfigFolder = "Assets/Config";
        const string ReactiveConfigPath = ConfigFolder + "/ReactiveConfig.asset";
        const string LooperConfigPath = ConfigFolder + "/LooperConfig.asset";
        const string DebugConfigPath = ConfigFolder + "/DebugConfig.asset";
        const string TablePath = ConfigFolder + "/ReactiveMaterialTable.asset";
        const string TableSeedPath = "ArtSource/reactive_groups.json";
        const string CatalogPath = ConfigFolder + "/ScenarioCatalog.asset";
        const string ScenariosFolder = ConfigFolder + "/Scenarios";

        [MenuItem("Tools/NeonMarimba/Setup/Reactive")]
        public static void Run()
        {
            SetupUtils.EnsureAsset<ReactiveConfig>(ReactiveConfigPath);
            SetupUtils.EnsureAsset<LooperConfig>(LooperConfigPath);
            SeedReactiveTable();

            BuildScenarioDefinitions();
            AssetDatabase.SaveAssets();
            BuildBootstrapScene();

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Reactive complete.");
        }

        [Serializable]
        sealed class TableSeed
        {
            public ReactiveMaterialTable.Entry[] Entries;
        }

        /// <summary>The table, seeded from the demo's 81 groups only while it is empty, so tuning in the asset stays.</summary>
        static void SeedReactiveTable()
        {
            var table = SetupUtils.EnsureAsset<ReactiveMaterialTable>(TablePath);
            if (table.Entries != null && table.Entries.Length > 0) return;

            var seed = JsonUtility.FromJson<TableSeed>(System.IO.File.ReadAllText(TableSeedPath));
            table.Entries = seed.Entries;
            EditorUtility.SetDirty(table);
        }

        // ---------------------------------------------------------------- scenario definitions (GM-19 – GM-24)

        static string DefinitionPath(ScenarioId id) => $"{ScenariosFolder}/{id}.asset";

        static void BuildScenarioDefinitions()
        {
            // Selva Lacandona, Tumba de Pakal and Kiosco de Jovel ship (GM-19).
            Define(ScenarioId.Selva, "Selva Lacandona", true, 0.5f, AudioReverbPreset.Forest,
                "#05070C", "#1A0B2E", "#070D13", "#39F5E0", "#0A0612", "#3A0F2E", "#0B1410", "#FF2E97");
            // The crypt (GM-30): jade lines in minor, cinnabar in major, over the vault's dark stone; a few stars up the stairway.
            Define(ScenarioId.Pakal, "Tumba de Pakal", true, 0.3f, AudioReverbPreset.Cave,
                "#030807", "#0C1A17", "#0A0C0B", "#1EF5A8", "#08050A", "#2A0E0A", "#100A08", "#FF3A1F");
            // The plaza (GM-35): turquesa lines in minor over the añil highland night, cempasúchil in major over the
            // town's warm glow; the open plaza echoes like a street (City).
            Define(ScenarioId.Kiosco, "Kiosco de Jovel", true, 0.45f, AudioReverbPreset.City,
                "#04050E", "#1A2150", "#0E0D12", "#2EC8FF", "#0A0610", "#3A1A2A", "#140C0A", "#FF9A1F");

            // The catalog lists the definitions in ScenarioId order (the ids have gaps: ScenarioCatalog looks them up by Id).
            var catalog = SetupUtils.EnsureAsset<ScenarioCatalog>(CatalogPath);
            ScenarioDefinition[] scenarios = Enum.GetValues(typeof(ScenarioId)).Cast<ScenarioId>().OrderBy(id => (int)id)
                .Select(id => AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(DefinitionPath(id))).ToArray();

            if (catalog.Scenarios == null || !catalog.Scenarios.SequenceEqual(scenarios))
            {
                catalog.Scenarios = scenarios;
                EditorUtility.SetDirty(catalog);
            }
        }

        static void Define(ScenarioId id, string displayName, bool shipping, float starDensity, AudioReverbPreset reverb,
            string minorTop, string minorHorizon, string minorGround, string minorLine,
            string majorTop, string majorHorizon, string majorGround, string majorLine)
        {
            var definition = SetupUtils.EnsureAsset<ScenarioDefinition>(DefinitionPath(id));
            var serialized = new SerializedObject(definition);
            serialized.FindProperty(nameof(ScenarioDefinition.Id)).intValue = (int)id;
            serialized.FindProperty(nameof(ScenarioDefinition.DisplayName)).stringValue = displayName;
            serialized.FindProperty(nameof(ScenarioDefinition.SceneName)).stringValue = $"Scenario_{id}";
            serialized.FindProperty(nameof(ScenarioDefinition.Shipping)).boolValue = shipping;
            SetColor(serialized, nameof(ScenarioDefinition.MinorSkyTop), minorTop);
            SetColor(serialized, nameof(ScenarioDefinition.MinorSkyHorizon), minorHorizon);
            SetColor(serialized, nameof(ScenarioDefinition.MinorGround), minorGround);
            SetColor(serialized, nameof(ScenarioDefinition.MinorLine), minorLine);
            SetColor(serialized, nameof(ScenarioDefinition.MajorSkyTop), majorTop);
            SetColor(serialized, nameof(ScenarioDefinition.MajorSkyHorizon), majorHorizon);
            SetColor(serialized, nameof(ScenarioDefinition.MajorGround), majorGround);
            SetColor(serialized, nameof(ScenarioDefinition.MajorLine), majorLine);
            serialized.FindProperty(nameof(ScenarioDefinition.KeyInfluence)).floatValue = 0.35f;
            serialized.FindProperty(nameof(ScenarioDefinition.StarDensity)).floatValue = starDensity;
            serialized.FindProperty(nameof(ScenarioDefinition.ReverbPreset)).intValue = (int)reverb;
            serialized.FindProperty(nameof(ScenarioDefinition.AmbienceDb)).floatValue = -20f;
            serialized.FindProperty(nameof(ScenarioDefinition.Seed)).intValue = ScenarioDefinition.DefaultSeed(id);
            SerializedProperty swatch = serialized.FindProperty(nameof(ScenarioDefinition.TileSwatch));
            swatch.arraySize = 2;
            swatch.GetArrayElementAtIndex(0).colorValue = Hex(minorHorizon);
            swatch.GetArrayElementAtIndex(1).colorValue = Hex(majorLine);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetColor(SerializedObject serialized, string field, string hex) =>
            serialized.FindProperty(field).colorValue = Hex(hex);

        static Color Hex(string hex) => ScenarioSetupUtils.Hex(hex);

        // ---------------------------------------------------------------- Bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupProject.BootstrapScenePath);

            var reactive = AssetDatabase.LoadAssetAtPath<ReactiveConfig>(ReactiveConfigPath);
            var looper = AssetDatabase.LoadAssetAtPath<LooperConfig>(LooperConfigPath);
            var debug = AssetDatabase.LoadAssetAtPath<DebugConfig>(DebugConfigPath);
            var selva = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(DefinitionPath(ScenarioId.Selva));

            GameObject services = SetupUtils.EnsureRootObject(scene, "GameServices");
            GameBootstrap bootstrap = services.GetComponent<GameBootstrap>();
            SetupUtils.Wire(bootstrap, "_reactive", reactive);
            SetupUtils.Wire(bootstrap, "_looper", looper);

            // Reactive root: ReactiveGlobals (SetupScenarios sets the boot world) and the dev Surge shortcut.
            GameObject reactiveRoot = SetupUtils.EnsureRootObject(scene, "Reactive");
            ReactiveGlobals globals = SetupUtils.EnsureComponent<ReactiveGlobals>(reactiveRoot);
            SetupUtils.Wire(globals, "_config", reactive);
            SetupUtils.Wire(globals, "_looper", looper);
            SetupUtils.Wire(globals, "_startScenario", selva);

            DebugInputRouter debugInput = SetupUtils.EnsureComponent<DebugInputRouter>(reactiveRoot);
            SetupUtils.Wire(debugInput, "_config", debug);
            SetupUtils.Wire(debugInput, "_gripLeft", ActionReference("GripLeft"));
            SetupUtils.Wire(debugInput, "_gripRight", ActionReference("GripRight"));
            SetupUtils.Wire(debugInput, "_triggerLeft", ActionReference("TriggerLeft"));
            SetupUtils.Wire(debugInput, "_triggerRight", ActionReference("TriggerRight"));

            // Debug panel: under Camera Offset, DebugPanelDistance ahead and DebugPanelAzimuth to the side.
            XROrigin origin = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XROrigin>(true)).First(o => o != null);
            GameObject panel = SetupUtils.EnsureChild(origin.CameraFloorOffsetObject, "ReactiveDebugPanel");
            Vector3 direction = Quaternion.Euler(0f, debug.DebugPanelAzimuth, 0f) * Vector3.forward;
            panel.transform.SetLocalPositionAndRotation(direction * debug.DebugPanelDistance + Vector3.up * debug.DebugPanelHeight,
                Quaternion.LookRotation(direction));
            GameObject textGo = SetupUtils.EnsureChild(panel, "Text");
            TextMeshPro text = SetupUtils.EnsureComponent<TextMeshPro>(textGo);
            text.text = "Reactive debug";
            text.fontSize = 0.35f;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(0.9f, 1.1f);
            ReactiveDebugPanel debugPanel = SetupUtils.EnsureComponent<ReactiveDebugPanel>(panel);
            SetupUtils.Wire(debugPanel, "_config", debug);
            SetupUtils.Wire(debugPanel, "_text", text);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static InputActionReference ActionReference(string actionName) => SetupUtils.ActionReference(actionName);
    }
}
