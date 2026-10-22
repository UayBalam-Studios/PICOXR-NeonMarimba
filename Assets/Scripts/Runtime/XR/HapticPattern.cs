using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// A haptic pattern (XR-11): amplitude = lerp(AmplitudeMin, AmplitudeMax, v), duration = Duration +
    /// DurationPerVelocity × v, played Repeats times with Gap seconds between impulses. Fixed patterns ignore v.
    /// </summary>
    [Serializable]
    public struct HapticPattern
    {
        [Range(0f, 1f)] public float AmplitudeMin;
        [Range(0f, 1f)] public float AmplitudeMax;
        public float Duration;
        public float DurationPerVelocity;
        [Min(1)] public int Repeats;
        public float Gap;

        public HapticPattern(float amplitudeMin, float amplitudeMax, float duration, float durationPerVelocity, int repeats = 1, float gap = 0f)
        {
            AmplitudeMin = amplitudeMin;
            AmplitudeMax = amplitudeMax;
            Duration = duration;
            DurationPerVelocity = durationPerVelocity;
            Repeats = repeats;
            Gap = gap;
        }

        public static HapticPattern Fixed(float amplitude, float duration, int repeats = 1, float gap = 0f) =>
            new HapticPattern(amplitude, amplitude, duration, 0f, repeats, gap);

        public float Amplitude(float velocity01) => Mathf.Lerp(AmplitudeMin, AmplitudeMax, Mathf.Clamp01(velocity01));

        public float DurationFor(float velocity01) => Duration + DurationPerVelocity * Mathf.Clamp01(velocity01);
    }
}
