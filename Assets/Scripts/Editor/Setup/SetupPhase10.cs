using System;
using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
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
    /// - ReactiveMaterialTable: Phase 10's rows are added once (<see cref="NewRows"/>); brocade rows emit white, so the
    ///   brocade keeps the weavers' colours (GM-20).
    /// - ArtSource/selva_layout.json from SelvaLacandonaLayout, for the Blender kit.
    /// - AUD-03: the night bed (SelvaBedGenerator, generated once) becomes Selva's ambience.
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
        const string ReactiveConfigPath = ConfigFolder + "/ReactiveConfig.asset";
        const string DefinitionPath = ConfigFolder + "/Scenarios/Selva.asset";
        const string LegacyBootstrapProbes = "MarimbaProbes";

        /// <summary>Rows whose emissive maps are brocade pictures in their own colours: the row's colour stays white.</summary>
        static readonly string[] BrocadeRows = { "AR_DeckRim" };

        /// <summary>
        /// Phase 10's rows, added once (tuning in the asset stays): templates for the per-vertex channel materials (the
        /// channel and its colour come per vertex: a heliconia's pitch class, a ceiba's band), the banners' brocade and the
        /// temple's brocade friezes (a large area: its band's safe channel).
        /// </summary>
        static readonly ReactiveMaterialTable.Entry[] NewRows =
        {
            Row("AR_Heliconia", ChannelState.PitchClassStart, 0.8f, 10f),
            Row("AR_LianaFiber", ChannelState.BandLow, 0.9f, 8f),
            Row("AR_Banner", ChannelState.BandMid, 0.35f, 2.5f),
            Row("AR_TempleFrieze", ChannelState.BandPresence, 0.6f, 4f, largeArea: true),
            Row("AR_NoteBeacon", ChannelState.PitchClassStart, 0.6f, 9f),
            Row("AR_Ruins", ChannelState.BandBrilliance, 0.25f, 5f),
        };

        static ReactiveMaterialTable.Entry Row(string name, int channel, float idle, float peak, bool largeArea = false) =>
            new ReactiveMaterialTable.Entry
            {
                Name = name, Channel = channel, Note = -1, LargeArea = largeArea, SafeChannel = largeArea ? channel : -1,
                EmissionColor = Color.white, EmissionIdle = idle, EmissionPeak = peak, AlbedoIdle = Color.white, AlbedoPeak = Color.white,
            };

        /// <summary>The gray-box pieces (Scenario_Selva/ScenarioRoot/Generated) each World child replaces.</summary>
        static readonly Dictionary<string, string[]> Replaces = new()
        {
            { "Deck", new[] { "Deck" } },
            { "Terrain", new[] { "Ground" } },
            { "Sky", new[] { "Sky" } },
            { "Foliage", new[] { "Heliconias" } },
            { "Hardware", new[] { "HardwareMarkers" } },
            { "Ceibas", new[] { "CeibaMarkers" } },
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
            AddNewRows(table);
            SyncPitchColors(table);
            WhiteBrocadeRows(table);
            SpeakerRingsOnEveryNote(table);
            MigrateReactiveConfig();
            AssetDatabase.SaveAssets();
            SelvaLayoutExport.Write();

            BuildNightBed();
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

        /// <summary>
        /// Follow-up 3: the speaker rings answer every note (rms, held up by the overall energy) instead of only the low band
        /// (the demo's table); moved once, from the seed's low band, so later tuning in the asset stays.
        /// </summary>
        static void SpeakerRingsOnEveryNote(ReactiveMaterialTable table)
        {
            for (int i = 0; i < table.Entries.Length; i++)
            {
                ReactiveMaterialTable.Entry entry = table.Entries[i];
                if (entry.Name != "AR_SpeakerRings" || entry.Channel != ChannelState.BandLow) continue;
                entry.Channel = ChannelState.Rms;
                table.Entries[i] = entry;
                EditorUtility.SetDirty(table);
            }
        }

        /// <summary>
        /// Follow-up 3's stronger reactions: ReactiveConfig values still at follow-up 2's defaults take the new ones (a value
        /// tuned to anything else stays).
        /// </summary>
        static void MigrateReactiveConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<ReactiveConfig>(ReactiveConfigPath);
            if (config == null) throw new InvalidOperationException($"[Setup] Missing {ReactiveConfigPath}. Run Phase 3 first.");
            var defaults = ScriptableObject.CreateInstance<ReactiveConfig>();
            bool changed = false;
            if (Mathf.Approximately(config.EnergyGain, 0.35f)) { config.EnergyGain = defaults.EnergyGain; changed = true; }
            if (Mathf.Approximately(config.PulseLength, 1.4f)) { config.PulseLength = defaults.PulseLength; changed = true; }
            if (Mathf.Approximately(config.IntensityLift, 0.8f)) { config.IntensityLift = defaults.IntensityLift; changed = true; }
            UnityEngine.Object.DestroyImmediate(defaults);
            if (changed) EditorUtility.SetDirty(config);
        }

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
            // Opening a scene in Single mode unloads unreferenced assets: load the configs again before wiring them.
            selva = AssetDatabase.LoadAssetAtPath<SelvaConfig>(SelvaConfigPath);
            table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            GameObject world = SetupUtils.EnsureChild(root, WorldRoot);
            world.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            BuildProbes(world);
            Vector3[] lenses = SelvaWorldBuilder.BuildDeck(world, selva, table);
            SelvaWorldBuilder.BuildTerrain(world, selva, table);
            SelvaWorldBuilder.BuildSky(world);
            SelvaWorldBuilder.BuildFoliage(world, selva, table);
            SelvaWorldBuilder.BuildHardware(world, selva, table);
            SelvaWorldBuilder.BuildMachinery(world, selva, table);
            SelvaWorldBuilder.BuildCeibas(world, selva, table);
            SelvaWorldBuilder.BuildFarCeibas(world);
            SelvaWorldBuilder.BuildTemple(world, selva, table);
            SelvaWorldBuilder.BuildCrown(world, selva, table);
            SelvaWorldBuilder.BuildDrones(world, table);
            SelvaWorldBuilder.BuildLights(world, selva, lenses);
            SelvaLighting.ApplySettings(scene, selva);
            RemoveReplacedGrayBox(root);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            WorldLighting.MigrateStamp(scene, SelvaLighting.Target);
            if (SelvaLighting.IsStale(scene))
            {
                Debug.LogWarning("[Setup] Scenario_Selva's lightmaps are stale: run Tools/NeonMarimba/Setup/Bake Selva Lighting " +
                                 "(or SelvaLighting.BakeLightingBatch in batch mode, without -nographics).");
            }
        }

        /// <summary>AUD-03: the night bed (generated once) is Selva's ambience.</summary>
        static void BuildNightBed()
        {
            SelvaBedGenerator.GenerateIfMissing();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(SelvaBedGenerator.Path);
            var definition = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(DefinitionPath);
            if (clip == null || definition == null) throw new InvalidOperationException($"[Setup] Missing {SelvaBedGenerator.Path} or {DefinitionPath}.");
            if (definition.AmbienceClip == clip) return;
            var serialized = new SerializedObject(definition);
            serialized.FindProperty(nameof(ScenarioDefinition.AmbienceClip)).objectReferenceValue = clip;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Setup] Selva's ambience is the night bed.");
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
