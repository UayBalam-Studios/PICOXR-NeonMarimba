using System;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// Selva Lacandona layout (GM-20): where the reference demo puts each element, in world space around the deck
    /// center at the origin. Azimuths are degrees clockwise from +Z (the temple), positive to the player's right
    /// (Section 4). Elements that face the deck turn their +Z toward the origin. The scattered elements (machines,
    /// understory, props, far ceibas, drones) come from the scenario seed, rejection-sampled away from everything placed
    /// by hand and from a sightline corridor to the temple. Plain C#; the setup and the Blender kit place everything from here.
    /// </summary>
    public static class SelvaLacandonaLayout
    {
        public readonly struct Placement
        {
            public readonly Vector3 Position;
            public readonly float Azimuth;

            public Placement(float radius, float azimuth, float height = 0f)
            {
                Azimuth = azimuth;
                Position = OnCircle(radius, azimuth, height);
            }

            /// <summary>Upright, with +Z toward the deck center.</summary>
            public Quaternion FacingDeck => Quaternion.Euler(0f, Azimuth + 180f, 0f);
        }

        /// <summary>The scattered understory's kinds (the demo's PCB-vein monstera, ferns, palms and mushrooms).</summary>
        public enum UnderstoryKind { Monstera, Fern, Palm, Mushroom }

        /// <summary>The scattered props' kinds (SelvaMachinery's modules of the same names); the ruins are old Maya stonework.</summary>
        public enum PropKind { Crate, Barrel, Spool, JunctionBox, Ruin0, Ruin1 }

        /// <summary>One scattered element: where, its yaw (degrees), scale and kind or band.</summary>
        public readonly struct Scatter
        {
            public readonly Vector3 Position;
            public readonly float Yaw;
            public readonly float Scale;
            public readonly int Kind;

            public Scatter(Vector3 position, float yaw, float scale, int kind)
            {
                Position = position;
                Yaw = yaw;
                Scale = scale;
                Kind = kind;
            }

            public float Radius => new Vector2(Position.x, Position.z).magnitude;
            public float Azimuth => Mathf.Atan2(Position.x, Position.z) * Mathf.Rad2Deg;
            public Quaternion Rotation => Quaternion.Euler(0f, Yaw, 0f);
        }

        public static readonly int Seed = ScenarioDefinition.DefaultSeed(ScenarioId.Selva);

        // Deck and ground (Phase 7's gray box keeps the disc until the deck art replaces it).
        public const float DeckRadius = 3.5f;
        public const int DeckSegments = 96;
        public const float DeckTile = 0.8f;
        public const float DeckSeamWidth = 0.03f;
        public const float DeckRimWidth = 0.18f;
        public const float GroundRadius = 40f;
        public const int GroundSegments = 96;
        public const float GroundFadeStart = 18f;
        public const float GroundFadeEnd = 40f;
        public const float SkyRadius = 450f;

        // The demo's deck: a hexagon pointed on ±X (top circumradius 3.3 m, a skirt to 3.75 m 0.16 m down), hex cells
        // 0.505 m flat to flat, and six sodium bollards at its corners.
        public const float DeckHexRadius = 3.3f;
        public const float DeckSkirtRadius = 3.75f;
        public const float DeckSkirtDepth = 0.16f;
        public const float DeckCell = 0.505f;
        public const float BollardRadius = 3.45f;
        public static readonly float[] BollardAzimuths = { -150f, -90f, -30f, 30f, 90f, 150f };
        public const float BollardLampHeight = 0.93f;

        // The terrain reaches past the temple's base (z 40–80) so it stands on ground.
        public const float TerrainRadius = 100f;

        // Heliconias (24): ring A in front from C at −70° to B at +70°, ring B behind mirrored, C at −110° to B at +110°
        // through 180°.
        public const float HeliconiaRingA = 4.7f;
        public const float HeliconiaRingB = 5.5f;
        public const float HeliconiaArc = 140f;
        public const float HeliconiaFrontStart = -70f;
        public const float HeliconiaBackStart = -110f;
        /// <summary>Ring B's heliconias stand taller (the demo's 2.7 m against ring A's 2.2 m).</summary>
        public const float HeliconiaRingBScale = 1.2f;

        // Note lanterns (25, the demo's note beacons): one per note C3–C5, behind the front heliconias from −66° (C3) to
        // +66° (C5), staggered between two radii and stepped back where a speaker stack stands; their lanterns ride
        // lower from left to right, a little up and down.
        public const int NoteBeaconLowMidi = 48;
        public const int NoteBeaconCount = 25;
        public const float NoteBeaconArc = 120f;
        public static readonly float[] NoteBeaconRadii = { 6.4f, 7.2f };
        public const float NoteBeaconSpeakerRadius = 7.7f;
        public const float NoteBeaconTopHigh = 2.6f;
        public const float NoteBeaconTopLow = 1.5f;

        public const float StelaRadius = 8.6f;
        public static readonly float[] StelaAzimuths = { -125f, -28f, 28f, 125f };

        public const float SpeakerRadius = 5.6f;
        public static readonly float[] SpeakerAzimuths = { -142f, -38f, 38f, 142f };

        public const float LampRadius = 7.4f;
        /// <summary>
        /// The deck's street lamps, clear of the sightlines to the temple (0°), the signs (−76°, 99°) and the catwalk (180°).
        /// </summary>
        public static readonly float[] LampAzimuths = { -125f, -100f, 72f, 125f };

        /// <summary>
        /// The seven tower ceibas where the demo stands them: five ringing the clearing at about 16 m, two further out on
        /// either side of the sightline to the temple.
        /// </summary>
        public static readonly Placement[] CeibaPlacements =
        {
            new Placement(15.7f, -149f), new Placement(16.1f, -95f), new Placement(15.7f, -37f), new Placement(16.2f, 34f),
            new Placement(15.6f, 138f), new Placement(31.9f, -41f), new Placement(36.1f, 42f),
        };
        public static int CeibaCount => CeibaPlacements.Length;
        /// <summary>Each tower's band, for its canopy and its sap alike (the demo's: presence, mid, low, lowmid, brilliance, click, low).</summary>
        public static readonly int[] CeibaBands = { 3, 2, 0, 1, 4, 5, 0 };

        public const float SignRadius = 12.2f;
        /// <summary>The two signs, their boards hanging just under their gantries' trusses.</summary>
        public static readonly Placement[] Signs = { new Placement(SignRadius, -76f, 4.6f), new Placement(SignRadius, 99f, 4.6f) };
        /// <summary>A sign board's size (its gantry's legs stand 3.3 m either side of its centre).</summary>
        public const float SignWidth = 6f;
        public const float SignHeight = 1.5f;

        public static readonly Vector3 TemplePosition = new Vector3(0f, 0f, 60f);
        public const float TempleBase = 40f;
        public const float TempleHeight = 45f;

        /// <summary>The temple's crown, the Maya calendar wheel, facing the deck.</summary>
        public static readonly Vector3 CrownPosition = new Vector3(0f, 52f, 62f);
        public const float CrownRadius = 9f;

        // The sightline to the temple and its crown: nothing tall stands within this half-angle beyond the near ring.
        public const float CorridorHalfAngle = 9f;
        public const float CorridorStart = 7.5f;

        // Scatter counts and rings (PRD GM-20, the demo's mix: 34 broadleaf monsteras, 48 ferns, 16 tall palms, 26
        // mushroom clusters). The tall ones (monsteras and palms) also keep out of a wider wedge toward the temple.
        public static readonly int[] UnderstoryCounts = { 34, 48, 16, 26 }; // Monstera, Fern, Palm, Mushroom
        static readonly Vector2[] UnderstoryRadii = { new(5.5f, 22f), new(5f, 20f), new(7f, 26f), new(5f, 18f) };
        static readonly Vector2[] UnderstoryScales = { new(0.85f, 1.4f), new(0.9f, 1.6f), new(0.85f, 1.15f), new(0.8f, 1.5f) };
        static readonly float[] UnderstorySpacing = { 2.0f, 1.2f, 3.5f, 0.9f };
        /// <summary>Monsteras and palms stand clear of this half-angle toward the temple (they'd hide its lower tiers).</summary>
        public const float TallPlantHalfAngle = 22f;
        public const int FarCeibaCount = 22;
        public const float FarCeibaMin = 30f;
        public const float FarCeibaMax = 73f;
        public const float FarCeibaSpacing = 7f;
        public const float FarCeibaCorridor = 22f;
        // The demo's 96 drones (follow-up F5, replacing the fireflies): homes in a shell round the clearing above the
        // low plants and the props, each kept clear of everything tall by the farthest it strays (DroneReach: DroneSwarm's
        // widest drift × √2); the low ones, under DroneLowCeiling, also clear of the heliconias, lanterns, speakers,
        // stelae, machines and palm trunks.
        public const int DroneCount = 96;
        public const float DroneMinRadius = 4.6f;
        public const float DroneMaxRadius = 12.5f;
        public const float DroneMinHeight = 1.8f;
        public const float DroneMaxHeight = 7f;
        public const float DroneLowCeiling = 4.2f;
        public const float DroneReach = 1.25f;
        public const float DroneSpacing = 1f;

        // Props (follow-up F5): clusters of crates, barrels, cable spools and junction boxes after the demo's clutter, and
        // the stones of old Maya ruins; each cluster one of a few themes, its members round its centre.
        public const int PropClusterCount = 14;
        public static readonly PropKind[][] PropThemes =
        {
            new[] { PropKind.Crate, PropKind.Crate, PropKind.Barrel },
            new[] { PropKind.Barrel, PropKind.Barrel, PropKind.Barrel, PropKind.Crate },
            new[] { PropKind.Spool, PropKind.JunctionBox },
            new[] { PropKind.Ruin0, PropKind.Ruin1, PropKind.Ruin0 },
            new[] { PropKind.Crate, PropKind.Spool, PropKind.Barrel },
        };
        public const float PropMinRadius = 6f;
        public const float PropMaxRadius = 22f;
        public const float PropSpacing = 1.1f;

        // The demo's machinery (follow-up F4): a catwalk from the deck's back edge into the jungle with street lamps along
        // it, a pipe rack running out through the widest gap between the towers, the river (bent around the temple) with
        // its sluice beside the deck, and seven machines scattered where they fit.
        public const float CatwalkStart = 3.9f;
        public const float CatwalkLength = 14f;
        public const float CatwalkHalfWidth = 0.5f;
        public static readonly float[] CatwalkLampDistances = { 7f, 11f, 15f };
        public const float CatwalkLampOffset = 1.1f;
        public const float PipeRackStart = 9f;
        public const float PipeRackAzimuth = -122f;
        public const float PipeRackLength = 30f;
        public const float PipeRackHalfWidth = 1.6f;
        public static readonly Vector3 SluicePosition = new Vector3(16.4f, 0f, 6f);
        public const float SluiceYaw = -171f;
        public const float SluiceHalfLength = 5.4f;
        /// <summary>The river's path: (x, z) in world space and the water's width, from the right-front to behind-right.</summary>
        public static readonly Vector3[] RiverPath =
        {
            new Vector3(52f, 46f, 6.5f), new Vector3(42f, 36f, 6f), new Vector3(33f, 25f, 5.5f), new Vector3(25.5f, 16.5f, 5f),
            new Vector3(19f, 11f, 4.8f), new Vector3(16.4f, 6f, 4.6f), new Vector3(17.2f, 0f, 4.6f), new Vector3(20.5f, -6f, 5f),
            new Vector3(27f, -11.5f, 5.5f), new Vector3(38f, -16.5f, 6f), new Vector3(55f, -21f, 6.5f), new Vector3(80f, -26f, 7f),
        };
        public const int MachineCount = 7;
        public const int MachineKinds = 3;

        /// <summary>Nothing but the deck and the heliconias stands within this radius of the player (comfort).</summary>
        public const float PlayerClearance = 2.5f;

        static Scatter[] _understory;
        static Scatter[] _machines;
        static Scatter[] _farCeibas;
        static Scatter[] _props;
        static Scatter[] _drones;

        /// <summary>A point <paramref name="radius"/> from the origin at <paramref name="azimuth"/> (degrees, clockwise from +Z).</summary>
        public static Vector3 OnCircle(float radius, float azimuth, float height = 0f)
        {
            float a = azimuth * Mathf.Deg2Rad;
            return new Vector3(radius * Mathf.Sin(a), height, radius * Mathf.Cos(a));
        }

        /// <summary>Heliconia azimuth: ring 0 in front of the player, ring 1 behind; C on the left, B on the right.</summary>
        public static float HeliconiaAzimuth(int ring, int pitchClass)
        {
            float step = pitchClass * HeliconiaArc / 11f;
            return ring == 0 ? HeliconiaFrontStart + step : Mathf.DeltaAngle(0f, HeliconiaBackStart - step);
        }

        public static Placement Heliconia(int ring, int pitchClass) =>
            new Placement(ring == 0 ? HeliconiaRingA : HeliconiaRingB, HeliconiaAzimuth(ring, pitchClass));

        public static Placement Bollard(int index) => new Placement(BollardRadius, BollardAzimuths[index]);

        /// <summary>Note lantern <paramref name="index"/> (0 = C3, leftmost): its stalk's foot, facing the deck.</summary>
        public static Placement NoteBeacon(int index)
        {
            float azimuth = -NoteBeaconArc * 0.5f + index * NoteBeaconArc / (NoteBeaconCount - 1);
            float radius = NoteBeaconRadii[index % 2];
            foreach (float speaker in SpeakerAzimuths)
                if (Mathf.Abs(Mathf.DeltaAngle(azimuth, speaker)) < 9f) radius = NoteBeaconSpeakerRadius;
            return new Placement(radius, azimuth);
        }

        /// <summary>The MIDI note of lantern <paramref name="index"/>.</summary>
        public static int NoteBeaconMidi(int index) => NoteBeaconLowMidi + index;

        /// <summary>The height of lantern <paramref name="index"/>'s stalk top: falling from left to right, a little wavy.</summary>
        public static float NoteBeaconTop(int index) =>
            Mathf.Lerp(NoteBeaconTopHigh, NoteBeaconTopLow, index / (float)(NoteBeaconCount - 1)) + 0.18f * Mathf.Sin(index * 2.3f);

        public static Placement Stela(int index) => new Placement(StelaRadius, StelaAzimuths[index]);

        public static Placement Speaker(int index) => new Placement(SpeakerRadius, SpeakerAzimuths[index]);

        public static Placement Lamp(int index) => new Placement(LampRadius, LampAzimuths[index]);

        /// <summary>The catwalk's foot at the deck's back edge; it runs away from the deck (−Z) for CatwalkLength.</summary>
        public static Vector3 CatwalkFoot => new Vector3(0f, 0f, -CatwalkStart);

        /// <summary>A street lamp beside the catwalk: side −1 left, +1 right; its yaw turns its arm over the walk.</summary>
        public static Vector3 CatwalkLamp(int index, int side, out float yaw)
        {
            yaw = side > 0 ? -90f : 90f;
            return new Vector3(side * CatwalkLampOffset, 0f, -CatwalkLampDistances[index]);
        }

        /// <summary>The pipe rack's foot and its yaw (it runs outward along its azimuth).</summary>
        public static Placement PipeRack => new Placement(PipeRackStart, PipeRackAzimuth);

        /// <summary>The seven machines: kind = their variant (generator, transformer, server cabinet); yaw faces the deck.</summary>
        public static Scatter[] Machines => _machines ??= BuildMachines();

        public static Placement Ceiba(int index) => CeibaPlacements[index];

        /// <summary>Whether a point at this radius and azimuth lies in the sightline corridor to the temple.</summary>
        public static bool InCorridor(float radius, float azimuth) =>
            radius > CorridorStart && Mathf.Abs(Mathf.DeltaAngle(0f, azimuth)) < CorridorHalfAngle;

        /// <summary>The 60 understory plants: kind = (int)UnderstoryKind; yaw faces the deck ± 40°.</summary>
        public static Scatter[] Understory => _understory ??= BuildUnderstory();

        /// <summary>The 22 far ceibas (impostors): kind = their band (0–5, cycling low → click).</summary>
        public static Scatter[] FarCeibas => _farCeibas ??= BuildFarCeibas();

        /// <summary>The props: kind = (int)PropKind; yaw at random.</summary>
        public static Scatter[] Props => _props ??= BuildProps();

        /// <summary>The 96 drones' homes: kind = their set (0 A click, 1 B brilliance, 2 C onset); scale = phase 0..1.</summary>
        public static Scatter[] Drones => _drones ??= BuildDrones();

        /// <summary>Hand-placed elements the scatter keeps clear of: (x, z, radius).</summary>
        public static Vector3[] FixedClearances()
        {
            var list = new System.Collections.Generic.List<Vector3>();
            void Add(Vector3 p, float r) => list.Add(new Vector3(p.x, p.z, r));
            for (int ring = 0; ring < 2; ring++)
                for (int pc = 0; pc < 12; pc++) Add(Heliconia(ring, pc).Position, 0.9f);
            for (int i = 0; i < NoteBeaconCount; i++) Add(NoteBeacon(i).Position, 0.5f);
            for (int i = 0; i < SpeakerAzimuths.Length; i++) Add(Speaker(i).Position, 1.5f);
            for (int i = 0; i < LampAzimuths.Length; i++) Add(Lamp(i).Position, 0.9f);
            for (int i = 0; i < StelaAzimuths.Length; i++) Add(Stela(i).Position, 1.6f);
            for (int i = 0; i < CeibaCount; i++) Add(Ceiba(i).Position, 5.5f);   // the towers' flared feet
            foreach (Placement sign in Signs) Add(sign.Position, 3.6f);
            for (float d = CatwalkStart; d <= CatwalkStart + CatwalkLength; d += 1.2f) Add(new Vector3(0f, 0f, -d), 1.3f);
            foreach (float d in CatwalkLampDistances)
                for (int side = -1; side <= 1; side += 2) Add(new Vector3(side * CatwalkLampOffset, 0f, -d), 0.6f);
            Vector3 rack = OnCircle(1f, PipeRackAzimuth);
            for (float d = 0f; d <= PipeRackLength; d += 1.5f) Add(PipeRack.Position + rack * d, PipeRackHalfWidth + 0.4f);
            for (int i = 0; i + 1 < RiverPath.Length; i++)
                for (float t = 0f; t < 1f; t += 0.25f)
                {
                    Vector3 a = RiverPath[i], b = RiverPath[i + 1];
                    Vector3 c = Vector3.Lerp(a, b, t);
                    Add(new Vector3(c.x, 0f, c.y), c.z * 0.5f + 1.2f);
                }
            for (float x = -SluiceHalfLength; x <= SluiceHalfLength; x += 1.5f) Add(SluicePosition + new Vector3(x, 0f, 0f), 1.4f);
            return list.ToArray();
        }

        static Scatter[] BuildMachines()
        {
            var rng = new System.Random(Seed ^ 0x3ACE);
            Vector3[] fixedClear = FixedClearances();
            var placed = new System.Collections.Generic.List<Scatter>();
            for (int attempt = 0; attempt < 20000 && placed.Count < MachineCount; attempt++)
            {
                float radius = Mathf.Lerp(9f, 24f, (float)rng.NextDouble());
                float azimuth = (float)rng.NextDouble() * 360f - 180f;
                if (Mathf.Abs(Mathf.DeltaAngle(0f, azimuth)) < TallPlantHalfAngle) continue;
                Vector3 position = OnCircle(radius, azimuth);
                if (!Clear(position, fixedClear, 1.6f)) continue;
                bool spaced = true;
                foreach (Scatter other in placed)
                    if ((other.Position - position).sqrMagnitude < 25f) { spaced = false; break; }
                if (!spaced) continue;
                float yaw = azimuth + 180f + ((float)rng.NextDouble() * 2f - 1f) * 25f;
                placed.Add(new Scatter(position, yaw, 1f, placed.Count % MachineKinds));
            }

            if (placed.Count < MachineCount) throw new InvalidOperationException($"Only {placed.Count} machines fit.");
            return placed.ToArray();
        }

        static Scatter[] BuildUnderstory()
        {
            var rng = new System.Random(Seed ^ 0x5E1A);
            var clearances = new System.Collections.Generic.List<Vector3>(FixedClearances());
            foreach (Scatter machine in Machines) clearances.Add(new Vector3(machine.Position.x, machine.Position.z, 2.2f));
            Vector3[] fixedClear = clearances.ToArray();
            var placed = new System.Collections.Generic.List<Scatter>();
            // The tallest first, so the small ones fill around them.
            UnderstoryKind[] order = { UnderstoryKind.Palm, UnderstoryKind.Monstera, UnderstoryKind.Fern, UnderstoryKind.Mushroom };
            foreach (UnderstoryKind kind in order)
            {
                int k = (int)kind;
                int count = 0;
                for (int attempt = 0; attempt < 20000 && count < UnderstoryCounts[k]; attempt++)
                {
                    Vector2 radii = UnderstoryRadii[k];
                    float radius = Mathf.Sqrt(Mathf.Lerp(radii.x * radii.x, radii.y * radii.y, (float)rng.NextDouble()));
                    float azimuth = (float)rng.NextDouble() * 360f - 180f;
                    if (InCorridor(radius, azimuth)) continue;
                    bool tall = kind == UnderstoryKind.Monstera || kind == UnderstoryKind.Palm;
                    if (tall && Mathf.Abs(Mathf.DeltaAngle(0f, azimuth)) < TallPlantHalfAngle) continue;
                    Vector3 position = OnCircle(radius, azimuth);
                    if (!Clear(position, fixedClear, 0f)) continue;
                    bool spaced = true;
                    foreach (Scatter other in placed)
                    {
                        float spacing = Mathf.Max(UnderstorySpacing[k], UnderstorySpacing[other.Kind]);
                        if ((other.Position - position).sqrMagnitude < spacing * spacing) { spaced = false; break; }
                    }
                    if (!spaced) continue;
                    float yaw = azimuth + 180f + ((float)rng.NextDouble() * 2f - 1f) * 40f;
                    float scale = Mathf.Lerp(UnderstoryScales[k].x, UnderstoryScales[k].y, (float)rng.NextDouble());
                    placed.Add(new Scatter(position, yaw, scale, k));
                    count++;
                }

                if (count < UnderstoryCounts[k]) throw new InvalidOperationException($"Only {count} {kind} fit the understory.");
            }

            return placed.ToArray();
        }

        static Scatter[] BuildFarCeibas()
        {
            var rng = new System.Random(Seed ^ 0xCE1B);
            var placed = new System.Collections.Generic.List<Scatter>();
            for (int attempt = 0; attempt < 20000 && placed.Count < FarCeibaCount; attempt++)
            {
                float radius = Mathf.Sqrt(Mathf.Lerp(FarCeibaMin * FarCeibaMin, FarCeibaMax * FarCeibaMax, (float)rng.NextDouble()));
                float azimuth = (float)rng.NextDouble() * 360f - 180f;
                if (Mathf.Abs(azimuth) < FarCeibaCorridor) continue;
                Vector3 position = OnCircle(radius, azimuth);
                bool spaced = true;
                foreach (Scatter other in placed)
                    if ((other.Position - position).sqrMagnitude < FarCeibaSpacing * FarCeibaSpacing) { spaced = false; break; }
                for (int i = 0; spaced && i < CeibaCount; i++)
                    if ((Ceiba(i).Position - position).sqrMagnitude < FarCeibaSpacing * FarCeibaSpacing) spaced = false;
                if (!spaced) continue;
                float scale = Mathf.Lerp(0.91f, 1.24f, (float)rng.NextDouble());
                placed.Add(new Scatter(position, azimuth + 180f, scale, placed.Count % 6));
            }

            if (placed.Count < FarCeibaCount) throw new InvalidOperationException($"Only {placed.Count} far ceibas fit.");
            return placed.ToArray();
        }

        static Scatter[] BuildProps()
        {
            var rng = new System.Random(Seed ^ 0x9A0C);
            var clearances = new System.Collections.Generic.List<Vector3>(FixedClearances());
            foreach (Scatter machine in Machines) clearances.Add(new Vector3(machine.Position.x, machine.Position.z, 2.2f));
            foreach (Scatter plant in Understory) clearances.Add(new Vector3(plant.Position.x, plant.Position.z, 0.5f));
            Vector3[] fixedClear = clearances.ToArray();
            var placed = new System.Collections.Generic.List<Scatter>();
            int clusters = 0;
            for (int attempt = 0; attempt < 20000 && clusters < PropClusterCount; attempt++)
            {
                float radius = Mathf.Sqrt(Mathf.Lerp(PropMinRadius * PropMinRadius, PropMaxRadius * PropMaxRadius, (float)rng.NextDouble()));
                float azimuth = (float)rng.NextDouble() * 360f - 180f;
                if (Mathf.Abs(Mathf.DeltaAngle(0f, azimuth)) < TallPlantHalfAngle) continue;
                Vector3 centre = OnCircle(radius, azimuth);
                PropKind[] theme = PropThemes[clusters % PropThemes.Length];
                var members = new System.Collections.Generic.List<Scatter>();
                float turn = (float)rng.NextDouble() * 360f;
                for (int m = 0; m < theme.Length; m++)
                {
                    // The first at the centre, the rest round it, 1.1–1.4 m out.
                    Vector3 at = m == 0 ? centre : centre + OnCircle(Mathf.Lerp(1.1f, 1.4f, (float)rng.NextDouble()), turn + m * 360f / theme.Length);
                    members.Add(new Scatter(at, (float)rng.NextDouble() * 360f, Mathf.Lerp(0.9f, 1.1f, (float)rng.NextDouble()), (int)theme[m]));
                }

                bool fits = true;
                foreach (Scatter member in members)
                {
                    if (!Clear(member.Position, fixedClear, 0.6f)) fits = false;
                    foreach (Scatter other in placed)
                        if ((other.Position - member.Position).sqrMagnitude < PropSpacing * PropSpacing * 4f) fits = false;
                }

                if (!fits) continue;
                placed.AddRange(members);
                clusters++;
            }

            if (clusters < PropClusterCount) throw new InvalidOperationException($"Only {clusters} prop clusters fit.");
            return placed.ToArray();
        }

        static Scatter[] BuildDrones()
        {
            var rng = new System.Random(Seed ^ 0xF1F1);
            // Everything above the low drones' ceiling: the street lamps, the gantries and signs, the palms.
            var tall = new System.Collections.Generic.List<Vector3>();
            void Tall(Vector3 p, float r) => tall.Add(new Vector3(p.x, p.z, r));
            for (int i = 0; i < LampAzimuths.Length; i++) Tall(Lamp(i).Position, 0.9f);
            foreach (float d in CatwalkLampDistances)
                for (int side = -1; side <= 1; side += 2) Tall(new Vector3(side * CatwalkLampOffset, 0f, -d), 0.6f);
            foreach (Placement sign in Signs) Tall(sign.Position, 3.6f);
            foreach (Scatter plant in Understory)
                if (plant.Kind == (int)UnderstoryKind.Palm) Tall(plant.Position, 1.6f);
            Vector3[] tallClear = tall.ToArray();
            var low = new System.Collections.Generic.List<Vector3>(FixedClearances());
            low.AddRange(tallClear);
            foreach (Scatter machine in Machines) low.Add(new Vector3(machine.Position.x, machine.Position.z, 2.2f));
            Vector3[] lowClear = low.ToArray();

            var homes = new System.Collections.Generic.List<Scatter>();
            for (int attempt = 0; attempt < 50000 && homes.Count < DroneCount; attempt++)
            {
                float radius = Mathf.Sqrt(Mathf.Lerp(DroneMinRadius * DroneMinRadius, DroneMaxRadius * DroneMaxRadius, (float)rng.NextDouble()));
                float azimuth = (float)rng.NextDouble() * 360f - 180f;
                float height = Mathf.Lerp(DroneMinHeight, DroneMaxHeight, (float)rng.NextDouble());
                Vector3 home = OnCircle(radius, azimuth, height);
                if (!Clear(home, tallClear, DroneReach)) continue;
                if (height < DroneLowCeiling && !Clear(home, lowClear, DroneReach)) continue;
                bool spaced = true;
                foreach (Scatter other in homes)
                    if ((other.Position - home).sqrMagnitude < DroneSpacing * DroneSpacing) { spaced = false; break; }
                if (!spaced) continue;
                homes.Add(new Scatter(home, 0f, (float)rng.NextDouble(), homes.Count % 3));
            }

            if (homes.Count < DroneCount) throw new InvalidOperationException($"Only {homes.Count} drones fit.");
            return homes.ToArray();
        }

        /// <summary>Whether <paramref name="position"/> (x, z) keeps clear of every (x, z, radius) by <paramref name="margin"/>.</summary>
        public static bool IsClear(Vector3 position, Vector3[] clearances, float margin) => Clear(position, clearances, margin);

        static bool Clear(Vector3 position, Vector3[] clearances, float margin)
        {
            foreach (Vector3 c in clearances)
            {
                float dx = position.x - c.x, dz = position.z - c.y, r = c.z + margin;
                if (dx * dx + dz * dz < r * r) return false;
            }

            return true;
        }
    }
}
