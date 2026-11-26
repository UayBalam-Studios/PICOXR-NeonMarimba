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
using static UayBalam.NeonMarimba.Editor.Setup.ScenarioSetupUtils;
using Layout = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Selva Lacandona (PRD GM-20, GM-17, GM-15, 5.2). Idempotent:
    /// - SelvaConfig is the Selva definition's World (its fog and key light follow it, GM-18).
    /// - ReactiveMaterialTable: the pitch-class and note rows follow PitchColorMap (sonochromatic, GM-12) on every run;
    ///   Selva's rows are added once (<see cref="NewRows"/>, tuning in the asset stays); brocade rows emit white, so the
    ///   brocade keeps the weavers' colours (GM-20); the speaker rings answer every note.
    /// - ArtSource/selva_layout.json from SelvaLacandonaLayout, for the Blender kit.
    /// - AUD-03: the night bed (SelvaBedGenerator, generated once) is Selva's ambience.
    /// - Scenario_Selva: the ScenarioRoot, and the world under ScenarioRoot/World, element group by group
    ///   (<see cref="SelvaWorldBuilder"/>), with the four Maya numeral stelae (the Blender stela, its NM_Lit material from
    ///   the table). The light probes, the reflection probe, the baked lights and the LightingSettings live in the world's
    ///   scene (5.2). The bake itself runs on demand (<see cref="SelvaLighting"/>): the setup only warns when the
    ///   lightmaps are stale. Then the scene goes in Build Settings.
    /// </summary>
    public static class SetupSelva
    {
        public const string SelvaScenePath = "Assets/Scenes/Scenario_Selva.unity";
        public const string WorldRoot = "World";
        const string ConfigFolder = "Assets/Config";
        const string SelvaConfigPath = ConfigFolder + "/SelvaConfig.asset";
        const string TablePath = ConfigFolder + "/ReactiveMaterialTable.asset";
        const string CatalogPath = ConfigFolder + "/ScenarioCatalog.asset";
        const string DefinitionPath = ConfigFolder + "/Scenarios/Selva.asset";
        const string ArtMaterialsFolder = "Assets/Art/Materials";
        const string LitShader = "NeonMarimba/NM_Lit";
        const string StelaRow = "AR_Stela_Glyphs";

        /// <summary>Rows whose emissive maps are brocade pictures in their own colours: the row's colour stays white.</summary>
        static readonly string[] BrocadeRows = { "AR_DeckRim" };

        /// <summary>
        /// Selva's rows beyond the demo's seed: templates for the per-vertex channel materials (the channel and its colour
        /// come per vertex: a heliconia's pitch class, a ceiba's band), the banners' brocade and the temple's brocade friezes
        /// (a large area: its band's safe channel).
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

        [MenuItem("Tools/NeonMarimba/Setup/Selva Lacandona")]
        public static void Run()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            if (catalog == null) throw new InvalidOperationException($"[Setup] Missing {CatalogPath}. Run SetupReactive first.");
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            if (table == null) throw new InvalidOperationException($"[Setup] Missing {TablePath}. Run SetupReactive first.");

            SelvaConfig selva = SetupUtils.EnsureAsset<SelvaConfig>(SelvaConfigPath);
            SetupScenarios.SetWorld(catalog.Get(ScenarioId.Selva), selva);
            AddNewRows(table);
            SyncPitchColors(table);
            WhiteBrocadeRows(table);
            SpeakerRingsOnEveryNote(table);
            ArtMeshBaker.Bake("Selva", "MayaStela");
            BuildStelaMaterial(table);
            AssetDatabase.SaveAssets();
            SelvaLayoutExport.Write();

            BuildNightBed();
            BuildWorld(selva, table);
            SetupScenarios.ApplyBuildScenes(AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath));
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Selva Lacandona complete.");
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
        /// The speaker rings answer every note (rms, held up by the overall energy) instead of only the low band (the demo's
        /// seed); a row moved to another channel in the asset stays.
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

        /// <summary>
        /// The stela's NM_Lit material Assets/Art/Materials/Selva/AR_Stela_Glyphs.mat: the baked maps and its reactive table
        /// row (linear colours are set as gamma, which Unity linearizes).
        /// </summary>
        static void BuildStelaMaterial(ReactiveMaterialTable table)
        {
            if (!table.TryGet(StelaRow, out ReactiveMaterialTable.Entry entry))
            {
                throw new InvalidOperationException($"[Setup] No '{StelaRow}' row in {TablePath}.");
            }

            string folder = $"{ArtMaterialsFolder}/Selva";
            SetupUtils.EnsureFolder(folder);
            Material material = SetupUtils.EnsureMaterial($"{folder}/{StelaRow}.mat", LitShader);
            foreach ((string property, string map) in new[]
                     {
                         ("_BaseMap", "Albedo"), ("_NormalMap", "Normal"), ("_ORMMap", "ORM"), ("_EmissionMap", "Emissive"),
                     })
            {
                string path = $"Assets/Art/Textures/Selva/MayaStela_{map}.png";
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null) throw new InvalidOperationException($"[Setup] Missing {path}. Build the art first (docs/ART_PIPELINE.md).");
                if (material.GetTexture(property) != texture) material.SetTexture(property, texture);
            }

            SetFloat(material, "_Channel", entry.Channel);
            SetFloat(material, "_SafeChannel", entry.LargeArea ? entry.SafeChannel : -1);
            SetColor(material, "_EmissionColor", entry.EmissionColor.gamma);
            SetFloat(material, "_EmissionIdle", entry.EmissionIdle);
            SetFloat(material, "_EmissionPeak", entry.EmissionPeak);
            SetColor(material, "_AlbedoIdle", entry.AlbedoIdle.gamma);
            SetColor(material, "_AlbedoPeak", entry.AlbedoPeak.gamma);
            SetKeyword(material, "_Lightmapped", "_NM_LIGHTMAP", true);
            material.enableInstancing = true;
        }

        // ---------------------------------------------------------------- the world (Scenario_Selva)

        static void BuildWorld(SelvaConfig selva, ReactiveMaterialTable table)
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SelvaScenePath);
            SceneManager.SetActiveScene(scene);
            // Opening a scene in Single mode unloads unreferenced assets: load the configs again before wiring them.
            selva = AssetDatabase.LoadAssetAtPath<SelvaConfig>(SelvaConfigPath);
            table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            var definition = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(DefinitionPath);

            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            ScenarioRoot scenarioRoot = SetupUtils.EnsureComponent<ScenarioRoot>(root);
            SetupUtils.Wire(scenarioRoot, "_definition", definition);
            WireArray(scenarioRoot, "_reactors", Array.Empty<Object>());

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
            BuildStelae(world);
            SelvaWorldBuilder.BuildLights(world, selva, lenses);
            SelvaLighting.ApplySettings(scene, selva);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            if (SelvaLighting.IsStale(scene))
            {
                Debug.LogWarning("[Setup] Scenario_Selva's lightmaps are stale: run Tools/NeonMarimba/Setup/Bake Selva Lighting " +
                                 "(or SelvaLighting.BakeLightingBatch in batch mode, without -nographics).");
            }
        }

        /// <summary>The Maya numeral stelae (GM-20): the Blender stela at the layout's four places, its panel toward the deck.</summary>
        static void BuildStelae(GameObject world)
        {
            GameObject stelae = SetupUtils.EnsureChild(world, "Stelae");
            stelae.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Selva", "MayaStela"));
            var material = AssetDatabase.LoadAssetAtPath<Material>($"{ArtMaterialsFolder}/Selva/{StelaRow}.mat");
            for (int i = 0; i < Layout.StelaAzimuths.Length; i++)
            {
                Layout.Placement placement = Layout.Stela(i);
                GameObject go = SetupUtils.EnsureChild(stelae, $"Stela{i}");
                go.transform.SetLocalPositionAndRotation(placement.Position, placement.FacingDeck);
                go.transform.localScale = Vector3.one;
                SetupUtils.EnsureComponent<MeshFilter>(go).sharedMesh = mesh;
                var renderer = SetupUtils.EnsureComponent<MeshRenderer>(go);
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            }
        }

        /// <summary>AUD-03: the night bed (generated once) is Selva's ambience.</summary>
        static void BuildNightBed()
        {
            SelvaBedGenerator.GenerateIfMissing();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(SelvaBedGenerator.Path);
            var definition = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(DefinitionPath);
            if (clip == null || definition == null) throw new InvalidOperationException($"[Setup] Missing {SelvaBedGenerator.Path} or {DefinitionPath}.");
            SetupScenarios.SetAmbience(definition, clip);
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
    }
}
