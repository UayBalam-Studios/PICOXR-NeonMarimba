using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Bar layout of one range in instrument space (GM-02). Built on range change only; lookups allocate nothing.
    /// </summary>
    public sealed class InstrumentLayout
    {
        readonly BarSpec[] _bars;
        readonly BarSpec[] _naturalsByX;
        readonly BarSpec[] _accidentalsByX;

        InstrumentLayout(RangePreset preset, BarSpec[] bars, BarSpec[] naturals, BarSpec[] accidentals, float totalWidth,
            float octaveWidth, float accidentalTopY)
        {
            Preset = preset;
            _bars = bars;
            _naturalsByX = naturals;
            _accidentalsByX = accidentals;
            TotalWidth = totalWidth;
            OctaveWidth = octaveWidth;
            AccidentalTopY = accidentalTopY;
        }

        public RangePreset Preset { get; }

        /// <summary>The lowest natural's left edge to the highest natural's right edge.</summary>
        public float TotalWidth { get; }

        /// <summary>7 × NaturalPitch.</summary>
        public float OctaveWidth { get; }

        public float NaturalTopY => 0f;
        public float AccidentalTopY { get; }

        public int BarCount => _bars.Length;
        public int LowMidi => _bars[0].Midi;
        public int HighMidi => _bars[_bars.Length - 1].Midi;

        public BarSpec this[int index] => _bars[index];

        public int NaturalCount => _naturalsByX.Length;
        public int AccidentalCount => _accidentalsByX.Length;

        public float RowTopY(BarRow row) => row == BarRow.Natural ? NaturalTopY : AccidentalTopY;

        /// <summary>The bar index for a MIDI note, or −1 outside the range.</summary>
        public int IndexOfMidi(int midi)
        {
            int index = midi - LowMidi;
            return index >= 0 && index < _bars.Length ? index : -1;
        }

        /// <summary>
        /// Finds the bar of <paramref name="row"/> whose footprint (widened by <paramref name="margin"/>) contains
        /// (x, z), by binary search over the row's x-sorted bars. Returns the bar index or −1.
        /// </summary>
        public int FindBar(BarRow row, float x, float z, float margin)
        {
            BarSpec[] sorted = row == BarRow.Natural ? _naturalsByX : _accidentalsByX;
            if (sorted.Length == 0) return -1;

            // First bar whose center is at or right of x; the hit is that bar or its left neighbor.
            int lo = 0;
            int hi = sorted.Length;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (sorted[mid].X < x) lo = mid + 1;
                else hi = mid;
            }

            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = lo - 1; i <= lo; i++)
            {
                if (i < 0 || i >= sorted.Length) continue;
                if (!sorted[i].ContainsXZ(x, z, margin)) continue;

                float distance = Mathf.Abs(sorted[i].X - x);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = sorted[i].Index;
                }
            }

            return best;
        }

        public static InstrumentLayout Build(InstrumentConfig config, RangePreset preset)
        {
            int low = preset.LowMidi();
            int high = preset.HighMidi();

            int naturalCount = 0;
            for (int m = low; m <= high; m++)
            {
                if (!NoteMath.IsAccidental(m)) naturalCount++;
            }

            var bars = new BarSpec[high - low + 1];
            var naturals = new BarSpec[naturalCount];
            var accidentals = new BarSpec[bars.Length - naturalCount];

            float half = (naturalCount - 1) * 0.5f;
            int k = 0;
            int a = 0;
            float lowerNaturalX = 0f;
            for (int m = low; m <= high; m++)
            {
                int index = m - low;
                float width = BarWidth(config, m);
                float length = NaturalLength(config, m);

                if (!NoteMath.IsAccidental(m))
                {
                    float x = (k - half) * config.NaturalPitch;
                    bars[index] = new BarSpec(index, m, BarRow.Natural, x, width, 0f, 0f, length);
                    naturals[k++] = bars[index];
                    lowerNaturalX = x;
                }
                else
                {
                    float x = lowerNaturalX + config.NaturalPitch * 0.5f;
                    float frontZ = length - config.AccidentalOverlap;
                    float backZ = frontZ + length * config.AccidentalLengthScale;
                    bars[index] = new BarSpec(index, m, BarRow.Accidental, x, width, config.AccidentalRaise, frontZ, backZ);
                    accidentals[a++] = bars[index];
                }
            }

            BarSpec first = naturals[0];
            BarSpec last = naturals[naturals.Length - 1];
            float totalWidth = (last.X + last.Width * 0.5f) - (first.X - first.Width * 0.5f);

            return new InstrumentLayout(preset, bars, naturals, accidentals, totalWidth, 7f * config.NaturalPitch,
                config.AccidentalRaise);
        }

        /// <summary>Bar width: lerp(BarWidthLow, BarWidthHigh, t(m)).</summary>
        public static float BarWidth(InstrumentConfig config, int midi) =>
            Mathf.Lerp(config.BarWidthLow, config.BarWidthHigh, NoteMath.RegisterT(midi));

        /// <summary>Natural length L(m): lerp(NaturalLengthLow, NaturalLengthHigh, t(m)).</summary>
        public static float NaturalLength(InstrumentConfig config, int midi) =>
            Mathf.Lerp(config.NaturalLengthLow, config.NaturalLengthHigh, NoteMath.RegisterT(midi));
    }
}
