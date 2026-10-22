namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>The scales the highlight can show (GM-28).</summary>
    public enum ScaleType
    {
        Major,
        Minor,
        MajorPentatonic,
        MinorPentatonic,
        Blues,
    }

    /// <summary>
    /// Scale highlighting (GM-28), plain C#: which bars are in the chosen scale from the chosen root. Fills the
    /// _NM_BarHighlight array: 1 for in-scale bars (and every bar when highlighting is off), 0 for the rest. Notes
    /// outside the scale still sound.
    /// </summary>
    public static class ScaleMath
    {
        public const int RootCount = 12;

        /// <summary>Every pitch class: the _NM_ScaleMask while highlighting is off.</summary>
        public const int AllPitchClasses = 0xFFF;

        // Bit i set: the note i semitones above the root is in the scale. Indexed by ScaleType.
        static readonly int[] Masks =
        {
            MaskOf(0, 2, 4, 5, 7, 9, 11),
            MaskOf(0, 2, 3, 5, 7, 8, 10),
            MaskOf(0, 2, 4, 7, 9),
            MaskOf(0, 3, 5, 7, 10),
            MaskOf(0, 3, 5, 6, 7, 10),
        };

        public static int Mask(ScaleType type) => Masks[(int)type];

        public static bool InScale(int midi, int root, ScaleType type) =>
            (Mask(type) & (1 << NoteMath.PitchClass(midi - root))) != 0;

        /// <summary>_NM_ScaleMask (GM-28): bit pc is set when pitch class pc is in the scale; all 12 when highlighting is off.</summary>
        public static int PitchClassMask(bool enabled, int root, ScaleType type)
        {
            if (!enabled) return AllPitchClasses;

            int mask = 0;
            for (int pc = 0; pc < 12; pc++)
            {
                if (InScale(pc, root, type)) mask |= 1 << pc;
            }

            return mask;
        }

        /// <summary>Writes one highlight value per bar index; indices past the layout's bars stay 1.</summary>
        public static void FillHighlight(InstrumentLayout layout, bool enabled, int root, ScaleType type, float[] highlight)
        {
            for (int i = 0; i < highlight.Length; i++)
            {
                bool lit = !enabled || layout == null || i >= layout.BarCount || InScale(layout[i].Midi, root, type);
                highlight[i] = lit ? 1f : 0f;
            }
        }

        static int MaskOf(params int[] intervals)
        {
            int mask = 0;
            foreach (int interval in intervals) mask |= 1 << interval;
            return mask;
        }
    }
}
