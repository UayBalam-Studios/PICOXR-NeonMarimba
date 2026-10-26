using System;
using System.Collections.Generic;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.MeshGen;
using UayBalam.NeonMarimba.Scenarios.Selva;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Builds Scenario_Selva's World from the Selva kit (PRD GM-20, 5.2, 5.7; Phase 10), group by group, each a child of
    /// ScenarioRoot/World named as in <see cref="SetupPhase10"/>'s Replaces map: the kit's baked modules under their
    /// NM_Lit materials (<see cref="SelvaMaterials"/>), static and lightmapped unless noted, and the baked lights. Every
    /// object updates in place by name. Idempotent.
    /// </summary>
    public static class SelvaWorldBuilder
    {
        const string Area = "Selva";

        // ---- The world's audio reactions (GM-18, follow-up 2): motion (XR-06: amplitude in m, the furthest it moves),
        // travelling pulses and the equalizer, per material. The strikes drive them through the shader globals.

        /// <summary>Heliconias bounce on their own pitch class, the tips most.</summary>
        static readonly ReactSpec HeliconiaReact = new ReactSpec
            { Mode = ReactMode.Bounce, Match = StrikeMatch.PerVertex, Amplitude = 0.07f, Hz = 1.6f, Tau = 0.7f, Lag = 0.15f };
        /// <summary>The understory lifts as each strike's ripple passes it.</summary>
        static readonly ReactSpec UnderstoryReact = new ReactSpec
            { Mode = ReactMode.Bounce, Match = StrikeMatch.Any, Amplitude = 0.05f, Hz = 2f, Tau = 0.6f, Lag = 0.25f, Wave = true };
        /// <summary>A note lantern bobs and nods when its note is struck.</summary>
        static readonly ReactSpec LanternReact = new ReactSpec
            { Mode = ReactMode.Bounce, Match = StrikeMatch.PerVertex, Amplitude = 0.06f, Hz = 2.4f, Tau = 0.55f };
        /// <summary>The woofer cones punch toward the deck on every strike, the strongest the hardest.</summary>
        static readonly ReactSpec SpeakerReact = new ReactSpec
            { Mode = ReactMode.Pump, Match = StrikeMatch.Any, Amplitude = 0.03f, Hz = 6f, Tau = 0.22f };
        /// <summary>The solar panels flutter with their tree's band's energy (Blender's Motion: signed across each panel).</summary>
        static readonly ReactSpec CanopyReact = new ReactSpec
            { Mode = ReactMode.Flutter, Match = StrikeMatch.PerVertex, Amplitude = 0.08f, Hz = 1.1f };
        /// <summary>Light runs up the sap lines from the ground in their band.</summary>
        static readonly PulseSpec SapPulse = new PulseSpec { Axis = PulseSpec.PulseAxis.Height, Match = StrikeMatch.PerVertex, Gain = 4.5f };
        /// <summary>And out along the fibres between the trees, from the deck.</summary>
        static readonly PulseSpec FibrePulse = new PulseSpec
            { Axis = PulseSpec.PulseAxis.DistanceFromDeck, Match = StrikeMatch.PerVertex, Gain = 4.5f };
        /// <summary>
        /// The low notes run along the black cables (their UVs run 0.5 m per repeat; the rubber isn't lit, so unmasked): only
        /// the low band, so each pulse reads on its own instead of the cables glowing whole during a run.
        /// </summary>
        static readonly PulseSpec CablePulse = new PulseSpec
        {
            Axis = PulseSpec.PulseAxis.U, Match = StrikeMatch.Band, Value = ChannelState.BandLow, Scale = 0.5f, Gain = 2f,
            UseMap = false,
        };
        /// <summary>Up the temple in the note's colour: its windows, tier edges and friezes.</summary>
        static readonly PulseSpec TemplePulse = new PulseSpec { Axis = PulseSpec.PulseAxis.Height, Match = StrikeMatch.Any, Gain = 5f };
        /// <summary>Out over the ground's traces with each strike's ripple (scaled to its 3 m/s).</summary>
        static readonly PulseSpec TerrainPulse = new PulseSpec
            { Axis = PulseSpec.PulseAxis.DistanceFromDeck, Match = StrikeMatch.Any, Scale = 7f / 3f, Gain = 3.5f };
        /// <summary>The trim's displays (the display band, tiling 2 m per repeat) show the spectrum.</summary>
        static readonly EqualizerSpec DisplayEqualizer = new EqualizerSpec { Rect = new Vector4(0f, 1f, 0.28125f, 0.34375f) };
        /// <summary>A strip of it under the temple screen's text (the screen's glass: u 0.875–0.9375, v 0–0.25 of 3.1 m).</summary>
        static readonly EqualizerSpec ScreenEqualizer = new EqualizerSpec
            { Rect = new Vector4(0.8778f, 0.9347f, 0.008f, 0.052f), Gain = 3f };

        // ---- The note tint (follow-up 3): large areas lean toward the hue of the notes just played and lift with the swell.

        /// <summary>The temple takes the notes' colour most, and lights up from its base as you play (to its ~43 m).</summary>
        static readonly TintSpec TempleTint = new TintSpec
            { Amount = 0.85f, SwellLift = 0.5f, FillHeight = 43f, FillSoft = 2.5f, FillBoost = 0.8f };
        /// <summary>The cranes and the skyline's windows and edges (not the beacons, slot 2) more gently.</summary>
        static readonly TintSpec RigTint = new TintSpec { Amount = 0.6f, SwellLift = 0.6f };
        static readonly TintSpec SkylineTint = new TintSpec { Amount = 0.5f, Slots = new Vector3(1f, 0f, 1f), SwellLift = 0.5f };
        /// <summary>The canopies, the ground's traces, the river, the calendar wheel and the deck's seams.</summary>
        static readonly TintSpec WorldTint = new TintSpec { Amount = 0.6f, SwellLift = 0.6f };
        static readonly TintSpec DeckTint = new TintSpec { Amount = 0.4f, SwellLift = 0.5f };

        /// <summary>A copy's motion phase, spread evenly (golden ratio) so neighbours move out of step.</summary>
        static float Phase(int index) => index * 0.618034f % 1f;
        const string SkyShader = "NeonMarimba/NM_Sky";
        const string ImpostorShader = "NeonMarimba/NM_Impostor";
        const string GlowShader = "NeonMarimba/NM_Glow";
        const float DroneHaloSize = 0.22f;
        const float DroneHaloBrightness = 0.2f;   // × the AR_Firefly rows' emission
        const float PlayerEyeHeight = 1.6f;   // the crown faces a standing player's head at the deck centre
        const float NoteLanternFoot = 0.25f;     // the lantern's foot below its origin (SelvaFoliage.BeaconPod)
        const float SignTextOffset = 0.075f;  // in front of the board's face (its depth 0.12)
        static readonly Color SignTextColor = new Color32(0xDB, 0xF5, 0xF1, 0xFF);   // UITheme Ink
        const string SignFontPath = "Assets/Art/UI/Fonts/UI_ChakraPetch-Bold SDF.asset";
        const string ScreenTitle = "CEIBA·NET // YAXCHÉ";
        const float ScreenTextWidth = 8.2f;     // the temple screen's glass is 9 × 3.1 m (kit/Selva/SelvaMegastructure.py)
        static readonly Color ScreenTitleColor = new Color32(0xD2, 0xF2, 0x40, 0xFF);   // the demo's chartreuse
        static readonly Color ScreenLineColor = new Color32(0xF2, 0xB8, 0x48, 0xFF);    // its amber
        const string InstrumentConfigPath = "Assets/Config/InstrumentConfig.asset";
        const string MergedFolder = "Assets/Art/Meshes/Selva/Merged";
        const int ImpostorVariants = 4;

        /// <summary>Deck: the hex top (one row, ripples) and the rim with its brocade and the bollards' sodium lenses.</summary>
        public static Vector3[] BuildDeck(GameObject world, SelvaConfig selva, ReactiveMaterialTable table)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaDeck");
            Material top = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_Deck", TextureSet = "SelvaDeck_Top", Rows = new[] { "AR_Deck" }, Ripples = true, Tint = DeckTint,
            }, table);
            Material rim = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_DeckRim", TextureSet = "SelvaDeck_Trim", Mode = EmissionMode.Slots,
                Rows = new[] { "AR_DeckRim", "AR_SodiumLamps" },
            }, table);

            GameObject deck = Group(world, "Deck");
            float scale = selva.DeckTexelsPerMeter / selva.NearTexelsPerMeter;
            WorldRenderer(deck, "DeckTop", kit["DeckTop"].Lod0, top, scale);
            WorldRenderer(deck, "DeckRim", kit["DeckRim"].Lod0, rim, scale);

            Vector3[] lenses = kit["DeckRim"].Anchors;
            if (lenses.Length == Layout.BollardAzimuths.Length) return lenses;
            Debug.LogWarning("[Setup] SelvaDeck has no lens anchors: the sodium lights go at the layout's bollards.");
            lenses = new Vector3[Layout.BollardAzimuths.Length];
            for (int i = 0; i < lenses.Length; i++) lenses[i] = Layout.Bollard(i).Position + Vector3.up * Layout.BollardLampHeight;
            return lenses;
        }

        /// <summary>
        /// Terrain: near (to SelvaConfig.NearRadius) at the near lightmap density, far at the far one; its mycelium traces carry
        /// each strike's pulse out with the ripple (GM-18).
        /// </summary>
        public static void BuildTerrain(GameObject world, SelvaConfig selva, ReactiveMaterialTable table)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaTerrain");
            Material ground = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_Terrain_Mycelium", TextureSet = "SelvaTerrain", Rows = new[] { "AR_Terrain_Mycelium" }, Ripples = true,
                Pulse = TerrainPulse, Tint = WorldTint,
            }, table);

            GameObject terrain = Group(world, "Terrain");
            WorldRenderer(terrain, "TerrainNear", kit["TerrainNear"].Lod0, ground, 1f);
            WorldRenderer(terrain, "TerrainFar", kit["TerrainFar"].Lod0, ground, selva.FarTexelsPerMeter / selva.NearTexelsPerMeter);
        }

        /// <summary>Sky: the dome under NM_Sky with the demo's sky map; not lightmapped, no probes, no fog.</summary>
        public static void BuildSky(GameObject world)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaSky");
            SetupUtils.EnsureFolder(SelvaMaterials.Folder);
            Material material = SetupUtils.EnsureMaterial(SelvaMaterials.MaterialPath("Selva_Sky"), SkyShader);
            string mapPath = $"{SelvaMaterials.TexturesFolder}/SelvaSky_Sky.png";
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(mapPath);
            if (map == null) throw new InvalidOperationException($"[Setup] Missing {mapPath}. Build the art first (docs/ART_PIPELINE.md).");
            if (material.GetTexture("_SkyMap") != map) material.SetTexture("_SkyMap", map);
            EditorUtility.SetDirty(material);

            GameObject sky = Group(world, "Sky");
            GameObject dome = SetupUtils.EnsureChild(sky, "Dome");
            dome.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            dome.transform.localScale = Vector3.one;
            SetupUtils.EnsureComponent<MeshFilter>(dome).sharedMesh = kit["Dome"].Lod0;
            var renderer = SetupUtils.EnsureComponent<MeshRenderer>(dome);
            SetupUtils.ConfigureUnlitRenderer(renderer, material);
            GameObjectUtility.SetStaticEditorFlags(dome, 0);
        }

        /// <summary>
        /// Foliage (GM-20): the 24 heliconias (each copy carries its pitch class's channel, C on the left, B on the right),
        /// the 124 understory plants and tall palms (LOD1 past SelvaConfig.UnderstoryLod1Radius) and the 25 note lanterns
        /// (each copy carries its MIDI note and lights when that note is struck), merged per material and per front/back half
        /// (StaticCombiner), so the foliage costs a handful of draw calls. GM-18: the heliconias bounce on their pitch class,
        /// the understory as each ripple passes, a lantern on its note.
        /// </summary>
        public static void BuildFoliage(GameObject world, SelvaConfig selva, ReactiveMaterialTable table)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaFoliage");
            Material heliconia = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_Heliconia", TextureSet = "SelvaFoliage", Mode = EmissionMode.VChannel, Rows = new[] { "AR_Heliconia" },
                Wind = true, React = HeliconiaReact,
            }, table);
            Material understory = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_Understory", TextureSet = "SelvaFoliage", Mode = EmissionMode.Slots,
                Rows = new[] { "AR_Understory", "AR_Fern", "AR_Fungi" }, Wind = true, React = UnderstoryReact,
            }, table);
            Material lanterns = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_NoteBeacon", TextureSet = "SelvaFoliage", Mode = EmissionMode.VChannel, Rows = new[] { "AR_NoteBeacon" },
                React = LanternReact,
            }, table);

            GameObject foliage = Group(world, "Foliage");
            float far = selva.FarTexelsPerMeter / selva.NearTexelsPerMeter;

            for (int ring = 0; ring < 2; ring++)
            {
                var instances = new List<StaticCombiner.Instance>();
                for (int pc = 0; pc < 12; pc++)
                {
                    Layout.Placement placement = Layout.Heliconia(ring, pc);
                    Vector3 scale = Vector3.one * (ring == 0 ? 1f : Layout.HeliconiaRingBScale);
                    instances.Add(new StaticCombiner.Instance(kit["Heliconia"].Lod0, Matrix4x4.TRS(placement.Position, placement.FacingDeck, scale),
                        ChannelState.PitchClassStart + pc, motion: StaticCombiner.Motion.Height, phase: Phase(ring * 12 + pc)));
                }

                MergedRenderer(foliage, ring == 0 ? "HeliconiasFront" : "HeliconiasBack", instances, heliconia, 1f);
            }

            var groups = new Dictionary<string, List<StaticCombiner.Instance>>();
            string[] modules = { "Monstera", "Fern", "Palm", "Mushroom" };
            Layout.Scatter[] plants = Layout.Understory;
            for (int p = 0; p < plants.Length; p++)
            {
                Layout.Scatter plant = plants[p];
                ArtMeshBaker.BakedModule module = kit[modules[plant.Kind]];
                bool lod1 = new Vector2(plant.Position.x, plant.Position.z).magnitude > selva.UnderstoryLod1Radius;
                Mesh mesh = lod1 && module.Lod1 != null ? module.Lod1 : module.Lod0;
                string key = $"Understory{(lod1 ? "Far" : "Near")}{(plant.Position.z >= 0f ? "Front" : "Back")}";
                if (!groups.TryGetValue(key, out List<StaticCombiner.Instance> list)) groups[key] = list = new List<StaticCombiner.Instance>();
                list.Add(new StaticCombiner.Instance(mesh, Matrix4x4.TRS(plant.Position, Quaternion.Euler(0f, plant.Yaw, 0f),
                    Vector3.one * plant.Scale), motion: StaticCombiner.Motion.Height, phase: Phase(p)));
            }

            foreach (string key in new[] { "UnderstoryNearFront", "UnderstoryNearBack", "UnderstoryFarFront", "UnderstoryFarBack" })
            {
                if (groups.TryGetValue(key, out List<StaticCombiner.Instance> list))
                    MergedRenderer(foliage, key, list, understory, key.Contains("Far") ? far : 1f);
            }

            // The note lanterns: each copy's TEXCOORD3 carries its pitch class (the bake's colour) and its MIDI note; the stalk
            // sways from its foot (height) and the pod rides on its top (whole), so they move together.
            var lanternInstances = new List<StaticCombiner.Instance>();
            for (int i = 0; i < Layout.NoteBeaconCount; i++)
            {
                Layout.Placement beacon = Layout.NoteBeacon(i);
                float top = Layout.NoteBeaconTop(i);
                int midi = Layout.NoteBeaconMidi(i);
                int channel = ChannelState.PitchClassStart + midi % 12;
                lanternInstances.Add(new StaticCombiner.Instance(kit["BeaconStalk"].Lod0,
                    Matrix4x4.TRS(beacon.Position, beacon.FacingDeck, new Vector3(1f, top, 1f)), channel, midi, StaticCombiner.Motion.Height));
                lanternInstances.Add(new StaticCombiner.Instance(kit["BeaconPod"].Lod0,
                    Matrix4x4.TRS(beacon.Position + Vector3.up * (top + NoteLanternFoot), beacon.FacingDeck, Vector3.one), channel, midi,
                    StaticCombiner.Motion.Whole));
            }

            MergedRenderer(foliage, "NoteLanterns", lanternInstances, lanterns, 1f);
            ScenarioSetupUtils.RemoveUnexpectedChildren(foliage, new HashSet<string>
            {
                "HeliconiasFront", "HeliconiasBack", "UnderstoryNearFront", "UnderstoryNearBack", "UnderstoryFarFront",
                "UnderstoryFarBack", "NoteLanterns",
            });
        }

        /// <summary>A merged mesh, drawn by one static lightmapped renderer at its instances' centre (rounded to a centimetre).</summary>
        static GameObject MergedRenderer(GameObject parent, string name, IReadOnlyList<StaticCombiner.Instance> instances, Material material,
            float lightmapScale)
        {
            Vector3 pivot = Vector3.zero;
            foreach (StaticCombiner.Instance instance in instances) pivot += (Vector3)instance.Transform.GetColumn(3);
            pivot /= instances.Count;
            pivot = new Vector3(Mathf.Round(pivot.x * 100f) / 100f, 0f, Mathf.Round(pivot.z * 100f) / 100f);
            GameObject go = WorldRenderer(parent, name, SaveMerged(name, instances, pivot), material, lightmapScale);
            go.transform.localPosition = pivot;
            return go;
        }

        /// <summary>Merges the instances and saves the mesh as Meshes/Selva/Merged/Selva_&lt;name&gt;.asset (updated in place).</summary>
        static Mesh SaveMerged(string name, IReadOnlyList<StaticCombiner.Instance> instances, Vector3 pivot)
        {
            Mesh combined = StaticCombiner.Combine($"Selva_{name}", instances, pivot);
            Mesh mesh = SetupUtils.SaveMeshAsset(combined, $"{MergedFolder}/Selva_{name}.asset");
            if (mesh != combined) Object.DestroyImmediate(combined);
            return mesh;
        }

        /// <summary>
        /// Hardware (GM-20): the four speaker stacks with their glyph columns and banners, and the two sign boards, merged
        /// per material (speakers: AR_Hardware; signs: AR_Signs, one slot per sign). Each stack's glyph column stands toward
        /// the deck's axis (ahead or behind): SpeakerMirror where the axis is on the stack's left as seen from the deck. GM-18:
        /// the woofer cones pump toward the deck on the low strikes (Blender's Motion layer).
        /// </summary>
        public static void BuildHardware(GameObject world, SelvaConfig selva, ReactiveMaterialTable table)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaHardware");
            Material hardware = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_Hardware", TextureSet = "SelvaHardware", Mode = EmissionMode.Slots,
                Rows = new[] { "AR_SpeakerRings", "AR_SodiumLamps", "AR_Banner" }, Wind = true, React = SpeakerReact,
            }, table);
            Material signs = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_Signs", TextureSet = "SelvaHardware", Mode = EmissionMode.Slots,
                Rows = new[] { "AR_Sign_Lacandona", "AR_Sign_CeibaNet" },
            }, table);

            GameObject group = Group(world, "Hardware");
            var speakers = new List<StaticCombiner.Instance>();
            for (int i = 0; i < Layout.SpeakerAzimuths.Length; i++)
            {
                Layout.Placement speaker = Layout.Speaker(i);
                float azimuth = Layout.SpeakerAzimuths[i];
                string module = (azimuth < 0f) == (Mathf.Abs(azimuth) < 90f) ? "Speaker" : "SpeakerMirror";
                speakers.Add(new StaticCombiner.Instance(kit[module].Lod0, Matrix4x4.TRS(speaker.Position, speaker.FacingDeck, Vector3.one),
                    motion: StaticCombiner.Motion.Source));
            }

            MergedRenderer(group, "Speakers", speakers, hardware, 1f);

            // The sign boards hang in their gantries (Machinery).
            var boards = new List<StaticCombiner.Instance>();
            string[] boardModules = { "SignBoardA", "SignBoardB" };
            for (int i = 0; i < Layout.Signs.Length; i++)
            {
                Layout.Placement sign = Layout.Signs[i];
                boards.Add(new StaticCombiner.Instance(kit[boardModules[i]].Lod0, Matrix4x4.TRS(sign.Position, sign.FacingDeck, Vector3.one)));
            }

            MergedRenderer(group, "Signs", boards, signs, selva.FarTexelsPerMeter / selva.NearTexelsPerMeter * 2f);
            BuildSignText(group);
            ScenarioSetupUtils.RemoveUnexpectedChildren(group, new HashSet<string> { "Speakers", "Signs", "SignText0", "SignText1" });
        }

        /// <summary>
        /// Machinery (GM-20, follow-up F4), on the industrial trim and merged front/back: the seven machines, the pipe rack, the
        /// catwalk behind the deck with its street lamps, the deck's street lamps, the signs' gantries, the river's sluice and the
        /// scattered props (F5); the ruins' stones on their own limestone (AR_Ruins: lichen glowing with brilliance); and the
        /// river itself (AR_River: its water ripples with the deck's, its veins on band mid).
        /// </summary>
        public static void BuildMachinery(GameObject world, SelvaConfig selva, ReactiveMaterialTable table)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaMachinery");
            Material industrial = IndustrialMaterial(table, true);
            Material water = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_River", TextureSet = "SelvaRiver", Rows = new[] { "AR_River" }, Ripples = true, Tint = WorldTint,
            }, table);
            Material ruinStone = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_Ruins", TextureSet = "SelvaRuins", Rows = new[] { "AR_Ruins" },
            }, table);

            var pieces = new List<(Mesh mesh, Matrix4x4 place)>();
            foreach (Layout.Scatter machine in Layout.Machines)
                pieces.Add((kit[$"Machine{machine.Kind}"].Lod0, Matrix4x4.TRS(machine.Position, Quaternion.Euler(0f, machine.Yaw, 0f), Vector3.one)));
            Layout.Placement rack = Layout.PipeRack;
            pieces.Add((kit["PipeRack"].Lod0, Matrix4x4.TRS(rack.Position, Quaternion.Euler(0f, rack.Azimuth, 0f), Vector3.one)));
            pieces.Add((kit["Catwalk"].Lod0, Matrix4x4.TRS(Layout.CatwalkFoot, Quaternion.Euler(0f, 180f, 0f), Vector3.one)));
            for (int i = 0; i < Layout.CatwalkLampDistances.Length; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 foot = Layout.CatwalkLamp(i, side, out float yaw);
                    pieces.Add((kit["StreetLamp"].Lod0, Matrix4x4.TRS(foot, Quaternion.Euler(0f, yaw, 0f), Vector3.one)));
                }
            for (int i = 0; i < Layout.LampAzimuths.Length; i++)
            {
                Layout.Placement lamp = Layout.Lamp(i);
                pieces.Add((kit["StreetLamp"].Lod0, Matrix4x4.TRS(lamp.Position, lamp.FacingDeck, Vector3.one)));
            }
            foreach (Layout.Placement sign in Layout.Signs)
                pieces.Add((kit["Gantry"].Lod0, Matrix4x4.TRS(new Vector3(sign.Position.x, 0f, sign.Position.z), sign.FacingDeck, Vector3.one)));
            pieces.Add((kit["Sluice"].Lod0, Matrix4x4.TRS(Layout.SluicePosition, Quaternion.Euler(0f, Layout.SluiceYaw, 0f), Vector3.one)));
            var ruins = new List<StaticCombiner.Instance>();
            foreach (Layout.Scatter prop in Layout.Props)
            {
                var kind = (Layout.PropKind)prop.Kind;
                Matrix4x4 place = Matrix4x4.TRS(prop.Position, Quaternion.Euler(0f, prop.Yaw, 0f), Vector3.one * prop.Scale);
                if (kind == Layout.PropKind.Ruin0 || kind == Layout.PropKind.Ruin1) ruins.Add(new StaticCombiner.Instance(kit[kind.ToString()].Lod0, place));
                else pieces.Add((kit[kind.ToString()].Lod0, place));
            }

            var front = new List<StaticCombiner.Instance>();
            var back = new List<StaticCombiner.Instance>();
            foreach ((Mesh mesh, Matrix4x4 place) in pieces)
                (place.GetColumn(3).z >= 0f ? front : back).Add(new StaticCombiner.Instance(mesh, place));

            GameObject group = Group(world, "Machinery");
            MergedRenderer(group, "MachineryFront", front, industrial, 1f);
            MergedRenderer(group, "MachineryBack", back, industrial, 1f);
            MergedRenderer(group, "Ruins", ruins, ruinStone, 1f);
            WorldRenderer(group, "River", kit["River"].Lod0, water, selva.FarTexelsPerMeter / selva.NearTexelsPerMeter);
        }

        /// <summary>
        /// Ceibas (GM-20): the seven tower ceibas on the industrial trim (two variants, merged, lightmapped); their solar
        /// canopies merged by material (bands low, lowmid, mid on AR_CanopyA; presence, brilliance, click on AR_CanopyB; the
        /// slots carry each tree's band, large areas on safe channels; the panels flutter with the band's energy); and,
        /// probe-lit (thin or hanging): their sap lines and lianas in their band (per-vertex channel; pulses run up them), the
        /// fibres arcing between them in theirs (AR_Fibres: pulses run out from the deck), the black cables with their sensor
        /// pods and the cables over the ground (pulses along them), and the epiphytes at each tower's anchors (bromeliads
        /// click, shelf fungi brilliance, alternating).
        /// </summary>
        public static void BuildCeibas(GameObject world, SelvaConfig selva, ReactiveMaterialTable table)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaCeiba");
            Material industrial = IndustrialMaterial(table, true);
            Material industrialProbe = IndustrialMaterial(table, false);
            Material canopyA = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_CanopyA", TextureSet = "SelvaCeiba", Mode = EmissionMode.Slots,
                Rows = new[] { "AR_Canopy_low", "AR_Canopy_lowmid", "AR_Canopy_mid" }, React = CanopyReact, Tint = WorldTint,
            }, table);
            Material canopyB = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_CanopyB", TextureSet = "SelvaCeiba", Mode = EmissionMode.Slots,
                Rows = new[] { "AR_Canopy_presence", "AR_Canopy_brilliance", "AR_Canopy_click" }, React = CanopyReact, Tint = WorldTint,
            }, table);
            Material glow = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_LianaFiber", TextureSet = "SelvaCeiba", Mode = EmissionMode.VChannel, Rows = new[] { "AR_LianaFiber" },
                Lightmapped = false, Pulse = SapPulse,
            }, table);
            Material fibre = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_Fibres", TextureSet = "SelvaCeiba", Mode = EmissionMode.VChannel, Rows = new[] { "AR_LianaFiber" },
                Lightmapped = false, Pulse = FibrePulse,
            }, table);

            GameObject group = Group(world, "Ceibas");
            float far = selva.FarTexelsPerMeter / selva.NearTexelsPerMeter;
            var towers = new List<StaticCombiner.Instance>();
            var canopiesA = new List<StaticCombiner.Instance>();
            var canopiesB = new List<StaticCombiner.Instance>();
            var glows = new List<StaticCombiner.Instance>();
            var epiphytes = new List<StaticCombiner.Instance>();
            for (int i = 0; i < Layout.CeibaCount; i++)
            {
                Vector3 position = Layout.Ceiba(i).Position;
                int band = Layout.CeibaBands[i];
                Matrix4x4 place = Matrix4x4.Translate(position);
                ArtMeshBaker.BakedModule tower = kit[$"CeibaTower{i % 2}"];
                towers.Add(new StaticCombiner.Instance(tower.Lod0, place));
                (band <= ChannelState.BandMid ? canopiesA : canopiesB).Add(new StaticCombiner.Instance(kit[$"CeibaCanopy{i}"].Lod0, place,
                    band, motion: StaticCombiner.Motion.Source, phase: Phase(i)));
                glows.Add(new StaticCombiner.Instance(kit[$"CeibaGlow{i}"].Lod0, place, band));

                for (int a = 0; a < tower.Anchors.Length; a++)
                {
                    bool fungus = (a + i) % 2 == 0;
                    Vector3 outward = new Vector3(tower.Anchors[a].x, 0f, tower.Anchors[a].z).normalized;
                    epiphytes.Add(new StaticCombiner.Instance(kit[fungus ? "ShelfFungus" : "Bromeliad"].Lod0,
                        Matrix4x4.TRS(position + tower.Anchors[a], Quaternion.LookRotation(outward, Vector3.up), Vector3.one),
                        fungus ? ChannelState.BandBrilliance : ChannelState.BandClick));
                }
            }

            var fibres = new List<StaticCombiner.Instance>();
            for (int b = 0; b < ChannelState.BandCount; b++)
                fibres.Add(new StaticCombiner.Instance(kit[$"Fibres{b}"].Lod0, Matrix4x4.identity, b));

            MergedRenderer(group, "Towers", towers, industrial, 1f);
            MergedRenderer(group, "CanopiesA", canopiesA, canopyA, far);
            MergedRenderer(group, "CanopiesB", canopiesB, canopyB, far);
            MergedDynamic(group, "CeibaGlow", glows, glow);
            MergedDynamic(group, "Epiphytes", epiphytes, glow);
            MergedDynamic(group, "Fibres", fibres, fibre);
            DynamicRenderer(group, "Cables", kit["Cables"].Lod0, industrialProbe);
            DynamicRenderer(group, "GroundCables", kit["GroundCables"].Lod0, industrialProbe);
            ScenarioSetupUtils.RemoveUnexpectedChildren(group, new HashSet<string>
            {
                "Towers", "CanopiesA", "CanopiesB", "CeibaGlow", "Epiphytes", "Fibres", "Cables", "GroundCables",
            });
        }

        /// <summary>
        /// AR_Industrial: the shared industrial trim (SelvaTrim, kit/Selva/_trim.py), its slots the displays and status LEDs
        /// (presence), the hazard lamps and beacons (onset) and the sodium lamps (rms); lightmapped for static scenery, or
        /// probe-lit (AR_IndustrialProbe) for what moves or is too thin to bake: the cables, which carry pulses (GM-18). Its
        /// displays show the live spectrum.
        /// </summary>
        public static Material IndustrialMaterial(ReactiveMaterialTable table, bool lightmapped) => SelvaMaterials.Build(new SelvaMaterialSpec
        {
            Name = lightmapped ? "AR_Industrial" : "AR_IndustrialProbe", TextureSet = "SelvaTrim", Mode = EmissionMode.Slots,
            Rows = new[] { "AR_Displays", "AR_HazardLamps", "AR_SodiumLamps" }, Lightmapped = lightmapped,
            Equalizer = DisplayEqualizer, Pulse = lightmapped ? null : CablePulse,
        }, table);

        /// <summary>A merged mesh in world space, drawn by one probe-lit renderer (hanging, thin or moving pieces).</summary>
        static GameObject MergedDynamic(GameObject parent, string name, IReadOnlyList<StaticCombiner.Instance> instances, Material material) =>
            DynamicRenderer(parent, name, SaveMerged(name, instances, Vector3.zero), material);

        /// <summary>
        /// The 22 far ceibas (GM-20, PERF-03): impostor cards (NM_Impostor, four variants) facing the deck, merged into one
        /// mesh; each card's rim glows faintly in its band (per-vertex channel). Pre-lit: not lightmapped, no probes.
        /// </summary>
        public static void BuildFarCeibas(GameObject world)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaImpostor");
            SetupUtils.EnsureFolder(SelvaMaterials.Folder);
            Material material = SetupUtils.EnsureMaterial(SelvaMaterials.MaterialPath("Selva_Impostor"), ImpostorShader);
            foreach ((string property, string map) in new[] { ("_BaseMap", "AlbedoA"), ("_EmissionMap", "Emissive") })
            {
                string path = $"{SelvaMaterials.TexturesFolder}/SelvaImpostor_{map}.png";
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null) throw new InvalidOperationException($"[Setup] Missing {path}. Build the art first (docs/ART_PIPELINE.md).");
                if (material.GetTexture(property) != texture) material.SetTexture(property, texture);
            }

            ScenarioSetupUtils.SetFloat(material, "_EmissionIdle", 0.15f);
            ScenarioSetupUtils.SetFloat(material, "_EmissionPeak", 2f);
            ScenarioSetupUtils.SetFloat(material, "_Cutoff", 0.5f);
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);

            var cards = new List<StaticCombiner.Instance>();
            Layout.Scatter[] trees = Layout.FarCeibas;
            for (int i = 0; i < trees.Length; i++)
            {
                Vector3 toDeck = -new Vector3(trees[i].Position.x, 0f, trees[i].Position.z).normalized;
                cards.Add(new StaticCombiner.Instance(kit[$"Card{i % ImpostorVariants}"].Lod0,
                    Matrix4x4.TRS(trees[i].Position, Quaternion.LookRotation(toDeck, Vector3.up), Vector3.one * trees[i].Scale),
                    trees[i].Kind));
            }

            GameObject group = Group(world, "FarCeibas");
            Mesh mesh = SaveMerged("FarCeibas", cards, Vector3.zero);
            GameObject go = SetupUtils.EnsureChild(group, "Cards");
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            SetupUtils.EnsureComponent<MeshFilter>(go).sharedMesh = mesh;
            SetupUtils.ConfigureUnlitRenderer(SetupUtils.EnsureComponent<MeshRenderer>(go), material);
            GameObjectUtility.SetStaticEditorFlags(go, 0);
        }

        /// <summary>
        /// The temple-megastructure (GM-20) at its layout position facing the deck, lightmapped at the far density, its
        /// windows, edges and brocade friezes on safe channels (its edges flood in the KeyColor during a Surge; pulses run up
        /// them with every strike, and the screen shows the spectrum under its text, GM-18); the skyline around it (probe-lit:
        /// too far for the bake); and the eight Surge lasers fanning from the roof comb's top.
        /// </summary>
        public static void BuildTemple(GameObject world, SelvaConfig selva, ReactiveMaterialTable table)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaMegastructure");
            Material temple = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_Megastructure", TextureSet = "SelvaMegastructure", Mode = EmissionMode.Slots,
                Rows = new[] { "AR_Megastructure_Windows", "AR_Megastructure_Edges", "AR_TempleFrieze" },
                FogScale = selva.MegastructureFogScale, SurgeFlood = new Vector3(0f, 1f, 0f), Pulse = TemplePulse,
                Equalizer = ScreenEqualizer, Tint = TempleTint,
            }, table);
            Material rig = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_TempleRig", TextureSet = "SelvaMegastructure", Mode = EmissionMode.Slots,
                Rows = new[] { "AR_Megastructure_Windows", "AR_Megastructure_Edges", "AR_TempleFrieze" }, Lightmapped = false,
                FogScale = selva.MegastructureFogScale, SurgeFlood = new Vector3(0f, 1f, 0f), Tint = RigTint,
            }, table);
            Material skyline = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_Skyline", TextureSet = "SelvaMegastructure", Mode = EmissionMode.Slots,
                Rows = new[] { "AR_Megastructure_Windows", "AR_Beacons", "AR_Megastructure_Edges" }, Lightmapped = false,
                FogScale = selva.MegastructureFogScale, Tint = SkylineTint,
            }, table);

            GameObject group = Group(world, "Temple");
            Quaternion facing = Quaternion.LookRotation(-new Vector3(Layout.TemplePosition.x, 0f, Layout.TemplePosition.z).normalized);
            GameObject body = WorldRenderer(group, "Megastructure", kit["Temple"].Lod0, temple, selva.FarTexelsPerMeter / selva.NearTexelsPerMeter);
            body.transform.SetLocalPositionAndRotation(Layout.TemplePosition, facing);
            GameObject cranes = DynamicRenderer(group, "Rig", kit["TempleRig"].Lod0, rig);
            cranes.transform.SetLocalPositionAndRotation(Layout.TemplePosition, facing);
            DynamicRenderer(group, "Skyline", kit["Skyline"].Lod0, skyline);

            Vector3 combTop = Layout.TemplePosition + facing * kit["Temple"].Anchors[0];
            BuildLasers(group, selva, combTop);
            BuildScreenText(group, Layout.TemplePosition + facing * kit["Temple"].Anchors[1], facing);
        }

        /// <summary>
        /// The temple's screen (the demo's CEIBA·NET board): its title and the live resonance line (SelvaSignage), TextMeshPro
        /// in Chakra Petch, just in front of the screen's glass and facing the deck with the temple.
        /// </summary>
        static void BuildScreenText(GameObject group, Vector3 front, Quaternion facing)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SignFontPath);
            if (font == null) throw new InvalidOperationException($"[Setup] Missing {SignFontPath}.");
            TMP_Text Line(string name, string content, float y, Vector2 size, float maxSize, Color color)
            {
                GameObject go = SetupUtils.EnsureChild(group, name);
                // TextMeshPro reads from its −Z side: turn it with the temple so it faces the deck.
                go.transform.SetLocalPositionAndRotation(front + facing * new Vector3(0f, y, 0f), facing * Quaternion.Euler(0f, 180f, 0f));
                var text = SetupUtils.EnsureComponent<TextMeshPro>(go);
                text.font = font;
                text.text = content;
                text.enableAutoSizing = true;
                text.fontSizeMin = 1f;
                text.fontSizeMax = maxSize;
                text.alignment = TextAlignmentOptions.Left;
                text.color = color;
                text.rectTransform.sizeDelta = size;
                text.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                EditorUtility.SetDirty(text);
                return text;
            }

            Line("ScreenTitle", ScreenTitle, 0.45f, new Vector2(ScreenTextWidth, 1.3f), 14f, ScreenTitleColor);
            TMP_Text line = Line("ScreenLine", string.Format(SelvaSignage.ResonanceFormat, 110f, 2093f), -0.6f,
                new Vector2(ScreenTextWidth, 0.5f), 3.5f, ScreenLineColor);
            SelvaSignage signage = SetupUtils.EnsureComponent<SelvaSignage>(group);
            SetupUtils.Wire(signage, "_resonance", line);
            SetupUtils.Wire(signage, "_instrument", AssetDatabase.LoadAssetAtPath<InstrumentConfig>(InstrumentConfigPath));
        }

        /// <summary>Surge: beams fanned in the plane facing the deck, each sweeping slowly; shown only while a Surge lasts.</summary>
        static void BuildLasers(GameObject group, SelvaConfig selva, Vector3 origin)
        {
            var data = new MeshData(8);
            QuadBuilder.Build(data, selva.LaserWidth, selva.LaserLength, new Vector2(0.5f, 0f));
            Mesh built = data.ToMesh("Selva_LaserBeam");
            Mesh beam = SetupUtils.SaveMeshAsset(built, $"{ArtMeshBaker.MeshesFolder}/{Area}/Selva_LaserBeam.asset");
            if (beam != built) Object.DestroyImmediate(built);
            SetupUtils.EnsureFolder(SelvaMaterials.Folder);
            Material material = SetupUtils.EnsureMaterial(SelvaMaterials.MaterialPath("Selva_Laser"), GlowShader);
            ScenarioSetupUtils.SetFloat(material, "_ColorSource", 1f);
            ScenarioSetupUtils.SetFloat(material, "_SurgeDrive", 1f);
            ScenarioSetupUtils.SetFloat(material, "_SurgeAlpha", selva.LaserSurgeAlpha);
            ScenarioSetupUtils.SetFloat(material, "_AcrossAxis", 0f);
            ScenarioSetupUtils.SetFloat(material, "_Softness", 0.5f);
            ScenarioSetupUtils.SetFloat(material, "_AlongFade", 0.7f);
            ScenarioSetupUtils.SetFloat(material, "_Fog", 1f);
            ScenarioSetupUtils.SetFloat(material, "_FogScale", selva.MegastructureFogScale);

            GameObject lasers = SetupUtils.EnsureChild(group, "Lasers");
            Quaternion facingDeck = Quaternion.LookRotation(-new Vector3(origin.x, 0f, origin.z).normalized);
            lasers.transform.SetLocalPositionAndRotation(origin, facingDeck);
            var renderers = new List<Object>();
            var expected = new HashSet<string>();
            for (int i = 0; i < selva.LaserCount; i++)
            {
                string name = $"Laser{i}";
                expected.Add(name);
                float roll = Mathf.Lerp(-selva.LaserFanDegrees, selva.LaserFanDegrees, selva.LaserCount > 1 ? i / (selva.LaserCount - 1f) : 0.5f);
                GameObject laser = SetupUtils.EnsureChild(lasers, name);
                laser.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 0f, roll));
                SetupUtils.EnsureComponent<MeshFilter>(laser).sharedMesh = beam;
                var renderer = SetupUtils.EnsureComponent<MeshRenderer>(laser);
                SetupUtils.ConfigureUnlitRenderer(renderer, material);
                renderer.enabled = false; // SurgeSetPiece shows them during a Surge
                renderers.Add(renderer);
                SinusoidSweep sweep = SetupUtils.EnsureComponent<SinusoidSweep>(laser);
                sweep.Configure(Vector3.forward, selva.LaserSweepDegrees, selva.LaserSweepHz, i / (float)selva.LaserCount);
                EditorUtility.SetDirty(sweep);
            }

            ScenarioSetupUtils.RemoveUnexpectedChildren(lasers, expected);
            SurgeSetPiece surge = SetupUtils.EnsureComponent<SurgeSetPiece>(lasers);
            ScenarioSetupUtils.WireArray(surge, "_renderers", renderers.ToArray());
        }

        /// <summary>
        /// The crown (GM-20): the Maya calendar wheel facing the player's head, its core and halo still, its number and day
        /// rings counter-rotating (CalendarSpin), the whole breathing in Idle. Probe-lit: the rings turn.
        /// </summary>
        public static void BuildCrown(GameObject world, SelvaConfig selva, ReactiveMaterialTable table)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaCalendar");
            Material calendar = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_Calendar", TextureSet = "SelvaCalendar", Mode = EmissionMode.Slots,
                Rows = new[] { "AR_Mandala_Core", "AR_Mandala_Spikes", "AR_Mandala_Halo" }, Lightmapped = false,
                FogScale = selva.MegastructureFogScale, Tint = WorldTint,
            }, table);

            GameObject crown = Group(world, "Crown");
            Vector3 toHead = new Vector3(0f, PlayerEyeHeight, 0f) - Layout.CrownPosition;
            crown.transform.SetLocalPositionAndRotation(Layout.CrownPosition, Quaternion.LookRotation(toHead.normalized, Vector3.up));
            DynamicRenderer(crown, "Core", kit["CalendarCore"].Lod0, calendar);
            GameObject numbers = DynamicRenderer(crown, "Numbers", kit["CalendarNumbers"].Lod0, calendar);
            GameObject days = DynamicRenderer(crown, "Days", kit["CalendarDays"].Lod0, calendar);
            DynamicRenderer(crown, "Halo", kit["CalendarHalo"].Lod0, calendar);

            CalendarSpin spin = SetupUtils.EnsureComponent<CalendarSpin>(crown);
            SetupUtils.Wire(spin, "_config", selva);
            SetupUtils.Wire(spin, "_numbers", numbers.transform);
            SetupUtils.Wire(spin, "_days", days.transform);
            IdleScaleBreath breath = SetupUtils.EnsureComponent<IdleScaleBreath>(crown);
            breath.Configure(selva.CalendarBreathScale, selva.CalendarBreathPeriod);
            EditorUtility.SetDirty(breath);
        }

        /// <summary>A renderer that moves or is too far to bake: lit by the probes, casting nothing, not static.</summary>
        static GameObject DynamicRenderer(GameObject parent, string name, Mesh mesh, Material material)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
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

        /// <summary>
        /// The 96 drones (GM-20, follow-up F5: the demo's quadcopters, replacing the fireflies): one SelvaDrone mesh drawn
        /// instanced by DroneSwarm, with a probe-lit trim material per set whose slot 1 follows that set's AR_Firefly row
        /// (A click, B brilliance, C onset), so each drone's lamps glow in its set's colour; and a halo at each nose, the
        /// fireflies' round NM_Glow cards in the fog (one ParticleSystem that never simulates: DroneSwarm writes it).
        /// </summary>
        public static void BuildDrones(GameObject world, ReactiveMaterialTable table)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaDrone");
            string[] setNames = { "A", "B", "C" };
            var materials = new Material[setNames.Length];
            for (int s = 0; s < setNames.Length; s++)
            {
                materials[s] = SelvaMaterials.Build(new SelvaMaterialSpec
                {
                    Name = "AR_Drone_" + setNames[s], TextureSet = "SelvaTrim", Mode = EmissionMode.Slots,
                    Rows = new[] { "AR_Firefly_" + setNames[s] }, Lightmapped = false,
                }, table);
            }

            Transform fireflies = world.transform.Find("Fireflies");
            if (fireflies != null) UnityEngine.Object.DestroyImmediate(fireflies.gameObject);

            GameObject go = Group(world, "Drones");
            Layout.Scatter[] drones = Layout.Drones;
            ParticleSystem halos = BuildHalos(go, drones.Length);
            var colors = new Color[setNames.Length];
            ReactiveMaterialTable.Entry first = default;
            for (int s = 0; s < setNames.Length; s++)
            {
                if (!table.TryGet("AR_Firefly_" + setNames[s], out ReactiveMaterialTable.Entry row))
                    throw new InvalidOperationException($"[Setup] No 'AR_Firefly_{setNames[s]}' row in the reactive table.");
                colors[s] = row.EmissionColor;
                if (s == 0) first = row;
            }

            var homes = new Vector3[drones.Length];
            var sets = new int[drones.Length];
            var phases = new float[drones.Length];
            for (int i = 0; i < drones.Length; i++)
            {
                homes[i] = drones[i].Position;
                sets[i] = drones[i].Kind;
                phases[i] = drones[i].Scale;
            }

            DroneSwarm swarm = SetupUtils.EnsureComponent<DroneSwarm>(go);
            var serialized = new SerializedObject(swarm);
            serialized.FindProperty("_mesh").objectReferenceValue = kit["Drone"].Lod0;
            SetArray(serialized.FindProperty("_materials"), materials.Length, (p, i) => p.objectReferenceValue = materials[i]);
            SetArray(serialized.FindProperty("_homes"), homes.Length, (p, i) => p.vector3Value = homes[i]);
            SetArray(serialized.FindProperty("_sets"), sets.Length, (p, i) => p.intValue = sets[i]);
            SetArray(serialized.FindProperty("_phases"), phases.Length, (p, i) => p.floatValue = phases[i]);
            serialized.FindProperty("_halos").objectReferenceValue = halos;
            SetArray(serialized.FindProperty("_colors"), colors.Length, (p, i) => p.colorValue = colors[i]);
            serialized.FindProperty("_idleLevel").floatValue = first.EmissionIdle;
            serialized.FindProperty("_peak").floatValue = first.EmissionPeak;
            serialized.FindProperty("_haloSize").floatValue = DroneHaloSize;
            serialized.FindProperty("_brightnessScale").floatValue = DroneHaloBrightness;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The drones' halos: a ParticleSystem that never simulates, round NM_Glow cards in the fog.</summary>
        static ParticleSystem BuildHalos(GameObject go, int count)
        {
            SetupUtils.EnsureFolder(SelvaMaterials.Folder);
            Material material = SetupUtils.EnsureMaterial(SelvaMaterials.MaterialPath("Selva_DroneHalo"), GlowShader);
            ScenarioSetupUtils.SetFloat(material, "_ColorSource", 0f);
            ScenarioSetupUtils.SetFloat(material, "_Shape", 1f);
            ScenarioSetupUtils.SetFloat(material, "_Intensity", 3f);
            ScenarioSetupUtils.SetFloat(material, "_Fog", 1f);

            var system = SetupUtils.EnsureComponent<ParticleSystem>(go);
            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.playOnAwake = true;
            main.maxParticles = count;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 1e6f;
            main.startSpeed = 0f;
            main.startSize = DroneHaloSize;
            main.gravityModifier = 0f;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            SetupUtils.ConfigureUnlitRenderer(renderer, material);
            return system;
        }

        static void SetArray(SerializedProperty array, int count, Action<SerializedProperty, int> set)
        {
            array.arraySize = count;
            for (int i = 0; i < count; i++) set(array.GetArrayElementAtIndex(i), i);
        }

        /// <summary>The two signs' text (TextMeshPro, Chakra Petch 700) just in front of their boards, and the live CEIBA·NET line.</summary>
        static void BuildSignText(GameObject group)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SignFontPath);
            if (font == null) throw new InvalidOperationException($"[Setup] Missing {SignFontPath}.");
            string[] lines = { "SELVA LACANDONA · BIOSÍNTESIS · SECTOR 07 · CHIAPAS · MX", SelvaSignage.CeibaNetFormat };
            var texts = new TMP_Text[Layout.Signs.Length];
            for (int i = 0; i < Layout.Signs.Length; i++)
            {
                Layout.Placement sign = Layout.Signs[i];
                GameObject go = SetupUtils.EnsureChild(group, $"SignText{i}");
                // TextMeshPro reads from its −Z side: turn it to face the deck with the board.
                go.transform.SetLocalPositionAndRotation(sign.Position + sign.FacingDeck * new Vector3(0f, 0f, SignTextOffset),
                    sign.FacingDeck * Quaternion.Euler(0f, 180f, 0f));
                var text = SetupUtils.EnsureComponent<TextMeshPro>(go);
                text.font = font;
                text.text = i == 0 ? lines[0] : string.Format(lines[1], 131f, 1047f);
                text.enableAutoSizing = true;
                text.fontSizeMin = 1f;
                text.fontSizeMax = 6f;
                text.alignment = TextAlignmentOptions.Center;
                text.color = SignTextColor;
                text.rectTransform.sizeDelta = new Vector2(Layout.SignWidth - 0.6f, Layout.SignHeight - 0.5f);
                text.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                EditorUtility.SetDirty(text);
                texts[i] = text;
            }

            SelvaSignage signage = SetupUtils.EnsureComponent<SelvaSignage>(group);
            SetupUtils.Wire(signage, "_ceibaNet", texts[1]);
            SetupUtils.Wire(signage, "_instrument", AssetDatabase.LoadAssetAtPath<InstrumentConfig>(InstrumentConfigPath));
        }

        /// <summary>
        /// The demo's lights, all Baked (5.2): sodium at each bollard lens, the cyan overhead, the magenta back light, the
        /// front fill and the moon; and the scene's hemisphere ambient, which the bake carries into the lightmaps and probes.
        /// </summary>
        public static void BuildLights(GameObject world, SelvaConfig selva, Vector3[] lenses)
        {
            GameObject lighting = SetupUtils.EnsureChild(world, "Lighting");
            GameObject lights = SetupUtils.EnsureChild(lighting, "Lights");
            lights.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var expected = new HashSet<string>();
            foreach (BakedPointLight point in selva.PointLights)
            {
                if (!point.AtBollards)
                {
                    BakedLight(lights, point.Name, LightType.Point, point.Position, Quaternion.identity, point.Color, point.Intensity, point.Range);
                    expected.Add(point.Name);
                    continue;
                }

                for (int i = 0; i < lenses.Length; i++)
                {
                    string name = $"{point.Name}{i}";
                    BakedLight(lights, name, LightType.Point, lenses[i] + point.Position, Quaternion.identity, point.Color, point.Intensity, point.Range);
                    expected.Add(name);
                }
            }

            Quaternion moon = Quaternion.LookRotation(-selva.MoonDirection.normalized, Vector3.up);
            BakedLight(lights, "Moon", LightType.Directional, Vector3.zero, moon, selva.MoonColor, selva.MoonIntensity, 0f);
            expected.Add("Moon");
            ScenarioSetupUtils.RemoveUnexpectedChildren(lights, expected);

            Color sky = selva.AmbientSky * selva.AmbientIntensity, ground = selva.AmbientGround * selva.AmbientIntensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = Color.Lerp(sky, ground, 0.5f);
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
        }

        static void BakedLight(GameObject parent, string name, LightType type, Vector3 position, Quaternion rotation, Color color,
            float intensity, float range)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            var light = SetupUtils.EnsureComponent<Light>(go);
            light.type = type;
            light.lightmapBakeType = LightmapBakeType.Baked;
            light.color = color;
            light.intensity = intensity;
            if (type != LightType.Directional) light.range = range;
            light.shadows = LightShadows.Soft;
            if (type == LightType.Directional) light.shadowAngle = 1f;
            else light.shadowRadius = 0.05f;
            EditorUtility.SetDirty(light);
        }

        static GameObject Group(GameObject world, string name)
        {
            GameObject group = SetupUtils.EnsureChild(world, name);
            group.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            group.transform.localScale = Vector3.one;
            return group;
        }

        /// <summary>
        /// A static scenery renderer in world space: lightmapped at <paramref name="lightmapScale"/> × the near density, casting
        /// into the bake (no realtime light casts shadows), its reflections from the deck's probe.
        /// </summary>
        public static GameObject WorldRenderer(GameObject parent, string name, Mesh mesh, Material material, float lightmapScale)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one;
            SetupUtils.EnsureComponent<MeshFilter>(go).sharedMesh = mesh;
            var renderer = SetupUtils.EnsureComponent<MeshRenderer>(go);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = false;
            renderer.receiveGI = ReceiveGI.Lightmaps;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderer.scaleInLightmap = lightmapScale;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic |
                                                       StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            EditorUtility.SetDirty(renderer);
            return go;
        }
    }
}
