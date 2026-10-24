using System;
using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Reactive;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Layout = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 10 — Selva Lacandona (PRD GM-20, GM-17, GM-15, 5.2). Idempotent:
    /// - SelvaConfig: the demo's fog colour replaces the first PRD's misread one (once).
    /// - ReactiveMaterialTable: the pitch-class and note rows follow PitchColorMap (sonochromatic, GM-12) on every run.
    /// - ReactiveMaterialTable: brocade rows emit white, so the brocade keeps the weavers' colours (GM-20).
    /// - ArtSource/selva_layout.json from SelvaLacandonaLayout, for the Blender kit.
    /// - Scenario_Selva: the world under ScenarioRoot/World, element group by group (<see cref="SelvaWorldBuilder"/>);
    ///   Phase 7's gray box keeps each piece until the World replaces it (<see cref="ReplacedGrayBox"/>). The light
    ///   probes, the reflection probe, the baked lights and the LightingSettings live here, in the world's scene (5.2);
    ///   Bootstrap's probes from Phase 9 go. The bake itself runs on demand (<see cref="SelvaLighting"/>): the setup
    ///   only warns when the lightmaps are stale.
    /// </summary>
    public static class SetupPhase10
    {
        public const string WorldRoot = "World";
        const string ConfigFolder = "Assets/Config";
        const string SelvaConfigPath = ConfigFolder + "/SelvaConfig.asset";
        const string TablePath = ConfigFolder + "/ReactiveMaterialTable.asset";
        const string LegacyBootstrapProbes = "MarimbaProbes";

        /// <summary>Rows whose emissive maps are brocade pictures in their own colours: the row's colour stays white.</summary>
        static readonly string[] BrocadeRows = { "AR_DeckRim" };

        /// <summary>The gray-box pieces (Scenario_Selva/ScenarioRoot/Generated) each World child replaces.</summary>
        static readonly Dictionary<string, string[]> Replaces = new()
        {
            { "Deck", new[] { "Deck" } },
            { "Terrain", new[] { "Ground" } },
            { "Sky", new[] { "Sky" } },
            { "Foliage", new[] { "Heliconias" } },
            { "Hardware", new[] { "Markers" } },
            { "Temple", new[] { "Temple", "TempleEdges" } },
            { "Crown", new[] { "Mandala" } },
            { "Stelae", new[] { "Stelae" } },
        };

        [MenuItem("Tools/NeonMarimba/Setup/Phase 10 - Selva Lacandona")]
        public static void Run()
        {
            SelvaConfig selva = MigrateSelvaConfig();
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            if (table == null) throw new InvalidOperationException($"[Setup] Missing {TablePath}. Run Phase 7 first.");
            SyncPitchColors(table);
            WhiteBrocadeRows(table);
            AssetDatabase.SaveAssets();
            SelvaLayoutExport.Write();

            BuildWorld(selva, table);
            RemoveBootstrapProbes();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 10 complete.");
        }

        /// <summary>Generated pieces of Phase 7's gray box that the World already replaces, so Phase 7 leaves them out.</summary>
        public static HashSet<string> ReplacedGrayBox(GameObject scenarioRoot)
        {
            var replaced = new HashSet<string>();
            Transform world = scenarioRoot.transform.Find(WorldRoot);
            if (world == null) return replaced;

            foreach (KeyValuePair<string, string[]> pair in Replaces)
            {
                if (world.Find(pair.Key) != null) replaced.UnionWith(pair.Value);
            }

            return replaced;
        }

        static SelvaConfig MigrateSelvaConfig()
        {
            SelvaConfig selva = SetupUtils.EnsureAsset<SelvaConfig>(SelvaConfigPath);
            if (selva.FogColor == SelvaConfig.LegacyFogColor)
            {
                selva.FogColor = new Color32(0x35, 0x38, 0x3C, 0xFF);
                Debug.Log("[Setup] SelvaConfig: the demo's fog colour (#35383C, exponential).");
            }

            EditorUtility.SetDirty(selva); // new fields serialize with their defaults
            return selva;
        }

        /// <summary>
        /// The pitch-class rows (AR_PitchClass_NN) light in their lane colour, the note rows in their note colour, and
        /// their albedo tints follow at the demo's ratios of the emission colour: 10 % (pitch class) or 8 % (note) at
        /// idle, 50 % at the peak.
        /// </summary>
        public static void SyncPitchColors(ReactiveMaterialTable table)
        {
            bool changed = false;
            for (int i = 0; i < table.Entries.Length; i++)
            {
                ReactiveMaterialTable.Entry entry = table.Entries[i];
                Color color;
                float idleTint;
                if (entry.Note >= 0)
                {
                    color = PitchColorMap.NoteColor(entry.Note).linear;
                    idleTint = 0.08f;
                }
                else if (entry.Channel >= 8 && entry.Channel < 20 && entry.Name.StartsWith("AR_PitchClass_", StringComparison.Ordinal))
                {
                    color = PitchColorMap.LaneColor(entry.Channel - 8).linear;
                    idleTint = 0.1f;
                }
                else
                {
                    continue;
                }

                color.a = 1f;
                Color albedoIdle = Tint(color, idleTint), albedoPeak = Tint(color, 0.5f);
                if (entry.EmissionColor == color && entry.AlbedoIdle == albedoIdle && entry.AlbedoPeak == albedoPeak) continue;
                entry.EmissionColor = color;
                entry.AlbedoIdle = albedoIdle;
                entry.AlbedoPeak = albedoPeak;
                table.Entries[i] = entry;
                changed = true;
            }

            if (changed) EditorUtility.SetDirty(table);
        }

        static Color Tint(Color color, float share) => new Color(color.r * share, color.g * share, color.b * share, 1f);

        static void WhiteBrocadeRows(ReactiveMaterialTable table)
        {
            for (int i = 0; i < table.Entries.Length; i++)
            {
                ReactiveMaterialTable.Entry entry = table.Entries[i];
                if (Array.IndexOf(BrocadeRows, entry.Name) < 0 || entry.EmissionColor == Color.white) continue;
                entry.EmissionColor = Color.white;
                table.Entries[i] = entry;
                EditorUtility.SetDirty(table);
            }
        }

        // ---------------------------------------------------------------- the world (Scenario_Selva)

        static void BuildWorld(SelvaConfig selva, ReactiveMaterialTable table)
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase7.SelvaScenePath);
            SceneManager.SetActiveScene(scene);
            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            GameObject world = SetupUtils.EnsureChild(root, WorldRoot);
            world.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            BuildProbes(world);
            Vector3[] lenses = SelvaWorldBuilder.BuildDeck(world, selva, table);
            SelvaWorldBuilder.BuildTerrain(world, selva, table);
            SelvaWorldBuilder.BuildSky(world);
            SelvaWorldBuilder.BuildLights(world, selva, lenses);
            SelvaLighting.ApplySettings(scene, selva);
            RemoveReplacedGrayBox(root);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            if (SelvaLighting.IsStale(scene))
            {
                Debug.LogWarning("[Setup] Scenario_Selva's lightmaps are stale: run Tools/NeonMarimba/Setup/Bake Selva Lighting " +
                                 "(or SelvaLighting.BakeLightingBatch in batch mode, without -nographics).");
            }
        }

        /// <summary>Phase 7's gray-box pieces the World now replaces (Run All builds Phase 7 first).</summary>
        static void RemoveReplacedGrayBox(GameObject root)
        {
            Transform generated = root.transform.Find("Generated");
            if (generated == null) return;
            HashSet<string> replaced = ReplacedGrayBox(root);
            for (int i = generated.childCount - 1; i >= 0; i--)
            {
                GameObject piece = generated.GetChild(i).gameObject;
                if (replaced.Contains(piece.name)) UnityEngine.Object.DestroyImmediate(piece);
            }
        }

        /// <summary>
        /// Light probes on a 0.5 m grid over the deck up to 2.2 m (the marimba and the mallets), a few around the crown
        /// (the calendar wheel turns, so it's probe-lit), and one box reflection probe at the deck.
        /// </summary>
        static void BuildProbes(GameObject world)
        {
            GameObject lighting = SetupUtils.EnsureChild(world, "Lighting");
            GameObject probesObject = SetupUtils.EnsureChild(lighting, "LightProbes");
            var group = SetupUtils.EnsureComponent<LightProbeGroup>(probesObject);
            var positions = new List<Vector3>();
            float[] heights = { 0.3f, 0.8f, 1.3f, 1.8f, 2.2f };
            for (float x = -3f; x <= 3.001f; x += 0.5f)
            {
                for (float z = -3f; z <= 3.001f; z += 0.5f)
                {
                    if (new Vector2(x, z).magnitude > Layout.DeckHexRadius) continue;
                    foreach (float y in heights) positions.Add(new Vector3(x, y, z));
                }
            }

            Vector3 crown = Layout.CrownPosition;
            float r = Layout.CrownRadius + 2f;
            for (int i = 0; i < 8; i++)
            {
                positions.Add(crown + new Vector3((i & 1) == 0 ? -r : r, (i & 2) == 0 ? -r : r, (i & 4) == 0 ? -r : r));
            }

            group.probePositions = positions.ToArray();

            GameObject reflectionObject = SetupUtils.EnsureChild(lighting, "ReflectionProbe");
            reflectionObject.transform.localPosition = new Vector3(0f, 1.2f, 0.3f);
            var probe = SetupUtils.EnsureComponent<ReflectionProbe>(reflectionObject);
            probe.size = new Vector3(6f, 3f, 6f);
            probe.center = Vector3.zero;
            probe.boxProjection = false;
            probe.importance = 1;
            probe.resolution = 512;
            probe.mode = ReflectionProbeMode.Baked;
            probe.customBakedTexture = null;
        }

        static void RemoveBootstrapProbes()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != LegacyBootstrapProbes) continue;
                UnityEngine.Object.DestroyImmediate(root);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[Setup] Bootstrap's probes moved to the world (Scenario_Selva/World/Lighting).");
                return;
            }
        }
    }
}
