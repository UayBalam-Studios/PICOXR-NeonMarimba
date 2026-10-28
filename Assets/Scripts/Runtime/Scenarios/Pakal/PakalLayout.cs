using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Pakal
{
    /// <summary>
    /// Tumba de Pakal layout (GM-30): where the reference standalone (Reference/tumba_de_pakal_src/crypt.js, LAYOUT) puts
    /// each element, in world space around the marimba at the origin. The standalone looks down −Z; here the player faces
    /// +Z, toward the lid, so every standalone z is negated (x and y keep their values) and a standalone yaw a becomes −a.
    /// The dais top is y = 0 and the crypt floor y = −0.45. Plain C#; the setup and the Blender kit
    /// (ArtSource/pakal_layout.json) place everything from here.
    /// </summary>
    public static class PakalLayout
    {
        public static readonly int Seed = ScenarioDefinition.DefaultSeed(ScenarioId.Pakal);

        /// <summary>The standalone's palette (gamma): jade the presence, cinnabar the bass, rose the lid's frame.</summary>
        public static class Palette
        {
            public const string Jade = "#1EF5A8";
            public const string Cinnabar = "#FF3A1F";
            public const string Gold = "#FFB347";
            public const string Violet = "#7A4DFF";
            public const string Bone = "#F2EAD8";
            public const string Sky = "#3FB8FF";
            public const string Orange = "#FF8A1F";
            public const string Yellow = "#FFD23F";
            public const string Rose = "#F51E6B";
        }

        // The crypt (the vault): walls to WallHeight, then CourseCount corbel courses, each CourseIn in and CourseUp up.
        public const float HalfWidth = 8f;
        /// <summary>The end wall behind the player (with the door to the stairway).</summary>
        public const float BackZ = -8f;
        /// <summary>The end wall beyond the lid and the mask (the inscription panels).</summary>
        public const float FrontZ = 21f;
        public const float Floor = -0.45f;
        public const float WallHeight = 4.5f;
        public const int CourseCount = 10;
        public const float CourseIn = 0.7f;
        public const float CourseUp = 0.75f;
        public const float DoorHalfWidth = 1.5f;
        public const float DoorHeight = 3.4f;

        public static float CapstoneHeight => WallHeight + CourseCount * CourseUp;
        public static float CapstoneHalfWidth => HalfWidth - CourseCount * CourseIn;

        // The dais the marimba stands on (GM-19's deck): its top is y = 0.
        public const float DaisHalfX = 2.8f;
        public const float DaisZ0 = -3.2f;
        public const float DaisZ1 = 1.6f;
        public const float DaisTop = 0f;

        // The sarcophagus: three stepped tiers and the open box with its cinnabar bed, centred at SarcophagusZ.
        public const float SarcophagusZ = 8f;

        /// <summary>The tiers: half width (x), half depth (z), bottom and top (y).</summary>
        public static readonly Vector4[] Tiers =
        {
            new Vector4(3.4f, 3.3f, -0.45f, -0.15f),
            new Vector4(2.95f, 2.9f, -0.15f, 0.15f),
            new Vector4(2.5f, 2.5f, 0.15f, 0.45f),
        };

        /// <summary>The open box: half width, half depth, bottom and top; its walls are BoxWall thick.</summary>
        public static readonly Vector4 Box = new Vector4(1.2f, 2.0f, 0.45f, 1.45f);
        public const float BoxWall = 0.18f;

        // The lid, lifted on hydraulics: its near edge on the pivot, tilted up toward +Z.
        public const float LidWidth = 3.1f;
        public const float LidLength = 5.4f;
        public const float LidThickness = 0.26f;
        public const float LidTiltDegrees = 68f;
        public static readonly Vector3 LidPivot = new Vector3(0f, 2.15f, 10.6f);

        /// <summary>The lid's rotation: its length runs along local +Z, its carved face along local +Y.</summary>
        public static Quaternion LidRotation => Quaternion.Euler(-LidTiltDegrees, 0f, 0f);

        // The jade mask's hologram above the lid.
        public static readonly Vector3 MaskPosition = new Vector3(0f, 9f, 13.8f);
        public const float MaskHeight = 3f;

        /// <summary>The Nine Lords' channels in G1 … G9 order (GM-30): the six bands, the level, the strike and harmony.</summary>
        public static readonly string[] LordChannels =
            { "band:low", "band:lowmid", "band:mid", "band:presence", "band:brilliance", "band:click", "rms", "onset", "harmony" };

        /// <summary>The Nine Lords' colours in G1 … G9 order.</summary>
        public static readonly string[] LordColors =
            { Palette.Cinnabar, Palette.Orange, Palette.Yellow, Palette.Jade, Palette.Sky, Palette.Violet, Palette.Bone, Palette.Gold, Palette.Jade };

        public const float LordX = 6.9f;
        static readonly float[] LordZ = { 1.5f, 6f, 10.5f, 15f };
        public static readonly Vector3 NinthLord = new Vector3(0f, 3.75f, -6.9f);
        public const int LordCount = 9;

        /// <summary>Lord k (0-based): G1–G4 along the left wall, G5–G8 along the right, G9 over the door behind the player.</summary>
        public static Vector3 Lord(int k) =>
            k < 4 ? new Vector3(-LordX, Floor, LordZ[k]) : k < 8 ? new Vector3(LordX, Floor, LordZ[k - 4]) : NinthLord;

        /// <summary>Lord k's yaw (degrees): each faces the middle of the crypt.</summary>
        public static float LordYaw(int k) => k < 4 ? 90f : k < 8 ? -90f : 0f;

        // The stone beams across the vault.
        public const float BeamHeight = 8.6f;
        public static readonly float[] BeamZ = { 18f, 9f, 4.5f, 0f };

        // The stairway behind the player, climbing to the night sky.
        public const float StairWidth = 3f;
        public const float StairZ0 = -8.3f;
        public const float StairZ1 = -27f;
        public const int StairSteps = 40;
        public const float StairLanding = 2.6f;
        public const float StairHeadroom = 3.2f;
        public const float StairTop = 11.01f;

        // The ring of the twenty day signs round the sarcophagus, on the floor.
        public const float RingInner = 5f;
        public const float RingOuter = 5.9f;

        // The restoration scaffold beside the lid, and the console.
        public static readonly Vector2 ScaffoldX = new Vector2(-5.8f, -4.3f);
        public static readonly Vector2 ScaffoldZ = new Vector2(9.4f, 11.4f);
        public const int ScaffoldLevels = 3;
        public const float ScaffoldLevelHeight = 2f;
        public static readonly Vector3 ConsolePosition = new Vector3(-3.7f, Floor, 2.5f);
        public const float ConsoleYawDegrees = -31.5f;

        // Pakal's stucco head on its plinth, facing the marimba (4.3 m from the player).
        public static readonly Vector3 BustPosition = new Vector3(4.15f, Floor, 1f);
        public const float BustYawDegrees = 64.2f;
        public const float BustScale = 1.3f;
        public const float BustPlinth = 1.3f;

        // The inscription panels on the far wall: three columns.
        public const float PanelZ = 20.9f;
        public static readonly Vector2 PanelY = new Vector2(1.2f, 6.6f);
        public static readonly Vector2[] PanelX = { new Vector2(-6.6f, -2.4f), new Vector2(-2f, 2f), new Vector2(2.4f, 6.6f) };

        // The offerings' vitrines and the copal burners.
        public static readonly Vector3[] Vitrines =
        {
            new Vector3(-5.4f, Floor, 3.7f), new Vector3(-5.4f, Floor, 12.8f), new Vector3(5.4f, Floor, 3.7f), new Vector3(5.4f, Floor, 12.8f),
        };

        public static readonly Vector3[] Incensarios =
        {
            new Vector3(-3.2f, Floor, 4.2f), new Vector3(3.2f, Floor, 4.2f), new Vector3(-3.2f, Floor, 11.8f), new Vector3(3.2f, Floor, 11.8f),
        };

        /// <summary>The dig's flight cases by the console (the standalone's yaws negated).</summary>
        public static readonly FlightCase[] FlightCases =
        {
            new FlightCase(new Vector3(-4.85f, Floor, 0.95f), -14.32f, 1f, 0.6f, 0.6f),
            new FlightCase(new Vector3(-4.85f, Floor + 0.6f, 0.95f), -20.05f, 0.7f, 0.42f, 0.5f),
            new FlightCase(new Vector3(-5.25f, Floor, -1.5f), 17.19f, 0.9f, 0.7f, 0.55f),
        };

        /// <summary>A flight case: the middle of its base, its yaw and its size (m).</summary>
        public readonly struct FlightCase
        {
            public readonly Vector3 Base;
            public readonly float YawDegrees, Width, Height, Depth;

            public FlightCase(Vector3 at, float yawDegrees, float width, float height, float depth)
            {
                Base = at;
                YawDegrees = yawDegrees;
                Width = width;
                Height = height;
                Depth = depth;
            }
        }

        /// <summary>Where the scanner on the scaffold aims: 4.4 m up, a metre past the lid's pivot.</summary>
        public static readonly Vector3 ScannerAim = new Vector3(0f, 4.4f, LidPivot.z + 1f);

        /// <summary>The middle of the Long Count plaque on the box's front (1.6 × 0.8 m), facing the player.</summary>
        public static Vector3 LongCountPlaqueCenter => new Vector3(0f, Box.z + 0.5f, SarcophagusZ - Box.y - 0.004f);

        /// <summary>The 1952 triangular door, propped open behind the player on the right.</summary>
        public static readonly Vector3 DoorPosition = new Vector3(4.2f, Floor, -5.8f);

        /// <summary>The psychoduct's path, from the sarcophagus down along the dais and up the stairway (Catmull-Rom points).</summary>
        public static readonly Vector3[] Psychoduct =
        {
            new Vector3(0.85f, 0.95f, 6.05f), new Vector3(0.95f, 0.87f, 5.65f), new Vector3(1.4f, 0.55f, 5.1f), new Vector3(1.9f, -0.33f, 4.4f),
            new Vector3(3.3f, -0.33f, 1.2f), new Vector3(3.3f, -0.33f, -3.6f), new Vector3(1.9f, -0.33f, -6.6f), new Vector3(1.3f, -0.33f, -7.8f),
            new Vector3(1.3f, -0.02f, -8.35f), new Vector3(1.3f, 11.15f, -27f),
        };

        /// <summary>The comfort radius (XR-06): nothing that moves comes closer to the player than this.</summary>
        public const float StillRadius = 2.5f;
    }
}
