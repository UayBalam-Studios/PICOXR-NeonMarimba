using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// GM-15's audit (Phase 12, v1.1's FlashSafetyAuditTests) beyond the single-note trains, at every reactivity level, on
    /// every flash-limited output (RegisterSafe and the safe channels, × SafeMaxBoost), over 10 s after 2 s to settle:
    /// - a 10 Hz roll on one note swings by at most 0.10 in every 1 s window (stepping by 0.5 s), as the trains do;
    /// - a seeded stream of random strikes at 12/s (random notes and velocities, ±25 % timing) makes at most 3 flashes
    ///   in any second, a flash being a pair of opposite changes of at least 0.10 (WCAG 2.3.1's general-flash count). The
    ///   music's own rise and fall over a second is not a flash, so random playing is held to the flash count, not the
    ///   window swing.
    /// And KeyColor and Mood change by at most 0.5 in any 0.33 s.
    /// </summary>
    public class FlashSafetyAuditTests
    {
        const float Dt = 1f / 90f;
        const float Seconds = 10f;
        const float Settle = 2f;
        const int WindowFrames = 90;
        const int StepFrames = 45;
        const int ColourFrames = 30; // 0.33 s
        const float Change = 0.10f;
        const int MaxFlashesPerSecond = 3;

        static readonly ReactivityLevel[] Levels = { ReactivityLevel.Calm, ReactivityLevel.Standard, ReactivityLevel.Vivid };

        ReactiveConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<ReactiveConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <summary>The strike times and notes of a stream: random (seeded) at 12/s, or a 10 Hz roll on one note.</summary>
        static (float[] times, int[] midi, float[] velocity) Stream(bool random)
        {
            var rng = new System.Random(1207);
            var times = new System.Collections.Generic.List<float>();
            var midi = new System.Collections.Generic.List<int>();
            var velocity = new System.Collections.Generic.List<float>();
            float t = 0f;
            while (t < Seconds)
            {
                times.Add(t);
                if (random)
                {
                    midi.Add(41 + rng.Next(0, 52)); // the Standard range
                    velocity.Add(0.3f + 0.7f * (float)rng.NextDouble());
                    t += 1f / 12f * (0.75f + 0.5f * (float)rng.NextDouble());
                }
                else
                {
                    midi.Add(60);
                    velocity.Add(1f);
                    t += 0.1f;
                }
            }

            return (times.ToArray(), midi.ToArray(), velocity.ToArray());
        }

        /// <summary>RegisterSafe × boost (4 outputs) or the safe channels × boost, every frame for 10 s.</summary>
        float[,] Series(bool random, ReactivityLevel level, bool channels)
        {
            (float[] times, int[] midi, float[] velocity) = Stream(random);
            int frames = Mathf.RoundToInt(Seconds / Dt);
            var limiter = new FlashLimiter(_config);
            limiter.SetLevel(level);
            var state = new ReactiveState(_config, 0.6f);
            var channelState = new ChannelState(_config, 0.6f, 440f);
            state.SetLevel(level);
            channelState.SetLevel(level);
            var series = new float[frames, channels ? ChannelState.SafeCount : 4];
            int next = 0;
            for (int frame = 0; frame < frames; frame++)
            {
                float t = frame * Dt;
                while (next < times.Length && times[next] <= t + 1e-4f)
                {
                    if (channels) channelState.Strike(midi[next], velocity[next], false);
                    else state.Strike(midi[next], velocity[next], false);
                    next++;
                }

                if (channels)
                {
                    channelState.Tick(Dt);
                    limiter.TickChannels(Dt, channelState.Channels);
                    for (int c = 0; c < ChannelState.SafeCount; c++) series[frame, c] = limiter.ChannelsSafe[c] * limiter.SafeMaxBoost;
                }
                else
                {
                    state.Tick(Dt);
                    limiter.Tick(Dt, state.Raw);
                    Vector4 boosted = limiter.RegisterSafe * limiter.SafeMaxBoost;
                    for (int c = 0; c < 4; c++) series[frame, c] = boosted[c];
                }
            }

            return series;
        }

        /// <summary>Peak-to-trough of each output in every 1 s window after Settle.</summary>
        static void AssertWindowSwing(float[,] series, string what)
        {
            int frames = series.GetLength(0);
            for (int start = Mathf.RoundToInt(Settle / Dt); start + WindowFrames <= frames; start += StepFrames)
            {
                for (int c = 0; c < series.GetLength(1); c++)
                {
                    float min = float.MaxValue, max = float.MinValue;
                    for (int f = start; f < start + WindowFrames; f++)
                    {
                        min = Mathf.Min(min, series[f, c]);
                        max = Mathf.Max(max, series[f, c]);
                    }

                    Assert.LessOrEqual(max - min, Change, $"{what}, output {c}, window from {start * Dt:F1} s: peak-to-trough {max - min:F4}");
                }
            }
        }

        /// <summary>
        /// The frames at which an output reverses after a change of at least <see cref="Change"/> (a hysteresis turning-point
        /// detector): two reversals are one flash.
        /// </summary>
        static System.Collections.Generic.List<int> Reversals(float[,] series, int c)
        {
            var reversals = new System.Collections.Generic.List<int>();
            int start = Mathf.RoundToInt(Settle / Dt);
            float hi = series[start, c], lo = hi;
            int direction = 0;
            for (int f = start; f < series.GetLength(0); f++)
            {
                float v = series[f, c];
                if (direction >= 0)
                {
                    hi = Mathf.Max(hi, v);
                    if (hi - v >= Change)
                    {
                        if (direction > 0) reversals.Add(f);
                        direction = -1;
                        lo = v;
                        continue;
                    }
                }

                if (direction <= 0)
                {
                    lo = Mathf.Min(lo, v);
                    if (v - lo >= Change)
                    {
                        if (direction < 0) reversals.Add(f);
                        direction = 1;
                        hi = v;
                    }
                }
            }

            return reversals;
        }

        static void AssertFlashCount(float[,] series, string what)
        {
            for (int c = 0; c < series.GetLength(1); c++)
            {
                System.Collections.Generic.List<int> reversals = Reversals(series, c);
                for (int i = 0; i < reversals.Count; i++)
                {
                    int inSecond = 1;
                    while (i + inSecond < reversals.Count && reversals[i + inSecond] - reversals[i] < WindowFrames) inSecond++;
                    Assert.LessOrEqual(inSecond, 2 * MaxFlashesPerSecond, $"{what}, output {c}: {inSecond / 2f:F1} flashes in the second from {reversals[i] * Dt:F2} s");
                }
            }
        }

        [Test]
        public void RegisterSafe_10HzRoll_EveryWindowWithin0_10()
        {
            foreach (ReactivityLevel level in Levels) AssertWindowSwing(Series(false, level, false), $"{level} 10 Hz roll, RegisterSafe");
        }

        [Test]
        public void SafeChannels_10HzRoll_EveryWindowWithin0_10()
        {
            foreach (ReactivityLevel level in Levels) AssertWindowSwing(Series(false, level, true), $"{level} 10 Hz roll, safe channels");
        }

        [Test]
        public void RegisterSafe_Random12PerSecond_AtMost3FlashesPerSecond()
        {
            foreach (ReactivityLevel level in Levels) AssertFlashCount(Series(true, level, false), $"{level} random 12/s, RegisterSafe");
        }

        [Test]
        public void SafeChannels_Random12PerSecond_AtMost3FlashesPerSecond()
        {
            foreach (ReactivityLevel level in Levels) AssertFlashCount(Series(true, level, true), $"{level} random 12/s, safe channels");
        }

        [Test]
        public void KeyColorAndMood_ChangeAtMost0_5Per0_33s()
        {
            (float[] times, int[] midi, float[] velocity) = Stream(true);
            foreach (ReactivityLevel level in Levels)
            {
                var state = new ReactiveState(_config, 0.6f);
                state.SetLevel(level);
                int frames = Mathf.RoundToInt(Seconds / Dt);
                var colours = new Color[frames];
                var moods = new float[frames];
                int next = 0;
                for (int frame = 0; frame < frames; frame++)
                {
                    float t = frame * Dt;
                    while (next < times.Length && times[next] <= t + 1e-4f)
                    {
                        state.Strike(midi[next], velocity[next], false);
                        next++;
                    }

                    state.Tick(Dt);
                    colours[frame] = state.KeyColor;
                    moods[frame] = state.Mood;
                }

                for (int frame = ColourFrames; frame < frames; frame++)
                {
                    Color a = colours[frame - ColourFrames], b = colours[frame];
                    float step = Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Max(Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b)));
                    Assert.LessOrEqual(step, 0.5f, $"{level}: KeyColor at {frame * Dt:F2} s");
                    Assert.LessOrEqual(Mathf.Abs(moods[frame] - moods[frame - ColourFrames]), 0.5f, $"{level}: Mood at {frame * Dt:F2} s");
                }
            }
        }
    }
}
