using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// Selva Lacandona layout (GM-20): where the reference demo puts each element, in world space around the deck
    /// center at the origin. Azimuths are degrees clockwise from +Z (the temple), positive to the player's right
    /// (Section 4). Elements that face the deck turn their +Z toward the origin. Plain C#; the setup and the Blender kit
    /// place everything from here.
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

        // Deck and ground.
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

        // Heliconias (24): ring A in front from C at −70° to B at +70°, ring B behind mirrored, C at −110° to B at +110°
        // through 180°.
        public const float HeliconiaRingA = 4.7f;
        public const float HeliconiaRingB = 5.5f;
        public const float HeliconiaArc = 140f;
        public const float HeliconiaFrontStart = -70f;
        public const float HeliconiaBackStart = -110f;

        public const float StelaRadius = 8.6f;
        public static readonly float[] StelaAzimuths = { -125f, -28f, 28f, 125f };

        public const float SpeakerRadius = 5.6f;
        public static readonly float[] SpeakerAzimuths = { -142f, -38f, 38f, 142f };

        public const float LampRadius = 7.4f;
        public static readonly float[] LampAzimuths = { -110f, -70f, 0f, 70f, 110f, 180f };

        public const float CeibaRadius = 16f;
        public static readonly float[] CeibaAzimuths = { -149f, -95f, -37f, 34f, 138f };

        public const float SignRadius = 12.2f;
        public static readonly Placement[] Signs = { new Placement(SignRadius, -71f, 3.8f), new Placement(SignRadius, 99f, 4.7f) };

        public static readonly Vector3 TemplePosition = new Vector3(0f, 0f, 60f);
        public const float TempleBase = 40f;
        public const float TempleHeight = 45f;

        public static readonly Vector3 MandalaPosition = new Vector3(0f, 52f, 62f);
        public const float MandalaRadius = 9f;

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

        public static Placement Stela(int index) => new Placement(StelaRadius, StelaAzimuths[index]);

        public static Placement Speaker(int index) => new Placement(SpeakerRadius, SpeakerAzimuths[index]);

        public static Placement Lamp(int index) => new Placement(LampRadius, LampAzimuths[index]);

        public static Placement Ceiba(int index) => new Placement(CeibaRadius, CeibaAzimuths[index]);
    }
}
