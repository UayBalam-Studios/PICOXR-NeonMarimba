using System;
using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.Kiosco;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = UayBalam.NeonMarimba.Scenarios.Kiosco.KioscoLayout;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Builds Scenario_Kiosco's World from the Kiosco kit (PRD GM-35, 5.2, 5.7; the Kiosco feature, part 2), group by group
    /// under ScenarioRoot/World: each kit module (built in place by Blender, in world space) under its NM_Lit material
    /// (<see cref="SelvaMaterials"/> by area), static and lightmapped; the cut-outs (the lattice, the lace, the papel
    /// picado, the leaves) and the far hills lit by the probes; the additive glows (NM_Glow), the small lights merged into a
    /// few renderers with their channels per vertex; the vane and the castillo's wheels and crown on pivots at their
    /// anchors; the eleven baked lights; the probes; and the light pools (<see cref="LightPoolsView"/>). Unity writes the
    /// reactive channels: the garland's pitch classes and the lampposts' bands (TEXCOORD3), the glows' channels (UV1).
    /// Part 3, the motion: the flowers open on their pitch classes (NM_Lit's pump), the vane sways, the globos rise and the
    /// mist thickens in Idle (NM_Glow's drift and Idle channel), and the castillo's Surge (<see cref="CastilloSurge"/>:
    /// the wheels, the crown, the falling sparks, the burst and the Surge's globos). Every object updates in place by
    /// name. Idempotent.
    /// </summary>
    public static class KioscoWorldBuilder
    {
        public const string Area = "Kiosco";
        const string GlowShader = "NeonMarimba/NM_Glow";
        const string SkyShader = "NeonMarimba/NM_Sky";
        const string MergedFolder = "Assets/Art/Meshes/Kiosco/Merged";

        /// <summary>The kit's scripts (kit/Kiosco), in build order.</summary>
        public static readonly string[] Kits =
        {
            "KioscoBandstand", "KioscoRoof", "KioscoChandelier", "KioscoGarland", "KioscoBody", "KioscoPlaza", "KioscoTrees",
            "KioscoStreetLife", "KioscoPapel", "KioscoCathedral", "KioscoPortales", "KioscoCastillo", "KioscoValley", "KioscoSky",
            "KioscoMotion",
        };

        /// <summary>One module: its kit, module, World group, material and lightmap scale (× the near density).</summary>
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

        const float Far = 0.3f, Mid = 0.5f, Near = 1f, Deck = 2f;

        /// <summary>The static, lightmapped modules.</summary>
        public static readonly Placement[] Static =
        {
            new("KioscoBandstand", "Deck", "Bandstand", "AR_KioscoTiles", Deck),
            new("KioscoBandstand", "Brocade", "Bandstand", "AR_KioscoBrocade", Near),
            // The bandstand's iron in eight sectors (the visual-quality pass's third round), so only those in view are drawn;
            // the ring that runs round it; its gilt accents on the trim's gilt band, as the chandelier's brass.
            new("KioscoBandstand", "Iron1", "Bandstand", "AR_KioscoIron", Near),
            new("KioscoBandstand", "Iron2", "Bandstand", "AR_KioscoIron", Near),
            new("KioscoBandstand", "Iron3", "Bandstand", "AR_KioscoIron", Near),
            new("KioscoBandstand", "Iron4", "Bandstand", "AR_KioscoIron", Near),
            new("KioscoBandstand", "Iron5", "Bandstand", "AR_KioscoIron", Near),
            new("KioscoBandstand", "Iron6", "Bandstand", "AR_KioscoIron", Near),
            new("KioscoBandstand", "Iron7", "Bandstand", "AR_KioscoIron", Near),
            new("KioscoBandstand", "Iron8", "Bandstand", "AR_KioscoIron", Near),
            new("KioscoBandstand", "IronRing", "Bandstand", "AR_KioscoIron", Near),
            new("KioscoBandstand", "Gilt", "Bandstand", "AR_KioscoTrim", Near),
            new("KioscoBandstand", "Globes", "Bandstand", "AR_KioscoLamps", Near),
            new("KioscoRoof", "Underside", "Roof", "AR_KioscoRoof", Near),
            new("KioscoRoof", "Top", "Roof", "AR_KioscoRoofSteel", Far),
            new("KioscoRoof", "Rafters", "Roof", "AR_KioscoIron", Near),
            new("KioscoRoof", "Ribs", "Roof", "AR_KioscoFlow", Near),
            new("KioscoRoof", "Rose", "Roof", "AR_KioscoPlaster", Near),
            new("KioscoRoof", "Drum", "Roof", "AR_KioscoPlaster", Mid),
            new("KioscoRoof", "DrumTrim", "Roof", "AR_KioscoRed", Mid),
            new("KioscoRoof", "Dome", "Roof", "AR_KioscoDome", Mid),
            new("KioscoRoof", "DomeRibs", "Roof", "AR_KioscoNeon", Far),
            new("KioscoRoof", "Gilt", "Roof", "AR_KioscoTrim", Mid),
            new("KioscoRoof", "Lamps", "Roof", "AR_KioscoLamps", Mid),
            new("KioscoChandelier", "Iron", "Chandelier", "AR_KioscoIron", Near),
            new("KioscoChandelier", "Gilt", "Chandelier", "AR_KioscoTrim", Near),
            new("KioscoChandelier", "Candles", "Chandelier", "AR_KioscoLamps", Near),
            new("KioscoGarland", "Flowers", "Garland", "AR_KioscoGarland", Near),
            new("KioscoGarland", "Rope", "Garland", "AR_KioscoPaper", Near),
            new("KioscoGarland", "Cores", "Garland", "AR_KioscoPaper", Near),
            // The garland repeated over the other five faces (the garland-ring feature), so the flowers close round the
            // player; each face its own pair (its dahlias; its twine, leaves and centres), so only those in view are drawn.
            new("KioscoGarland", "Flowers2", "Garland", "AR_KioscoGarland", Near),
            new("KioscoGarland", "Paper2", "Garland", "AR_KioscoPaper", Near),
            new("KioscoGarland", "Flowers3", "Garland", "AR_KioscoGarland", Near),
            new("KioscoGarland", "Paper3", "Garland", "AR_KioscoPaper", Near),
            new("KioscoGarland", "Flowers4", "Garland", "AR_KioscoGarland", Near),
            new("KioscoGarland", "Paper4", "Garland", "AR_KioscoPaper", Near),
            new("KioscoGarland", "Flowers5", "Garland", "AR_KioscoGarland", Near),
            new("KioscoGarland", "Paper5", "Garland", "AR_KioscoPaper", Near),
            new("KioscoGarland", "Flowers6", "Garland", "AR_KioscoGarland", Near),
            new("KioscoGarland", "Paper6", "Garland", "AR_KioscoPaper", Near),
            new("KioscoBody", "Plaster", "Body", "AR_KioscoPlaster", Mid),
            new("KioscoBody", "Red", "Body", "AR_KioscoRed", Mid),
            new("KioscoBody", "Wood", "Body", "AR_KioscoTrim", Mid),
            new("KioscoBody", "Windows", "Body", "AR_KioscoLamps", Mid),
            new("KioscoBody", "Medallions", "Body", "AR_KioscoBrocade", Mid),
            new("KioscoBody", "Paving", "Body", "AR_KioscoFlagstone", Mid),
            new("KioscoBody", "Rails", "Body", "AR_KioscoIron", Mid),
            new("KioscoBody", "Fiesta", "Body", "AR_KioscoPaper", Mid),
            new("KioscoPlaza", "Paving", "Plaza", "AR_KioscoFlagstone", Far),
            new("KioscoPlaza", "Street", "Plaza", "AR_KioscoCobble", Far),
            new("KioscoPlaza", "CurbFaces", "Plaza", "AR_KioscoRed", Far),
            new("KioscoPlaza", "Neon", "Plaza", "AR_KioscoNeon", Far),
            new("KioscoPlaza", "Curbs", "Plaza", "AR_KioscoPlaster", Far),
            new("KioscoPlaza", "Soil", "Plaza", "AR_KioscoSoil", Far),
            new("KioscoPlaza", "Fences", "Plaza", "AR_KioscoIron", Far),
            new("KioscoPlaza", "Flowers", "Plaza", "AR_KioscoPaper", Far),
            new("KioscoTrees", "TrunksAsh", "Trees", "AR_KioscoBarkAsh", Far),
            new("KioscoTrees", "TrunksLaurel", "Trees", "AR_KioscoBarkLaurel", Far),
            new("KioscoTrees", "Trunks", "Trees", "AR_KioscoBark", Far),
            new("KioscoStreetLife", "Iron", "StreetLife", "AR_KioscoIron", Far),
            new("KioscoStreetLife", "Lanterns", "StreetLife", "AR_KioscoLamps", Far),
            new("KioscoStreetLife", "Collars", "StreetLife", "AR_KioscoCollars", Far),
            new("KioscoStreetLife", "Trim", "StreetLife", "AR_KioscoTrim", Far),
            new("KioscoStreetLife", "Textiles", "StreetLife", "AR_KioscoBrocade", Far),
            new("KioscoStreetLife", "StallNeon", "StreetLife", "AR_KioscoNeon", Far),
            new("KioscoStreetLife", "Balloons", "StreetLife", "AR_KioscoPaper", Far),
            new("KioscoPapel", "Trim", "Papel", "AR_KioscoTrim", Far),
            new("KioscoPapel", "PoleLamps", "Papel", "AR_KioscoLamps", Far),
            new("KioscoCathedral", "Facade", "Cathedral", "AR_KioscoCathedral", Far),
            new("KioscoCathedral", "White", "Cathedral", "AR_KioscoCathedralStone", Far),
            new("KioscoCathedral", "Ochre", "Cathedral", "AR_KioscoOchre", Far),
            new("KioscoCathedral", "Wood", "Cathedral", "AR_KioscoTrim", Far),
            new("KioscoCathedral", "Roof", "Cathedral", "AR_KioscoClayTiles", Far),
            new("KioscoCathedral", "Windows", "Cathedral", "AR_KioscoLamps", Far),
            new("KioscoCathedral", "Atrium", "Cathedral", "AR_KioscoFlagstone", Far),
            new("KioscoCathedral", "Rails", "Cathedral", "AR_KioscoIron", Far),
            // The portales' fronts in eight sectors round the plaza (the visual-quality pass's third round), so only those in
            // view are drawn.
            new("KioscoPortales", "Fronts1", "Portales", "AR_KioscoFacades", Far),
            new("KioscoPortales", "Fronts2", "Portales", "AR_KioscoFacades", Far),
            new("KioscoPortales", "Fronts3", "Portales", "AR_KioscoFacades", Far),
            new("KioscoPortales", "Fronts4", "Portales", "AR_KioscoFacades", Far),
            new("KioscoPortales", "Fronts5", "Portales", "AR_KioscoFacades", Far),
            new("KioscoPortales", "Fronts6", "Portales", "AR_KioscoFacades", Far),
            new("KioscoPortales", "Fronts7", "Portales", "AR_KioscoFacades", Far),
            new("KioscoPortales", "Fronts8", "Portales", "AR_KioscoFacades", Far),
            new("KioscoPortales", "Roofs", "Portales", "AR_KioscoClayTiles", Far),
            new("KioscoPortales", "Sides", "Portales", "AR_KioscoPlaster", Far),
            new("KioscoCastillo", "Cane", "Castillo", "AR_KioscoTrim", Far),
            // The visual-quality pass: a castillo standing on each of the other diagonal walks, in cane, unlit.
            new("KioscoCastillo", "Tower2", "Castillo", "AR_KioscoTrim", Far),
            new("KioscoCastillo", "Tower3", "Castillo", "AR_KioscoTrim", Far),
            new("KioscoCastillo", "Tower4", "Castillo", "AR_KioscoTrim", Far),
            new("KioscoCastillo", "Chase", "Castillo", "AR_KioscoFlow", Far),
            new("KioscoValley", "Churches", "Valley", "AR_KioscoPlaster", Far),
            new("KioscoValley", "Masts", "Valley", "AR_KioscoTrim", Far),
        };

        /// <summary>
        /// The modules lit by the light probes, in place: the alpha-clipped cut-outs (two-sided in the kit; they cast no
        /// shadows, so the bake doesn't take them for solid sheets) and the far hills, beyond the baked lights.
        /// </summary>
        public static readonly (string Kit, string Module, string Group, string Material)[] Probe =
        {
            ("KioscoBandstand", "Lace", "Bandstand", "AR_KioscoLace"),
            ("KioscoBody", "FenceLattice", "Body", "AR_KioscoLattice"), ("KioscoPlaza", "FenceLattice", "Plaza", "AR_KioscoLattice"),
            ("KioscoPlaza", "Shrubs", "Plaza", "AR_KioscoFoliage"), ("KioscoTrees", "Leaves", "Trees", "AR_KioscoFoliage"),
            ("KioscoStreetLife", "BenchLattice", "StreetLife", "AR_KioscoLattice"), ("KioscoPapel", "Flags", "Papel", "AR_KioscoPapel"),
            ("KioscoPortales", "Balconies", "Portales", "AR_KioscoLattice"),
            ("KioscoValley", "Hills", "Valley", "AR_KioscoHills"),
        };

        /// <summary>
        /// The small lights merged into one additive renderer each: (merged name, group, material, its sources, their channels
        /// and a brightness factor). The kit writes each light's colour in its vertices; the factors bring the sources to the
        /// standalone's strengths under the material's intensity (the halos 0.35 beside the pools, which carry theirs; the
        /// flames 6 beside the candles' 2.4; the strings' fairy lights 1.2 beside the trees', which carry theirs ÷ 2).
        /// </summary>
        static readonly (string Name, string Group, string Material, (string Kit, string Module, int Channel, float Factor)[] Sources)[] MergedGlows =
        {
            ("Kiosco_Halos", "Bandstand", "AR_KioscoHalo",
                new[] { ("KioscoBandstand", "Halos", -1, 0.35f), ("KioscoStreetLife", "Pools", -1, 1f) }),
            ("Kiosco_Lights", "Valley", "AR_KioscoLights",
                new[] { ("KioscoChandelier", "Flames", -1, 2.5f), ("KioscoCathedral", "Candles", -1, 1f), ("KioscoValley", "Lights", -1, 1f) }),
            ("Kiosco_Sparkles", "Trees", "AR_KioscoSparkles",
                new[]
                {
                    ("KioscoTrees", "Lights", ChannelState.BandBrilliance, 1f), ("KioscoTrees", "Wraps", ChannelState.BandClick, 1f),
                    ("KioscoStreetLife", "Bulbs", ChannelState.BandBrilliance, 1f), ("KioscoPapel", "Fairy", ChannelState.BandBrilliance, 0.8f),
                    ("KioscoCathedral", "Bulbs", ChannelState.BandBrilliance, 1f),
                }),
        };

        /// <summary>The additive glows that stay as they are: kit, module, group, material.</summary>
        static readonly (string Kit, string Module, string Group, string Material)[] StaticGlows =
        {
            ("KioscoChandelier", "Crystals", "Chandelier", "AR_KioscoCrystals"), ("KioscoCathedral", "Flood", "Cathedral", "AR_KioscoFlood"),
            ("KioscoCathedral", "Neon", "Cathedral", "AR_KioscoChurchNeon"),
            ("KioscoMotion", "Globos", "Motion", "AR_KioscoGlobos"), ("KioscoMotion", "Mist", "Motion", "AR_KioscoMist"),
        };

        // ---------------------------------------------------------------- materials

        static SelvaMaterialSpec Spec(string name, string set, params string[] rows) =>
            new() { Name = name, Area = Area, TextureSet = set, Rows = rows, Pools = true };

        static SelvaMaterialSpec Slots(string name, string set, params string[] rows) =>
            new() { Name = name, Area = Area, TextureSet = set, Mode = EmissionMode.Slots, Rows = rows, Pools = true };

        /// <summary>The plaza's NM_Lit materials (GM-35): texture set, mode, rows, options.</summary>
        static IEnumerable<SelvaMaterialSpec> LitSpecs(KioscoConfig config)
        {
            // The bandstand's floor: GM-19's ripples run out across the cement tiles from each strike.
            SelvaMaterialSpec tiles = Spec("AR_KioscoTiles", "KioscoTiles", "AR_KioscoTiles");
            tiles.Ripples = true;
            yield return tiles;
            // The iron, lit by real fixtures (the Kiosco realism feature), each light falling off per vertex from its fixture
            // (the kit writes the weights): the railing's scrollwork from the LED strip under the handrail (lowmid), the columns
            // from the uplights at their feet (rms), the spandrels from the cove under the beam (mid); warm, leaning toward the
            // notes' colours, the strikes' pulses running out from the deck. Its emissive map is the paint lit, so the iron
            // reads lit, not outlined; the roof's, the chandelier's, the fences' and the lampposts' iron carries no weights.
            SelvaMaterialSpec iron = Slots("AR_KioscoIron", "KioscoIron", "AR_KioscoRailingGlow", "AR_KioscoColumnLeds", "AR_KioscoArches");
            iron.Tint = new TintSpec { Amount = 0.45f, SwellLift = 0.3f, Slots = new Vector4(1f, 1f, 1f, 0f) };
            iron.Pulse = new PulseSpec { Axis = PulseSpec.PulseAxis.DistanceFromDeck, Match = StrikeMatch.Any, Gain = 1.5f, Slots = Vector3.one };
            yield return iron;
            // The fences' lattice (round the body, the planters, the benches): cut iron that doesn't light.
            SelvaMaterialSpec lattice = Spec("AR_KioscoLattice", "KioscoLattice", "AR_KioscoLattice");
            lattice.AlphaClip = true;
            lattice.Lightmapped = false;
            yield return lattice;
            // The valance: a pressed, pierced sheet lit from behind the eave (brilliance), leaning toward the notes' colours.
            SelvaMaterialSpec lace = Slots("AR_KioscoLace", "KioscoLace", "AR_KioscoValance");
            lace.AlphaClip = true;
            lace.Lightmapped = false;
            lace.Tint = new TintSpec { Amount = 0.4f, SwellLift = 0.3f, Slots = new Vector4(1f, 0f, 0f, 0f) };
            yield return lace;
            // The brocade: the deck's fascia (lowmid), the eave frieze (mid), the medallions and the stalls' textiles (presence).
            SelvaMaterialSpec brocade = Slots("AR_KioscoBrocade", "KioscoBrocade", "AR_KioscoFascia", "AR_KioscoEaveFrieze", "AR_KioscoPresence");
            brocade.Tint = new TintSpec { Amount = 0.6f, SwellLift = 0.3f, Slots = new Vector4(0f, 0f, 1f, 0f) };
            yield return brocade;
            // Light climbs the columns (rms), runs along the roof's ribs into the lantern (mid) and chases up the castillo
            // (onset): u is metres from the marimba along each path, so each strike's pulse travels out.
            SelvaMaterialSpec flow = Slots("AR_KioscoFlow", "KioscoLeds", "AR_KioscoColumnLeds", "AR_KioscoRibs", "AR_KioscoChase");
            flow.Pulse = new PulseSpec { Axis = PulseSpec.PulseAxis.U, Match = StrikeMatch.Any, Gain = 3f, Slots = Vector3.one };
            yield return flow;
            // The neon: the plaza's red curbs (low; a large area, so its safe channel), the dome's ribs (low), the stalls (lowmid);
            // the pulses run round the curbs out from the kiosk.
            SelvaMaterialSpec neon = Slots("AR_KioscoNeon", "KioscoLeds", "AR_KioscoCurbNeon", "AR_KioscoDomeRibs", "AR_KioscoStallNeon");
            neon.Pulse = new PulseSpec { Axis = PulseSpec.PulseAxis.DistanceFromDeck, Match = StrikeMatch.Any, Gain = 2.5f, Slots = new Vector3(1f, 0f, 0f) };
            yield return neon;
            yield return Slots("AR_KioscoLamps", "KioscoLeds", "AR_KioscoLanterns", "AR_KioscoWindows", "AR_KioscoSteadyLamps");
            yield return new SelvaMaterialSpec
            {
                Name = "AR_KioscoCollars", Area = Area, TextureSet = "KioscoLeds", Mode = EmissionMode.VChannel, Rows = new[] { "AR_KioscoCollars" },
                Pools = true,
            };
            // The roof's underside, the bandstand's sky: four brocade zones (low, lowmid, mid, presence), a large area overhead,
            // so safe channels, leaning toward the notes' colours.
            yield return new SelvaMaterialSpec
            {
                Name = "AR_KioscoRoof", Area = Area, TextureSet = "KioscoRoof", Mode = EmissionMode.Zones, Pools = true,
                Rows = new[] { "AR_KioscoRoof_Low", "AR_KioscoRoof_LowMid", "AR_KioscoRoof_Mid", "AR_KioscoRoof_Presence" },
                Tint = new TintSpec { Amount = 0.5f, SwellLift = 0.3f, Slots = Vector4.one },
            };
            yield return Spec("AR_KioscoRoofSteel", "KioscoRoofSteel", "AR_KioscoRoofSteel");
            yield return Spec("AR_KioscoDome", "KioscoDome", "AR_KioscoDome");
            yield return Spec("AR_KioscoTrim", "KioscoTrim", "AR_KioscoTrim");
            yield return Spec("AR_KioscoPlaster", "KioscoPlaster", "AR_KioscoPlaster");
            yield return Spec("AR_KioscoRed", "KioscoRed", "AR_KioscoRed");
            // The garland's twelve flowers, each in its pitch class's colour (TEXCOORD3, GM-19), dimmed outside the scale (GM-28);
            // each opens toward the player on a strike of its own pitch class (the pump along TEXCOORD3.zw, the tips most).
            yield return new SelvaMaterialSpec
            {
                Name = "AR_KioscoGarland", Area = Area, TextureSet = "KioscoPaper", Mode = EmissionMode.VChannel, Rows = new[] { "AR_KioscoFlowers" },
                Pools = true,
                React = new ReactSpec
                {
                    Mode = ReactMode.Pump, Match = StrikeMatch.PerVertex, Amplitude = config.FlowerOpen, Hz = config.FlowerOpenHz,
                    Tau = config.FlowerOpenTau, Lag = 0f, VertexAxis = true,
                },
            };
            yield return Spec("AR_KioscoPaper", "KioscoPaper", "AR_KioscoPaper");
            yield return Spec("AR_KioscoFlagstone", "KioscoFlagstone", "AR_KioscoFlagstone");
            yield return Spec("AR_KioscoCobble", "KioscoCobble", "AR_KioscoCobble");
            yield return Spec("AR_KioscoSoil", "KioscoSoil", "AR_KioscoSoil");
            // The trees lit from uplights in their planters (the realism feature, part 3): each vertex's first slot is its
            // share of the light, the maps' emission the leaves' and the bark's own colours.
            SelvaMaterialSpec foliage = Slots("AR_KioscoFoliage", "KioscoFoliage", "AR_KioscoFoliageLit");
            foliage.AlphaClip = true;
            foliage.Lightmapped = false;
            yield return foliage;
            yield return Slots("AR_KioscoBark", "KioscoBark", "AR_KioscoBarkLit");
            // Each broadleaf species its own bark at true scale (the visual-quality pass's third round), lit as the palms'.
            yield return Slots("AR_KioscoBarkAsh", "KioscoBarkAsh", "AR_KioscoBarkLit");
            yield return Slots("AR_KioscoBarkLaurel", "KioscoBarkLaurel", "AR_KioscoBarkLit");
            // The papel picado: presence, the pulses running outward along the strings.
            SelvaMaterialSpec papel = Spec("AR_KioscoPapel", "KioscoPapel", "AR_KioscoPapel");
            papel.AlphaClip = true;
            papel.Lightmapped = false;
            papel.Pulse = new PulseSpec { Axis = PulseSpec.PulseAxis.DistanceFromDeck, Match = StrikeMatch.Any, Gain = 1.5f };
            yield return papel;
            // The cathedral's façade floodlit in four zones (the realism feature, part 3: storey 1 low, storey 2 lowmid, the
            // remate mid, the glass and niches lit from within presence; safe), leaning a little toward the notes; the fog is
            // thinner on it (the standalone's unfog 0.45), so it reads across the plaza.
            yield return new SelvaMaterialSpec
            {
                Name = "AR_KioscoCathedral", Area = Area, TextureSet = "KioscoCathedral", Mode = EmissionMode.Zones, Pools = true, FogScale = 0.55f,
                Rows = new[] { "AR_KioscoCathedral_Low", "AR_KioscoCathedral_LowMid", "AR_KioscoCathedral_Mid", "AR_KioscoCathedral_Presence" },
                Tint = new TintSpec { Amount = 0.4f, SwellLift = 0.3f, Slots = Vector4.one },
            };
            // The cathedral's carved stone (the visual-quality pass): lit by the floods as the façade is, each vertex carrying
            // its storey's wash on the same three rows.
            SelvaMaterialSpec stone = Slots("AR_KioscoCathedralStone", "KioscoStone", "AR_KioscoCathedral_Low", "AR_KioscoCathedral_LowMid",
                "AR_KioscoCathedral_Mid");
            stone.FogScale = 0.55f;
            stone.Tint = new TintSpec { Amount = 0.4f, SwellLift = 0.3f, Slots = new Vector4(1f, 1f, 1f, 0f) };
            yield return stone;
            SelvaMaterialSpec ochre = Spec("AR_KioscoOchre", "KioscoOchre", "AR_KioscoOchre");
            ochre.FogScale = 0.55f;
            yield return ochre;
            yield return Spec("AR_KioscoClayTiles", "KioscoClayTiles", "AR_KioscoClayTiles");
            yield return Slots("AR_KioscoFacades", "KioscoFacades", "AR_KioscoFacadeLights", "AR_KioscoSigns");
            SelvaMaterialSpec hills = Slots("AR_KioscoHills", "KioscoHills", "AR_KioscoHillLights");
            hills.Lightmapped = false;
            hills.FogScale = 0.25f;
            yield return hills;
        }

        /// <summary>The plaza's additive glows (NM_Glow), after the standalone's additive materials.</summary>
        static Dictionary<string, Material> BuildGlows(KioscoConfig config)
        {
            var glows = new Dictionary<string, Material>();
            void Glow(string name, string hex, float intensity, int shape, int channel = -1, float channelBase = 1f, float gain = 0f,
                float alongFade = 0f, int colorSource = 0, bool vertexChannel = false, Vector3 drift = default, bool surge = false,
                float fogScale = 1f)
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
                ScenarioSetupUtils.SetFloat(material, "_AcrossAxis", 0f);
                ScenarioSetupUtils.SetFloat(material, "_Softness", 0.5f);
                ScenarioSetupUtils.SetFloat(material, "_EndSoftness", 0f);
                ScenarioSetupUtils.SetFloat(material, "_Fog", 1f);
                ScenarioSetupUtils.SetFloat(material, "_FogScale", fogScale);
                var driftVector = new Vector4(drift.x, drift.y, drift.z, 0f);
                if (material.GetVector("_Drift") != driftVector) material.SetVector("_Drift", driftVector);
                ScenarioSetupUtils.SetFloat(material, "_SurgeDrive", surge ? 1f : 0f);
                ScenarioSetupUtils.SetFloat(material, "_SurgeAlpha", 1f);
                ScenarioSetupUtils.SetFloat(material, "_SurgeRise", 0f);
                ScenarioSetupUtils.SetFloat(material, "_SurgeBoost", 0f);
                EditorUtility.SetDirty(material);
                glows[name] = material;
            }

            const int Round = 1, Flat = 3;
            // The globes' halos and the lamps' and café's pools on the ground (their colours and strengths in the vertices).
            Glow("AR_KioscoHalo", "#FFFFFF", 1f, Round);
            // The small lights in the trees, along the strings, round the palms and over the stalls: brilliance (the palms'
            // wraps click), rising fourfold as the standalone's fairy lights (1.2 → 4.5), wraps (0.7 → 3) and bulbs (1.1 → 3).
            Glow("AR_KioscoSparkles", "#FFFFFF", 2f, Round, channelBase: 1f, gain: 3f, vertexChannel: true);
            // Candle flames, the niches' candles, the hill churches' and the stairways' lights, the masts' beacons: steady.
            Glow("AR_KioscoLights", "#FFFFFF", 2.4f, Flat);
            // The chandelier's crystals in the harmony's colour (GM-35): the strongest pitch class's, 0.9 → 5.
            Glow("AR_KioscoCrystals", "#FFFFFF", 1f, Flat, ChannelState.Harmony, 0.9f, 4.1f, colorSource: 5);
            // The cathedral's floodlight, washing up the façade from its foot.
            Glow("AR_KioscoFlood", "#FFBF6A", 0.18f, Flat, alongFade: 1f);
            // The fiesta's neon on the church (the visual-quality pass), in its colours in the vertices: swelling with the mids.
            Glow("AR_KioscoChurchNeon", "#FFFFFF", 1f, Flat, ChannelState.BandMid, 1f, 1.6f);
            // The castillo's pinwheels' and crown's fire: dark at rest (the realism feature, part 3: the cane shows) until the
            // Surge lights them (CastilloSurge sets each one's intensity through a property block); the crown's burst, lit only
            // in its flight's last moments.
            Glow("AR_KioscoWheels", "#FFFFFF", config.WheelRestGlow, Flat);
            Glow("AR_KioscoBurst", "#FFFFFF", 0f, Flat);
            // The wheels' sparks fall through the Surge (a negative drift), in their wheels' colours.
            Glow("AR_KioscoSparks", "#FFFFFF", 2.4f, Flat, drift: config.SparksDrift, surge: true);
            // The globos de cantoya rise always (rms, 0.8 → 1.8), and many more in the Surge.
            Glow("AR_KioscoGlobos", "#FFFFFF", 1f, Flat, ChannelState.Rms, 0.8f, 1f, drift: config.GlobosDrift);
            Glow("AR_KioscoGlobosSurge", "#FFFFFF", 1.4f, Flat, drift: config.GlobosSurgeDrift, surge: true);
            // The highland mist thickens as Idle rises (the Idle channel: 0.2 → 0.85), thinly fogged itself.
            Glow("AR_KioscoMist", "#FFFFFF", 1f, Round, ChannelState.Idle, config.MistBase, config.MistGain, fogScale: 0.7f);
            return glows;
        }

        // ---------------------------------------------------------------- the world

        public static void Build(GameObject world, KioscoConfig config, ReactiveMaterialTable table)
        {
            var materials = new Dictionary<string, Material>();
            foreach (SelvaMaterialSpec spec in LitSpecs(config)) materials[spec.Name] = SelvaMaterials.Build(spec, table);
            foreach (KeyValuePair<string, Material> glow in BuildGlows(config)) materials[glow.Key] = glow.Value;
            Material skyMaterial = SkyMaterial();

            var kits = new Dictionary<string, Dictionary<string, ArtMeshBaker.BakedModule>>();
            foreach (string kit in Kits) kits[kit] = ArtMeshBaker.BakeKit(Area, kit, Channels(kit));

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

            foreach ((string kit, string module, string group, string material) in Probe)
            {
                string name = $"{kit}_{module}";
                GameObject go = ProbeRenderer(Group(group), name, Module(kits, kit, module).Lod0, materials[material]);
                go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                Expect(group, name);
            }

            foreach ((string name, string group, string material, (string Kit, string Module, int Channel, float Factor)[] sources) in MergedGlows)
            {
                var parts = new (Mesh, int, float)[sources.Length];
                for (int i = 0; i < sources.Length; i++)
                    parts[i] = (Module(kits, sources[i].Kit, sources[i].Module).Lod0, sources[i].Channel, sources[i].Factor);
                GlowRenderer(Group(group), name, MergedGlow(name, parts), materials[material]);
                Expect(group, name);
            }

            foreach ((string kit, string module, string group, string material) in StaticGlows)
            {
                string name = $"{kit}_{module}";
                GlowRenderer(Group(group), name, Module(kits, kit, module).Lod0, materials[material]);
                Expect(group, name);
            }

            // The vane (built round its pivot): probe-lit, so the feature's third part can sway it.
            ArtMeshBaker.BakedModule vane = Module(kits, "KioscoRoof", "VaneBody");
            GameObject vanePivot = Pivot(Group("Roof"), "VanePivot", Anchor(vane), Quaternion.identity);
            Expect("Roof", vanePivot.name);
            GameObject vaneBody = ProbeRenderer(vanePivot, "KioscoRoof_VaneBody", vane.Lod0, materials["AR_KioscoTrim"]);
            vaneBody.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ScenarioSetupUtils.RemoveUnexpectedChildren(vanePivot, new HashSet<string> { vaneBody.name });
            Configure(SetupUtils.EnsureComponent<SinusoidSweep>(vanePivot),
                sweep => sweep.Configure(Vector3.up, config.VaneSwayDegrees, config.VaneSwayHz, 0f));

            BuildCastillo(kits, materials, config, Group, Expect);

            GameObject sky = Unlit(Group("Sky"), "KioscoSky_Sky", Module(kits, "KioscoSky", "Sky").Lod0, skyMaterial);
            sky.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Expect("Sky", sky.name);

            foreach (KeyValuePair<string, HashSet<string>> pair in expected) ScenarioSetupUtils.RemoveUnexpectedChildren(groups[pair.Key], pair.Value);

            BuildLights(world, config);
            BuildProbes(world);
            SetupUtils.Wire(SetupUtils.EnsureComponent<LightPoolsView>(world), "_config", config);
            var expectedGroups = new HashSet<string>(groups.Keys) { "Lighting" };
            ScenarioSetupUtils.RemoveUnexpectedChildren(world, expectedGroups);
        }

        /// <summary>
        /// The castillo (GM-35): its wheels on pivots facing the kiosk (built facing their local −Z in Unity's axes), the
        /// wheels' sparks in one renderer in place (they don't turn with the wheels), the crown upright on its pivot, the burst
        /// at the top of the crown's flight, and <see cref="CastilloSurge"/> on the group driving them; the sparks, the burst
        /// and the Surge's globos show only while the Surge plays.
        /// </summary>
        static void BuildCastillo(Dictionary<string, Dictionary<string, ArtMeshBaker.BakedModule>> kits, Dictionary<string, Material> materials,
            KioscoConfig config, Func<string, GameObject> group, Action<string, string> expect)
        {
            GameObject castillo = group("Castillo");
            // The wheels face the player's spot (the Kiosco realism feature), not the kiosk's centre.
            Quaternion facing = Quaternion.LookRotation(new Vector3(Layout.CastilloBase.x - Layout.PlayerSpot.x, 0f,
                Layout.CastilloBase.z - Layout.PlayerSpot.z));
            (GameObject Pivot, Renderer Renderer) Piece(string module, string material, Quaternion rotation, string cane = null)
            {
                ArtMeshBaker.BakedModule baked = Module(kits, "KioscoCastillo", module);
                GameObject pivot = Pivot(castillo, $"{module}Pivot", Anchor(baked), rotation);
                expect("Castillo", pivot.name);
                GameObject glow = GlowRenderer(pivot, $"KioscoCastillo_{module}", baked.Lod0, materials[material]);
                var keep = new HashSet<string> { glow.name };
                if (cane != null)
                {
                    // The pinwheel itself in cane, what shows at rest (the realism feature, part 3): probe-lit as it turns.
                    GameObject body = ProbeRenderer(pivot, $"KioscoCastillo_{cane}", Module(kits, "KioscoCastillo", cane).Lod0,
                        materials["AR_KioscoTrim"]);
                    body.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    keep.Add(body.name);
                }

                ScenarioSetupUtils.RemoveUnexpectedChildren(pivot, keep);
                return (pivot, glow.GetComponent<MeshRenderer>());
            }

            int wheelCount = Layout.CastilloWheels.Length;
            var wheels = new Object[wheelCount];
            var wheelRenderers = new Object[wheelCount];
            var shown = new List<Object>();
            for (int k = 0; k < wheelCount; k++)
            {
                (GameObject pivot, Renderer renderer) = Piece($"Wheel{k + 1}", "AR_KioscoWheels", facing, $"WheelCane{k + 1}");
                wheels[k] = pivot.transform;
                wheelRenderers[k] = renderer;
            }

            GameObject sparks = GlowRenderer(castillo, "KioscoCastillo_Sparks", Module(kits, "KioscoCastillo", "Sparks").Lod0,
                materials["AR_KioscoSparks"]);
            expect("Castillo", sparks.name);
            var sparksRenderer = sparks.GetComponent<MeshRenderer>();
            sparksRenderer.enabled = false;
            shown.Add(sparksRenderer);

            (GameObject crown, Renderer crownRenderer) = Piece("Crown", "AR_KioscoWheels", Quaternion.identity, "CrownCane");
            (GameObject burst, Renderer burstRenderer) = Piece("Burst", "AR_KioscoBurst", Quaternion.identity);
            burst.transform.localScale = Vector3.one * 0.01f;
            burstRenderer.enabled = false;
            shown.Add(burstRenderer);

            GameObject globos = GlowRenderer(group("Motion"), "KioscoMotion_GlobosSurge", Module(kits, "KioscoMotion", "GlobosSurge").Lod0,
                materials["AR_KioscoGlobosSurge"]);
            expect("Motion", globos.name);
            var globosRenderer = globos.GetComponent<MeshRenderer>();
            globosRenderer.enabled = false;
            shown.Add(globosRenderer);

            // The standing castillos (the visual-quality pass), animated: each tower static (a Static placement), its five
            // pinwheels and crown in cane on pivots at the tower's anchors (the front-right one's meshes, built round their own
            // origins), facing the kiosk as the tower does; its fire one glow in place, dark at rest.
            var otherWheels = new List<Object>();
            var otherCrowns = new List<Object>();
            var otherFire = new List<Object>();
            for (int i = 0; i < Layout.CastilloOthers.Length; i++)
            {
                ArtMeshBaker.BakedModule tower = Module(kits, "KioscoCastillo", $"Tower{i + 2}");
                if (tower.Anchors.Length < wheelCount + 1) throw new InvalidOperationException($"[Setup] {tower.Name} needs {wheelCount + 1} anchors.");
                Vector3 b = Layout.CastilloOthers[i];
                Quaternion face = Quaternion.LookRotation(new Vector3(b.x, 0f, b.z));
                GameObject Spinner(string name, Vector3 at, Quaternion rotation, string module)
                {
                    GameObject pivot = Pivot(castillo, name, at, rotation);
                    expect("Castillo", pivot.name);
                    GameObject body = ProbeRenderer(pivot, $"KioscoCastillo_{module}", Module(kits, "KioscoCastillo", module).Lod0,
                        materials["AR_KioscoTrim"]);
                    body.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    ScenarioSetupUtils.RemoveUnexpectedChildren(pivot, new HashSet<string> { body.name });
                    return pivot;
                }

                for (int k = 0; k < wheelCount; k++)
                    otherWheels.Add(Spinner($"Tower{i + 2}Wheel{k + 1}Pivot", tower.Anchors[k], face, $"WheelCane{k + 1}").transform);
                otherCrowns.Add(Spinner($"Tower{i + 2}CrownPivot", tower.Anchors[wheelCount], Quaternion.identity, "CrownCane").transform);
                GameObject fire = GlowRenderer(castillo, $"KioscoCastillo_Fire{i + 2}", Module(kits, "KioscoCastillo", $"Fire{i + 2}").Lod0,
                    materials["AR_KioscoWheels"]);
                expect("Castillo", fire.name);
                otherFire.Add(fire.GetComponent<MeshRenderer>());
            }

            CastilloSurge surge = SetupUtils.EnsureComponent<CastilloSurge>(castillo);
            SetupUtils.Wire(surge, "_config", config);
            ScenarioSetupUtils.WireArray(surge, "_wheels", wheels);
            ScenarioSetupUtils.WireArray(surge, "_wheelRenderers", wheelRenderers);
            SetupUtils.Wire(surge, "_crown", crown.transform);
            SetupUtils.Wire(surge, "_crownRenderer", crownRenderer);
            SetupUtils.Wire(surge, "_burst", burst.transform);
            SetupUtils.Wire(surge, "_burstRenderer", burstRenderer);
            ScenarioSetupUtils.WireArray(surge, "_renderers", shown.ToArray());
            ScenarioSetupUtils.WireArray(surge, "_otherWheels", otherWheels.ToArray());
            ScenarioSetupUtils.WireArray(surge, "_otherCrowns", otherCrowns.ToArray());
            ScenarioSetupUtils.WireArray(surge, "_otherFire", otherFire.ToArray());
            EditorUtility.SetDirty(surge);
        }

        static void Configure<T>(T component, Action<T> configure) where T : Component
        {
            configure(component);
            EditorUtility.SetDirty(component);
        }

        /// <summary>
        /// The sky (the Kiosco realism feature): NM_Sky with the night's own map at full weight (the Milky Way, the clouds, the
        /// moon, the town's glow) and its three layers of stars, thickest where the map's alpha says (the Milky Way) and none
        /// under cloud; a thin haze at the horizon; it barely answers the music (a quiet sky reads real).
        /// </summary>
        static Material SkyMaterial()
        {
            const string path = "Assets/Art/Textures/Kiosco/KioscoSky_Sky.png";
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (map == null) throw new InvalidOperationException($"[Setup] Missing {path}. Build the art first (docs/ART_PIPELINE.md).");
            Material material = SetupUtils.EnsureMaterial(SelvaMaterials.MaterialPath(Area, "AR_KioscoSky"), SkyShader);
            if (material.shaderKeywords.Length > 0) material.shaderKeywords = Array.Empty<string>(); // NM_Lit's, from before
            if (material.GetTexture("_SkyMap") != map) material.SetTexture("_SkyMap", map);
            ScenarioSetupUtils.SetFloat(material, "_SkyMapWeight", 1f);
            ScenarioSetupUtils.SetFloat(material, "_HazeHeight", 0.05f);
            ScenarioSetupUtils.SetFloat(material, "_HazeBoost", 1.1f);
            ScenarioSetupUtils.SetFloat(material, "_BelowFade", 0.04f);
            ScenarioSetupUtils.SetFloat(material, "_StarLayers", 1f);
            ScenarioSetupUtils.SetFloat(material, "_StarGrid", 220f);
            ScenarioSetupUtils.SetFloat(material, "_StarRadius", 0.03f);
            ScenarioSetupUtils.SetFloat(material, "_StarRadiusBright", 0.045f);
            ScenarioSetupUtils.SetFloat(material, "_StarLayerDensity", 1f);
            ScenarioSetupUtils.SetFloat(material, "_StarColorSpread", 0.6f);
            ScenarioSetupUtils.SetFloat(material, "_MapStarGain", 2.4f);
            ScenarioSetupUtils.SetFloat(material, "_StarBrightness", 1.4f);
            ScenarioSetupUtils.SetFloat(material, "_SafeGain", 0.05f);
            EditorUtility.SetDirty(material);
            return material;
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

        // ---------------------------------------------------------------- channels (Unity writes every reactive channel)

        /// <summary>The channel data a kit's modules get: the garland's pitch classes, the lampposts' collars' bands.</summary>
        static Func<string, Action<Mesh>> Channels(string kit) => kit switch
        {
            "KioscoGarland" => module => module.StartsWith("Flowers", StringComparison.Ordinal) ? WriteFlowerChannels : null,
            "KioscoStreetLife" => module => module == "Collars" ? WriteCollarChannels : null,
            _ => null,
        };

        /// <summary>
        /// TEXCOORD3 for the garland's flowers (the front's and, since the garland-ring feature, the repeats' round the eave):
        /// x the pitch class of the nearest flower (the front's C on the left to B on the right, GM-19), zw the way that
        /// flower faces (toward the kiosk's axis, x and z), for the feature's third part.
        /// </summary>
        static void WriteFlowerChannels(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            var data = new List<Vector4>(vertices.Length);
            foreach (Vector3 v in vertices)
            {
                int flower = NearestRingFlower(v);
                Vector3 at = Layout.RingFlower(flower);
                Vector2 inward = new Vector2(-at.x, -at.z).normalized;
                data.Add(new Vector4(ChannelState.PitchClassStart + Layout.RingFlowerPitchClass(flower), 0f, inward.x, inward.y));
            }

            mesh.SetUVs(3, data);
        }

        /// <summary>The garland flower round the eave nearest a point, across the plan (x, z): its ring index.</summary>
        public static int NearestRingFlower(Vector3 position)
        {
            int nearest = 0;
            float best = float.MaxValue;
            for (int i = 0; i < Layout.RingFlowerCount; i++)
            {
                Vector3 at = Layout.RingFlower(i);
                float d = new Vector2(position.x - at.x, position.z - at.z).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                nearest = i;
            }

            return nearest;
        }

        /// <summary>TEXCOORD3.x for the lampposts' LED collars: the band of the plaza's sector the lamppost stands in (GM-35).</summary>
        static void WriteCollarChannels(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            var data = new List<Vector4>(vertices.Length);
            foreach (Vector3 v in vertices) data.Add(new Vector4(SectorBand(v), 0f, 0f, 0f));
            mesh.SetUVs(3, data);
        }

        /// <summary>
        /// The band of the sector a plaza point stands in: six sectors of 60° round the kiosk, clockwise from ahead, starting
        /// 30° to its left (the standalone's lampposts: low ahead, then lowmid, mid, presence, brilliance, click).
        /// </summary>
        public static int SectorBand(Vector3 position)
        {
            float azimuth = Mathf.Atan2(position.x, position.z) * Mathf.Rad2Deg;
            return Mathf.FloorToInt(Mathf.Repeat(azimuth + 30f, 360f) / 60f) % ChannelState.BandCount;
        }

        // ---------------------------------------------------------------- renderers

        /// <summary>
        /// Glow modules merged into one mesh (Meshes/Kiosco/Merged/&lt;name&gt;.asset, updated in place), each part's channel in
        /// UV1.x (NM_Glow's per-vertex channel; −1 none) and its vertices' colours × its factor.
        /// </summary>
        static Mesh MergedGlow(string name, params (Mesh Mesh, int Channel, float Factor)[] parts)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv0 = new List<Vector2>();
            var uv1 = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            var sourceUv = new List<Vector2>();
            var sourceColors = new List<Color>();
            foreach ((Mesh mesh, int channel, float factor) in parts)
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
                    Color colour = v < sourceColors.Count ? sourceColors[v] : Color.white;
                    colors.Add(new Color(colour.r * factor, colour.g * factor, colour.b * factor, 1f)); // NM_Glow multiplies by alpha too
                }

                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    foreach (int index in mesh.GetTriangles(sub)) triangles.Add(offset + index);
            }

            var merged = new Mesh { name = name };
            merged.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            merged.SetVertices(vertices);
            merged.SetNormals(normals);
            merged.SetUVs(0, uv0);
            merged.SetUVs(1, uv1);
            merged.SetColors(colors);
            merged.SetTriangles(triangles, 0);
            merged.RecalculateBounds();
            SetupUtils.EnsureFolder(MergedFolder);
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

        /// <summary>An additive NM_Glow renderer: no GI, no shadows, not static.</summary>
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

        /// <summary>A renderer lit by the probes: no lightmap, no shadows cast (a cut-out isn't a solid sheet to the bake).</summary>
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

        // ---------------------------------------------------------------- light

        /// <summary>
        /// KioscoConfig's point lights (plaza.js's eleven and, since the visual-quality pass, a rosa light for each standing
        /// castillo), all Baked (5.2), and the standalone's hemisphere ambient, which the bake carries
        /// into the lightmaps and probes.
        /// </summary>
        static void BuildLights(GameObject world, KioscoConfig config)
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
        /// Light probes on a 0.75 m grid over the bandstand up to 2.8 m (the marimba, the mallets, the lattice), a ring under
        /// the eave and the roof (the lace, the valance, the vane), and a 6 m grid over the plaza from the flagstones to the
        /// treetops (the leaves, the shrubs, the papel picado), leaving out the points inside the kiosk's body and plinth; and
        /// one box reflection probe on the bandstand.
        /// </summary>
        static void BuildProbes(GameObject world)
        {
            GameObject lighting = SetupUtils.EnsureChild(world, "Lighting");
            GameObject probesObject = SetupUtils.EnsureChild(lighting, "LightProbes");
            var group = SetupUtils.EnsureComponent<LightProbeGroup>(probesObject);
            var positions = new List<Vector3>();
            float[] heights = { 0.3f, 0.9f, 1.5f, 2.1f, 2.8f };
            for (float x = -4.5f; x <= 4.501f; x += 0.75f)
                for (float z = -4.5f; z <= 4.501f; z += 0.75f)
                {
                    if (new Vector2(x, z).magnitude > Layout.Apothem(Layout.RailRadius) - 0.1f) continue;
                    foreach (float y in heights) positions.Add(new Vector3(x, y, z));
                }

            for (int k = 0; k < 16; k++)
            {
                float azimuth = k * 22.5f;
                positions.Add(Layout.AtAzimuth(azimuth, 5.3f, 2.6f));
                positions.Add(Layout.AtAzimuth(azimuth, 5.3f, 4.2f));
                positions.Add(Layout.AtAzimuth(azimuth, 3f, 5.4f));
            }

            positions.Add(new Vector3(0f, Layout.VaneHeight, 0f));
            float[] plazaHeights = { Layout.Floor + 0.6f, Layout.Floor + 2.8f, Layout.Floor + 6.5f, Layout.Floor + 11f };
            for (float x = -36f; x <= 36.01f; x += 6f)
                for (float z = -36f; z <= 36.01f; z += 6f)
                {
                    float r = new Vector2(x, z).magnitude;
                    foreach (float y in plazaHeights)
                    {
                        bool inPlinth = r < Layout.PlinthRadius + 0.4f && y < Layout.Floor + Layout.PlinthHeight + 0.2f;
                        bool inKiosk = r < Layout.DeckRadius + 0.6f && y < Layout.EaveHeight + 0.5f;
                        if (!inPlinth && !inKiosk) positions.Add(new Vector3(x, y, z));
                    }
                }

            group.probePositions = positions.ToArray();

            GameObject reflectionObject = SetupUtils.EnsureChild(lighting, "ReflectionProbe");
            reflectionObject.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            var probe = SetupUtils.EnsureComponent<ReflectionProbe>(reflectionObject);
            probe.size = new Vector3(10f, 4f, 10f);
            probe.center = Vector3.zero;
            probe.boxProjection = false;
            probe.importance = 1;
            probe.resolution = 512;
            probe.mode = ReflectionProbeMode.Baked;
            probe.customBakedTexture = null;
        }
    }
}
