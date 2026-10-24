using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// Pitch colors (GM-12): Neil Harbisson's Sonochromatic Music Scale. One hue per pitch class, 30° apart from F red:
    /// F red, F♯ orange, G yellow, G♯ chartreuse, A green, A♯ spring, B cyan, C azure, C♯ blue, D violet, D♯ magenta,
    /// E rose. Octaves follow his sonochromatic chart: F4–E5 is the middle octave at full color; each octave below is
    /// darker and each above paler, up to three either way. Lane colors (pitch class only) are the middle octave's.
    /// Colors are returned in gamma (sRGB) space; use <c>.linear</c> for shader globals.
    /// </summary>
    public static class PitchColorMap
    {
        /// <summary>Saturation of every note color.</summary>
        public const float Saturation = 0.92f;

        /// <summary>The pitch class at hue 0 (red): F.</summary>
        public const int RedPitchClass = 5;

        /// <summary>The first note of the middle octave (F4).</summary>
        public const int MiddleOctaveStart = 65;

        /// <summary>Brightness of the 1st, 2nd and 3rd octave below the middle one (index 0 = the middle octave).</summary>
        static readonly float[] Darken = { 1f, 0.80f, 0.64f, 0.46f };

        /// <summary>How far toward white the 1st, 2nd and 3rd octave above the middle one go.</summary>
        static readonly float[] Lighten = { 0f, 0.30f, 0.55f, 0.78f };

        public static float Hue(int pitchClass) => NoteMath.PitchClass(pitchClass - RedPitchClass) * 30f;

        /// <summary>Octaves from the middle one (F4–E5 = 0), clamped to ±3.</summary>
        public static int Octave(int midi) => Mathf.Clamp(Mathf.FloorToInt((midi - MiddleOctaveStart) / 12f), -3, 3);

        /// <summary>Note color: the lane color, darker below the middle octave and paler above it.</summary>
        public static Color NoteColor(int midi)
        {
            Color color = LaneColor(NoteMath.PitchClass(midi));
            int octave = Octave(midi);
            if (octave >= 0) return Color.Lerp(color, Color.white, Lighten[octave]);
            float k = Darken[-octave];
            return new Color(color.r * k, color.g * k, color.b * k, color.a);
        }

        /// <summary>Lane color (pitch class only): HSV(hue, Saturation, 1.0), the middle octave's note color.</summary>
        public static Color LaneColor(int pitchClass) => Color.HSVToRGB(Hue(pitchClass) / 360f, Saturation, 1.0f);

        /// <summary>Circular hue interpolation in degrees along the shortest arc; the result is in [0, 360).</summary>
        public static float LerpHue(float from, float to, float t)
        {
            float delta = Mathf.Repeat(to - from + 180f, 360f) - 180f;
            return Mathf.Repeat(from + delta * t, 360f);
        }
    }
}
