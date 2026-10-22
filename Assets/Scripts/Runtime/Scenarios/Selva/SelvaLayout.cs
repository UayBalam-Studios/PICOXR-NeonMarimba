using System.Collections.Generic;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// Selva Neón layout (GM-23): the ground, deck, treeline, stepped pyramid, 12 steles with their motifs, fireflies,
    /// 24 flowers and the jaguar constellation, in world space around the play position at the origin. Plain C#,
    /// seeded with <c>ScenarioDefinition.Seed</c>.
    /// </summary>
    public sealed class SelvaLayout
    {
        public readonly struct Stele
        {
            public readonly int PitchClass;
            public readonly int RingIndex;
            public readonly Vector3 Position;

            /// <summary>Local +Z points away from the origin, so the motif face (−Z) looks at the player.</summary>
            public readonly Quaternion Rotation;

            public Stele(int pitchClass, int ringIndex, Vector3 position, Quaternion rotation)
            {
                PitchClass = pitchClass;
                RingIndex = ringIndex;
                Position = position;
                Rotation = rotation;
            }

            /// <summary>Which of the four motifs (A–D) this stele carries: ring index mod 4.</summary>
            public int Motif => RingIndex % 4;

            public Vector3 FaceNormal => Rotation * Vector3.back;
        }

        public readonly struct Tree
        {
            public readonly Vector3 Base;
            public readonly float Height;
            public readonly float Yaw;
            public readonly int Seed;

            public Tree(Vector3 basePosition, float height, float yaw, int seed)
            {
                Base = basePosition;
                Height = height;
                Yaw = yaw;
                Seed = seed;
            }
        }

        public readonly struct Flower
        {
            public readonly int Index;
            public readonly Vector3 Position;
            public readonly float Yaw;

            public Flower(int index, Vector3 position, float yaw)
            {
                Index = index;
                Position = position;
                Yaw = yaw;
            }

            /// <summary>Flower k opens for midi 72 + k (+ 24n), so its pitch class is k mod 12.</summary>
            public int PitchClass => Index % 12;
        }

        // Ground and deck.
        public const float GroundRadius = 90f;
        public const int GroundSegments = 64;
        public const float GroundFadeStart = 30f;
        public const float GroundFadeEnd = 80f;
        public const float DeckRadius = 2f;
        public const int DeckSegments = 48;
        public const float DeckGridCell = 0.5f;
        public const float DeckLineWidth = 0.02f;

        // Treeline (KeyColor edge glow, static intensity).
        public const int TreeCount = 64;
        public const float TreeMinRadius = 25f;
        public const float TreeMaxRadius = 60f;
        public const float TreeMinHeight = 12f;
        public const float TreeMaxHeight = 25f;
        public const float TreeMinSpacing = 4f;
        public const float TreeSightlineDegrees = 14f; // kept clear around +Z so the temple stays in view
        public const float TreePyramidMargin = 6f;
        public const float TreeEdgeGlow = 0.15f;

        // Stepped pyramid (Low register).
        public static readonly Vector3 PyramidPosition = new Vector3(0f, 0f, 75f);
        public const int PyramidTiers = 7;
        public const float PyramidBase = 34f;
        public const float PyramidTop = 8f;
        public const float PyramidHeight = 24f;
        public const float TempleWidth = 6f;
        public const float TempleHeight = 4f;
        public const float PyramidEdgeThickness = 0.3f;
        public const float PyramidEdgeGain = 2.5f;

        // Steles (lanes 0–11).
        public const float SteleRingRadius = 8.5f;
        public const float SteleWidth = 1.2f;
        public const float SteleHeight = 3f;
        public const float SteleDepth = 0.4f;
        public const int MotifGridWidth = 8;
        public const int MotifGridHeight = 20;
        public const float MotifCell = 0.15f;
        public const float MotifOffset = 0.01f;
        public const float SteleIdleBreathPeriod = 10f; // 0.1 Hz

        // Fireflies (Mid register).
        public const int FireflyCount = 220;
        public const float FireflyMinRadius = 3f;
        public const float FireflyMaxRadius = 15f;
        public const float FireflyMinHeight = 0.5f;
        public const float FireflyMaxHeight = 6f;
        public const float FireflyDrift = 0.2f;
        public const float FireflyLifetime = 8f;
        public const float FireflyMinSize = 0.06f;
        public const float FireflyMaxSize = 0.12f;
        public const float FireflyIdleBrightness = 0.4f;

        // Flowers (High register one-shots).
        public const int FlowerCount = 24;
        public const float FlowerMinRadius = 2.6f;
        public const float FlowerMaxRadius = 5f;
        public const float FlowerJitterDegrees = 4f;
        public const int FlowerPetals = 5;
        public const float PetalLength = 0.3f;
        public const float PetalWidth = 0.12f;
        public const float PetalTiltDegrees = 35f;
        public const float FlowerCenterHeight = 0.35f;
        public const float FlowerClosedScale = 0.5f;
        public const float FlowerOpenSeconds = 0.15f;
        public const float FlowerHoldSeconds = 1.5f;
        public const float FlowerCloseSeconds = 1.5f;

        // Surge: the jaguar constellation.
        public const float ConstellationAzimuth = 0f;
        public const float ConstellationElevation = 28f;
        public const float ConstellationDistance = 160f;
        public const float ConstellationWidth = 45f;
        public const float ConstellationLineWidth = 0.3f;
        public const float ConstellationStarSize = 3f;
        public const float ConstellationDrawSeconds = 2f;

        /// <summary>The four stele motifs (A stairs, B fret, C eye, D bands) as (x, y, w, h) cells on the 8 × 20 face grid.</summary>
        public static readonly RectInt[][] Motifs =
        {
            new[]
            {
                new RectInt(1, 2, 2, 1), new RectInt(2, 3, 2, 1), new RectInt(3, 4, 2, 1), new RectInt(4, 5, 2, 1), new RectInt(5, 6, 2, 1),
                new RectInt(1, 17, 2, 1), new RectInt(2, 16, 2, 1), new RectInt(3, 15, 2, 1), new RectInt(4, 14, 2, 1), new RectInt(5, 13, 2, 1),
            },
            new[]
            {
                new RectInt(1, 3, 6, 1), new RectInt(6, 4, 1, 4), new RectInt(2, 7, 5, 1), new RectInt(2, 5, 1, 2), new RectInt(3, 5, 2, 1),
                new RectInt(1, 12, 6, 1), new RectInt(6, 13, 1, 4), new RectInt(2, 16, 5, 1), new RectInt(2, 14, 1, 2), new RectInt(3, 14, 2, 1),
            },
            new[]
            {
                new RectInt(2, 8, 4, 1), new RectInt(2, 12, 4, 1), new RectInt(1, 9, 1, 3), new RectInt(6, 9, 1, 3), new RectInt(3, 10, 2, 1),
            },
            new[]
            {
                new RectInt(1, 2, 6, 1), new RectInt(1, 5, 6, 1), new RectInt(1, 8, 6, 1), new RectInt(1, 11, 6, 1), new RectInt(1, 14, 6, 1),
                new RectInt(1, 17, 6, 1), new RectInt(3, 3, 2, 1), new RectInt(3, 9, 2, 1), new RectInt(3, 15, 2, 1),
            },
        };

        /// <summary>The jaguar constellation's 14 points in a unit box, in polyline order (the last closes onto the second).</summary>
        public static readonly Vector2[] JaguarPoints =
        {
            new Vector2(0.00f, 0.55f), new Vector2(0.12f, 0.45f), new Vector2(0.30f, 0.52f), new Vector2(0.62f, 0.55f),
            new Vector2(0.74f, 0.62f), new Vector2(0.78f, 0.72f), new Vector2(0.92f, 0.60f), new Vector2(0.86f, 0.52f),
            new Vector2(0.70f, 0.40f), new Vector2(0.68f, 0.10f), new Vector2(0.45f, 0.36f), new Vector2(0.25f, 0.10f),
            new Vector2(0.18f, 0.40f), new Vector2(0.12f, 0.45f),
        };

        public SelvaLayout(int seed)
        {
            Seed = seed;
            var random = new System.Random(seed);

            Steles = new Stele[12];
            for (int pc = 0; pc < 12; pc++)
            {
                int ring = NoteMath.FifthsIndex(pc);
                Vector3 outward = Quaternion.Euler(0f, ring * 30f, 0f) * Vector3.forward;
                Steles[pc] = new Stele(pc, ring, outward * SteleRingRadius, Quaternion.LookRotation(outward));
            }

            Trees = PlaceTrees(random, seed);

            // Flowers walk clockwise around the deck with ascending index, jittered.
            Flowers = new Flower[FlowerCount];
            for (int k = 0; k < FlowerCount; k++)
            {
                float angle = k * 360f / FlowerCount + Mathf.Lerp(-FlowerJitterDegrees, FlowerJitterDegrees, (float)random.NextDouble());
                float radius = Mathf.Lerp(FlowerMinRadius, FlowerMaxRadius, (float)random.NextDouble());
                Vector3 position = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                Flowers[k] = new Flower(k, position, (float)random.NextDouble() * 360f);
            }

            Fireflies = new Vector3[FireflyCount];
            for (int i = 0; i < FireflyCount; i++)
            {
                float r = Mathf.Lerp(FireflyMinRadius, FireflyMaxRadius, (float)random.NextDouble());
                float angle = (float)random.NextDouble() * 2f * Mathf.PI;
                float y = Mathf.Lerp(FireflyMinHeight, FireflyMaxHeight, (float)random.NextDouble());
                Fireflies[i] = new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r);
            }
        }

        public int Seed { get; }

        /// <summary>Indexed by pitch class.</summary>
        public Stele[] Steles { get; }

        public Tree[] Trees { get; }

        /// <summary>Indexed by flower index (0–23).</summary>
        public Flower[] Flowers { get; }

        /// <summary>The fireflies' spawn points (the firefly emitter's shape mesh).</summary>
        public Vector3[] Fireflies { get; }

        /// <summary>The jaguar points in world space: a 45 m box facing the origin at azimuth 0°, elevation 28°, 160 m away.</summary>
        public static Vector3[] ConstellationPoints()
        {
            Vector3 direction = Quaternion.Euler(-ConstellationElevation, ConstellationAzimuth, 0f) * Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
            Vector3 up = Vector3.Cross(direction, right);
            Vector3 center = direction * ConstellationDistance;

            var points = new Vector3[JaguarPoints.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 p = JaguarPoints[i] - new Vector2(0.5f, 0.5f);
                points[i] = center + (right * p.x + up * p.y) * ConstellationWidth;
            }

            return points;
        }

        /// <summary>Rejection-samples tree bases on the annulus, at least TreeMinSpacing apart, clear of the temple sightline.</summary>
        static Tree[] PlaceTrees(System.Random random, int seed)
        {
            float halfPyramid = PyramidBase * 0.5f + TreePyramidMargin;
            var trees = new List<Tree>(TreeCount);
            for (int attempt = 0; trees.Count < TreeCount && attempt < 50000; attempt++)
            {
                float r = Mathf.Sqrt(Mathf.Lerp(TreeMinRadius * TreeMinRadius, TreeMaxRadius * TreeMaxRadius, (float)random.NextDouble()));
                float angle = (float)random.NextDouble() * 360f;
                if (Mathf.Abs(Mathf.DeltaAngle(angle, 0f)) < TreeSightlineDegrees) continue;

                Vector3 candidate = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * r;
                if (Mathf.Abs(candidate.x - PyramidPosition.x) < halfPyramid && Mathf.Abs(candidate.z - PyramidPosition.z) < halfPyramid) continue;

                bool clear = true;
                foreach (Tree tree in trees)
                {
                    if ((tree.Base - candidate).sqrMagnitude >= TreeMinSpacing * TreeMinSpacing) continue;
                    clear = false;
                    break;
                }

                if (!clear) continue;

                float height = Mathf.Lerp(TreeMinHeight, TreeMaxHeight, (float)random.NextDouble());
                trees.Add(new Tree(candidate, height, (float)random.NextDouble() * 360f, seed * 101 + trees.Count));
            }

            return trees.ToArray();
        }
    }
}
