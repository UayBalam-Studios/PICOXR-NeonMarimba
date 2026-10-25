using System;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// Selva Lacandona layout (GM-20): where the reference demo puts each element, in world space around the deck
    /// center at the origin. Azimuths are degrees clockwise from +Z (the temple), positive to the player's right
    /// (Section 4). Elements that face the deck turn their +Z toward the origin. The scattered elements (understory,
    /// far ceibas, fireflies) come from the scenario seed, rejection-sampled away from everything placed by hand and
    /// from a sightline corridor to the temple. Plain C#; the setup and the Blender kit place everything from here.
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

        // Lantern pods (12): behind the front heliconias, −62° … +62°, staggered between two radii; their pods hang
        // lower from left (C) to right.
        public const int LanternPodCount = 12;
        public const float LanternPodArc = 124f;
        public static readonly float[] LanternPodRadii = { 6.1f, 6.8f };
        public const float LanternPodTopHigh = 2.6f;
        public const float LanternPodTopLow = 1.2f;

        public const float StelaRadius = 8.6f;
        public static readonly float[] StelaAzimuths = { -125f, -28f, 28f, 125f };

        public const float SpeakerRadius = 5.6f;
        public static readonly float[] SpeakerAzimuths = { -142f, -38f, 38f, 142f };

        public const float LampRadius = 7.4f;
        public static readonly float[] LampAzimuths = { -110f, -70f, 0f, 70f, 110f, 180f };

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
        public static readonly Placement[] Signs = { new Placement(SignRadius, -71f, 3.8f), new Placement(SignRadius, 99f, 4.7f) };
        /// <summary>A sign board's size; its two legs stand this far either side of its centre, sunk this deep.</summary>
        public const float SignWidth = 6f;
        public const float SignHeight = 1.5f;
        public const float SignLegOffset = 2.6f;
        public const float SignLegSink = 0.5f;

        public static readonly Vector3 TemplePosition = new Vector3(0f, 0f, 60f);
        public const float TempleBase = 40f;
        public const float TempleHeight = 45f;

        /// <summary>The temple's crown, the Maya calendar wheel, facing the deck.</summary>
        public static readonly Vector3 CrownPosition = new Vector3(0f, 52f, 62f);
        public const float CrownRadius = 9f;

        // The sightline to the temple and its crown: nothing tall stands within this half-angle beyond the near ring.
        public const float CorridorHalfAngle = 9f;
        public const float CorridorStart = 7.5f;

        // Scatter counts and rings (PRD GM-20, the demo's mix scaled to 60 understory instances).
        public static readonly int[] UnderstoryCounts = { 18, 24, 8, 10 }; // Monstera, Fern, Palm, Mushroom
        static readonly Vector2[] UnderstoryRadii = { new(6f, 18f), new(5f, 16f), new(8f, 20f), new(5.5f, 14f) };
        static readonly Vector2[] UnderstoryScales = { new(0.9f, 1.6f), new(0.85f, 1.7f), new(0.92f, 1.08f), new(0.8f, 1.4f) };
        static readonly float[] UnderstorySpacing = { 2.2f, 1.4f, 2.6f, 1.0f };
        public const int FarCeibaCount = 22;
        public const float FarCeibaMin = 30f;
        public const float FarCeibaMax = 73f;
        public const float FarCeibaSpacing = 7f;
        public const float FarCeibaCorridor = 22f;
        public const int FireflyCount = 96;
        public const float FireflyMinRadius = 3.7f;
        public const float FireflyMaxRadius = 14.7f;
        public const float FireflyMinHeight = 0.6f;
        public const float FireflyMaxHeight = 6.5f;

        /// <summary>Nothing but the deck and the heliconias stands within this radius of the player (comfort).</summary>
        public const float PlayerClearance = 2.5f;

        static Scatter[] _understory;
        static Scatter[] _farCeibas;
        static Scatter[] _fireflies;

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

        /// <summary>Lantern pod <paramref name="index"/> (0 = leftmost): its pole's base, facing the deck.</summary>
        public static Placement LanternPod(int index) =>
            new Placement(LanternPodRadii[index % 2], -LanternPodArc * 0.5f + index * LanternPodArc / (LanternPodCount - 1));

        /// <summary>The height of lantern pod <paramref name="index"/>'s pole top, falling from left to right.</summary>
        public static float LanternPodTop(int index) =>
            Mathf.Lerp(LanternPodTopHigh, LanternPodTopLow, index / (float)(LanternPodCount - 1));

        public static Placement Stela(int index) => new Placement(StelaRadius, StelaAzimuths[index]);

        public static Placement Speaker(int index) => new Placement(SpeakerRadius, SpeakerAzimuths[index]);

        public static Placement Lamp(int index) => new Placement(LampRadius, LampAzimuths[index]);

        public static Placement Ceiba(int index) => CeibaPlacements[index];

        /// <summary>Whether a point at this radius and azimuth lies in the sightline corridor to the temple.</summary>
        public static bool InCorridor(float radius, float azimuth) =>
            radius > CorridorStart && Mathf.Abs(Mathf.DeltaAngle(0f, azimuth)) < CorridorHalfAngle;

        /// <summary>The 60 understory plants: kind = (int)UnderstoryKind; yaw faces the deck ± 40°.</summary>
        public static Scatter[] Understory => _understory ??= BuildUnderstory();

        /// <summary>The 22 far ceibas (impostors): kind = their band (0–5, cycling low → click).</summary>
        public static Scatter[] FarCeibas => _farCeibas ??= BuildFarCeibas();

        /// <summary>The 96 fireflies' homes: kind = their set (0 A click, 1 B brilliance, 2 C onset); scale = phase 0..1.</summary>
        public static Scatter[] Fireflies => _fireflies ??= BuildFireflies();

        /// <summary>Hand-placed elements the scatter keeps clear of: (x, z, radius).</summary>
        public static Vector3[] FixedClearances()
        {
            var list = new System.Collections.Generic.List<Vector3>();
            void Add(Vector3 p, float r) => list.Add(new Vector3(p.x, p.z, r));
            for (int ring = 0; ring < 2; ring++)
                for (int pc = 0; pc < 12; pc++) Add(Heliconia(ring, pc).Position, 0.9f);
            for (int i = 0; i < LanternPodCount; i++) Add(LanternPod(i).Position, 0.7f);
            for (int i = 0; i < SpeakerAzimuths.Length; i++) Add(Speaker(i).Position, 1.5f);
            for (int i = 0; i < LampAzimuths.Length; i++) Add(Lamp(i).Position, 0.9f);
            for (int i = 0; i < StelaAzimuths.Length; i++) Add(Stela(i).Position, 1.6f);
            for (int i = 0; i < CeibaCount; i++) Add(Ceiba(i).Position, 4.5f);
            foreach (Placement sign in Signs) Add(sign.Position, 3f);
            return list.ToArray();
        }

        static Scatter[] BuildUnderstory()
        {
            var rng = new System.Random(Seed ^ 0x5E1A);
            Vector3[] fixedClear = FixedClearances();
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

        static Scatter[] BuildFireflies()
        {
            var rng = new System.Random(Seed ^ 0xF1F1);
            var homes = new Scatter[FireflyCount];
            for (int i = 0; i < FireflyCount; i++)
            {
                float radius = Mathf.Lerp(FireflyMinRadius, FireflyMaxRadius, (float)rng.NextDouble());
                float azimuth = (float)rng.NextDouble() * 360f - 180f;
                float height = Mathf.Lerp(FireflyMinHeight, FireflyMaxHeight, (float)rng.NextDouble());
                homes[i] = new Scatter(OnCircle(radius, azimuth, height), 0f, (float)rng.NextDouble(), i % 3);
            }

            return homes;
        }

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
