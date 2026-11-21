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
    /// Feature "Kiosco de Jovel" (PRD v2.2, GM-35), part 1: the third world ships beside Selva Lacandona and Tumba de Pakal.
    /// Creates KioscoConfig (the highland night's fog, key light, ambient, baked lights and light pools) and makes it the
    /// Kiosco definition's World; writes ArtSource/kiosco_layout.json for the Blender kit; builds Scenario_Kiosco as the
    /// GM-35 gray box from KioscoLayout (the bandstand's octagonal deck with ripples, its railing, eight columns, the eave
    /// beam, the umbrella roof, the drum and the onion dome, the café's lower body, the plinth, the plaza floor, the twelve
    /// pitch-class flowers of the garland C to B, the cathedral, the castillo, the portales and the night sky), all
    /// PH_Kiosco_ meshes and materials; then puts the scene in Build Settings.
    /// Part 2, the plaza: the ReactiveMaterialTable gains the plaza's rows (<see cref="NewRows"/>, transcribed from the
    /// standalone's reactive materials; large areas read safe channels, GM-15), and Scenario_Kiosco's World is built from
    /// the Kiosco kit (<see cref="KioscoWorldBuilder"/>) under ScenarioRoot/World, replacing the gray box (once the World
    /// exists, the gray box isn't built). Its baked lights, probes and LightingSettings live in the scene; the bake runs on
    /// demand (<see cref="KioscoLighting"/>): the setup only warns when the lightmaps are stale.
    /// Part 3, the motion: the world's motion, drift, Idle mist and the castillo's Surge are part of what
    /// <see cref="KioscoWorldBuilder"/> builds; AUD-03: the plaza's own bed (<see cref="KioscoBedGenerator"/>, generated once)
    /// becomes the Kiosco ambience, replacing part 1's placeholder PH_Amb_Kiosco. Idempotent.
    /// </summary>
    public static class SetupKiosco
    {
        public const string KioscoScenePath = "Assets/Scenes/Scenario_Kiosco.unity";
        public const string KioscoConfigPath = ConfigFolder + "/KioscoConfig.asset";
        /// <summary>The world's root under ScenarioRoot (the feature's second part); its presence retires the gray box.</summary>
        public const string WorldRoot = "World";

        const string ConfigFolder = "Assets/Config";
        const string CatalogPath = ConfigFolder + "/ScenarioCatalog.asset";
        const string TablePath = ConfigFolder + "/ReactiveMaterialTable.asset";
        const string SkyShader = "NeonMarimba/NM_Sky";
        const float SkyRadius = 380f;

        /// <summary>The gray box's pieces under Scenario_Kiosco/ScenarioRoot/Generated.</summary>
        public static readonly string[] GrayBoxPieces =
        {
            "Deck", "DeckTop", "Railing", "Columns", "Roof", "Dome", "Body", "Plinth", "Plaza", "Garland", "Cathedral", "Castillo", "Portales",
            "Trees", "Sky",
        };

        [MenuItem("Tools/NeonMarimba/Setup/Kiosco - The third world")]
        public static void Run()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            if (catalog == null || catalog.Get(ScenarioId.Kiosco) == null)
            {
                throw new InvalidOperationException($"[Setup] Missing the Kiosco definition in {CatalogPath}. Run Phase 3 first.");
            }

            var config = SetupUtils.EnsureAsset<KioscoConfig>(KioscoConfigPath);
            EditorUtility.SetDirty(config); // new fields serialize with their defaults
            MigrateConfig(config);
            SetupPhase7.SetWorld(catalog.Get(ScenarioId.Kiosco), config);
            KioscoLayoutExport.Write();
            BuildMeshes();
            BuildMaterials();
            AssetDatabase.SaveAssets();
            BuildScene();
            SetupPhase7.ApplyBuildScenes(AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath));
            AssetDatabase.SaveAssets();
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            if (table == null) throw new InvalidOperationException($"[Setup] Missing {TablePath}. Run Phase 7 first.");
            AddNewRows(table);
            AssetDatabase.SaveAssets();
            BuildWorld();
            BuildBed();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Kiosco de Jovel (the third world, the plaza, its motion) complete.");
        }

        /// <summary>
        /// The Kiosco realism feature retuned the air (a thin blue-grey haze, a dimmer, cooler ambient): an asset from before it
        /// takes the config's new fog and ambient once (its Revision), so the numbers stay the config's own defaults.
        /// </summary>
        internal static void MigrateConfig(KioscoConfig config)
        {
            if (config.Revision >= KioscoConfig.CurrentRevision) return;
            var defaults = ScriptableObject.CreateInstance<KioscoConfig>();
            if (config.Revision < 2)
            {
                config.FogColor = defaults.FogColor;
                config.FogDensity = defaults.FogDensity;
                config.FogHorizonBlend = defaults.FogHorizonBlend;
                config.AmbientSky = defaults.AmbientSky;
                config.AmbientGround = defaults.AmbientGround;
                config.AmbientIntensity = defaults.AmbientIntensity;
            }

            if (config.Revision < 3)
            {
                // The visual-quality pass: every castillo lit by its own baked rosa light, as the front-right one.
                config.PointLights = (BakedPointLight[])defaults.PointLights.Clone();
                config.Pools = (LightPool[])defaults.Pools.Clone();
            }

            config.Revision = KioscoConfig.CurrentRevision;
            Object.DestroyImmediate(defaults);
            EditorUtility.SetDirty(config);
            Debug.Log($"[Setup] KioscoConfig: revision {KioscoConfig.CurrentRevision} (the realism feature's fog and ambient; the castillos' lights).");
        }

        /// <summary>AUD-03: the plaza's bed (generated once) is Kiosco de Jovel's ambience.</summary>
        static void BuildBed()
        {
            KioscoBedGenerator.GenerateIfMissing();
            // Opening a scene in Single mode unloads unreferenced assets: load the definition again.
            ScenarioDefinition definition = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath).Get(ScenarioId.Kiosco);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(KioscoBedGenerator.Path);
            if (clip == null) throw new InvalidOperationException($"[Setup] Missing {KioscoBedGenerator.Path}.");
            if (definition.AmbienceClip == clip) return;
            var serialized = new SerializedObject(definition);
            serialized.FindProperty(nameof(ScenarioDefinition.AmbienceClip)).objectReferenceValue = clip;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Setup] Kiosco de Jovel's ambience is the plaza bed.");
        }

        // ---------------------------------------------------------------- part 2: the plaza's rows and world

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
            // The realism feature: the iron lit by its fixtures (the LED strip under the handrail, the columns' uplights, the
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
            // The realism feature, part 3: the castillo's chase a fuse's faint glow at rest; the curbs' neon a warm LED strip
            // set in the paving (still a large area on its safe channel); the stalls' neon a warm LED strip under the awning.
            Row("AR_KioscoChase", ChannelState.Onset, 0.1f, 1.6f, Layout.Palette.Ambar),
            Row("AR_KioscoCurbNeon", ChannelState.BandLow, 0.3f, 1.4f, Warm, largeArea: true),
            Row("AR_KioscoDomeRibs", ChannelState.BandLow, 0.6f, 3f, Layout.Palette.Cempasuchil),
            Row("AR_KioscoStallNeon", ChannelState.BandLowMid, 0.6f, 2f, Warm),
            Row("AR_KioscoLanterns", ChannelState.Rms, 2.4f, 3.6f, Layout.Palette.Sodium),
            Row("AR_KioscoWindows", ChannelState.Rms, 1.4f, 2.2f, "#FFB45A"),
            Row("AR_KioscoSteadyLamps", None, 3.2f, 3.2f, "#FFF0D6"),
            Row("AR_KioscoCollars", None, 0.6f, 5f),
            // The realism feature, part 2: the roof's zones are a concealed cove's warm wash up the boards (still leaning
            // toward the notes' colours), softly on at rest; golden since the visual-quality pass, so the cedar stays honey.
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
            // The realism feature, part 3: the trees lit from uplights in their planters (the kit writes each vertex's share).
            Row("AR_KioscoFoliageLit", None, 0.8f, 0.8f, Warm),
            Row("AR_KioscoBarkLit", None, 0.8f, 0.8f, Warm),
            Row("AR_KioscoPapel", ChannelState.BandPresence, 0.4f, 0.8f),
            // The realism feature, part 3: the façade floodlit storey by storey (warm washes, always on), its glass and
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

        /// <summary>Adds the plaza's rows, and brings a row already there to its definition here (the realism feature
        /// retuned the bandstand's), so the table follows the code.</summary>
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

        /// <summary>Scenario_Kiosco's World from the Kiosco kit, replacing the gray box (ScenarioRoot/Generated goes).</summary>
        internal static void BuildWorld()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(KioscoScenePath);
            SceneManager.SetActiveScene(scene);
            // Opening a scene in Single mode unloads unreferenced assets: load the configs again before wiring them.
            var config = AssetDatabase.LoadAssetAtPath<KioscoConfig>(KioscoConfigPath);
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            GameObject world = SetupUtils.EnsureChild(root, WorldRoot);
            // The player stands 1.5 m toward the cathedral (the Kiosco realism feature): the World moves, the rig stays.
            world.transform.SetLocalPositionAndRotation(-Layout.PlayerSpot, Quaternion.identity);
            KioscoWorldBuilder.Build(world, config, table);
            KioscoLighting.ApplySettings(scene, config);
            Transform generated = root.transform.Find("Generated");
            if (generated != null) Object.DestroyImmediate(generated.gameObject);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            if (KioscoLighting.IsStale(scene))
            {
                Debug.LogWarning("[Setup] Scenario_Kiosco's lightmaps are stale: run Tools/NeonMarimba/Setup/Bake Kiosco Lighting " +
                                 "(or KioscoLighting.BakeLightingBatch in batch mode, without -nographics).");
            }
        }

        public static bool HasWorld(GameObject scenarioRoot) => scenarioRoot.transform.Find(WorldRoot) != null;

        static string P(string element) => $"PH_Kiosco_{element}";

        // ---------------------------------------------------------------- meshes

        /// <summary>The octagon's corners stand at azimuth 22.5 + 45k: the builders' segments start on +X, so turn them 22.5°.</summary>
        static readonly Matrix4x4 Octagon = Matrix4x4.Rotate(Quaternion.Euler(0f, 22.5f, 0f));

        /// <summary>A box from its extents (SlabBuilder grows up from the centre's y).</summary>
        static void Box(MeshData into, MeshData part, float x0, float x1, float y0, float y1, float z0, float z1, Matrix4x4 frame)
        {
            part.Clear();
            SlabBuilder.Build(part, new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f), x1 - x0, y1 - y0, z1 - z0);
            into.Append(part, frame * Matrix4x4.Translate(new Vector3(0f, y0, 0f)));
        }

        static void Box(MeshData into, MeshData part, float x0, float x1, float y0, float y1, float z0, float z1) =>
            Box(into, part, x0, x1, y0, y1, z0, z1, Matrix4x4.identity);

        /// <summary>An octagonal band from radius r0 at y0 to r1 at y1 (a frustum's side), facing out (up) or in (down).</summary>
        static void Frustum(MeshData into, float r0, float y0, float r1, float y1, bool outward)
        {
            int start = into.VertexCount;
            for (int s = 0; s <= 8; s++)
            {
                float angle = 2f * Mathf.PI * s / 8f + 22.5f * Mathf.Deg2Rad;
                var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 slope = new Vector3(0f, r0 - r1, 0f) + radial * (y1 - y0);
                Vector3 normal = (outward ? 1f : -1f) * slope.normalized;
                into.AddVertex(radial * r0 + Vector3.up * y0, normal, new Vector2(s / 8f, 0f));
                into.AddVertex(radial * r1 + Vector3.up * y1, normal, new Vector2(s / 8f, 1f));
            }

            for (int s = 0; s < 8; s++)
            {
                int a = start + s * 2;
                Vector3 facing = into.Normals[a] + into.Normals[a + 2];
                into.AddTriangleFacing(a, a + 2, a + 3, facing);
                into.AddTriangleFacing(a, a + 3, a + 1, facing);
            }
        }

        static void Band(MeshData into, MeshData part, float radius, float y0, float y1, bool bothSides)
        {
            part.Clear();
            CylinderBandBuilder.Build(part, radius, y1 - y0, 8, (y0 + y1) * 0.5f, false);
            into.Append(part, Octagon);
            if (!bothSides) return;
            part.Clear();
            CylinderBandBuilder.Build(part, radius, y1 - y0, 8, (y0 + y1) * 0.5f, true);
            into.Append(part, Octagon);
        }

        static void Disc(MeshData into, MeshData part, float radius, float y)
        {
            part.Clear();
            DiscBuilder.Build(part, radius, 8);
            into.Append(part, Matrix4x4.Translate(new Vector3(0f, y, 0f)) * Octagon);
        }

        static void BuildMeshes()
        {
            var data = new MeshData(8192);
            var part = new MeshData(256);
            float floor = Layout.Floor;

            // The bandstand (GM-19's deck): its slab and edge, and the top with the ripples.
            data.Clear();
            Band(data, part, Layout.DeckRadius, -Layout.DeckThickness, Layout.DeckTop - 0.002f, false);
            part.Clear();
            DiscBuilder.Build(part, Layout.DeckRadius, 8);
            data.Append(part, Matrix4x4.Translate(new Vector3(0f, -Layout.DeckThickness, 0f)) * Matrix4x4.Rotate(Quaternion.Euler(180f, 0f, 0f)) * Octagon);   // the soffit, facing down
            SaveMesh(data, P("Deck"));

            data.Clear();
            Disc(data, part, Layout.DeckRadius, Layout.DeckTop);
            SaveMesh(data, P("DeckTop"));

            // The railing: the handrail and the base rail, both faces, so it reads from the bandstand and the plaza.
            data.Clear();
            Band(data, part, Layout.RailRadius, Layout.RailHeight - 0.06f, Layout.RailHeight, true);
            Band(data, part, Layout.RailRadius, 0.06f, 0.13f, true);
            SaveMesh(data, P("Railing"));

            // Eight columns at the octagon's corners and the eave beam over them.
            data.Clear();
            for (int k = 0; k < 8; k++)
            {
                Vector3 c = Layout.Column(k);
                Box(data, part, c.x - 0.075f, c.x + 0.075f, 0f, Layout.ColumnHeight, c.z - 0.075f, c.z + 0.075f);
            }

            Band(data, part, Layout.ColumnRadius, Layout.ColumnHeight, Layout.EaveHeight, true);
            SaveMesh(data, P("Columns"));

            // The umbrella roof: its underside (the bandstand's sky) and its top, rising concave from the eave to the drum.
            data.Clear();
            const int rings = 6;
            for (int i = 0; i < rings; i++)
            {
                float t0 = i / (float)rings, t1 = (i + 1) / (float)rings;
                float r0 = Mathf.Lerp(Layout.RoofRadius, Layout.DrumRadius, t0), r1 = Mathf.Lerp(Layout.RoofRadius, Layout.DrumRadius, t1);
                float y0 = Mathf.Lerp(Layout.EaveHeight, Layout.DrumHeight.x, Mathf.Pow(t0, Layout.RoofCurve));
                float y1 = Mathf.Lerp(Layout.EaveHeight, Layout.DrumHeight.x, Mathf.Pow(t1, Layout.RoofCurve));
                Frustum(data, r0, y0, r1, y1, true);
                Frustum(data, r0, y0, r1, y1, false);
            }

            Band(data, part, Layout.RoofRadius, Layout.EaveHeight - Layout.Valance, Layout.EaveHeight, true);
            SaveMesh(data, P("Roof"));

            // The drum, the red onion dome over it, and the spire.
            data.Clear();
            Band(data, part, Layout.DrumRadius, Layout.DrumHeight.x, Layout.DrumHeight.y, false);
            part.Clear();
            IcosphereBuilder.Build(part, 2, 1f, false);
            float domeHeight = Layout.DomeTop - Layout.DrumHeight.y;
            data.Append(part, Matrix4x4.TRS(new Vector3(0f, Layout.DrumHeight.y + domeHeight * 0.42f, 0f), Quaternion.identity,
                new Vector3(1.55f, domeHeight * 0.5f, 1.55f)));
            Box(data, part, -0.04f, 0.04f, Layout.DomeTop - 0.2f, Layout.SpireTop, -0.04f, 0.04f);
            SaveMesh(data, P("Dome"));

            // The café's lower body, under the bandstand's cornice.
            data.Clear();
            Band(data, part, Layout.BodyRadius, Layout.BodyHeight.x, Layout.BodyHeight.y, false);
            SaveMesh(data, P("Body"));

            // The calicanto plinth and its flagstone top, with steps on the four axes.
            data.Clear();
            Band(data, part, Layout.PlinthRadius, floor, floor + Layout.PlinthHeight, false);
            Disc(data, part, Layout.PlinthRadius, floor + Layout.PlinthHeight);
            float apothem = Layout.Apothem(Layout.PlinthRadius);
            for (int k = 0; k < 4; k++)
            {
                Matrix4x4 face = Matrix4x4.Rotate(Quaternion.Euler(0f, 90f * k, 0f));
                for (int step = 0; step < Layout.Steps; step++)
                {
                    float top = floor + (step + 1) * Layout.PlinthHeight / Layout.Steps;
                    Box(data, part, -Layout.StepWidth * 0.5f, Layout.StepWidth * 0.5f, floor, top, apothem, apothem + (Layout.Steps - step) * 0.3f, face);
                }
            }

            SaveMesh(data, P("Plinth"));

            // The plaza's flagstones out to the street.
            data.Clear();
            part.Clear();
            PlaneGridBuilder.Build(part, 2f * Layout.Street, 2f * Layout.Street, 16, 16);
            data.Append(part, Matrix4x4.Translate(new Vector3(0f, floor, 0f)));
            SaveMesh(data, P("Plaza"));

            // The garland: the twelve pitch-class flowers, C on the left to B on the right (GM-19), each facing the bandstand.
            data.Clear();
            for (int pc = 0; pc < Layout.FlowerCount; pc++)
            {
                part.Clear();
                DiscBuilder.Build(part, Layout.FlowerRadius, 12);
                LaneStamp.Stamp(part, pc);
                Vector3 at = Layout.Flower(pc);
                Vector3 toCentre = new Vector3(-at.x, 0f, -at.z).normalized;
                data.Append(part, Matrix4x4.TRS(at, Quaternion.FromToRotation(Vector3.up, toCentre), Vector3.one));
            }

            SaveMesh(data, P("Garland"));

            // The cathedral's façade straight ahead with its tower on the right, and the castillo front-right.
            data.Clear();
            float half = Layout.CathedralWidth * 0.5f, z = Layout.CathedralZ;
            Box(data, part, -half, half, floor, floor + Layout.CathedralBody, z, z + 30f);
            Box(data, part, -6.2f, 6.2f, floor + Layout.CathedralBody, floor + Layout.CathedralHeight, z, z + 1.2f);
            Box(data, part, half + 0.4f, half + 6.4f, floor, floor + 23.5f, z, z + 6f);
            SaveMesh(data, P("Cathedral"));

            data.Clear();
            Vector3 castillo = Layout.CastilloBase;
            Matrix4x4 castilloFrame = Matrix4x4.TRS(castillo, Quaternion.Euler(0f, Layout.CastilloYaw, 0f), Vector3.one);
            Box(data, part, -0.9f, 0.9f, 0f, Layout.CastilloHeight, -0.9f, 0.9f, castilloFrame);
            foreach (Vector2 wheel in Layout.CastilloWheels)
            {
                part.Clear();
                DiscBuilder.Build(part, wheel.y, 16);
                data.Append(part, castilloFrame * Matrix4x4.TRS(new Vector3(0f, wheel.x, 1f), Quaternion.Euler(90f, 0f, 0f), Vector3.one));
            }

            SaveMesh(data, P("Castillo"));

            // The portales round the plaza: two storeys, a gap ahead for the cathedral's atrium.
            data.Clear();
            float front = Layout.Front;
            Box(data, part, -front - 10f, -front, floor, floor + 8.5f, -front, front);
            Box(data, part, front, front + 10f, floor, floor + 8.5f, -front, front);
            Box(data, part, -front, front, floor, floor + 9.5f, -front - 10f, -front);
            Box(data, part, -front, -half - 2.5f, floor, floor + 8.5f, front, front + 10f);
            Box(data, part, half + 7f, front, floor, floor + 8.5f, front, front + 10f);
            SaveMesh(data, P("Portales"));

            // Ash trees and palms in the planters, as canopies on trunks.
            data.Clear();
            var random = new System.Random(Layout.Seed);
            for (int i = 0; i < 16; i++)
            {
                float az = 22.5f + 45f * (i % 8) + (i < 8 ? -8f : 8f);
                Vector3 at = Layout.AtAzimuth(az, i < 8 ? 16f : 23.5f, floor + Layout.BedHeight);
                float height = 10f + 4f * (float)random.NextDouble();
                Box(data, part, at.x - 0.25f, at.x + 0.25f, at.y, at.y + height * 0.5f, at.z - 0.25f, at.z + 0.25f);
                part.Clear();
                IcosphereBuilder.Build(part, 1, 1f, false);
                data.Append(part, Matrix4x4.TRS(at + Vector3.up * height * 0.7f, Quaternion.identity, new Vector3(4f, height * 0.3f, 4f)));
            }

            SaveMesh(data, P("Trees"));

            data.Clear();
            IcosphereBuilder.Build(data, 3, SkyRadius, true);
            SaveMesh(data, P("Sky"));
        }

        // ---------------------------------------------------------------- materials

        static void BuildMaterials()
        {
            // Lime-washed plaster and green iron that read by their silhouettes (the gray box has no lighting yet).
            Material plaster = EnsureMaterial(P("PlasterMat"), NeonUnlit);
            SetColor(plaster, "_BaseColor", Hex("#1A1816"));
            SetFloat(plaster, "_EmissionSource", 2f);
            SetColor(plaster, "_EmissionColor", Hex(Layout.Palette.Cal));
            SetFloat(plaster, "_EmissionBase", 0.07f);
            SetFloat(plaster, "_EmissionGain", 0f);
            SetFloat(plaster, "_RimPower", 2.5f);
            SetKeyword(plaster, "_Rim", "_NM_RIM", true);

            Material iron = EnsureMaterial(P("IronMat"), NeonUnlit);
            SetColor(iron, "_BaseColor", Hex("#0A140F"));
            SetFloat(iron, "_EmissionSource", 2f);
            SetColor(iron, "_EmissionColor", Hex(Layout.Palette.Hierro));
            SetFloat(iron, "_EmissionBase", 0.12f);
            SetFloat(iron, "_EmissionGain", 0.6f);
            SetFloat(iron, "_UseSafeRegister", 1f);
            SetFloat(iron, "_SafeChannel", 1f);
            SetFloat(iron, "_RimPower", 2.5f);
            SetKeyword(iron, "_Rim", "_NM_RIM", true);

            // The bandstand: GM-19's deck, tiled with the ripples (a large area: the safe register only, GM-15).
            Material deck = EnsureMaterial(P("DeckMat"), RippleSurface);
            SetFloat(deck, "_Mode", 4f);
            SetFloat(deck, "_CellSize", 0.4f);
            SetFloat(deck, "_LineWidth", 0.012f);
            SetFloat(deck, "_SafeBand", 3f);
            SetFloat(deck, "_SafeLineGain", 2f);

            // The onion dome glows dome-red on the bass; the cathedral's mouldings ámbar on the safe low-mid (large areas).
            Material dome = EnsureMaterial(P("DomeMat"), NeonUnlit);
            SetColor(dome, "_BaseColor", Hex("#1C0604"));
            SetFloat(dome, "_EmissionSource", 2f);
            SetColor(dome, "_EmissionColor", Hex(Layout.Palette.Dome));
            SetFloat(dome, "_EmissionBase", 0.2f);
            SetFloat(dome, "_EmissionGain", 0.8f);
            SetFloat(dome, "_UseSafeRegister", 1f);
            SetFloat(dome, "_SafeChannel", 0f);

            Material cathedral = EnsureMaterial(P("CathedralMat"), NeonUnlit);
            SetColor(cathedral, "_BaseColor", Hex("#1A1206"));
            SetFloat(cathedral, "_EmissionSource", 2f);
            SetColor(cathedral, "_EmissionColor", Hex(Layout.Palette.Ambar));
            SetFloat(cathedral, "_EmissionBase", 0.12f);
            SetFloat(cathedral, "_EmissionGain", 0.6f);
            SetFloat(cathedral, "_UseSafeRegister", 1f);
            SetFloat(cathedral, "_SafeChannel", 1f);
            SetFloat(cathedral, "_RimPower", 2f);
            SetKeyword(cathedral, "_Rim", "_NM_RIM", true);

            // The garland's flowers light with their pitch classes (GM-19); the castillo's wheels in rosa on the onsets.
            Material garland = EnsureMaterial(P("GarlandMat"), NeonUnlit);
            SetColor(garland, "_BaseColor", Hex("#100308"));
            SetFloat(garland, "_EmissionSource", 0f);
            SetFloat(garland, "_EmissionBase", 0.3f);
            SetFloat(garland, "_EmissionGain", 1.2f);

            Material castillo = EnsureMaterial(P("CastilloMat"), NeonUnlit);
            SetColor(castillo, "_BaseColor", Hex("#120A04"));
            SetFloat(castillo, "_EmissionSource", 2f);
            SetColor(castillo, "_EmissionColor", Hex(Layout.Palette.Rosa));
            SetFloat(castillo, "_EmissionBase", 0.15f);
            SetFloat(castillo, "_EmissionGain", 0.8f);
            SetFloat(castillo, "_RimPower", 2f);
            SetKeyword(castillo, "_Rim", "_NM_RIM", true);

            Material ground = EnsureMaterial(P("PlazaMat"), RippleSurface);
            SetFloat(ground, "_Mode", 3f);

            Material sky = EnsureMaterial(P("SkyMat"), SkyShader);
            SetFloat(sky, "_StarDensity", 0.45f);
        }

        // ---------------------------------------------------------------- scene

        static void BuildScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(KioscoScenePath);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            // Load assets only now: opening a scene in Single mode unloads unreferenced assets.
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            var config = AssetDatabase.LoadAssetAtPath<KioscoConfig>(KioscoConfigPath);

            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            ScenarioRoot scenarioRoot = SetupUtils.EnsureComponent<ScenarioRoot>(root);
            SetupUtils.Wire(scenarioRoot, "_definition", catalog.Get(ScenarioId.Kiosco));
            if (HasWorld(root))
            {
                Transform replaced = root.transform.Find("Generated");
                if (replaced != null) Object.DestroyImmediate(replaced.gameObject);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                return;
            }

            GameObject generated = SetupUtils.EnsureChild(root, "Generated");
            RemoveUnexpectedChildren(generated, new HashSet<string>(GrayBoxPieces));

            // Until the feature's second part bakes the plaza, NM_Lit's probe path (the marimba) sees the standalone's ambient.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = config.AmbientSky;
            RenderSettings.ambientEquatorColor = Color.Lerp(config.AmbientSky, config.AmbientGround, 0.5f);
            RenderSettings.ambientGroundColor = config.AmbientGround;
            RenderSettings.ambientIntensity = config.AmbientIntensity;

            Material plaster = LoadMaterial(P("PlasterMat"));
            Material iron = LoadMaterial(P("IronMat"));
            StaticMeshObject(generated, "Deck", Vector3.zero, Quaternion.identity, LoadMesh(P("Deck")), plaster);
            StaticMeshObject(generated, "DeckTop", Vector3.zero, Quaternion.identity, LoadMesh(P("DeckTop")), LoadMaterial(P("DeckMat")));
            StaticMeshObject(generated, "Railing", Vector3.zero, Quaternion.identity, LoadMesh(P("Railing")), iron);
            StaticMeshObject(generated, "Columns", Vector3.zero, Quaternion.identity, LoadMesh(P("Columns")), iron);
            StaticMeshObject(generated, "Roof", Vector3.zero, Quaternion.identity, LoadMesh(P("Roof")), iron);
            StaticMeshObject(generated, "Dome", Vector3.zero, Quaternion.identity, LoadMesh(P("Dome")), LoadMaterial(P("DomeMat")));
            StaticMeshObject(generated, "Body", Vector3.zero, Quaternion.identity, LoadMesh(P("Body")), plaster);
            StaticMeshObject(generated, "Plinth", Vector3.zero, Quaternion.identity, LoadMesh(P("Plinth")), plaster);
            StaticMeshObject(generated, "Plaza", Vector3.zero, Quaternion.identity, LoadMesh(P("Plaza")), LoadMaterial(P("PlazaMat")));
            StaticMeshObject(generated, "Garland", Vector3.zero, Quaternion.identity, LoadMesh(P("Garland")), LoadMaterial(P("GarlandMat")));
            StaticMeshObject(generated, "Cathedral", Vector3.zero, Quaternion.identity, LoadMesh(P("Cathedral")), LoadMaterial(P("CathedralMat")));
            StaticMeshObject(generated, "Castillo", Vector3.zero, Quaternion.identity, LoadMesh(P("Castillo")), LoadMaterial(P("CastilloMat")));
            StaticMeshObject(generated, "Portales", Vector3.zero, Quaternion.identity, LoadMesh(P("Portales")), plaster);
            StaticMeshObject(generated, "Trees", Vector3.zero, Quaternion.identity, LoadMesh(P("Trees")), iron);
            StaticMeshObject(generated, "Sky", Vector3.zero, Quaternion.identity, LoadMesh(P("Sky")), LoadMaterial(P("SkyMat")));

            WireArray(scenarioRoot, "_reactors", Array.Empty<Object>());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
