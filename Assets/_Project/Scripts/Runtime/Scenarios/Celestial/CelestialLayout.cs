using System.Collections.Generic;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Celestial
{
    /// <summary>
    /// Celestial Observatory layout (GM-24): the floating platform, 12 orbs with rings, nebulae, aurora arcs, 48
    /// constellation stars and the Surge galaxy, in world space around the play position at the origin. Nothing but
    /// the sky lies below the platform. Plain C#, seeded with <c>ScenarioDefinition.Seed</c>.
    /// </summary>
    public sealed class CelestialLayout
    {
        public readonly struct Orb
        {
            public readonly int PitchClass;
            public readonly int RingIndex;
            public readonly Vector3 Position;
            public readonly float Radius;

            /// <summary>The ring's tilt: 20° about the horizontal axis across the line of sight, so it opens toward the player.</summary>
            public readonly Quaternion RingRotation;

            public Orb(int pitchClass, int ringIndex, Vector3 position, float radius, Quaternion ringRotation)
            {
                PitchClass = pitchClass;
                RingIndex = ringIndex;
                Position = position;
                Radius = radius;
                RingRotation = ringRotation;
            }
        }

        public readonly struct Arc
        {
            public readonly float CenterAzimuth;
            public readonly float Height;

            public Arc(float centerAzimuth, float height)
            {
                CenterAzimuth = centerAzimuth;
                Height = height;
            }
        }

        /// <summary>A bounding sphere of a scenery element (for clearance checks).</summary>
        public readonly struct Element
        {
            public readonly string Name;
            public readonly Vector3 Center;
            public readonly float Radius;

            public Element(string name, Vector3 center, float radius)
            {
                Name = name;
                Center = center;
                Radius = radius;
            }
        }

        // Platform (the deck): a thick disc with a glowing rim and a railing; nothing below it but the sky.
        public const float PlatformRadius = 2.5f;
        public const float PlatformThickness = 0.3f;
        public const int PlatformSegments = 64;
        public const float RimTube = 0.04f;
        public const float RailingHeight = 1f;
        public const float RailingRadius = 2.45f;
        public const float RailingTube = 0.03f;
        public const int RailingPosts = 8;
        public const float RailingPostRadius = 0.02f;
        public const int TorusSegments = 96;
        public const int TorusTubeSegments = 8;
        public const float RimGlow = 0.6f;

        // Orbs (lanes 0–11).
        public const float OrbRingRadius = 18f;
        public const float OrbBaseRadius = 1f;
        public const float OrbRadiusStep = 0.25f;
        public const float OrbBaseHeight = 1.6f;
        public const float OrbHeightSwing = 2.5f;
        public const int OrbSubdivisions = 3;
        public const int OrbRingSegments = 48;
        public const float OrbRingInner = 1.45f; // × orb radius
        public const float OrbRingOuter = 1.65f;
        public const float OrbRingTiltDegrees = 20f;
        public const int OrbStripes = 6;
        public const float OrbIdleBreathPeriod = 10f; // 0.1 Hz

        // Orb halos.
        public const int HaloPool = 12;
        public const float HaloMinVelocity = 0.6f;
        public const float HaloStartScale = 1f; // × orb radius
        public const float HaloEndScale = 3f;
        public const float HaloSeconds = 1.2f;
        public const float HaloRingUvRadius = 0.85f; // where NM_Glow's Ring shape draws, in quad half-sizes

        // Nebulae (Low register).
        public const float NebulaSize = 200f;
        public const float NebulaDistance = 350f;
        public static readonly float[] NebulaAzimuths = { 30f, 160f, 260f };
        public const float NebulaMinElevation = 10f;
        public const float NebulaMaxElevation = 35f;
        public const float NebulaBase = 0.4f;
        public const float NebulaSafeGain = 1.5f;

        // Aurora (Mid register).
        public const int AuroraStrips = 4;
        public const int AuroraSegments = 60;
        public const float AuroraLength = 90f;
        public const float AuroraWidth = 12f;
        public const float AuroraDistance = 60f;
        public const float AuroraMinHeight = 35f;
        public const float AuroraMaxHeight = 50f;
        public const float AuroraJitterDegrees = 20f;
        public const float AuroraWave = 3f;
        public const float AuroraWaveHz = 0.08f;
        public const float AuroraBase = 0.3f;
        public const float AuroraSafeGain = 2f;

        // Constellation stars (High register one-shots).
        public const int StarCount = 48;
        public const float StarSphereRadius = 300f;
        public const float StarMinElevation = 15f;
        public const float StarMaxElevation = 75f;
        public const float StarSize = 3f;
        public const float StarFlareScale = 2.5f;
        public const float StarAttackSeconds = 0.03f;
        public const float StarDecayTau = 0.5f;

        // Surge: the galaxy.
        public const float GalaxySize = 250f;
        public const float GalaxyElevation = 70f;
        public const float GalaxyAzimuth = 0f;
        public const float GalaxyDistance = 400f;

        public CelestialLayout(int seed)
        {
            Seed = seed;
            var random = new System.Random(seed);

            Orbs = new Orb[12];
            for (int pc = 0; pc < 12; pc++)
            {
                int ring = NoteMath.FifthsIndex(pc);
                Vector3 outward = Quaternion.Euler(0f, ring * 30f, 0f) * Vector3.forward;
                float height = OrbBaseHeight + OrbHeightSwing * Mathf.Sin(ring * 60f * Mathf.Deg2Rad);
                float radius = OrbBaseRadius + OrbRadiusStep * (ring % 4);
                Vector3 across = Vector3.Cross(Vector3.up, outward);
                Orbs[pc] = new Orb(pc, ring, outward * OrbRingRadius + Vector3.up * height, radius,
                    Quaternion.AngleAxis(-OrbRingTiltDegrees, across));
            }

            NebulaDirections = new Vector3[NebulaAzimuths.Length];
            for (int i = 0; i < NebulaAzimuths.Length; i++)
            {
                float elevation = Mathf.Lerp(NebulaMinElevation, NebulaMaxElevation, (float)random.NextDouble());
                NebulaDirections[i] = Direction(NebulaAzimuths[i], elevation);
            }

            Arcs = new Arc[AuroraStrips];
            for (int i = 0; i < AuroraStrips; i++)
            {
                float azimuth = i * 360f / AuroraStrips + Mathf.Lerp(-AuroraJitterDegrees, AuroraJitterDegrees, (float)random.NextDouble());
                Arcs[i] = new Arc(azimuth, Mathf.Lerp(AuroraMinHeight, AuroraMaxHeight, (float)random.NextDouble()));
            }

            Stars = new Vector3[StarCount];
            for (int i = 0; i < StarCount; i++)
            {
                // Uniform over the band of the sphere between the two elevations.
                float sinMin = Mathf.Sin(StarMinElevation * Mathf.Deg2Rad);
                float sinMax = Mathf.Sin(StarMaxElevation * Mathf.Deg2Rad);
                float elevation = Mathf.Asin(Mathf.Lerp(sinMin, sinMax, (float)random.NextDouble())) * Mathf.Rad2Deg;
                Stars[i] = Direction((float)random.NextDouble() * 360f, elevation) * StarSphereRadius;
            }
        }

        public int Seed { get; }

        /// <summary>Indexed by pitch class.</summary>
        public Orb[] Orbs { get; }

        public Vector3[] NebulaDirections { get; }

        public Arc[] Arcs { get; }

        /// <summary>Indexed by star (midi mod 48).</summary>
        public Vector3[] Stars { get; }

        public static Vector3 GalaxyDirection => Direction(GalaxyAzimuth, GalaxyElevation);

        /// <summary>A unit direction at an azimuth (clockwise from +Z seen from above) and an elevation, in degrees.</summary>
        public static Vector3 Direction(float azimuth, float elevation) => Quaternion.Euler(-elevation, azimuth, 0f) * Vector3.forward;

        /// <summary>An aurora strip's centerline: an arc at AuroraDistance around the origin, AuroraLength long.</summary>
        public Vector3[] ArcPath(int strip)
        {
            Arc arc = Arcs[strip];
            float span = AuroraLength / AuroraDistance * Mathf.Rad2Deg;
            var path = new Vector3[AuroraSegments + 1];
            for (int i = 0; i <= AuroraSegments; i++)
            {
                float azimuth = arc.CenterAzimuth + span * (i / (float)AuroraSegments - 0.5f);
                path[i] = Quaternion.Euler(0f, azimuth, 0f) * Vector3.forward * AuroraDistance + Vector3.up * arc.Height;
            }

            return path;
        }

        /// <summary>Bounding spheres of every scenery element except the platform itself.</summary>
        public IEnumerable<Element> Elements()
        {
            foreach (Orb orb in Orbs) yield return new Element($"Orb{orb.RingIndex:00}", orb.Position, orb.Radius * OrbRingOuter);

            for (int i = 0; i < NebulaDirections.Length; i++)
            {
                yield return new Element($"Nebula{i}", NebulaDirections[i] * NebulaDistance, NebulaSize * 0.7072f);
            }

            for (int i = 0; i < Arcs.Length; i++)
            {
                foreach (Vector3 point in ArcPath(i)) yield return new Element($"Aurora{i}", point, AuroraWidth * 0.5f + AuroraWave);
            }

            for (int i = 0; i < Stars.Length; i++) yield return new Element($"Star{i:00}", Stars[i], StarSize * StarFlareScale);

            yield return new Element("Galaxy", GalaxyDirection * GalaxyDistance, GalaxySize * 0.7072f);
        }
    }
}
