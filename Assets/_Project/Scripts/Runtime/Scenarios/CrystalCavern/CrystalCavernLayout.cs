using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Scenarios.MeshGen;
using UnityEngine;
using MeshData = UayBalam.NeonMarimba.Scenarios.MeshGen.MeshData;

namespace UayBalam.NeonMarimba.Scenarios.CrystalCavern
{
    /// <summary>
    /// Crystal Cavern layout (GM-22): the dome, floor, 12 crystal clusters in circle-of-fifths order, 36 stalactites,
    /// glints and the Surge column, in world space around the play position at the origin. Plain C#, seeded with
    /// <c>ScenarioDefinition.Seed</c>.
    /// </summary>
    public sealed class CrystalCavernLayout
    {
        public readonly struct Prism
        {
            /// <summary>Base point in cluster space.</summary>
            public readonly Vector3 Base;
            public readonly Quaternion Rotation;
            public readonly float Radius;
            public readonly float Length;
            public readonly float TipLength;

            public Prism(Vector3 basePoint, Quaternion rotation, float radius, float length, float tipLength)
            {
                Base = basePoint;
                Rotation = rotation;
                Radius = radius;
                Length = length;
                TipLength = tipLength;
            }

            /// <summary>The tip in cluster space.</summary>
            public Vector3 Tip => Base + Rotation * (Vector3.up * (Length + TipLength));
        }

        public readonly struct Cluster
        {
            public readonly int PitchClass;
            public readonly int RingIndex;
            public readonly Vector3 Position;

            /// <summary>Rotation of the cluster's axis (+Y) in world space.</summary>
            public readonly Quaternion Rotation;
            public readonly Prism[] Prisms;

            public Cluster(int pitchClass, int ringIndex, Vector3 position, Quaternion rotation, Prism[] prisms)
            {
                PitchClass = pitchClass;
                RingIndex = ringIndex;
                Position = position;
                Rotation = rotation;
                Prisms = prisms;
            }

            public Vector3 TipWorld(int prism) => Position + Rotation * Prisms[prism].Tip;
        }

        public readonly struct Stalactite
        {
            /// <summary>Where it hangs from the dome (world).</summary>
            public readonly Vector3 Base;
            public readonly float Length;
            public readonly float Radius;

            public Stalactite(Vector3 basePoint, float length, float radius)
            {
                Base = basePoint;
                Length = length;
                Radius = radius;
            }
        }

        // Dome and floor.
        public static readonly Vector3 DomeCenter = new Vector3(0f, 2f, 0f);
        public const float DomeRadius = 20f;
        public const int DomeSubdivisions = 4;
        public const float DomeAmplitude = 2.0f;
        public const float DomeFrequency = 0.15f;
        public const float DomeFlattenTo = -0.05f;
        public const float FloorRadius = 18f;
        public const int FloorSegments = 64;
        public const float VeinCell = 1.5f;
        public const float VeinWidth = 0.035f;
        public const float VeinBase = 0.3f;
        public const float VeinSafeGain = 2f;

        // Crystal clusters (lanes 0–11).
        public const int PrismsPerCluster = 7;
        public const float PrismMinRadius = 0.15f;
        public const float PrismMaxRadius = 0.35f;
        public const float PrismMinLength = 0.8f;
        public const float PrismMaxLength = 2.2f;
        public const float PrismTipRatio = 1.6f; // tip length = radius × this
        public const float PrismSpreadDegrees = 25f;
        public const float PrismBaseScatter = 0.35f;
        public const float ClusterBaseDistance = 9f;
        public const float ClusterOddExtraDistance = 2f;
        public const float WallClusterMinY = 3f;
        public const float WallClusterMaxY = 5f;
        public const float WallClusterTiltDegrees = 30f;
        public const float CrystalIdleShimmer = 0.1f;

        // Stalactites (Mid register).
        public const int StalactiteCount = 36;
        public const int StalactiteSides = 6;
        public const float StalactiteMinLength = 1f;
        public const float StalactiteMaxLength = 3f;
        public const float StalactiteMinBaseY = 8f;
        public const float StalactiteRadiusRatio = 0.18f; // base radius = length × this

        // Glints (High register one-shots).
        public const int GlintPool = 32;
        public const int GlintsPerStrike = 2;
        public const float GlintSize = 0.25f;
        public const float GlintSeconds = 0.6f;

        // Surge.
        public const float SurgeCrystalScale = 1.15f;
        public static readonly Vector3 ColumnBase = new Vector3(0f, 0f, 6f);
        public const float ColumnRadius = 0.8f;
        public const float ColumnAlpha = 0.35f;
        public const int ColumnSegments = 24;

