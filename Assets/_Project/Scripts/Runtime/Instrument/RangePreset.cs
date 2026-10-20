namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>Instrument ranges (GM-01). Every preset starts and ends on a natural.</summary>
    public enum RangePreset
    {
        /// <summary>C3–C6, 37 bars.</summary>
        Compact,

        /// <summary>A2–C7, 52 bars.</summary>
        Standard,

        /// <summary>C2–C7, 61 bars.</summary>
        Concert,
    }

    public static class RangePresetExtensions
    {
        public static int LowMidi(this RangePreset preset)
        {
            switch (preset)
            {
                case RangePreset.Compact: return 48;
                case RangePreset.Concert: return 36;
                default: return 45;
            }
        }

        public static int HighMidi(this RangePreset preset)
        {
            switch (preset)
            {
                case RangePreset.Compact: return 84;
                default: return 96;
            }
        }

        public static int BarCount(this RangePreset preset) => preset.HighMidi() - preset.LowMidi() + 1;
    }
}
