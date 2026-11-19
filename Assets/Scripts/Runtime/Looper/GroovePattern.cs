using System;
using UayBalam.NeonMarimba.Config;

namespace UayBalam.NeonMarimba.Looper
{
    /// <summary>
    /// A groove's hits indexed by step (GM-34), plain C#: built once from a <see cref="DrumGroove"/>, so the metronome
    /// finds a step's hits without searching or allocating.
    /// </summary>
    public sealed class GroovePattern
    {
        readonly int[] _first;
        readonly DrumVoice[] _voices;
        readonly float[] _velocities;

        public GroovePattern(DrumGroove groove)
        {
            BeatsPerBar = Math.Max(1, groove.BeatsPerBar);
            StepsPerBeat = Math.Max(1, groove.StepsPerBeat);
            Bars = Math.Max(1, groove.Bars);
            StepCount = Bars * BeatsPerBar * StepsPerBeat;

            DrumHit[] hits = groove.Hits ?? Array.Empty<DrumHit>();
            var sorted = new DrumHit[hits.Length];
            int count = 0;
            foreach (DrumHit hit in hits)
            {
                if (hit.Step >= 0 && hit.Step < StepCount) sorted[count++] = hit;
            }

            Array.Sort(sorted, 0, count, StepOrder.Instance);
            _voices = new DrumVoice[count];
            _velocities = new float[count];
            _first = new int[StepCount + 1];
            int next = 0;
            for (int step = 0; step < StepCount; step++)
            {
                _first[step] = next;
                while (next < count && sorted[next].Step == step)
                {
                    _voices[next] = sorted[next].Voice;
                    _velocities[next] = sorted[next].Velocity;
                    next++;
                }
            }

            _first[StepCount] = next;
        }

        public int BeatsPerBar { get; }

        public int StepsPerBeat { get; }

        public int Bars { get; }

        public int StepCount { get; }

        /// <summary>The hits of <paramref name="step"/> are indices [First, End).</summary>
        public int First(int step) => _first[step];

        public int End(int step) => _first[step + 1];

        public DrumVoice Voice(int hit) => _voices[hit];

        public float Velocity(int hit) => _velocities[hit];

        /// <summary>The pattern's step at sub-step <paramref name="sub"/> of beat <paramref name="beat"/> (bars wrap).</summary>
        public int StepAt(long beat, int sub)
        {
            long bar = FloorDiv(beat, BeatsPerBar);
            int beatInBar = (int)(beat - bar * BeatsPerBar);
            int barInPattern = (int)(((bar % Bars) + Bars) % Bars);
            return (barInPattern * BeatsPerBar + beatInBar) * StepsPerBeat + sub;
        }

        static long FloorDiv(long a, long b) => a >= 0 ? a / b : -((-a + b - 1) / b);

        sealed class StepOrder : System.Collections.Generic.IComparer<DrumHit>
        {
            public static readonly StepOrder Instance = new StepOrder();

            public int Compare(DrumHit a, DrumHit b) => a.Step.CompareTo(b.Step);
        }
    }
}
