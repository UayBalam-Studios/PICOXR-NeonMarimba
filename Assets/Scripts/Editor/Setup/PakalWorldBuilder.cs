using System;
using System.Collections.Generic;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.Pakal;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = UayBalam.NeonMarimba.Scenarios.Pakal.PakalLayout;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Builds Scenario_Pakal's World from the Pakal kit (PRD GM-30, 5.2, 5.7; Phases 15–16), group by group under
    /// ScenarioRoot/World: each kit module (built in place by Blender, in world space) under its NM_Lit material
    /// (<see cref="SelvaMaterials"/> by area), static and lightmapped unless noted; the moving pieces at their anchors,
    /// probe-lit or additive (NM_Glow), moved by Phase 16's components (the mask floating, swaying and breathing on its pivot,
    /// the scanner sweeping, the scan sheet and the bust's ring travelling, the motes and smoke drifting, the lords' cones
    /// pumping, the Ascension Surge); the console's spectrum and scope (<see cref="ScopeFeed"/>); the plaque's and labels'
    /// words (TextMeshPro, Chakra Petch); the twelve baked lights; the probes; and the light pools
    /// (<see cref="LightPoolsView"/>). Every object updates in place by name. Idempotent.
    /// </summary>
    public static class PakalWorldBuilder
    {
        public const string Area = "Pakal";
        const string GlowShader = "NeonMarimba/NM_Glow";
        const string FontPath = "Assets/Art/UI/Fonts/UI_ChakraPetch-Bold SDF.asset";

        /// <summary>The kit's scripts (kit/Pakal), in build order.</summary>
        public static readonly string[] Kits =
        {
            "PakalVault", "PakalGlyphs", "PakalDais", "PakalSarcophagus", "PakalLid", "PakalLords", "PakalBeams", "PakalStair",
            "PakalSky", "PakalScaffold", "PakalConsole", "PakalMask", "PakalRelics", "PakalIncensarios", "PakalDoor", "PakalHead",
            "PakalMotion",
        };

        /// <summary>One static module: its kit, module, World group, material and lightmap scale (× the near density).</summary>
        public readonly struct Placement
        {
            public readonly string Kit, Module, Group, Material;
            public readonly float LightmapScale;

            public Placement(string kit, string module, string group, string material, float lightmapScale)
            {
                Kit = kit;
                Module = module;
                Group = group;
                Material = material;
                LightmapScale = lightmapScale;
            }
        }

        const float Far = 0.33f, Mid = 0.5f, Near = 1f, Deck = 2f;

        /// <summary>The static modules (lightmapped NM_Lit unless the material says otherwise).</summary>
        public static readonly Placement[] Static =
        {
            new("PakalVault", "Walls", "Vault", "AR_PakalStone", Far), new("PakalVault", "Floor", "Vault", "AR_PakalFloor", Near),
            new("PakalVault", "Trays", "Vault", "AR_PakalIndustrial", Mid), new("PakalVault", "TrayLeds", "Vault", "AR_PakalFlow", Mid),
            new("PakalGlyphs", "Bands", "Glyphs", "AR_PakalBand", Mid), new("PakalGlyphs", "Panels", "Glyphs", "AR_PakalPanels", Mid),
            new("PakalGlyphs", "Ring", "Glyphs", "AR_PakalSigns", Near), new("PakalGlyphs", "RingLines", "Glyphs", "AR_PakalLines", Near),
            new("PakalGlyphs", "Plaques", "Glyphs", "AR_PakalSigns", Near),
            new("PakalDais", "DaisTop", "Dais", "AR_PakalDais", Deck), new("PakalDais", "DaisFrieze", "Dais", "AR_PakalFrieze", Near),
            new("PakalDais", "DaisEdges", "Dais", "AR_PakalLines", Near),
            new("PakalSarcophagus", "Tiers", "Sarcophagus", "AR_PakalStone", Near),
            new("PakalSarcophagus", "Box", "Sarcophagus", "AR_PakalBasalt", Near),
            new("PakalSarcophagus", "Bed", "Sarcophagus", "AR_PakalCinnabar", Near),
            new("PakalSarcophagus", "Plaque", "Sarcophagus", "AR_PakalSigns", Near),
            new("PakalSarcophagus", "Neon", "Sarcophagus", "AR_PakalLines", Near),
            new("PakalLid", "Lid", "Lid", "AR_PakalLid", Near), new("PakalLid", "LidBody", "Lid", "AR_PakalBasalt", Near),
            new("PakalLid", "Cradle", "Lid", "AR_PakalIndustrial", Mid),
            new("PakalLords", "Niches", "Lords", "AR_PakalStone", Mid), new("PakalLords", "Recesses", "Lords", "AR_PakalNiches", Mid),
            new("PakalLords", "LordsA", "Lords", "AR_PakalLordsA", Mid), new("PakalLords", "LordsB", "Lords", "AR_PakalLordsB", Mid),
            new("PakalLords", "LordsC", "Lords", "AR_PakalLordsC", Mid), new("PakalLords", "Friezes", "Lords", "AR_PakalFrieze", Mid),
            new("PakalBeams", "Stone", "Beams", "AR_PakalStone", Far), new("PakalBeams", "Steel", "Beams", "AR_PakalIndustrial", Far),
            new("PakalBeams", "Leds", "Beams", "AR_PakalLines", Far),
            new("PakalStair", "Stone", "Stair", "AR_PakalStone", Far), new("PakalStair", "Nosings", "Stair", "AR_PakalFlow", Far),
            new("PakalStair", "Duct", "Stair", "AR_PakalFlow", Mid), new("PakalStair", "DuctSteel", "Stair", "AR_PakalIndustrial", Mid),
            new("PakalScaffold", "Scaffold", "Scaffold", "AR_PakalIndustrial", Far),
            new("PakalConsole", "Console", "Console", "AR_PakalConsole", Near),
            new("PakalMask", "Projector", "Mask", "AR_PakalIndustrial", Far),
            new("PakalRelics", "Jade", "Relics", "AR_PakalJade", Near), new("PakalRelics", "Clay", "Relics", "AR_PakalClay", Near),
            new("PakalRelics", "Pedestals", "Relics", "AR_PakalBasalt", Near), new("PakalRelics", "Metal", "Relics", "AR_PakalIndustrial", Near),
            new("PakalRelics", "Cases", "Relics", "AR_PakalLordsA", Near), new("PakalRelics", "Leds", "Relics", "AR_PakalLines", Near),
            new("PakalRelics", "Labels", "Relics", "AR_PakalSigns", Near), new("PakalRelics", "Wall", "Relics", "AR_PakalSigns", Near),
            new("PakalIncensarios", "Incensarios", "Incensarios", "AR_PakalClay", Near),
            new("PakalDoor", "Door", "Door", "AR_PakalStone", Mid), new("PakalDoor", "Supports", "Door", "AR_PakalIndustrial", Mid),
        };

        /// <summary>
        /// The additive glows that stay put (NM_Glow): kit, module, group, material. The lamps' cones (the beams' and the
        /// scaffold's) are merged into one renderer (<see cref="MergedGlow"/>): one transparent draw fewer (PERF-07).
        /// </summary>
        static readonly (string Kit, string Module, string Group, string Material)[] StaticGlows =
        {
            ("PakalBeams", "Halos", "Beams", "AR_PakalHalo"), ("PakalSky", "MoonShaft", "Stair", "AR_PakalMoonShaft"),
            ("PakalRelics", "Glass", "Relics", "AR_PakalGlass"),
        };

        const string MergedFolder = "Assets/Art/Meshes/Pakal/Merged";

        /// <summary>Glow materials Phase 16 merged away (the mask's shell and spools are AR_PakalMaskAccents).</summary>
        static readonly string[] RetiredMaterials = { "AR_PakalMaskShell", "AR_PakalMaskSpools" };

        // ---------------------------------------------------------------- materials

        /// <summary>The inscription panels' foot on the far wall (GM-30: panels y 1.2–6.6).</summary>
        const float PanelsFoot = 1.2f;

        /// <summary>SelvaTrim's display band (kit/Selva/_trim.py BANDS["display"]): the console's screens' v range.</summary>
        const float DisplayV0 = 0.28125f, DisplayV1 = 0.34375f;

        /// <summary>The crypt's NM_Lit materials (GM-30): texture set, mode, rows, options.</summary>
        static IEnumerable<SelvaMaterialSpec> LitSpecs(PakalConfig config)
        {
            static SelvaMaterialSpec Spec(string name, string set, params string[] rows) =>
                new() { Name = name, Area = Area, TextureSet = set, Rows = rows, Pools = true };

            var flowPulse = new PulseSpec { Axis = PulseSpec.PulseAxis.U, Match = StrikeMatch.Any, Gain = 3f, Slots = new Vector3(1f, 1f, 0f) };
            // The room answers every note (GM-30, after Phase 16), within GM-15: each strike's ripple spreads on through the
            // vault's stone as a sphere from the strike (thin arcs climbing the walls and corbels, meeting the floor's ring at
            // the walls' feet, fading toward the capstone; lifted for the fade by the time they reach the walls), and the large
            // emissive surfaces lean toward the notes' colours and swell as you play (the slow note tint), as Selva's world does.
            var roomTint = new TintSpec { Amount = config.RoomTintAmount, SwellLift = config.RoomSwellLift };
            SelvaMaterialSpec stone = Spec("AR_PakalStone", "PakalStone", "AR_PakalStone");
            stone.Ripples = true;
            stone.RippleGain = config.StoneRippleGain;
            stone.Ripples3D = true;
            yield return stone;
            yield return new SelvaMaterialSpec
            {
                Name = "AR_PakalFloor", Area = Area, TextureSet = "PakalFloor", Rows = new[] { "AR_PakalFloor" }, Ripples = true, Pools = true,
                Tint = roomTint,
            };
            yield return new SelvaMaterialSpec
            {
                Name = "AR_PakalDais", Area = Area, TextureSet = "PakalBasalt", Rows = new[] { "AR_PakalDais" }, Ripples = true, Pools = true,
            };
            yield return Spec("AR_PakalBasalt", "PakalBasalt", "AR_PakalBasalt");
            yield return Spec("AR_PakalFrieze", "PakalFrieze", "AR_PakalFrieze");
            // The lid floods with the KeyColor in the Surge, and fills from the maw (its pivot) to the bird as Intensity builds.
            yield return new SelvaMaterialSpec
            {
                Name = "AR_PakalLid", Area = Area, TextureSet = "PakalLid", Mode = EmissionMode.Zones, Pools = true,
                Rows = new[] { "AR_PakalLid_Maw", "AR_PakalLid_Pakal", "AR_PakalLid_Tree", "AR_PakalLid_Frame" },
                SurgeFlood = Vector4.one,
                Tint = new TintSpec
                {
                    Amount = 0f, SwellLift = 0f, FillBase = Layout.LidPivot.y, FillHeight = config.LidFillHeight, FillSoft = config.LidFillSoft,
                    FillBoost = config.LidFillBoost,
                },
            };
            yield return new SelvaMaterialSpec
            {
                Name = "AR_PakalBand", Area = Area, TextureSet = "PakalBand", Mode = EmissionMode.Zones, Pools = true,
                Rows = new[] { "AR_PakalBand_Presence", "AR_PakalBand_Brilliance", "AR_PakalBand_Click", "AR_PakalBand_Rms" },
                Tint = new TintSpec { Amount = config.RoomTintAmount, SwellLift = config.RoomSwellLift, Slots = Vector4.one },
            };
            yield return new SelvaMaterialSpec
            {
                Name = "AR_PakalPanels", Area = Area, TextureSet = "PakalPanels", Mode = EmissionMode.Zones, Pools = true,
                Rows = new[] { "AR_PakalPanels_LowMid", "AR_PakalPanels_Mid", "AR_PakalPanels_Presence", "AR_PakalPanels_Brilliance" },
                // …and fill from their foot (1.2 m) toward their top as Intensity builds, like the lid.
                Tint = new TintSpec
                {
                    Amount = config.RoomTintAmount, SwellLift = config.RoomSwellLift, Slots = Vector4.one, FillBase = PanelsFoot,
                    FillHeight = config.PanelFillHeight, FillSoft = config.PanelFillSoft, FillBoost = config.PanelFillBoost,
                },
            };
            yield return Slots("AR_PakalSigns", "PakalSigns", "AR_PakalLongCount", "AR_PakalDaySigns", "AR_PakalSteady");
            yield return Spec("AR_PakalCinnabar", "PakalCinnabar", "AR_PakalCinnabar");
            SelvaMaterialSpec flow = Slots("AR_PakalFlow", "PakalLeds", "AR_PakalTrays", "AR_PakalStairDuct");
            flow.Pulse = flowPulse;
            yield return flow;
            // Light runs out from the marimba along the beams' LED strips, the dais edges and the day-sign ring's lines (slot 1) at
            // every strike: by the distance from the deck, since their strips are box-mapped.
            SelvaMaterialSpec lines = Slots("AR_PakalLines", "PakalLeds", "AR_PakalLinesMid", "AR_PakalNeon", "AR_PakalWhiteLeds");
            lines.Pulse = new PulseSpec
                { Axis = PulseSpec.PulseAxis.DistanceFromDeck, Match = StrikeMatch.Any, Gain = 3f, Slots = new Vector3(1f, 0f, 0f) };
            yield return lines;
            yield return Slots("AR_PakalIndustrial", "Selva/SelvaTrim", "AR_PakalLamps", "AR_PakalDisplays");
            // The console: the spectrum in the lords' colours (G1–G6) on its left screen, the scope on its right (PakalConsole.py).
            SelvaMaterialSpec console = Slots("AR_PakalConsole", "Selva/SelvaTrim", "AR_PakalLamps", "AR_PakalDisplays");
            var lords = new Color[6];
            for (int bar = 0; bar < lords.Length; bar++) ColorUtility.TryParseHtmlString(Layout.LordColors[bar], out lords[bar]);
            ColorUtility.TryParseHtmlString(Layout.Palette.Jade, out Color trace);
            console.Equalizer = new EqualizerSpec
            {
                Rect = new Vector4(0f, 0.5f, DisplayV0, DisplayV1), Slots = new Vector3(0f, 1f, 0f), Gain = 3f, Palette = lords,
                ScopeRect = new Vector4(0.5f, 1f, DisplayV0, DisplayV1), ScopeColor = trace,
            };
            yield return console;
            SelvaMaterialSpec probe = Slots("AR_PakalIndustrialProbe", "Selva/SelvaTrim", "AR_PakalLamps", "AR_PakalDisplays");
            probe.Lightmapped = false;
            yield return probe;
            // The lords' rings and horn strips flood with the KeyColor in the Surge; their cones pump toward the vault's middle on
            // each strike of their lord's channel (TEXCOORD3, LordChannels; G7–G9 on every strike), a phase apart.
            var pump = new ReactSpec
            {
                Mode = ReactMode.Pump, Match = StrikeMatch.PerVertexOrAny, Amplitude = config.ConePump, Hz = config.ConePumpHz,
                Tau = config.ConePumpTau, Lag = 0.1f, VertexAxis = true,
            };
            foreach ((string name, string[] rows) in new[]
                     {
                         ("AR_PakalLordsA", new[] { "AR_PakalLord1", "AR_PakalLord2", "AR_PakalLord3" }),
                         ("AR_PakalLordsB", new[] { "AR_PakalLord4", "AR_PakalLord5", "AR_PakalLord6" }),
                         ("AR_PakalLordsC", new[] { "AR_PakalLord7", "AR_PakalLord8", "AR_PakalLord9" }),
                     })
            {
                SelvaMaterialSpec lordsSpec = Slots(name, "PakalLords", rows);
                lordsSpec.SurgeFlood = new Vector4(1f, 1f, 1f, 0f);
                lordsSpec.React = pump;
                yield return lordsSpec;
            }
            yield return Spec("AR_PakalNiches", "PakalNiches", "AR_PakalNiches");
            yield return Slots("AR_PakalJade", "PakalJade", "AR_PakalJadeOffering", "AR_PakalJadeDisplay");
            yield return Slots("AR_PakalClay", "PakalClay", "AR_PakalEmbers");
            SelvaMaterialSpec head = Spec("AR_PakalHead", "PakalHead", "AR_PakalHead");
            head.Lightmapped = false;
            yield return head;
            yield return new SelvaMaterialSpec
            {
                Name = "AR_PakalSky", Area = Area, TextureSet = "PakalSky", Rows = new[] { "AR_PakalSky" }, Lightmapped = false, FogScale = 0f,
                MetaEmissionScale = 0f,
            };
        }

        static SelvaMaterialSpec Slots(string name, string set, params string[] rows) =>
            new() { Name = name, Area = Area, TextureSet = set, Mode = EmissionMode.Slots, Rows = rows, Pools = true };

        /// <summary>The crypt's additive glows (NM_Glow), after the standalone's additive materials.</summary>
        static Dictionary<string, Material> BuildGlows(PakalConfig config)
        {
            var glows = new Dictionary<string, Material>();
            Material Glow(string name, string hex, float intensity, int shape, int channel = -1, float channelBase = 1f, float gain = 0f,
                float alongFade = 0f, int colorSource = 0, bool vertexChannel = false, int acrossAxis = 0, float endSoftness = 0f,
                Vector3 drift = default, bool surge = false, bool surgeRise = false, float surgeBoost = 0f)
            {
                SetupUtils.EnsureFolder(SelvaMaterials.FolderOf(Area));
                Material material = SetupUtils.EnsureMaterial(SelvaMaterials.MaterialPath(Area, name), GlowShader);
                ColorUtility.TryParseHtmlString(hex, out Color tint);
                ScenarioSetupUtils.SetColor(material, "_Tint", tint);
                ScenarioSetupUtils.SetFloat(material, "_ColorSource", colorSource);
                ScenarioSetupUtils.SetFloat(material, "_Shape", shape);
                ScenarioSetupUtils.SetFloat(material, "_Intensity", intensity);
                ScenarioSetupUtils.SetFloat(material, "_Channel", channel);
                ScenarioSetupUtils.SetFloat(material, "_VertexChannel", vertexChannel ? 1f : 0f);
                ScenarioSetupUtils.SetFloat(material, "_ChannelBase", channelBase);
                ScenarioSetupUtils.SetFloat(material, "_ChannelGain", gain);
                ScenarioSetupUtils.SetFloat(material, "_AlongFade", alongFade);
                ScenarioSetupUtils.SetFloat(material, "_AcrossAxis", acrossAxis);
                ScenarioSetupUtils.SetFloat(material, "_Softness", 0.5f);
                ScenarioSetupUtils.SetFloat(material, "_EndSoftness", endSoftness);
                ScenarioSetupUtils.SetFloat(material, "_Fog", 1f);
                ScenarioSetupUtils.SetFloat(material, "_FogScale", 1f);
                var driftVector = new Vector4(drift.x, drift.y, drift.z, 0f);
                if (material.GetVector("_Drift") != driftVector) material.SetVector("_Drift", driftVector);
                ScenarioSetupUtils.SetFloat(material, "_SurgeDrive", surge ? 1f : 0f);
                ScenarioSetupUtils.SetFloat(material, "_SurgeAlpha", config.SurgeGlowAlpha);
                ScenarioSetupUtils.SetFloat(material, "_SurgeRise", surgeRise ? 1f : 0f);
                ScenarioSetupUtils.SetFloat(material, "_SurgeBoost", surgeBoost);
                EditorUtility.SetDirty(material);
                glows[name] = material;
                return material;
            }

            const int Strip = 0, Round = 1, Flat = 3;
            // The mask's tiles: jade leaning to their pitch class's colour (strength 0.55 → 4.5, crypt.js's Mask_PC). Its shell
            // eyes (onset, 0.7 → 3.5) and ear spools (click, 0.8 → 4) share one material: their channels in UV1, their colours
            // (the shell's × 0.875, for its lower range) in the vertices (MergedGlow).
            Glow("AR_PakalMaskTiles", "#1EF5A8", 1f, Flat, 8, 0.55f, 3.95f, colorSource: 4, vertexChannel: true);
            Glow("AR_PakalMaskAccents", "#FFFFFF", 1f, Flat, -1, 0.8f, 3.2f, vertexChannel: true);
            foreach (string retired in RetiredMaterials)
            {
                string path = SelvaMaterials.MaterialPath(Area, retired);
                if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            }
            Glow("AR_PakalHolo", "#1EF5A8", 1f, Flat, 2, 0.18f, 0.52f, alongFade: 1f, surgeBoost: config.HoloSurgeBoost);
            // The lamps' cones: fainter than the standalone's 0.12, which its bloom spreads; the nearest hang over the dais.
            Glow("AR_PakalShaft", "#FFD9A0", 0.05f, Flat, alongFade: 1f, endSoftness: 0.25f);
            Glow("AR_PakalMoonShaft", "#8FB8FF", 0.1f, Strip, alongFade: 1f);
            Glow("AR_PakalHalo", "#FFCF8A", 0.6f, Round);
            Glow("AR_PakalGlass", "#99D9CC", 0.04f, Flat);
            Glow("AR_PakalScanSheet", "#FF6A4A", 1f, Flat, 3, 0.8f, 1.8f, alongFade: 1f);
            Glow("AR_PakalScannerLens", "#FF3A1F", 1f, Flat, 5, 1.5f, 4.5f);
            Glow("AR_PakalScannerBeam", "#FF3A1F", 1f, Strip, 3, 0.22f, 0.98f, alongFade: 1f);
            // Phase 16: the motes (rms) and the copal smoke drift; the bust's scan ring (presence); the Ascension's lights in the
            // KeyColor, the lords' beams filling up the corbels with the envelope and the column climbing the stairway.
            Glow("AR_PakalMotes", "#FFB38A", 1f, Flat, ChannelState.Rms, 0.8f, 2.2f, drift: config.MotesDrift);
            Glow("AR_PakalSmoke", "#D8C9A8", 0.22f, Flat, drift: config.SmokeDrift);
            Glow("AR_PakalBustScan", "#1EF5A8", 1f, Flat, ChannelState.BandPresence, 1f, 2.5f);
            Glow("AR_PakalSurgeBeams", "#FFFFFF", 1.4f, Strip, colorSource: 1, surge: true, surgeRise: true);
            Glow("AR_PakalAscent", "#FFFFFF", 0.9f, Strip, alongFade: 0.7f, colorSource: 1, endSoftness: 0.15f, surge: true);
            return glows;
        }

        // ---------------------------------------------------------------- the world

        public static void Build(GameObject world, PakalConfig config, ReactiveMaterialTable table)
        {
            var materials = new Dictionary<string, Material>();
            foreach (SelvaMaterialSpec spec in LitSpecs(config)) materials[spec.Name] = SelvaMaterials.Build(spec, table);
            foreach (KeyValuePair<string, Material> glow in BuildGlows(config)) materials[glow.Key] = glow.Value;

            var kits = new Dictionary<string, Dictionary<string, ArtMeshBaker.BakedModule>>();
            foreach (string kit in Kits) kits[kit] = ArtMeshBaker.BakeKit(Area, kit, kit == "PakalLords" ? LordChannels(table) : null);

            var groups = new Dictionary<string, GameObject>();
            GameObject Group(string name)
            {
                if (groups.TryGetValue(name, out GameObject group)) return group;
                group = SetupUtils.EnsureChild(world, name);
                group.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                group.transform.localScale = Vector3.one;
                groups[name] = group;
                return group;
            }

            var expected = new Dictionary<string, HashSet<string>>();
            void Expect(string group, string child)
            {
                if (!expected.TryGetValue(group, out HashSet<string> set)) expected[group] = set = new HashSet<string>();
                set.Add(child);
            }

            float scaleBase = 1f / config.NearTexelsPerMeter;
            foreach (Placement p in Static)
            {
                string name = $"{p.Kit}_{p.Module}";
                SelvaWorldBuilder.WorldRenderer(Group(p.Group), name, Module(kits, p.Kit, p.Module).Lod0, materials[p.Material],
                    Mathf.Max(p.LightmapScale, config.FarTexelsPerMeter * scaleBase));
                Expect(p.Group, name);
            }

            foreach ((string kit, string module, string group, string material) in StaticGlows)
            {
                string name = $"{kit}_{module}";
                GlowRenderer(Group(group), name, Module(kits, kit, module).Lod0, materials[material]);
                Expect(group, name);
            }

            Mesh shafts = MergedGlow("Pakal_Shafts", (Module(kits, "PakalBeams", "Shafts").Lod0, -1, Color.white),
                (Module(kits, "PakalScaffold", "Shafts").Lod0, -1, Color.white));
            GlowRenderer(Group("Beams"), "Pakal_Shafts", shafts, materials["AR_PakalShaft"]);
            Expect("Beams", "Pakal_Shafts");

            Unlit(Group("Stair"), "PakalSky_Sky", Module(kits, "PakalSky", "Sky").Lod0, materials["AR_PakalSky"]);
            Expect("Stair", "PakalSky_Sky");

            // The mask (GM-19): its tiles, shell, spools and cone on its pivot, leaning back 0.1 rad as in the standalone (a
            // standalone rotation about x by a is −a in Unity's mirrored frame). The pivot floats, sways and, in Idle, breathes.
            GameObject maskPivot = Pivot(Group("Mask"), "MaskPivot", Anchor(Module(kits, "PakalMask", "Tiles")), Quaternion.identity);
            Expect("Mask", maskPivot.name);
            Quaternion maskTilt = Quaternion.Euler(0.1f * Mathf.Rad2Deg, 0f, 0f);
            ColorUtility.TryParseHtmlString("#E8FFF6", out Color shell);
            ColorUtility.TryParseHtmlString(Layout.Palette.Jade, out Color jade);
            Color shellColor = shell.linear * 0.875f;
            shellColor.a = 1f; // NM_Glow multiplies by the vertex alpha too
            Mesh accents = MergedGlow("PakalMask_Accents", (Module(kits, "PakalMask", "Shell").Lod0, ChannelState.Onset, shellColor),
                (Module(kits, "PakalMask", "Spools").Lod0, ChannelState.BandClick, jade.linear));
            foreach ((string name, Mesh mesh, string material) in new[]
                     {
                         ("PakalMask_Tiles", Module(kits, "PakalMask", "Tiles").Lod0, "AR_PakalMaskTiles"),
                         ("PakalMask_Accents", accents, "AR_PakalMaskAccents"),
                         ("PakalMask_Holo", Module(kits, "PakalMask", "Holo").Lod0, "AR_PakalHolo"),
                     })
            {
                GameObject go = GlowRenderer(maskPivot, name, mesh, materials[material]);
                go.transform.SetLocalPositionAndRotation(Vector3.zero, maskTilt);
            }

            ScenarioSetupUtils.RemoveUnexpectedChildren(maskPivot, new HashSet<string> { "PakalMask_Tiles", "PakalMask_Accents", "PakalMask_Holo" });
            Configure(SetupUtils.EnsureComponent<SinusoidSlide>(maskPivot),
                slide => slide.Configure(Vector3.up, config.MaskFloat, config.MaskFloatHz, 0f, MotionCurves.Wave.Sine));
            Configure(SetupUtils.EnsureComponent<SinusoidSweep>(maskPivot),
                sweep => sweep.Configure(Vector3.up, config.MaskSwayDegrees, config.MaskSwayHz, 0f));
            Configure(SetupUtils.EnsureComponent<IdleScaleBreath>(maskPivot),
                breath => breath.Configure(config.MaskBreathScale, config.MaskBreathPeriod));

            // The scanner on the scaffold, on a pivot turned toward the lid (its front is the model's −Z), sweeping ±6°.
            ArtMeshBaker.BakedModule scannerBody = Module(kits, "PakalScaffold", "Scanner");
            Vector3 scannerAt = Anchor(scannerBody);
            Vector3 toLid = Layout.ScannerAim - scannerAt;
            Quaternion scannerFacing = Quaternion.Euler(0f, Mathf.Atan2(toLid.x, toLid.z) * Mathf.Rad2Deg + 180f, 0f);
            GameObject scannerPivot = Pivot(Group("Scaffold"), "ScannerPivot", scannerAt, scannerFacing);
            Expect("Scaffold", scannerPivot.name);
            GameObject body = ProbeRenderer(scannerPivot, "PakalScaffold_Scanner", scannerBody.Lod0, materials["AR_PakalIndustrialProbe"]);
            body.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach ((string module, string material) in new[] { ("ScannerLens", "AR_PakalScannerLens"), ("ScannerBeam", "AR_PakalScannerBeam") })
                GlowRenderer(scannerPivot, $"PakalScaffold_{module}", Module(kits, "PakalScaffold", module).Lod0, materials[material]);
            ScenarioSetupUtils.RemoveUnexpectedChildren(scannerPivot,
                new HashSet<string> { "PakalScaffold_Scanner", "PakalScaffold_ScannerLens", "PakalScaffold_ScannerBeam" });
            Configure(SetupUtils.EnsureComponent<SinusoidSweep>(scannerPivot),
                sweep => sweep.Configure(Vector3.up, config.ScannerSweepDegrees, config.ScannerSweepHz, 0f));

            // The scan sheet travels the cinnabar bed.
            ArtMeshBaker.BakedModule sheet = Module(kits, "PakalSarcophagus", "ScanSheet");
            GameObject scan = GlowRenderer(Group("Sarcophagus"), "PakalSarcophagus_ScanSheet", sheet.Lod0, materials["AR_PakalScanSheet"]);
            scan.transform.SetLocalPositionAndRotation(Anchor(sheet), Quaternion.identity);
            Configure(SetupUtils.EnsureComponent<SinusoidSlide>(scan),
                slide => slide.Configure(Vector3.forward, config.ScanSheetTravel, config.ScanSheetHz, 0f, MotionCurves.Wave.Sine));
            Expect("Sarcophagus", scan.name);

            BuildMotion(kits, materials, config, Group, Expect);

            // The stucco head on its plinth's rod, 1.3× life, facing the marimba; probe-lit (its parts overlap: PakalHead.py).
            ArtMeshBaker.BakedModule head = Module(kits, "PakalHead", "Head");
            GameObject headObject = ProbeRenderer(Group("Head"), "PakalHead_Head", head.Lod0, materials["AR_PakalHead"]);
            headObject.transform.SetLocalPositionAndRotation(Anchor(head), Quaternion.Euler(0f, Layout.BustYawDegrees, 0f));
            headObject.transform.localScale = Vector3.one * Layout.BustScale;
            Expect("Head", headObject.name);

            BuildText(Group("Sarcophagus"), Group("Relics"), Expect);
            foreach (KeyValuePair<string, HashSet<string>> pair in expected) ScenarioSetupUtils.RemoveUnexpectedChildren(groups[pair.Key], pair.Value);

            BuildLights(world, config);
            BuildProbes(world, scannerAt, Anchor(head));
            LightPoolsView pools = SetupUtils.EnsureComponent<LightPoolsView>(world);
            SetupUtils.Wire(pools, "_config", config);
            SetupUtils.Wire(SetupUtils.EnsureComponent<ScopeFeed>(world), "_config", config);
            var expectedGroups = new HashSet<string>(groups.Keys) { "Lighting" };
            ScenarioSetupUtils.RemoveUnexpectedChildren(world, expectedGroups);
        }

        static ArtMeshBaker.BakedModule Module(Dictionary<string, Dictionary<string, ArtMeshBaker.BakedModule>> kits, string kit, string module)
        {
            if (!kits[kit].TryGetValue(module, out ArtMeshBaker.BakedModule baked))
                throw new InvalidOperationException($"[Setup] {kit} has no module {module}. Build the art first (docs/ART_PIPELINE.md).");
            return baked;
        }

        static Vector3 Anchor(ArtMeshBaker.BakedModule module)
        {
            if (module.Anchors.Length == 0) throw new InvalidOperationException($"[Setup] {module.Name} has no anchor.");
            return module.Anchors[0];
        }

        /// <summary>
        /// Phase 16's moving lights (kit/Pakal/PakalMotion.py): the motes over the sarcophagus and the copal smoke (NM_Glow
        /// drift), the bust's scan ring rising and falling, and the Ascension Surge's lords' beams and stairway column, shown
        /// only during a Surge.
        /// </summary>
        static void BuildMotion(Dictionary<string, Dictionary<string, ArtMeshBaker.BakedModule>> kits, Dictionary<string, Material> materials,
            PakalConfig config, Func<string, GameObject> group, Action<string, string> expect)
        {
            GameObject motes = GlowRenderer(group("Sarcophagus"), "PakalMotion_Motes", Module(kits, "PakalMotion", "Motes").Lod0,
                materials["AR_PakalMotes"]);
            expect("Sarcophagus", motes.name);
            GameObject smoke = GlowRenderer(group("Incensarios"), "PakalMotion_Smoke", Module(kits, "PakalMotion", "Smoke").Lod0,
                materials["AR_PakalSmoke"]);
            expect("Incensarios", smoke.name);

            ArtMeshBaker.BakedModule ring = Module(kits, "PakalMotion", "BustScan");
            GameObject scan = GlowRenderer(group("Head"), "PakalMotion_BustScan", ring.Lod0, materials["AR_PakalBustScan"]);
            scan.transform.SetLocalPositionAndRotation(Anchor(ring), Quaternion.identity);
            Configure(SetupUtils.EnsureComponent<SinusoidSlide>(scan),
                slide => slide.Configure(Vector3.up, config.BustScanRise, config.BustScanHz, 0f, MotionCurves.Wave.Rise));
            expect("Head", scan.name);

            GameObject beams = GlowRenderer(group("Lords"), "PakalMotion_SurgeBeams", Module(kits, "PakalMotion", "SurgeBeams").Lod0,
                materials["AR_PakalSurgeBeams"]);
            var beamsRenderer = beams.GetComponent<MeshRenderer>();
            beamsRenderer.enabled = false; // SurgeSetPiece shows them during a Surge
            ScenarioSetupUtils.WireArray(SetupUtils.EnsureComponent<SurgeSetPiece>(beams), "_renderers", new Object[] { beamsRenderer });
            expect("Lords", beams.name);

            ArtMeshBaker.BakedModule column = Module(kits, "PakalMotion", "Ascent");
            GameObject ascent = GlowRenderer(group("Stair"), "PakalMotion_Ascent", column.Lod0, materials["AR_PakalAscent"]);
            Vector3 foot = Anchor(column);
            ascent.transform.SetLocalPositionAndRotation(foot, Quaternion.identity);
            var ascentRenderer = ascent.GetComponent<MeshRenderer>();
            ascentRenderer.enabled = false;
            StairAscent climb = SetupUtils.EnsureComponent<StairAscent>(ascent);
            ScenarioSetupUtils.WireArray(climb, "_renderers", new Object[] { ascentRenderer });
            SetupUtils.Wire(climb, "_config", config);
            var serialized = new SerializedObject(climb);
            serialized.FindProperty("_foot").vector3Value = foot;
            serialized.FindProperty("_top").vector3Value = new Vector3(0f, Layout.StairTop, Layout.StairZ1);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            expect("Stair", ascent.name);
        }

        /// <summary>
        /// TEXCOORD3 for the lords' meshes (Unity writes every reactive channel): x the channel of the lord a vertex belongs to
        /// (the nearest, from the table's AR_PakalLord rows), zw the way that lord faces (x, z), for NM_Lit's pump.
        /// </summary>
        static Func<string, Action<Mesh>> LordChannels(ReactiveMaterialTable table)
        {
            var channels = new int[Layout.LordCount];
            for (int k = 0; k < channels.Length; k++)
            {
                if (!table.TryGet($"AR_PakalLord{k + 1}", out ReactiveMaterialTable.Entry row))
                    throw new InvalidOperationException($"[Setup] The reactive table has no AR_PakalLord{k + 1} row (Phase 15).");
                channels[k] = row.Channel;
            }

            return module => module.StartsWith("Lords", StringComparison.Ordinal) ? mesh => WriteLordChannels(mesh, channels) : null;
        }

        static void WriteLordChannels(Mesh mesh, int[] channels)
        {
            Vector3[] vertices = mesh.vertices;
            var data = new List<Vector4>(vertices.Length);
            foreach (Vector3 v in vertices)
            {
                int lord = NearestLord(v);
                float yaw = Layout.LordYaw(lord) * Mathf.Deg2Rad;
                data.Add(new Vector4(channels[lord], 0f, Mathf.Sin(yaw), Mathf.Cos(yaw)));
            }

            mesh.SetUVs(3, data);
        }

        /// <summary>The lord nearest a point, across the floor (x, z).</summary>
        public static int NearestLord(Vector3 position)
        {
            int nearest = 0;
            float best = float.MaxValue;
            for (int k = 0; k < Layout.LordCount; k++)
            {
                Vector3 at = Layout.Lord(k);
                float d = new Vector2(position.x - at.x, position.z - at.z).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                nearest = k;
            }

            return nearest;
        }

        /// <summary>
        /// Glow modules merged into one mesh (Meshes/Pakal/Merged/&lt;name&gt;.asset, updated in place), each part's channel in
        /// UV1.x (NM_Glow's per-vertex channel; −1 none) and its colour (linear) on its vertices' colour.
        /// </summary>
        static Mesh MergedGlow(string name, params (Mesh Mesh, int Channel, Color Color)[] parts)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv0 = new List<Vector2>();
            var uv1 = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            var sourceUv = new List<Vector2>();
            var sourceColors = new List<Color>();
            foreach ((Mesh mesh, int channel, Color color) in parts)
            {
                int offset = vertices.Count;
                Vector3[] positions = mesh.vertices;
                Vector3[] sourceNormals = mesh.normals;
                mesh.GetUVs(0, sourceUv);
                mesh.GetColors(sourceColors);
                for (int v = 0; v < positions.Length; v++)
                {
                    vertices.Add(positions[v]);
                    normals.Add(v < sourceNormals.Length ? sourceNormals[v] : Vector3.up);
                    uv0.Add(v < sourceUv.Count ? sourceUv[v] : Vector2.zero);
                    uv1.Add(new Vector2(channel, 0f));
                    colors.Add((v < sourceColors.Count ? sourceColors[v] : Color.white) * color);
                }

                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    foreach (int index in mesh.GetTriangles(sub)) triangles.Add(offset + index);
            }

            var merged = new Mesh { name = name };
            merged.SetVertices(vertices);
            merged.SetNormals(normals);
            merged.SetUVs(0, uv0);
            merged.SetUVs(1, uv1);
            merged.SetColors(colors);
            merged.SetTriangles(triangles, 0);
            merged.RecalculateBounds();
            Mesh saved = SetupUtils.SaveMeshAsset(merged, $"{MergedFolder}/{name}.asset");
            if (saved != merged) Object.DestroyImmediate(merged);
            return saved;
        }

        /// <summary>An empty transform the moving pieces hang from.</summary>
        static GameObject Pivot(GameObject parent, string name, Vector3 position, Quaternion rotation)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one;
            GameObjectUtility.SetStaticEditorFlags(go, 0);
            return go;
        }

        static void Configure<T>(T component, Action<T> configure) where T : Component
        {
            configure(component);
            EditorUtility.SetDirty(component);
        }

        /// <summary>An additive NM_Glow renderer: no GI, no shadows, not static (Phase 16 moves some).</summary>
        static GameObject GlowRenderer(GameObject parent, string name, Mesh mesh, Material material)
        {
            GameObject go = Unlit(parent, name, mesh, material);
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            return go;
        }

        static GameObject Unlit(GameObject parent, string name, Mesh mesh, Material material)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.transform.localScale = Vector3.one;
            SetupUtils.EnsureComponent<MeshFilter>(go).sharedMesh = mesh;
            var renderer = SetupUtils.EnsureComponent<MeshRenderer>(go);
            SetupUtils.ConfigureUnlitRenderer(renderer, material);
            GameObjectUtility.SetStaticEditorFlags(go, 0);
            return go;
        }

        /// <summary>A renderer lit by the probes (it moves in Phase 16): no lightmap, no shadows, not static.</summary>
        static GameObject ProbeRenderer(GameObject parent, string name, Mesh mesh, Material material)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.transform.localScale = Vector3.one;
            SetupUtils.EnsureComponent<MeshFilter>(go).sharedMesh = mesh;
            var renderer = SetupUtils.EnsureComponent<MeshRenderer>(go);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.receiveGI = ReceiveGI.LightProbes;
            renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            GameObjectUtility.SetStaticEditorFlags(go, 0);
            EditorUtility.SetDirty(renderer);
            return go;
        }

        // ---------------------------------------------------------------- words (TextMeshPro, Chakra Petch)

        /// <summary>
        /// The Long Count plaque's words (its places' names, YAX, Pakal's name and the date) and the labels of the flight cases
        /// and the stucco head, as the standalone paints them; the glyphs themselves are in PakalSigns.
        /// </summary>
        static void BuildText(GameObject sarcophagus, GameObject relics, Action<string, string> expect)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null) throw new InvalidOperationException($"[Setup] Missing {FontPath}.");

            // The plaque: 1.6 × 0.8 m on the box's front (the standalone's 1024 × 512 canvas), facing the player.
            Vector3 plaque = Layout.LongCountPlaqueCenter;
            Vector3 At(float cx, float cy) => plaque + new Vector3(-0.8f + cx / 1024f * 1.6f, 0.4f - cy / 512f * 0.8f, -0.002f);
            string places = "<color=#FFB347><pos=6%>BAK'TUN<pos=26.5%>K'ATUN<pos=48%>TUN<pos=66%>WINAL<pos=87%>K'IN";
            Text(sarcophagus, font, "LongCountPlaces", places, At(512f, 268f), Quaternion.identity, new Vector2(1.55f, 0.06f), 0.034f,
                TextAlignmentOptions.Left);
            Text(sarcophagus, font, "LongCountMonth", "<color=#1EF5A8>YAX", At(700f, 372f), Quaternion.identity, new Vector2(0.3f, 0.12f),
                0.1f, TextAlignmentOptions.Center);
            Text(sarcophagus, font, "LongCountName", "<color=#F2EAD8>K'INICH JANAAB' PAKAL  ·  9.12.11.5.18  ·  683 CE", At(512f, 462f),
                Quaternion.identity, new Vector2(1.5f, 0.06f), 0.041f, TextAlignmentOptions.Center);
            foreach (string name in new[] { "LongCountPlaces", "LongCountMonth", "LongCountName" }) expect("Sarcophagus", name);

            for (int i = 0; i < Layout.FlightCases.Length; i++)
            {
                Layout.FlightCase c = Layout.FlightCases[i];
                Quaternion facing = Quaternion.Euler(0f, c.YawDegrees, 0f);
                float side = c.Width * 0.32f;
                Vector3 at = c.Base + facing * new Vector3(0f, c.Height * 0.2f + side * 0.5f, -(c.Depth * 0.5f + 0.004f));
                string label = "PAKAL · CRIPTA\n<size=55%>TEMPLO DE LAS INSCRIPCIONES</size>\n<color=#FF3A1F><size=75%>FRÁGIL";
                Text(relics, font, $"CaseLabel{i}", label, at, facing, new Vector2(side * 1.9f, side * 0.95f), side * 0.2f,
                    TextAlignmentOptions.Left);
                expect("Relics", $"CaseLabel{i}");
            }

            Quaternion bustFacing = Quaternion.Euler(0f, Layout.BustYawDegrees, 0f);
            Vector3 bustAt = Layout.BustPosition + bustFacing * new Vector3(0f, Layout.BustPlinth - 0.26f, -0.266f);
            string bust = "<color=#EFE8D6>K'INICH JANAAB' PAKAL</color>\n<size=58%><color=#B9C4BF>RETRATO EN ESTUCO · SIGLO VII\n" +
                          "HALLADO BAJO EL SARCÓFAGO · 1952";
            Text(relics, font, "BustLabel", bust, bustAt, bustFacing, new Vector2(0.38f, 0.19f), 0.03f, TextAlignmentOptions.Left);
            expect("Relics", "BustLabel");
        }

        static void Text(GameObject parent, TMP_FontAsset font, string name, string text, Vector3 position, Quaternion rotation, Vector2 size,
            float fontSize, TextAlignmentOptions alignment)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            var tmp = SetupUtils.EnsureComponent<TextMeshPro>(go);
            tmp.font = font;
            tmp.text = text;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.05f;
            tmp.fontSizeMax = fontSize * 10f;
            tmp.alignment = alignment;
            tmp.color = Color.white;
            tmp.richText = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = size;
            tmp.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            EditorUtility.SetDirty(tmp);
        }

        // ---------------------------------------------------------------- light

        /// <summary>
        /// PakalConfig's twelve point lights, all Baked (5.2), and the standalone's hemisphere ambient, which the bake carries into
        /// the lightmaps and probes.
        /// </summary>
        static void BuildLights(GameObject world, PakalConfig config)
        {
            GameObject lighting = SetupUtils.EnsureChild(world, "Lighting");
            GameObject lights = SetupUtils.EnsureChild(lighting, "Lights");
            lights.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var expected = new HashSet<string>();
            foreach (BakedPointLight point in config.PointLights)
            {
                GameObject go = SetupUtils.EnsureChild(lights, point.Name);
                go.transform.SetLocalPositionAndRotation(point.Position, Quaternion.identity);
                var light = SetupUtils.EnsureComponent<Light>(go);
                light.type = LightType.Point;
                light.lightmapBakeType = LightmapBakeType.Baked;
                light.color = point.Color;
                light.intensity = point.Intensity;
                light.range = point.Range;
                light.shadows = LightShadows.Soft;
                light.shadowRadius = 0.05f;
                EditorUtility.SetDirty(light);
                expected.Add(point.Name);
            }

            ScenarioSetupUtils.RemoveUnexpectedChildren(lights, expected);
            Color sky = config.AmbientSky * config.AmbientIntensity, ground = config.AmbientGround * config.AmbientIntensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = Color.Lerp(sky, ground, 0.5f);
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
        }

        /// <summary>
        /// Light probes on a 0.5 m grid over the dais up to 2.2 m (the marimba, the mallets), a box round each moving piece (the
        /// mask, the scanner, the stucco head), and one box reflection probe at the dais.
        /// </summary>
        static void BuildProbes(GameObject world, Vector3 scannerAt, Vector3 headAt)
        {
            GameObject lighting = SetupUtils.EnsureChild(world, "Lighting");
            GameObject probesObject = SetupUtils.EnsureChild(lighting, "LightProbes");
            var group = SetupUtils.EnsureComponent<LightProbeGroup>(probesObject);
            var positions = new List<Vector3>();
            float[] heights = { 0.3f, 0.8f, 1.3f, 1.8f, 2.2f };
            for (float x = -Layout.DaisHalfX; x <= Layout.DaisHalfX + 0.001f; x += 0.5f)
                for (float z = Layout.DaisZ0; z <= Layout.DaisZ1 + 0.001f; z += 0.5f)
                    foreach (float y in heights) positions.Add(new Vector3(x, y, z));
            void Box(Vector3 centre, float r)
            {
                for (int i = 0; i < 8; i++) positions.Add(centre + new Vector3((i & 1) == 0 ? -r : r, (i & 2) == 0 ? -r : r, (i & 4) == 0 ? -r : r));
            }

            Box(Layout.MaskPosition, 2f);
            Box(scannerAt, 0.8f);
            Box(headAt + Vector3.up * 0.15f, 0.45f);
            group.probePositions = positions.ToArray();

            GameObject reflectionObject = SetupUtils.EnsureChild(lighting, "ReflectionProbe");
            reflectionObject.transform.localPosition = new Vector3(0f, 1.2f, -0.6f);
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
