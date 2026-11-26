using System;
using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UayBalam.NeonMarimba.Editor.Setup.ScenarioSetupUtils;
using Layout = UayBalam.NeonMarimba.Scenarios.Pakal.PakalLayout;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Tumba de Pakal, the crypt (PRD GM-30, GM-15, XR-06, AUD-03, TECH-10, 5.2, 5.7). Idempotent:
    /// - PakalConfig (the crypt's fog, key light, ambient and baked lights) is the Pakal definition's World;
    ///   ArtSource/pakal_layout.json from PakalLayout, for the Blender kit.
    /// - ReactiveMaterialTable: the crypt's rows, transcribed from the standalone's reactive groups (crypt.js's
    ///   extras.reactive: channel, idle and peak), added once (<see cref="NewRows"/>); large areas read safe channels (GM-15).
    /// - AUD-03: the crypt's bed (<see cref="PakalBedGenerator"/>, generated once) is Tumba de Pakal's ambience.
    /// - Scenario_Pakal: the ScenarioRoot, and the world under ScenarioRoot/World (<see cref="PakalWorldBuilder"/>: the
    ///   crypt, its motion, drift, Surge and screens). Its baked lights, probes and LightingSettings live in the scene; the
    ///   bake runs on demand (<see cref="PakalLighting"/>): the setup only warns when the lightmaps are stale. Then the
    ///   scene goes in Build Settings.
    /// </summary>
    public static class SetupPakal
    {
        public const string PakalScenePath = "Assets/Scenes/Scenario_Pakal.unity";
        public const string PakalConfigPath = ConfigFolder + "/PakalConfig.asset";
        public const string DefinitionPath = ConfigFolder + "/Scenarios/Pakal.asset";
        public const string WorldRoot = "World";

        const string ConfigFolder = "Assets/Config";
        const string CatalogPath = ConfigFolder + "/ScenarioCatalog.asset";
        const string TablePath = ConfigFolder + "/ReactiveMaterialTable.asset";

        static ReactiveMaterialTable.Entry Row(string name, int channel, float idle, float peak, string colour = "#FFFFFF",
            bool largeArea = false, float colourScale = 1f, int safeChannel = -2)
        {
            ColorUtility.TryParseHtmlString(colour, out Color gamma);
            Color linear = gamma.linear * colourScale;
            linear.a = 1f;
            return new ReactiveMaterialTable.Entry
            {
                Name = name, Channel = channel, Note = -1, LargeArea = largeArea,
                SafeChannel = largeArea ? (safeChannel == -2 ? channel : safeChannel) : -1,
                EmissionColor = linear, EmissionIdle = idle, EmissionPeak = peak, AlbedoIdle = Color.white, AlbedoPeak = Color.white,
            };
        }

        const int None = -1;
        const string Jade = Layout.Palette.Jade, Gold = Layout.Palette.Gold, Cinnabar = Layout.Palette.Cinnabar;

        /// <summary>
        /// The crypt's rows (crypt.js's materials): the lid's four zones on the low, lowmid and mid bands (its jade figures)
        /// and presence (its rose frame at 80 %), the glyph bands' and panels' zones in gold, the floor's inlay, the cinnabar,
        /// the niches (large areas: safe channels); the flows, lines, signs, lords, jade and embers (small areas). Rows that
        /// emit white carry their colours in their maps.
        /// </summary>
        public static readonly ReactiveMaterialTable.Entry[] NewRows =
        {
            Row("AR_PakalStone", None, 0f, 0f),
            Row("AR_PakalFloor", ChannelState.BandLow, 0.35f, 2.4f, Jade, largeArea: true),
            Row("AR_PakalDais", None, 0f, 0f),
            Row("AR_PakalBasalt", None, 0f, 0f),
            Row("AR_PakalFrieze", ChannelState.BandLowMid, 1f, 4.5f),
            Row("AR_PakalLid_Maw", ChannelState.BandLow, 0.4f, 2.5f, Jade, largeArea: true),
            Row("AR_PakalLid_Pakal", ChannelState.BandLowMid, 0.4f, 2.5f, Jade, largeArea: true),
            Row("AR_PakalLid_Tree", ChannelState.BandMid, 0.4f, 2.5f, Jade, largeArea: true),
            Row("AR_PakalLid_Frame", ChannelState.BandPresence, 0.4f, 2.5f, Layout.Palette.Rose, largeArea: true, colourScale: 0.8f),
            Row("AR_PakalBand_Presence", ChannelState.BandPresence, 0.45f, 4.5f, Gold, largeArea: true),
            Row("AR_PakalBand_Brilliance", ChannelState.BandBrilliance, 0.45f, 4.5f, Gold, largeArea: true),
            Row("AR_PakalBand_Click", ChannelState.BandClick, 0.45f, 4.5f, Gold, largeArea: true),
            Row("AR_PakalBand_Rms", ChannelState.Rms, 0.45f, 4.5f, Gold, largeArea: true),
            Row("AR_PakalPanels_LowMid", ChannelState.BandLowMid, 0.4f, 4f, Gold, largeArea: true),
            Row("AR_PakalPanels_Mid", ChannelState.BandMid, 0.4f, 4f, Gold, largeArea: true),
            Row("AR_PakalPanels_Presence", ChannelState.BandPresence, 0.4f, 4f, Gold, largeArea: true),
            Row("AR_PakalPanels_Brilliance", ChannelState.BandBrilliance, 0.4f, 4f, Gold, largeArea: true),
            Row("AR_PakalLongCount", ChannelState.Rms, 1.4f, 3.5f),
            Row("AR_PakalDaySigns", ChannelState.BandPresence, 0.7f, 4f),
            Row("AR_PakalSteady", None, 1.4f, 1.4f),
            Row("AR_PakalCinnabar", ChannelState.Rms, 0.12f, 0.7f, Cinnabar, largeArea: true),
            Row("AR_PakalTrays", ChannelState.BandLowMid, 0.35f, 2f, Jade),
            Row("AR_PakalStairDuct", ChannelState.Rms, 0.35f, 2.2f, Jade),
            Row("AR_PakalLinesMid", ChannelState.BandMid, 0.8f, 4.5f, Jade),
            Row("AR_PakalNeon", ChannelState.Onset, 1.2f, 5f, Cinnabar),
            Row("AR_PakalWhiteLeds", None, 2.2f, 2.2f, "#DFF7FF"),
            Row("AR_PakalLamps", None, 4f, 4f, "#FFCF8A"),
            Row("AR_PakalDisplays", ChannelState.BandPresence, 0.5f, 3f),
            Row("AR_PakalLord1", ChannelState.BandLow, 1f, 7f, Layout.LordColors[0]),
            Row("AR_PakalLord2", ChannelState.BandLowMid, 1f, 7f, Layout.LordColors[1]),
            Row("AR_PakalLord3", ChannelState.BandMid, 1f, 7f, Layout.LordColors[2]),
            Row("AR_PakalLord4", ChannelState.BandPresence, 1f, 7f, Layout.LordColors[3]),
            Row("AR_PakalLord5", ChannelState.BandBrilliance, 1f, 7f, Layout.LordColors[4]),
            Row("AR_PakalLord6", ChannelState.BandClick, 1f, 7f, Layout.LordColors[5]),
            Row("AR_PakalLord7", ChannelState.Rms, 1f, 7f, Layout.LordColors[6]),
            Row("AR_PakalLord8", ChannelState.Onset, 1f, 7f, Layout.LordColors[7]),
            Row("AR_PakalLord9", ChannelState.Harmony, 1f, 7f, Layout.LordColors[8]),
            Row("AR_PakalNiches", ChannelState.Rms, 0.6f, 2.4f, largeArea: true),
            Row("AR_PakalJadeOffering", ChannelState.BandPresence, 0.05f, 0.6f),
            Row("AR_PakalJadeDisplay", ChannelState.BandPresence, 0.4f, 1.4f),
            Row("AR_PakalEmbers", ChannelState.BandLow, 2f, 6f),
            Row("AR_PakalHead", None, 0f, 0f),
            Row("AR_PakalSky", None, 1.6f, 1.6f),
        };

        [MenuItem("Tools/NeonMarimba/Setup/Tumba de Pakal")]
        public static void Run()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            if (catalog == null || catalog.Get(ScenarioId.Pakal) == null)
            {
                throw new InvalidOperationException($"[Setup] Missing the Pakal definition in {CatalogPath}. Run SetupReactive first.");
            }

            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            if (table == null) throw new InvalidOperationException($"[Setup] Missing {TablePath}. Run SetupReactive first.");

            var config = SetupUtils.EnsureAsset<PakalConfig>(PakalConfigPath);
            SetupScenarios.SetWorld(catalog.Get(ScenarioId.Pakal), config);
            PakalLayoutExport.Write();
            AddNewRows(table);
            BuildBed();
            AssetDatabase.SaveAssets();

            BuildWorld();
            SetupScenarios.ApplyBuildScenes(AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath));
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Tumba de Pakal complete.");
        }

        static void AddNewRows(ReactiveMaterialTable table)
        {
            var rows = new List<ReactiveMaterialTable.Entry>(table.Entries);
            foreach (ReactiveMaterialTable.Entry row in NewRows)
            {
                if (!table.TryGet(row.Name, out _)) rows.Add(row);
            }

            if (rows.Count == table.Entries.Length) return;
            table.Entries = rows.ToArray();
            EditorUtility.SetDirty(table);
            Debug.Log($"[Setup] ReactiveMaterialTable: {rows.Count} rows.");
        }

        /// <summary>AUD-03: the crypt bed (generated once) is Tumba de Pakal's ambience.</summary>
        static void BuildBed()
        {
            PakalBedGenerator.GenerateIfMissing();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(PakalBedGenerator.Path);
            var definition = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(DefinitionPath);
            if (clip == null || definition == null) throw new InvalidOperationException($"[Setup] Missing {PakalBedGenerator.Path} or {DefinitionPath}.");
            SetupScenarios.SetAmbience(definition, clip);
        }

        static void BuildWorld()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(PakalScenePath);
            SceneManager.SetActiveScene(scene);
            // Opening a scene in Single mode unloads unreferenced assets: load the configs again before wiring them.
            var config = AssetDatabase.LoadAssetAtPath<PakalConfig>(PakalConfigPath);
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            var definition = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(DefinitionPath);

            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            ScenarioRoot scenarioRoot = SetupUtils.EnsureComponent<ScenarioRoot>(root);
            SetupUtils.Wire(scenarioRoot, "_definition", definition);
            WireArray(scenarioRoot, "_reactors", Array.Empty<Object>());

            GameObject world = SetupUtils.EnsureChild(root, WorldRoot);
            world.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            PakalWorldBuilder.Build(world, config, table);
            PakalLighting.ApplySettings(scene, config);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            if (PakalLighting.IsStale(scene))
            {
                Debug.LogWarning("[Setup] Scenario_Pakal's lightmaps are stale: run Tools/NeonMarimba/Setup/Bake Pakal Lighting " +
                                 "(or PakalLighting.BakeLightingBatch in batch mode, without -nographics).");
            }
        }
    }
}
