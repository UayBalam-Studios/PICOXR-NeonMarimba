using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.SynthHorizon
{
    /// <summary>
    /// Synth Horizon's layout (GM-20): every position, size and seed of its elements, in world space around the play
    /// position at the origin. Plain C#, seeded with <c>ScenarioDefinition.Seed</c>.
    /// </summary>
    public sealed class SynthHorizonLayout
    {
        public readonly struct Peak
        {
            public readonly int PitchClass;

            /// <summary>Position on the ring, clockwise from +Z: FifthsIndex(pitch class).</summary>
            public readonly int RingIndex;
            public readonly Vector3 Position;
            public readonly float Height;
            public readonly float BaseRadius;
            public readonly int Seed;

            public Peak(int pitchClass, int ringIndex, Vector3 position, float height, float baseRadius, int seed)
            {
                PitchClass = pitchClass;
                RingIndex = ringIndex;
                Position = position;
                Height = height;
                BaseRadius = baseRadius;
                Seed = seed;
            }
        }

        /// <summary>An element's footprint for the GM-19 clearance rule.</summary>
        public readonly struct Clearance
        {
            public readonly string Name;
            public readonly float MinHorizontalDistance;

            /// <summary>Floor surfaces (deck, ground) are exempt from the 2.5 m rule.</summary>
            public readonly bool IsFloor;

            public Clearance(string name, float minHorizontalDistance, bool isFloor)
            {
                Name = name;
                MinHorizontalDistance = minHorizontalDistance;
                IsFloor = isFloor;
            }
        }

        // Ground and deck.
        public const float GroundSize = 400f;
        public const int GroundCells = 20;
        public const float GroundY = -0.001f;
        public const float GroundGridCell = 2.0f;
        public const float GroundLineWidth = 0.04f;
        public const float GroundFadeStart = 60f;
        public const float GroundFadeEnd = 200f;
        public const float DeckRadius = 2.0f;
        public const int DeckSegments = 48;
        public const float DeckGridCell = 0.5f;

        // Sky.
        public const float SkyRadius = 450f;
        public const int SkySubdivisions = 3;

        // Sun (Low register).
        public const float SunSize = 120f;
        public static readonly Vector3 SunPosition = new Vector3(0f, 35f, 320f);
        public const float SunBreathScale = 1.03f;
        public const float SunBreathPeriod = 6f;

        // Mountains (lanes 0–11).
        public const float MountainRingRadius = 140f;
        public const float MountainBaseRadius = 30f;
        public const float MountainBaseHeight = 22f;
        public const float MountainHeightStep = 8f;
        public const int MountainSides = 8;
        public const int MountainRings = 3;
        public const float MountainNoise = 0.15f;

        // Horizon band (Mid register).
        public const float HorizonRadius = 180f;
        public const float HorizonHeight = 0.6f;
        public const float HorizonY = 0.5f;
        public const int HorizonSegments = 96;

        // Shooting stars (High register one-shots).
        public const int ShootingStarPool = 12;
        public const float ShootingStarMaxPerSecond = 8f;
        public const float ShootingStarDistance = 250f;
        public const float ShootingStarLateralDegrees = 60f;
        public const float ShootingStarMinElevation = 20f;
        public const float ShootingStarMaxElevation = 55f;
        public const float ShootingStarSpeed = 70f;
        public const float ShootingStarLifetime = 0.9f;
        public const float ShootingStarTrailTime = 0.25f;
        public const float ShootingStarTrailWidth = 0.6f;

        // Surge: lasers fanned from behind the sun.
        public const int LaserCount = 8;
        public const float LaserLength = 300f;
        public const float LaserWidth = 1.2f;
        public const float LaserFanDegrees = 35f;
        public const float LaserSweepDegrees = 10f;
        public const float LaserSweepHz = 0.05f;
        public const float LaserSurgeAlpha = 0.8f;
        public static readonly Vector3 LaserOrigin = SunPosition + new Vector3(0f, 0f, 10f);

        public SynthHorizonLayout(int seed)
        {
            Seed = seed;
            Peaks = new Peak[12];
            for (int pc = 0; pc < 12; pc++)
            {
                int ring = NoteMath.FifthsIndex(pc);
                Vector3 direction = Quaternion.Euler(0f, AzimuthDegrees(pc), 0f) * Vector3.forward;
                float height = MountainBaseHeight + MountainHeightStep * (ring % 3);
                Peaks[pc] = new Peak(pc, ring, direction * MountainRingRadius, height, MountainBaseRadius, seed * 100 + ring);
            }

            LaserRolls = new float[LaserCount];
            LaserPhases = new float[LaserCount];
            var random = new System.Random(seed);
            for (int i = 0; i < LaserCount; i++)
            {
                LaserRolls[i] = Mathf.Lerp(-LaserFanDegrees, LaserFanDegrees, i / (float)(LaserCount - 1));
                LaserPhases[i] = (float)random.NextDouble();
            }
        }

        public int Seed { get; }

        /// <summary>Indexed by pitch class.</summary>
        public Peak[] Peaks { get; }

        /// <summary>Each laser's roll about the view axis, −35° … +35°.</summary>
        public float[] LaserRolls { get; }

        /// <summary>Each laser's sweep phase (0..1), so they don't move in lockstep.</summary>
        public float[] LaserPhases { get; }

        /// <summary>GM-19: azimuth = FifthsIndex(pc) × 30°, clockwise from +Z seen from above.</summary>
        public static float AzimuthDegrees(int pitchClass) => NoteMath.FifthsIndex(pitchClass) * 30f;

        public Clearance[] Clearances()
        {
            var clearances = new Clearance[Peaks.Length + 5];
            for (int i = 0; i < Peaks.Length; i++)
            {
                Vector3 p = Peaks[i].Position;
                clearances[i] = new Clearance($"Mountain {i}", new Vector2(p.x, p.z).magnitude - Peaks[i].BaseRadius * (1f + MountainNoise), false);
            }

            int n = Peaks.Length;
            clearances[n] = new Clearance("Sun", new Vector2(SunPosition.x, SunPosition.z).magnitude - SunSize * 0.5f, false);
            clearances[n + 1] = new Clearance("Horizon band", HorizonRadius, false);
            clearances[n + 2] = new Clearance("Sky", SkyRadius * 0.95f, false); // icosphere faces sit slightly inside
            clearances[n + 3] = new Clearance("Lasers", new Vector2(LaserOrigin.x, LaserOrigin.z).magnitude - LaserLength * Mathf.Sin((LaserFanDegrees + LaserSweepDegrees) * Mathf.Deg2Rad), false);
            clearances[n + 4] = new Clearance("Shooting stars", ShootingStarDistance - ShootingStarSpeed * ShootingStarLifetime, false);
            return clearances;
        }
    }
}
