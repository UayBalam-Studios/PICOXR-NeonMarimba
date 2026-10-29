using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// The slow periodic motions of a world's set pieces (XR-06) in plain C#: a sine swing (−1..1) and a rise and fall
    /// (0..1, a raised cosine), and their peak speeds, so tests can hold every sweep under 2°/s and every slide to its reach.
    /// </summary>
    public static class MotionCurves
    {
        public enum Wave
        {
            /// <summary>sin 2π(f t + phase): −1..1.</summary>
            Sine = 0,
            /// <summary>(1 − cos 2π(f t + phase)) / 2: rises 0..1 and falls back.</summary>
            Rise = 1,
        }

        public static float Value(Wave wave, float time, float hz, float phase)
        {
            float angle = 2f * Mathf.PI * (hz * time + phase);
            return wave == Wave.Rise ? 0.5f - 0.5f * Mathf.Cos(angle) : Mathf.Sin(angle);
        }

        /// <summary>The fastest the motion moves, in amplitude units per second: 2π A f for a sine, π A f for a rise.</summary>
        public static float PeakSpeed(Wave wave, float amplitude, float hz) =>
            (wave == Wave.Rise ? 1f : 2f) * Mathf.PI * Mathf.Abs(amplitude) * hz;

        /// <summary>The furthest it reaches from rest: A for both.</summary>
        public static float Reach(float amplitude) => Mathf.Abs(amplitude);
    }
}
