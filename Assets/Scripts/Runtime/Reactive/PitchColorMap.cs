using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// Pitch colors (GM-12): one hue per pitch class in chromatic order, hue(pc) = pc × 30° (C red, C♯ orange, D yellow
    /// … B rose), the reference demo's bar emissives. Every octave of a pitch class has the same color. Colors are
    /// returned in gamma (sRGB) space; use <c>.linear</c> for shader globals.
    /// </summary>
    public static class PitchColorMap
    {
        /// <summary>Saturation of every note color: the demo's #FF1414 for C.</summary>
        public const float Saturation = 0.92f;

        public static float Hue(int pitchClass) => NoteMath.PitchClass(pitchClass) * 30f;

        /// <summary>Note color: HSV(hue, Saturation, 1.0) for every octave.</summary>
        public static Color NoteColor(int midi) => LaneColor(NoteMath.PitchClass(midi));

        /// <summary>Lane color (pitch class only): the same as the note color.</summary>
        public static Color LaneColor(int pitchClass) => Color.HSVToRGB(Hue(pitchClass) / 360f, Saturation, 1.0f);

        /// <summary>Circular hue interpolation in degrees along the shortest arc; the result is in [0, 360).</summary>
        public static float LerpHue(float from, float to, float t)
        {
            float delta = Mathf.Repeat(to - from + 180f, 360f) - 180f;
            return Mathf.Repeat(from + delta * t, 360f);
        }
    }
}
