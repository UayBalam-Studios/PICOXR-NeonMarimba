using UnityEngine;

namespace UayBalam.NeonMarimba.Demo
{
    /// <summary>
    /// What the lessons and the warm-up light on the marimba (GM-32, GM-33): the bar to strike and the ones after it. A
    /// frame's focus goes to InstrumentGlobals.SetLessonFocus; <see cref="None"/> is no focus.
    /// </summary>
    public readonly struct LessonFocus
    {
        public static readonly LessonFocus None = new LessonFocus(-1, -1, -1, 0f);

        /// <summary>Bar indices (−1: none): the next bar, then the look-ahead.</summary>
        public readonly int Next;
        public readonly int Ahead0;
        public readonly int Ahead1;

        /// <summary>The next bar's breathing glow (_NM_BarGlow).</summary>
        public readonly float Glow;

        public LessonFocus(int next, int ahead0, int ahead1, float glow)
        {
            Next = next;
            Ahead0 = ahead0;
            Ahead1 = ahead1;
            Glow = glow;
        }

        public bool IsActive => Next >= 0;
    }

    /// <summary>
    /// The lessons' cue (GM-32), plain C# and allocation-free: the octave fit of a melody to the marimba's range, the next
    /// bar's breathing glow, and the highlight that lights the next bar, the look-ahead dimmer and dims every other bar
    /// (GM-28's dimming).
    /// </summary>
    public static class LessonCue
    {
        const int MaxOctaves = 4;

        /// <summary>
        /// Whole octaves to move a melody spanning [<paramref name="low"/>, <paramref name="high"/>] so it fits the range
        /// [<paramref name="rangeLow"/>, <paramref name="rangeHigh"/>]: 0 when it already fits; otherwise the move that leaves
        /// the fewest semitones outside, the smallest move on a tie.
        /// </summary>
        public static int FitShift(int low, int high, int rangeLow, int rangeHigh)
        {
            int best = 0;
            int bestOutside = Outside(low, high, rangeLow, rangeHigh);
            if (bestOutside == 0) return 0;

            for (int step = 1; step <= MaxOctaves; step++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int shift = sign * step;
                    int outside = Outside(low + 12 * shift, high + 12 * shift, rangeLow, rangeHigh);
                    if (outside >= bestOutside) continue;

                    best = shift;
                    bestOutside = outside;
                }
            }

            return best;
        }

        static int Outside(int low, int high, int rangeLow, int rangeHigh) =>
            Mathf.Max(0, rangeLow - low) + Mathf.Max(0, high - rangeHigh);

        /// <summary>
        /// A note moved by whole octaves into [<paramref name="rangeLow"/>, <paramref name="rangeHigh"/>] (a range of at least an
        /// octave), so every note of a song sounds on a bar of any marimba; notes inside stay where they are.
        /// </summary>
        public static int Fold(int midi, int rangeLow, int rangeHigh)
        {
            if (rangeHigh - rangeLow < 11) return Mathf.Clamp(midi, rangeLow, rangeHigh);
            while (midi < rangeLow) midi += 12;
            while (midi > rangeHigh) midi -= 12;
            return midi;
        }

        /// <summary>The next bar's glow, breathing between <paramref name="min"/> and <paramref name="max"/> at <paramref name="hz"/>.</summary>
        public static float Breath(float time, float min, float max, float hz) =>
            min + (max - min) * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * hz * time));

        /// <summary>
        /// _NM_BarHighlight for a focus: the next bar 1, the look-ahead <paramref name="lookAhead"/>, every other bar of the
        /// range <paramref name="rest"/>; indices past the range stay 1.
        /// </summary>
        public static void FillHighlight(int barCount, in LessonFocus focus, float lookAhead, float rest, float[] highlight)
        {
            for (int i = 0; i < highlight.Length; i++) highlight[i] = i < barCount ? rest : 1f;
            Set(highlight, focus.Ahead1, lookAhead);
            Set(highlight, focus.Ahead0, lookAhead);
            Set(highlight, focus.Next, 1f);
        }

        /// <summary>A note's name on the chips and the cue: the bar labels' mode, letters when they're off.</summary>
        /// <param name="si">B's solfège name is "Si" (Spanish and Chinese, UI-18).</param>
        public static string Name(int midi, Instrument.NoteLabelMode mode, bool si = false) =>
            mode == Instrument.NoteLabelMode.Solfege ? Instrument.NoteMath.SolfegeName(midi, si) : Instrument.NoteMath.LetterName(midi);

        static void Set(float[] highlight, int index, float value)
        {
            if (index >= 0 && index < highlight.Length) highlight[index] = Mathf.Max(highlight[index], value);
        }
    }
}