        public CrystalCavernLayout(int seed)
        {
            Seed = seed;
            var random = new System.Random(seed);

            Clusters = new Cluster[12];
            for (int pc = 0; pc < 12; pc++)
            {
                int ring = NoteMath.FifthsIndex(pc);
                Quaternion azimuth = Quaternion.Euler(0f, ring * 30f, 0f);
                float distance = ClusterBaseDistance + (ring % 2) * ClusterOddExtraDistance;
                Vector3 position = azimuth * Vector3.forward * distance;
                Quaternion rotation = Quaternion.identity;
                if (ring % 2 == 1)
                {
                    // Odd clusters sit on the cave wall side, 3–5 m up, their axis tilted 30° toward the center.
                    position.y = Mathf.Lerp(WallClusterMinY, WallClusterMaxY, (float)random.NextDouble());
                    rotation = azimuth * Quaternion.Euler(-WallClusterTiltDegrees, 0f, 0f);
                }

                var prisms = new Prism[PrismsPerCluster];
                for (int p = 0; p < PrismsPerCluster; p++)
                {
                    float spread = PrismSpreadDegrees * Mathf.Sqrt((float)random.NextDouble());
                    float around = (float)random.NextDouble() * 360f;
                    Quaternion tilt = Quaternion.Euler(0f, around, 0f) * Quaternion.Euler(spread, 0f, 0f);
                    float radius = Mathf.Lerp(PrismMinRadius, PrismMaxRadius, (float)random.NextDouble());
                    float length = Mathf.Lerp(PrismMinLength, PrismMaxLength, (float)random.NextDouble());
                    float angle = (float)random.NextDouble() * 2f * Mathf.PI;
                    float scatter = PrismBaseScatter * Mathf.Sqrt((float)random.NextDouble());
                    var basePoint = new Vector3(Mathf.Cos(angle) * scatter, 0f, Mathf.Sin(angle) * scatter);
                    prisms[p] = new Prism(basePoint, tilt, radius, length, radius * PrismTipRatio);
                }

                Clusters[pc] = new Cluster(pc, ring, position, rotation, prisms);
            }

            Stalactites = new Stalactite[StalactiteCount];
            for (int i = 0; i < StalactiteCount; i++)
            {
                Vector3 surface;
                do
                {
                    // A random direction on the upper dome; keep it where the surface is above StalactiteMinBaseY.
                    float y = Mathf.Lerp(0.35f, 0.98f, (float)random.NextDouble());
                    float around = (float)random.NextDouble() * 2f * Mathf.PI;
                    float horizontal = Mathf.Sqrt(1f - y * y);
                    surface = DomeSurface(new Vector3(Mathf.Cos(around) * horizontal, y, Mathf.Sin(around) * horizontal));
                }
                while (surface.y <= StalactiteMinBaseY + 0.5f);

                float length = Mathf.Lerp(StalactiteMinLength, StalactiteMaxLength, (float)random.NextDouble());
                // Hang from just inside the dome surface so the base is buried in the rock.
                Vector3 inward = (DomeCenter - surface).normalized * 0.3f;
                Stalactites[i] = new Stalactite(surface + inward, length, length * StalactiteRadiusRatio);
            }
        }

        public int Seed { get; }

        /// <summary>Indexed by pitch class.</summary>
        public Cluster[] Clusters { get; }

        public Stalactite[] Stalactites { get; }

        /// <summary>The noise seed shared by the dome mesh and <see cref="DomeSurface"/>.</summary>
        public int DomeSeed => Seed * 31 + 5;

        /// <summary>The displaced dome surface along a unit direction from DomeCenter (matches the dome mesh).</summary>
        public Vector3 DomeSurface(Vector3 direction)
        {
            float displaced = DomeRadius + DomeAmplitude * ValueNoise.Sample(direction * DomeRadius * DomeFrequency, DomeSeed);
            return DomeCenter + direction * displaced;
        }

        public void BuildDome(MeshData into)
        {
            DisplacedIcosphereBuilder.Build(into, DomeSubdivisions, DomeRadius, DomeCenter, DomeAmplitude, DomeFrequency, DomeSeed,
                true, 0f, DomeFlattenTo);
        }

        /// <summary>The Surge column's height: from the floor to the dome above ColumnBase.</summary>
        public float ColumnHeight()
        {
            Vector3 up = (ColumnBase + Vector3.up * 30f - DomeCenter).normalized;
            return DomeSurface(up).y - ColumnBase.y;
        }
    }
}
