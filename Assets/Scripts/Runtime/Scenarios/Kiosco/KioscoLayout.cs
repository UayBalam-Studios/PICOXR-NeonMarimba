using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Kiosco
{
    /// <summary>
    /// Kiosco de Jovel layout (GM-35): where the reference standalone (Reference/kiosco_de_jovel_src/plaza.js, LAYOUT) puts
    /// each element, in world space around the marimba at the origin, on the kiosk's upper bandstand. The standalone looks
    /// down −Z; here the player faces +Z, toward the cathedral, so every standalone z is negated (x and y keep their values)
    /// and a standalone azimuth keeps its sign (both measure clockwise from the facing direction, the player's right
    /// positive). The bandstand's deck top is y = 0 and the plaza floor y = −4.3. The kiosk is an octagon: its flat faces
    /// look along azimuth 45k (face 0 straight ahead), its corners (the columns) stand at 22.5 + 45k. Plain C#; the setup and
    /// the Blender kit (ArtSource/kiosco_layout.json) place everything from here.
    /// </summary>
    public static class KioscoLayout
    {
        public static readonly int Seed = ScenarioDefinition.DefaultSeed(ScenarioId.Kiosco);

        /// <summary>The standalone's palette (gamma): rosa mexicano and cempasúchil the fiesta, hierro the iron, turquesa the night.</summary>
        public static class Palette
        {
            public const string Rosa = "#FF2E88";
            public const string Cempasuchil = "#FF9A1F";
            public const string Ambar = "#FFC23A";
            public const string Hierro = "#2FE58C";
            public const string Turquesa = "#2EC8FF";
            public const string Dome = "#FF3A1F";
            public const string Cal = "#F2ECE0";
            public const string Anil = "#1A2150";
            public const string Sodium = "#FFB45A";
            public const string Violeta = "#9A5CFF";
        }

        /// <summary>The six bands' colours (the lampposts' collars by sector of the plaza): low is the dome's red, click the rosa mexicano.</summary>
        public static readonly string[] BandColors = { Palette.Dome, Palette.Cempasuchil, Palette.Ambar, Palette.Hierro, Palette.Turquesa, Palette.Rosa };

        // ---------------------------------------------------------------- the kiosk (the bandstand is the deck, GM-19)

        public const float DeckRadius = 4.9f;
        public const float DeckThickness = 0.32f;
        public const float DeckTop = 0f;
        public const float RailRadius = 4.8f;
        public const float RailHeight = 1.0f;
        public const float ColumnRadius = 4.78f;
        public const float ColumnHeight = 3.45f;
        public const float EaveHeight = 3.62f;
        public const float RoofRadius = 5.75f;
        public const float RoofCurve = 1.7f;
        public const float DrumRadius = 1.15f;
        public static readonly Vector2 DrumHeight = new Vector2(5.9f, 6.75f);
        public const float DomeTop = 9.45f;
        public const float SpireTop = 12.2f;
        public const float VaneHeight = 11.35f;
        public const float Valance = 0.42f;
        public const float ChandelierHeight = 4.55f;
        /// <summary>The café below: the lower body's circumradius and its bottom and top.</summary>
        public const float BodyRadius = 4.3f;
        public static readonly Vector2 BodyHeight = new Vector2(-3.3f, -0.35f);
        public const float CorniceRadius = 4.62f;
        /// <summary>The calicanto plinth the kiosk stands on, with steps on the four axes.</summary>
        public const float PlinthRadius = 8.2f;
        public const float PlinthHeight = 1.0f;
        public const int Steps = 6;
        public const float StepWidth = 3.2f;

        // ---------------------------------------------------------------- the plaza

        public const float Floor = -4.3f;
        /// <summary>The plaza's flagstones reach ±Half; the street ring to ±Street; the portales' fronts stand at ±Front.</summary>
        public const float Half = 30f;
        public const float Street = 38f;
        public const float Front = 41f;
        /// <summary>The ring walk round the plinth, the eight radial walks' half widths, the planters' height and outer edge.</summary>
        public const float RingWalk = 11f;
        public const float OrthWalk = 3.5f;
        public const float DiagWalk = 2.25f;
        public const float BedHeight = 0.35f;
        public const float Perimeter = 27f;

        // ---------------------------------------------------------------- the garland: the twelve pitch-class flowers (GM-19)

        public const int FlowerCount = 12;
        /// <summary>The garland spans these azimuths over the three front faces: C (pitch class 0) on the left, B on the right.</summary>
        public static readonly Vector2 GarlandAzimuth = new Vector2(-62f, 62f);
        public const float GarlandHeight = 3.1f;
        public const float FlowerRadius = 0.27f;
        /// <summary>The flowers hang this far inside the eave beam's inner edge.</summary>
        public const float GarlandInset = 0.2f;

        /// <summary>
        /// The garland repeated round the eave (the Kiosco garland-ring feature), so its flowers close round the player: each
        /// repeat is the front garland turned <c>Yaw</c> degrees clockwise about the kiosk's axis (whole faces, so its flowers
        /// land on the eave's chords as the front's do), its first <c>Count</c> flowers from C. Its left two thirds turned
        /// three faces hang C to G over the right side, after the front's B; the whole garland turned five faces hangs C to B
        /// behind and over the left side, its B beside the front's C. Eight faces of four flowers; the run's one break (G to C)
        /// is at the back-right column, behind the player.
        /// </summary>
        public static readonly (float Yaw, int Count)[] GarlandRepeats = { (135f, 8), (225f, 12) };

        // ---------------------------------------------------------------- the fiesta

        public const float PapelPoleRadius = 17.5f;
        public const float PapelPoleHeight = 6f;
        public static readonly Vector2 PapelFlag = new Vector2(0.32f, 0.42f);
        public const float PapelSpacing = 0.42f;
        public const int LightStrings = 24;
        /// <summary>The strings of lights start round the drum (radius, height) and end at LightsTo m out, LightsToHeight up.</summary>
        public static readonly Vector2 LightsFrom = new Vector2(1.3f, 6.55f);
        public const float LightsTo = 25f;
        public const float LightsToHeight = Floor + 6.4f;
        public const float LightSpacing = 0.55f;

        // ---------------------------------------------------------------- around the plaza

        /// <summary>The cathedral's façade faces the kiosk straight ahead, CathedralZ out; its width, body, crest and atrium.</summary>
        public const float CathedralZ = 44f;
        public const float CathedralWidth = 24f;
        public const float CathedralBody = 14f;
        public const float CathedralHeight = 19f;
        public const float CathedralAtrium = 6f;

        /// <summary>The castillo stands front-right, centred on the diagonal walk (azimuth 45°; the visual-quality pass moved it
        /// off the planter's edge), facing the kiosk.</summary>
        public static readonly Vector3 CastilloBase = new Vector3(19.5f, Floor, 19.5f);
        /// <summary>A castillo on each of the other diagonal walks (the visual-quality pass), the same distance out: front-left,
        /// back-left, back-right. They stand unlit, in cane; the front-right one fires in the Surge.</summary>
        public static readonly Vector3[] CastilloOthers =
        {
            new Vector3(-19.5f, Floor, 19.5f), new Vector3(-19.5f, Floor, -19.5f), new Vector3(19.5f, Floor, -19.5f),
        };
        public const float CastilloHeight = 18f;
        /// <summary>The wheels up its front: height above its base and radius.</summary>
        public static readonly Vector2[] CastilloWheels =
        {
            new Vector2(3.2f, 1.3f), new Vector2(6.4f, 1.25f), new Vector2(9.4f, 1.1f), new Vector2(12.2f, 0.95f), new Vector2(14.8f, 0.8f),
        };

        /// <summary>The vendors' stalls along the plaza's right edge (x), facing the kiosk; and the balloon seller's bunch.</summary>
        public const float StallX = 27.4f;
        public static readonly float[] StallZ = { 12f, 6f, 0f, -6f, -12f };
        public static readonly Vector3 Balloons = new Vector3(-9.2f, Floor, 13.2f);

        /// <summary>The valley's two ridges (radius); the hill churches of El Cerrito and Guadalupe (x, z, the hill's height).</summary>
        public const float RidgeNear = 300f;
        public const float RidgeFar = 480f;
        public static readonly Vector3 Cerrito = new Vector3(-300f, -90f, 46f);
        public static readonly Vector3 Guadalupe = new Vector3(310f, 140f, 36f);

        /// <summary>XR-06: nothing within this radius of the player moves.</summary>
        public const float StillRadius = 2.5f;

        /// <summary>
        /// Where the player stands on the bandstand (the Kiosco realism feature): 1.5 m from the kiosk's centre toward the
        /// cathedral, so the front railing is about 2.9 m ahead and the plaza in view, every garland flower more than 2.5 m
        /// from the eyes. The layout stays in the kiosk's frame; the World stands at −PlayerSpot, so the player (the XR rig,
        /// and the marimba placed in front of it) is at the scene's origin.
        /// </summary>
        public static readonly Vector3 PlayerSpot = new Vector3(0f, 0f, 1.5f);

        // ---------------------------------------------------------------- helpers

        /// <summary>A point at azimuth <paramref name="degrees"/> (clockwise from +Z, the player's right positive), <paramref name="distance"/> out, at height y.</summary>
        public static Vector3 AtAzimuth(float degrees, float distance, float y)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(distance * Mathf.Sin(a), y, distance * Mathf.Cos(a));
        }

        /// <summary>An octagon's apothem (the distance to a flat face) for circumradius r.</summary>
        public static float Apothem(float r) => r * Mathf.Cos(22.5f * Mathf.Deg2Rad);

        public static float ColumnAzimuth(int k) => 22.5f + 45f * k;
        public static float FaceAzimuth(int k) => 45f * k;
        public static Vector3 Column(int k) => AtAzimuth(ColumnAzimuth(k), ColumnRadius, DeckTop);

        public static float FlowerAzimuth(int pitchClass) => Mathf.Lerp(GarlandAzimuth.x, GarlandAzimuth.y, pitchClass / (FlowerCount - 1f));

        /// <summary>A pitch class's flower: on the eave's chord nearest its azimuth, GarlandInset inside the beam, facing the middle.</summary>
        public static Vector3 Flower(int pitchClass) => OnEave(FlowerAzimuth(pitchClass));

        /// <summary>A garland flower's place at azimuth <paramref name="degrees"/>: on the eave's chord there, GarlandInset inside the beam.</summary>
        public static Vector3 OnEave(float degrees)
        {
            float face = Mathf.Round(degrees / 45f) * 45f;
            float distance = (Apothem(ColumnRadius) - GarlandInset) / Mathf.Cos((degrees - face) * Mathf.Deg2Rad);
            return AtAzimuth(degrees, distance, GarlandHeight);
        }

        /// <summary>Every flower round the eave: the front's twelve and the repeats' (<see cref="GarlandRepeats"/>).</summary>
        public static int RingFlowerCount
        {
            get
            {
                int count = FlowerCount;
                foreach ((float Yaw, int Count) repeat in GarlandRepeats) count += repeat.Count;
                return count;
            }
        }

        /// <summary>Ring flower <paramref name="index"/>'s pitch class and azimuth: the front's twelve first (index = pitch
        /// class), then each repeat's flowers in order.</summary>
        public static int RingFlowerPitchClass(int index) => RingFlowerAt(index, out _);

        public static float RingFlowerAzimuth(int index)
        {
            int pitchClass = RingFlowerAt(index, out float yaw);
            return FlowerAzimuth(pitchClass) + yaw;
        }

        public static Vector3 RingFlower(int index) => OnEave(RingFlowerAzimuth(index));

        /// <summary>The face (0–7, face k at azimuth 45k) a ring flower hangs over.</summary>
        public static int RingFlowerFace(int index) => (int)Mathf.Repeat(Mathf.Round(RingFlowerAzimuth(index) / 45f), 8f);

        static int RingFlowerAt(int index, out float yaw)
        {
            yaw = 0f;
            if (index < FlowerCount) return index;
            index -= FlowerCount;
            foreach ((float turn, int count) in GarlandRepeats)
            {
                if (index < count)
                {
                    yaw = turn;
                    return index;
                }

                index -= count;
            }

            throw new System.ArgumentOutOfRangeException(nameof(index));
        }

        /// <summary>The castillo's yaw (degrees): its front toward the kiosk.</summary>
        public static float CastilloYaw => Mathf.Atan2(-CastilloBase.x, -CastilloBase.z) * Mathf.Rad2Deg;
    }
}
