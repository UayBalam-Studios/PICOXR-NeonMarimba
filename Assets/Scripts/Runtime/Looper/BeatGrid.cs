using System;

namespace UayBalam.NeonMarimba.Looper
{
    /// <summary>
    /// The metronome's beats on the DSP clock (GM-27): beat k falls at Anchor + (k − AnchorBeat) × BeatSeconds, and a bar
    /// starts every BeatsPerBar beats (beat 0 of a bar is the accent). <see cref="Free"/> (the metronome off) is inactive:
    /// nothing snaps to it.
    /// </summary>
    public readonly struct BeatGrid
    {
        public readonly bool Active;
        public readonly double Anchor;
        public readonly long AnchorBeat;
        public readonly double BeatSeconds;
        public readonly int BeatsPerBar;

        public BeatGrid(double anchor, long anchorBeat, double beatSeconds, int beatsPerBar)
        {
            Active = true;
            Anchor = anchor;
            AnchorBeat = anchorBeat;
            BeatSeconds = beatSeconds;
            BeatsPerBar = beatsPerBar;
        }

        public static BeatGrid Free => default;

        public double BarSeconds => BeatSeconds * BeatsPerBar;

        public double TimeOf(long beat) => Anchor + (beat - AnchorBeat) * BeatSeconds;

        /// <summary>The beat in progress at t (the last one at or before it).</summary>
        public long BeatIndexAt(double t) => AnchorBeat + (long)Math.Floor((t - Anchor) / BeatSeconds + 1e-9);

        /// <summary>The first beat at or after t.</summary>
        public long FirstBeatFrom(double t) => AnchorBeat + (long)Math.Ceiling((t - Anchor) / BeatSeconds - 1e-9);

        /// <summary>The beat nearest t (GM-27: a loop recorded with the metronome starts on it).</summary>
        public long NearestBeatIndex(double t) =>
            AnchorBeat + (long)Math.Round((t - Anchor) / BeatSeconds, MidpointRounding.AwayFromZero);

        /// <summary>Where beat k falls in its bar, 0 for the accent.</summary>
        public int BeatInBar(long beat) => (int)(((beat % BeatsPerBar) + BeatsPerBar) % BeatsPerBar);

        /// <summary>
        /// A loop's length rounded to the nearest whole bar, at least one bar, and at most as many whole bars as fit in
        /// <paramref name="maxSeconds"/> (GM-27).
        /// </summary>
        public double SnapLength(double rawSeconds, double maxSeconds)
        {
            double bar = BarSeconds;
            long bars = Math.Max(1L, (long)Math.Round(rawSeconds / bar, MidpointRounding.AwayFromZero));
            long fit = Math.Max(1L, (long)Math.Floor(maxSeconds / bar + 1e-9));
            return Math.Min(bars, fit) * bar;
        }
    }
}
