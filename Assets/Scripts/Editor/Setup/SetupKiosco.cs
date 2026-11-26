using System;
using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.MeshGen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UayBalam.NeonMarimba.Editor.Setup.ScenarioSetupUtils;
using Object = UnityEngine.Object;
using Layout = UayBalam.NeonMarimba.Scenarios.Kiosco.KioscoLayout;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Kiosco de Jovel, the plaza (PRD GM-35, GM-15, AUD-03, 5.2, 5.7). Idempotent:
    /// - KioscoConfig (the highland night's fog, key light, ambient, baked lights and light pools) is the Kiosco
    ///   definition's World; ArtSource/kiosco_layout.json from KioscoLayout, for the Blender kit.
    /// - ReactiveMaterialTable: the plaza's rows (<see cref="NewRows"/>, transcribed from the standalone's reactive
    ///   materials; large areas read safe channels, GM-15), added once.
    /// - AUD-03: the plaza's bed (<see cref="KioscoBedGenerator"/>, generated once) is Kiosco de Jovel's ambience.
    /// - Scenario_Kiosco: the ScenarioRoot, and the world under ScenarioRoot/World from the Kiosco kit
    ///   (<see cref="KioscoWorldBuilder"/>: the plaza, its motion, drift, Idle mist and the castillo's Surge). Its baked
    ///   lights, probes and LightingSettings live in the scene; the bake runs on demand (<see cref="KioscoLighting"/>): the
    ///   setup only warns when the lightmaps are stale. Then the scene goes in Build Settings.
    /// </summary>
    public static class SetupKiosco
    {
        public const string KioscoScenePath = "Assets/Scenes/Scenario_Kiosco.unity";
        public const string KioscoConfigPath = ConfigFolder + "/KioscoConfig.asset";
        /// <summary>The world's root under ScenarioRoot.</summary>
        public const string WorldRoot = "World";

        const string ConfigFolder = "Assets/Config";
        const string CatalogPath = ConfigFolder + "/ScenarioCatalog.asset";
        const string TablePath = ConfigFolder + "/ReactiveMaterialTable.asset";
        [MenuItem("Tools/NeonMarimba/Setup/Kiosco de Jovel")]
        public static void Run()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            if (catalog == null || catalog.Get(ScenarioId.Kiosco) == null)
            {
                throw new InvalidOperationException($"[Setup] Missing the Kiosco definition in {CatalogPath}. Run SetupReactive first.");
            }

            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            if (table == null) throw new InvalidOperationException($"[Setup] Missing {TablePath}. Run SetupReactive first.");

            var config = SetupUtils.EnsureAsset<KioscoConfig>(KioscoConfigPath);
            SetupScenarios.SetWorld(catalog.Get(ScenarioId.Kiosco), config);
            KioscoLayoutExport.Write();
            AddNewRows(table);
            BuildBed();
            AssetDatabase.SaveAssets();

            BuildWorld();
            SetupScenarios.ApplyBuildScenes(AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath));
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Kiosco de Jovel complete.");
        }

        /// <summary>AUD-03: the plaza's bed (generated once) is Kiosco de Jovel's ambience.</summary>
        static void BuildBed()
        {
            KioscoBedGenerator.GenerateIfMissing();
            ScenarioDefinition definition = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath).Get(ScenarioId.Kiosco);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(KioscoBedGenerator.Path);
            if (clip == null) throw new InvalidOperationException($"[Setup] Missing {KioscoBedGenerator.Path}.");
            SetupScenarios.SetAmbience(definition, clip);
        }

        // ---------------------------------------------------------------- the plaza's rows and world

        static ReactiveMaterialTable.Entry Row(string name, int channel, float idle, float peak, string colour = "#FFFFFF",
            bool largeArea = false)
        {
            ColorUtility.TryParseHtmlString(colour, out Color gamma);
            Color linear = gamma.linear;
            linear.a = 1f;
            return new ReactiveMaterialTable.Entry
            {
                Name = name, Channel = channel, Note = -1, LargeArea = largeArea, SafeChannel = largeArea ? channel : -1,
                EmissionColor = linear, EmissionIdle = idle, EmissionPeak = peak, AlbedoIdle = Color.white, AlbedoPeak = Color.white,
            };
        }

        const int None = -1;
        const string Warm = "#FFE2B0";
        const string Floodlight = "#FFBE5C";   // the cathedral's golden floods, so the ochre still reads under them

        /// <summary>
        /// The plaza's rows (GM-35), transcribed from the standalone's reactive materials (plaza.js's extras.reactive: channel,
        /// idle and peak): the roof's four zones and the cathedral's (large areas: safe channels), the curbs' neon (a large
        /// area), the lines, lamps, windows, brocade and paper (small areas). Rows that emit white carry their colours in their
        /// maps; the garland's flowers and the lampposts' collars light per vertex (their channel and its colour).
        /// </summary>
        public static readonly ReactiveMaterialTable.Entry[] NewRows =
        {
            Row("AR_KioscoTiles", None, 0f, 0f),
            Row("AR_KioscoIron", None, 0f, 0f),
            // The iron lit by its fixtures (the LED strip under the handrail, the columns' uplights, the
            // cove under the beam), the valance from behind the eave, the stencilled friezes under their lamps; warm light,
            // its levels on the paint's own lit colour (the maps), so the iron reads lit, not outlined.
            Row("AR_KioscoRailingGlow", ChannelState.BandLowMid, 0.5f, 2f, Warm),
            Row("AR_KioscoArches", ChannelState.BandMid, 0.5f, 1.8f, Warm),
            Row("AR_KioscoValance", ChannelState.BandBrilliance, 0.5f, 1.6f, Warm),
            Row("AR_KioscoFascia", ChannelState.BandLowMid, 0.25f, 0.9f),
            Row("AR_KioscoEaveFrieze", ChannelState.BandMid, 0.25f, 0.9f),
            Row("AR_KioscoPresence", ChannelState.BandPresence, 0.7f, 3f),
            Row("AR_KioscoColumnLeds", ChannelState.Rms, 0.6f, 2f, Warm),
            Row("AR_KioscoRibs", ChannelState.BandMid, 0.4f, 1.6f, Layout.Palette.Ambar),
            // The castillo's chase a fuse's faint glow at rest; the curbs' neon a warm LED strip
            // set in the paving (still a large area on its safe channel); the stalls' neon a warm LED strip under the awning.
            Row("AR_KioscoChase", ChannelState.Onset, 0.1f, 1.6f, Layout.Palette.Ambar),
            Row("AR_KioscoCurbNeon", ChannelState.BandLow, 0.3f, 1.4f, Warm, largeArea: true),
            Row("AR_KioscoDomeRibs", ChannelState.BandLow, 0.6f, 3f, Layout.Palette.Cempasuchil),
            Row("AR_KioscoStallNeon", ChannelState.BandLowMid, 0.6f, 2f, Warm),
            Row("AR_KioscoLanterns", ChannelState.Rms, 2.4f, 3.6f, Layout.Palette.Sodium),
            Row("AR_KioscoWindows", ChannelState.Rms, 1.4f, 2.2f, "#FFB45A"),
            Row("AR_KioscoSteadyLamps", None, 3.2f, 3.2f, "#FFF0D6"),
            Row("AR_KioscoCollars", None, 0.6f, 5f),
            // The roof's zones are a concealed cove's warm wash up the boards (still leaning
            // toward the notes' colours), softly on at rest; golden, so the cedar stays honey.
            Row("AR_KioscoRoof_Low", ChannelState.BandLow, 0.22f, 0.75f, Floodlight, largeArea: true),
            Row("AR_KioscoRoof_LowMid", ChannelState.BandLowMid, 0.22f, 0.75f, Floodlight, largeArea: true),
            Row("AR_KioscoRoof_Mid", ChannelState.BandMid, 0.22f, 0.75f, Floodlight, largeArea: true),
            Row("AR_KioscoRoof_Presence", ChannelState.BandPresence, 0.22f, 0.75f, Floodlight, largeArea: true),
            Row("AR_KioscoRoofSteel", None, 0f, 0f),
            Row("AR_KioscoDome", ChannelState.BandLow, 1f, 4f, Layout.Palette.Dome, largeArea: true),
            Row("AR_KioscoTrim", None, 0f, 0f),
            Row("AR_KioscoPlaster", None, 0f, 0f),
            Row("AR_KioscoRed", None, 0f, 0f),
            Row("AR_KioscoFlowers", None, 0.28f, 4.5f),
            Row("AR_KioscoPaper", ChannelState.BandPresence, 0.25f, 1.3f),
            Row("AR_KioscoFlagstone", None, 0f, 0f),
            Row("AR_KioscoCobble", None, 0f, 0f),
            Row("AR_KioscoSoil", None, 0f, 0f),
            Row("AR_KioscoFoliage", None, 0f, 0f),
            Row("AR_KioscoBark", None, 0f, 0f),
            Row("AR_KioscoBarkAsh", None, 0f, 0f),
            Row("AR_KioscoBarkLaurel", None, 0f, 0f),
            // The trees lit from uplights in their planters (the kit writes each vertex's share).
            Row("AR_KioscoFoliageLit", None, 0.8f, 0.8f, Warm),
            Row("AR_KioscoBarkLit", None, 0.8f, 0.8f, Warm),
            Row("AR_KioscoPapel", ChannelState.BandPresence, 0.4f, 0.8f),
            // The façade floodlit storey by storey (warm washes, always on), its glass and
            // niches lit from within.
            Row("AR_KioscoCathedral_Low", ChannelState.BandLow, 0.42f, 1.4f, Floodlight, largeArea: true),
            Row("AR_KioscoCathedral_LowMid", ChannelState.BandLowMid, 0.42f, 1.4f, Floodlight, largeArea: true),
            Row("AR_KioscoCathedral_Mid", ChannelState.BandMid, 0.42f, 1.4f, Floodlight, largeArea: true),
            Row("AR_KioscoCathedral_Presence", ChannelState.BandPresence, 0.6f, 1.8f, "#FFC98A", largeArea: true),
            Row("AR_KioscoOchre", None, 0f, 0f),
            Row("AR_KioscoClayTiles", None, 0f, 0f),
            Row("AR_KioscoFacadeLights", None, 0.9f, 0.9f),
            Row("AR_KioscoSigns", ChannelState.Rms, 1.8f, 3.2f),
            Row("AR_KioscoHillLights", None, 0.9f, 0.9f),
            Row("AR_KioscoSky", None, 1.3f, 1.3f),
            Row("AR_KioscoLattice", None, 0f, 0f),
        };

        /// <summary>Adds the plaza's rows, and brings a row already there to its definition here, so the table follows the
        /// code.</summary>
        static void AddNewRows(ReactiveMaterialTable table)
        {
            var rows = new List<ReactiveMaterialTable.Entry>(table.Entries);
            bool changed = false;
            foreach (ReactiveMaterialTable.Entry row in NewRows)
            {
                int index = rows.FindIndex(r => r.Name == row.Name);
                if (index < 0)
                {
                    rows.Add(row);
                    changed = true;
                }
                else if (JsonUtility.ToJson(rows[index]) != JsonUtility.ToJson(row))
                {
                    rows[index] = row;
                    changed = true;
                }
            }

            if (!changed) return;
            table.Entries = rows.ToArray();
            EditorUtility.SetDirty(table);
            Debug.Log($"[Setup] ReactiveMaterialTable: {rows.Count} rows.");
        }

        /// <summary>Scenario_Kiosco's ScenarioRoot and its World from the Kiosco kit.</summary>
        internal static void BuildWorld()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(KioscoScenePath);
            SceneManager.SetActiveScene(scene);
            // Opening a scene in Single mode unloads unreferenced assets: load the configs again before wiring them.
            var config = AssetDatabase.LoadAssetAtPath<KioscoConfig>(KioscoConfigPath);
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);

            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            ScenarioRoot scenarioRoot = SetupUtils.EnsureComponent<ScenarioRoot>(root);
            SetupUtils.Wire(scenarioRoot, "_definition", catalog.Get(ScenarioId.Kiosco));
            WireArray(scenarioRoot, "_reactors", Array.Empty<Object>());

            GameObject world = SetupUtils.EnsureChild(root, WorldRoot);
            // The player stands 1.5 m toward the cathedral: the World moves, the rig stays.
            world.transform.SetLocalPositionAndRotation(-Layout.PlayerSpot, Quaternion.identity);
            KioscoWorldBuilder.Build(world, config, table);
            KioscoLighting.ApplySettings(scene, config);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            if (KioscoLighting.IsStale(scene))
            {
                Debug.LogWarning("[Setup] Scenario_Kiosco's lightmaps are stale: run Tools/NeonMarimba/Setup/Bake Kiosco Lighting " +
                                 "(or KioscoLighting.BakeLightingBatch in batch mode, without -nographics).");
            }
        }
    }
}
