using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// Pitch colors (GM-12): hue(pc) = (FifthsIndex(pc) × 30° + HueOffset) mod 360. Colors are returned in gamma
    /// (sRGB) space; use <c>.linear</c> for shader globals.
    /// </summary>
    public static class PitchColorMap
    {
        public static float Hue(int pitchClass, float hueOffset)
        {
            float hue = (NoteMath.FifthsIndex(pitchClass) * 30f + hueOffset) % 360f;
            return hue < 0f ? hue + 360f : hue;
        }

        /// <summary>Note color: HSV(hue, lerp(1.0, 0.6, u), lerp(0.75, 1.0, u)), u = clamp01((m − 36) / 60).</summary>
        public static Color NoteColor(int midi, float hueOffset)
        {
            float u = NoteMath.RegisterT(midi);
            return Color.HSVToRGB(Hue(NoteMath.PitchClass(midi), hueOffset) / 360f, Mathf.Lerp(1.0f, 0.6f, u), Mathf.Lerp(0.75f, 1.0f, u));
        }

        /// <summary>Lane color (pitch class only): HSV(hue, 0.9, 1.0).</summary>
        public static Color LaneColor(int pitchClass, float hueOffset) =>
            Color.HSVToRGB(Hue(pitchClass, hueOffset) / 360f, 0.9f, 1.0f);

        /// <summary>Circular hue interpolation in degrees along the shortest arc; the result is in [0, 360).</summary>
        public static float LerpHue(float from, float to, float t)
        {
            float delta = Mathf.Repeat(to - from + 180f, 360f) - 180f;
            return Mathf.Repeat(from + delta * t, 360f);
        }
    }
}
