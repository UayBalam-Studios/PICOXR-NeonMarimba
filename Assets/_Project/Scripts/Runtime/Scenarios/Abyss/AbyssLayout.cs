using System.Collections.Generic;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Abyss
{
    /// <summary>
    /// Bioluminescent Abyss layout (GM-21): every position, size and seed of its elements, in world space around the
    /// play position at the origin. Plain C#, seeded with <c>ScenarioDefinition.Seed</c>.
    /// </summary>
    public sealed class AbyssLayout
    {
        public readonly struct Jelly
        {
            public readonly int PitchClass;
            public readonly int RingIndex;
            public readonly Vector3 Position;
            public readonly float BobPhase;

            public Jelly(int pitchClass, int ringIndex, Vector3 position, float bobPhase)
            {
                PitchClass = pitchClass;
                RingIndex = ringIndex;
                Position = position;
                BobPhase = bobPhase;
            }
        }

        public readonly struct Kelp
        {
            public readonly Vector3 Base;
            public readonly float Height;
            public readonly float Yaw;

            public Kelp(Vector3 basePosition, float height, float yaw)
            {
                Base = basePosition;
                Height = height;
                Yaw = yaw;
            }
        }

        public readonly struct Shaft
        {
            public readonly Vector3 Position;
            public readonly float Yaw;

            public Shaft(Vector3 position, float yaw)
            {
                Position = position;
                Yaw = yaw;
            }
        }

        // Seabed.
        public const float SeabedRadius = 150f;
        public const int SeabedSegments = 64;
        public const float SeabedFadeStart = 40f;
        public const float SeabedFadeEnd = 120f;
        public const float SeabedSparkle = 1.5f;

        // Light shafts (static).
        public const int ShaftCount = 5;
        public const float ShaftWidth = 6f;
        public const float ShaftHeight = 40f;
        public const float ShaftMinY = 30f;
        public const float ShaftMaxY = 60f;
        public const float ShaftMinRadius = 8f;
        public const float ShaftMaxRadius = 25f;
        public const float ShaftAlpha = 0.08f;

        // Jellyfish (lanes 0–11).
        public const float JellyRingRadius = 11f;
        public const float JellyBaseHeight = 3.5f;
        public const float JellyHeightStep = 1.5f;
        public const float JellyBellRadius = 0.9f;
        public const int JellyBellSegments = 16;
        public const int JellyBellRings = 8;
        public const int JellyTentacles = 8;
        public const float JellyTentacleWidth = 0.03f;
        public const float JellyTentacleLength = 2.5f;
        public const int JellyTentacleSegments = 6;
        public const float JellyPulse = 0.12f;
        public const float JellyRiseThreshold = 0.4f;
        public const float JellyRiseStep = 0.6f;
        public const float JellyRiseCap = 1.5f;
        public const float JellyRiseSpeed = 1.0f;
        public const float JellySinkSpeed = 0.1f;
        public const float JellyBobAmplitude = 0.1f;
        public const float JellyBobHz = 0.2f;
        public const float JellyIdlePulsePeriod = 5f; // 0.2 Hz
        public const float JellySurgeGain = 0.5f;

        // Whale (Low register).
        public const float WhaleLength = 24f;
        public const int WhaleSegments = 24;
        public const float WhaleOrbitRadius = 70f;
        public const float WhaleHeight = 18f;
        public const float WhaleDegreesPerSecond = 1.2f;
        public const float WhaleStripeGain = 2f;

        // Kelp (Mid register).
        public const int KelpCount = 48;
        public const float KelpWidth = 0.25f;
        public const int KelpSegments = 10;
        public const float KelpMinRadius = 5f;
        public const float KelpMaxRadius = 30f;
        public const float KelpMinSpacing = 3f;
        public const float KelpMinHeight = 6f;
        public const float KelpMaxHeight = 14f;
        public const float KelpSway = 0.3f;
        public const float KelpSwayHz = 0.15f;
        public const float KelpBandSpeed = 2f;
        public const float KelpIdleGlow = 0.3f;

        // Plankton (High register one-shots).
        public const int PlanktonMaxParticles = 600;
        public const int PlanktonPerStrike = 24;
        public const float PlanktonDistance = 2.5f;
        public const float PlanktonLateral = 2f;
        public const float PlanktonMinHeight = 1.2f;
        public const float PlanktonMaxHeight = 2.2f;
        public const float PlanktonStartSpeed = 0.3f;
        public const float PlanktonDrift = 0.15f;
        public const float PlanktonLifetime = 3.5f;
        public const float PlanktonMinSize = 0.03f;
        public const float PlanktonMaxSize = 0.06f;

        // Surge: a manta crossing overhead.
        public const float MantaSpan = 6f;
        public const float MantaLength = 4f;
        public static readonly Vector3 MantaStart = new Vector3(-80f, 15f, 60f);
        public static readonly Vector3 MantaEnd = new Vector3(80f, 15f, 60f);
        public const float MantaSeconds = 16f;

        /// <summary>The whale's body profile (radius, height along the body) for LatheBuilder.</summary>
        public static readonly Vector2[] WhaleProfile =
        {
            new Vector2(0f, 0f), new Vector2(0.9f, 1f), new Vector2(1.8f, 3f), new Vector2(2.5f, 5.5f),
            new Vector2(2.9f, 8f), new Vector2(3.0f, 10.5f), new Vector2(2.8f, 13f), new Vector2(2.4f, 15.5f),
            new Vector2(1.8f, 18f), new Vector2(1.1f, 20.5f), new Vector2(0.5f, 22.5f), new Vector2(0f, 24f),
        };

        public AbyssLayout(int seed)
        {
            Seed = seed;
            var random = new System.Random(seed);

            Jellies = new Jelly[12];
            for (int pc = 0; pc < 12; pc++)
            {
                int ring = NoteMath.FifthsIndex(pc);
                Vector3 direction = Quaternion.Euler(0f, ring * 30f, 0f) * Vector3.forward;
                float height = JellyBaseHeight + JellyHeightStep * (ring % 3);
                Jellies[pc] = new Jelly(pc, ring, direction * JellyRingRadius + Vector3.up * height, (float)random.NextDouble());
            }

            Kelps = PlaceKelp(random);

            Shafts = new Shaft[ShaftCount];
            for (int i = 0; i < ShaftCount; i++)
            {
                float angle = (float)random.NextDouble() * 360f;
                float radius = Mathf.Lerp(ShaftMinRadius, ShaftMaxRadius, (float)random.NextDouble());
                float y = Mathf.Lerp(ShaftMinY, ShaftMaxY, (float)random.NextDouble());
                Vector3 position = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius + Vector3.up * y;
                Shafts[i] = new Shaft(position, angle);
            }

            WhaleStartDegrees = (float)random.NextDouble() * 360f;
        }

        public int Seed { get; }

        /// <summary>Indexed by pitch class.</summary>
        public Jelly[] Jellies { get; }

        public Kelp[] Kelps { get; }

        public Shaft[] Shafts { get; }

        public float WhaleStartDegrees { get; }

        /// <summary>Rejection-samples kelp bases on the annulus KelpMinRadius–KelpMaxRadius, at least KelpMinSpacing apart.</summary>
        static Kelp[] PlaceKelp(System.Random random)
        {
            var kelps = new List<Kelp>(KelpCount);
            for (int attempt = 0; kelps.Count < KelpCount && attempt < 20000; attempt++)
            {
                // Uniform over the annulus area.
                float r = Mathf.Sqrt(Mathf.Lerp(KelpMinRadius * KelpMinRadius, KelpMaxRadius * KelpMaxRadius, (float)random.NextDouble()));
                float angle = (float)random.NextDouble() * 2f * Mathf.PI;
                var candidate = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);

                bool clear = true;
                foreach (Kelp kelp in kelps)
                {
                    if ((kelp.Base - candidate).sqrMagnitude >= KelpMinSpacing * KelpMinSpacing) continue;
                    clear = false;
                    break;
                }

                if (!clear) continue;

                float height = Mathf.Lerp(KelpMinHeight, KelpMaxHeight, (float)random.NextDouble());
                kelps.Add(new Kelp(candidate, height, (float)random.NextDouble() * 180f));
            }

            return kelps.ToArray();
        }
    }
}
