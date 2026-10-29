using System;
using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Reactive;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Layout = UayBalam.NeonMarimba.Scenarios.Pakal.PakalLayout;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 15 — Tumba de Pakal: the crypt (PRD GM-30, GM-15, TECH-10, 5.2, 5.7). Idempotent:
    /// - ReactiveMaterialTable: the crypt's rows, transcribed from the standalone's reactive groups (crypt.js's
    ///   extras.reactive: channel, idle and peak), added once (<see cref="NewRows"/>); large areas read safe channels (GM-15).
    /// - Scenario_Pakal: the world under ScenarioRoot/World (<see cref="PakalWorldBuilder"/>), replacing Phase 14's gray box
    ///   (ScenarioRoot/Generated goes; Phase 14 no longer builds it once the World exists). Its baked lights, probes and
    ///   LightingSettings live in the scene; the bake runs on demand (<see cref="PakalLighting"/>): the setup only warns
    ///   when the lightmaps are stale.
    /// </summary>
    public static class SetupPhase15
    {
        public const string WorldRoot = "World";
        const string TablePath = "Assets/Config/ReactiveMaterialTable.asset";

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

        [MenuItem("Tools/NeonMarimba/Setup/Phase 15 - Tumba de Pakal Crypt")]
        public static void Run()
        {
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            if (table == null) throw new InvalidOperationException($"[Setup] Missing {TablePath}. Run Phase 7 first.");
            var config = AssetDatabase.LoadAssetAtPath<PakalConfig>(SetupPhase14.PakalConfigPath);
            if (config == null) throw new InvalidOperationException($"[Setup] Missing {SetupPhase14.PakalConfigPath}. Run Phase 14 first.");
            EditorUtility.SetDirty(config); // new fields serialize with their defaults
            AddNewRows(table);
            AssetDatabase.SaveAssets();
            BuildWorld();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 15 complete.");
        }

        /// <summary>True when Scenario_Pakal's World exists (Phase 14 then leaves its gray box out).</summary>
        public static bool HasWorld(GameObject scenarioRoot) => scenarioRoot.transform.Find(WorldRoot) != null;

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

        internal static void BuildWorld()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase14.PakalScenePath);
            SceneManager.SetActiveScene(scene);
            // Opening a scene in Single mode unloads unreferenced assets: load the configs again before wiring them.
            var config = AssetDatabase.LoadAssetAtPath<PakalConfig>(SetupPhase14.PakalConfigPath);
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            GameObject world = SetupUtils.EnsureChild(root, WorldRoot);
            world.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            PakalWorldBuilder.Build(world, config, table);
            PakalLighting.ApplySettings(scene, config);
            Transform generated = root.transform.Find("Generated");
            if (generated != null) UnityEngine.Object.DestroyImmediate(generated.gameObject);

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
