using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// The console's scope (GM-30) in plain C#: from a block of output samples, a trace of <see cref="Points"/> values in
    /// −1..1 for NM_Lit's _NM_Scope. It starts at the first rising zero crossing (so a held note stands still), spans
    /// <c>window</c> samples, averages each point's share (a box filter: no aliasing from the upper partials), and scales
    /// by a gain that follows the peak, which falls over <c>tau</c> seconds and never below <c>floor</c> (silence stays flat).
    /// Allocates only in its constructor.
    /// </summary>
    public sealed class ScopeTrace
    {
        public const int Points = 64;

        readonly int _window;
        readonly float _tau;
        readonly float _floor;
        float _peak;

        public ScopeTrace(int window, float tau, float floor)
        {
            _window = Mathf.Max(Points, window);
            _tau = Mathf.Max(0.01f, tau);
            _floor = Mathf.Max(1e-4f, floor);
            _peak = _floor;
        }

        /// <summary>The trace (−1..1), written by <see cref="Process"/>.</summary>
        public float[] Trace { get; } = new float[Points];

        /// <summary>The samples a block should hold: the window plus as much again to find a crossing in.</summary>
        public int BlockLength => 2 * _window;

        public float Peak => _peak;

        public void Process(float[] samples, int count, float dt)
        {
            count = Mathf.Min(count, samples.Length);
            int window = Mathf.Min(_window, count);
            int start = 0;
            for (int i = 1; i <= count - window; i++)
            {
                if (samples[i - 1] < 0f && samples[i] >= 0f)
                {
                    start = i;
                    break;
                }
            }

            float blockPeak = 0f;
            for (int i = start; i < start + window; i++) blockPeak = Mathf.Max(blockPeak, Mathf.Abs(samples[i]));
            _peak = Mathf.Max(Mathf.Max(blockPeak, _floor), _peak * Mathf.Exp(-Mathf.Max(0f, dt) / _tau));
            float gain = 1f / _peak;

            for (int p = 0; p < Points; p++)
            {
                int from = start + p * window / Points;
                int to = Mathf.Max(from + 1, start + (p + 1) * window / Points);
                float sum = 0f;
                for (int i = from; i < to; i++) sum += samples[i];
                Trace[p] = Mathf.Clamp(sum / (to - from) * gain, -1f, 1f);
            }
        }

        public void Clear()
        {
            _peak = _floor;
            for (int p = 0; p < Points; p++) Trace[p] = 0f;
        }
    }
}
