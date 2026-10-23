using System;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Tests
{
    public class ChannelStateTests
    {
        ReactiveConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<ReactiveConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        ChannelState Create() => new ChannelState(_config, 0.6f, 440f);

        /// <summary>Ticks exactly <paramref name="seconds"/> in frames of at most ReactiveTestUtil.Dt.</summary>
        static void Tick(ChannelState state, float seconds)
        {
            int frames = Mathf.CeilToInt(seconds / ReactiveTestUtil.Dt - 1e-4f);
            for (int i = 0; i < frames; i++) state.Tick(seconds / frames);
        }

        [Test]
        public void C4_FundamentalInLowMid_PartialsInPresenceAndBrilliance()
        {
            ChannelState state = Create();
            state.Strike(60, 1f, false); // 261.6 Hz; ×4 = 1046.5 Hz; ×10 = 2616 Hz
            float[] c = state.Channels;

            Assert.AreEqual(0f, c[ChannelState.BandLow]);
            Assert.AreEqual(1.0f, c[ChannelState.BandLowMid], 1e-5f);
            Assert.AreEqual(0f, c[ChannelState.BandMid]);
            Assert.AreEqual(0.7f, c[ChannelState.BandPresence], 1e-5f);
            Assert.AreEqual(0.5f, c[ChannelState.BandBrilliance], 1e-5f);
            Assert.AreEqual(1f, c[ChannelState.Onset], 1e-5f);
            Assert.AreEqual(1f, c[ChannelState.PitchClassStart], 1e-5f, "pitch class C");
            Assert.AreEqual(0f, c[ChannelState.PitchClassStart + 1]);

            // A5 (880 Hz): the fundamental in presence, ×4 = 3520 Hz in brilliance, ×10 = 8800 Hz in the click band.
            state.Clear();
            state.Strike(81, 1f, false);
            Assert.AreEqual(1.0f, c[ChannelState.BandPresence], 1e-5f);
            Assert.AreEqual(0.7f, c[ChannelState.BandBrilliance], 1e-5f);
            Assert.AreEqual(0.8f, c[ChannelState.BandClick], 1e-5f, "click 0.8 v beats the ×10 partial's 0.5");

            Assert.AreEqual(0, state.Band(50f), "below the low band counts as low");
            Assert.AreEqual(-1, state.Band(16000f), "above the click band is dropped");
        }

        [Test]
        public void Click_EveryStrike()
        {
            ChannelState state = Create();
            foreach (int midi in new[] { 48, 60, 72, 84 })
            {
                state.Clear();
                state.Strike(midi, 0.5f, false);
                Assert.AreEqual(0.4f, state.Channels[ChannelState.BandClick], 1e-5f, $"midi {midi}");
            }
        }

        [Test]
        public void Decays_PerBand()
        {
            ChannelState state = Create();
            state.Strike(48, 1f, false); // C3 130.8 Hz: low; ×4 523 Hz mid; ×10 1308 Hz presence
            float[] c = state.Channels;
            Tick(state, 0.08f);
            Assert.AreEqual(0.8f * Mathf.Exp(-1f), c[ChannelState.BandClick], 2e-3f, "click τ 0.08");
            Assert.AreEqual(Mathf.Exp(-0.08f / 0.7f), c[ChannelState.BandLow], 2e-3f, "low τ 0.70");
            Assert.AreEqual(0.7f * Mathf.Exp(-0.08f / 0.4f), c[ChannelState.BandMid], 2e-3f, "mid τ 0.40");
            Assert.AreEqual(Mathf.Exp(-0.08f / 0.12f), c[ChannelState.Onset], 2e-3f, "onset τ 0.12");
            Assert.AreEqual(Mathf.Exp(-0.08f / 0.55f), c[ChannelState.PitchClassStart], 2e-3f, "pitch class τ 0.55");
            Assert.Greater(c[ChannelState.Rms], 0.4f, "rms rises toward 0.8 × the loudest band with τ 1/12 s");

            Tick(state, 2f);
            float settled = c[ChannelState.Rms];
            Assert.Less(settled, 0.8f * c[ChannelState.BandLow] + 0.1f, "rms falls with the bands");
        }

        [Test]
        public void LoopStrike_Scaled0_6()
        {
            ChannelState live = Create();
            ChannelState loop = Create();
            live.Strike(60, 1f, false);
            loop.Strike(60, 1f, true);
            for (int c = 0; c < ChannelState.PitchClassStart + 12; c++)
            {
                Assert.AreEqual(live.Channels[c] * 0.6f, loop.Channels[c], 1e-5f, $"channel {c}");
            }
        }

        [Test]
        public void ReactivityLevel_ScalesAndClamps()
        {
            ChannelState state = Create();
            state.SetLevel(ReactivityLevel.Calm);
            state.Strike(60, 1f, false);
            Assert.AreEqual(0.6f, state.Channels[ChannelState.BandLowMid], 1e-5f, "Calm LaneGainScale 0.6");

            state.SetLevel(ReactivityLevel.Vivid);
            state.Strike(60, 1f, false);
            Assert.AreEqual(1f, state.Channels[ChannelState.BandLowMid], 1e-5f, "Vivid 1.3, clamped to 1");
        }

        [Test]
        public void Meters_CopiedToChannels20To23()
        {
            ChannelState state = Create();
            state.SetMeters(0.25f, 0.5f, 0.75f, 1f);
            Tick(state, 0.1f);
            Assert.AreEqual(0.25f, state.Channels[ChannelState.Surge]);
            Assert.AreEqual(0.5f, state.Channels[ChannelState.Idle]);
            Assert.AreEqual(0.75f, state.Channels[ChannelState.Mood]);
            Assert.AreEqual(1f, state.Channels[ChannelState.Intensity]);
        }

        [Test]
        public void NoAllocations()
        {
            ChannelState state = Create();
            var limiter = new FlashLimiter(_config);
            state.Strike(60, 1f, false);
            state.Tick(ReactiveTestUtil.Dt);
            limiter.TickChannels(ReactiveTestUtil.Dt, state.Channels);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                state.Strike(48 + i % 37, 0.8f, (i & 1) == 0);
                state.Tick(ReactiveTestUtil.Dt);
                state.SetMeters(0.1f, 0.2f, 0.3f, 0.4f);
                limiter.TickChannels(ReactiveTestUtil.Dt, state.Channels);
            }

            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }

    public class ScaleMaskTests
    {
        [Test]
        public void PitchClassMask_RotatesWithRoot_AllWhenOff()
        {
            Assert.AreEqual(0xFFF, Instrument.ScaleMath.PitchClassMask(false, 3, Instrument.ScaleType.Blues));
            Assert.AreEqual(0b1010_1011_0101, Instrument.ScaleMath.PitchClassMask(true, 0, Instrument.ScaleType.Major), "C major");
            // G major pentatonic: G A B D E → pitch classes 7 9 11 2 4.
            int expected = (1 << 7) | (1 << 9) | (1 << 11) | (1 << 2) | (1 << 4);
            Assert.AreEqual(expected, Instrument.ScaleMath.PitchClassMask(true, 7, Instrument.ScaleType.MajorPentatonic));
        }
    }

    public class FlashSafetyTests
    {
        ReactiveConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<ReactiveConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <summary>
        /// GM-15 proof for the channels: v = 1 strikes on one note at 5 Hz and 10 Hz for 3 s, at every reactivity
        /// level; each safe band, rms and onset × SafeMaxBoost swings by at most 0.10 over the last second.
        /// </summary>
        [Test]
        public void Bands_5Hz10Hz_PeakToTrough()
        {
            foreach (float rateHz in new[] { 5f, 10f })
            foreach (int midi in new[] { 40, 60, 84 })
            foreach (ReactivityLevel level in new[] { ReactivityLevel.Calm, ReactivityLevel.Standard, ReactivityLevel.Vivid })
            {
                var state = new ChannelState(_config, 0.6f, 440f);
                var limiter = new FlashLimiter(_config);
                state.SetLevel(level);
                limiter.SetLevel(level);

                var min = new float[ChannelState.SafeCount];
                var max = new float[ChannelState.SafeCount];
                for (int c = 0; c < ChannelState.SafeCount; c++)
                {
                    min[c] = float.MaxValue;
                    max[c] = float.MinValue;
                }

                float nextStrike = 0f;
                const int frames = 270; // 3 s at 90 Hz
                for (int frame = 0; frame < frames; frame++)
                {
                    float t = frame * ReactiveTestUtil.Dt;
                    if (t >= nextStrike - 1e-4f)
                    {
                        state.Strike(midi, 1f, false);
                        nextStrike += 1f / rateHz;
                    }

                    state.Tick(ReactiveTestUtil.Dt);
                    limiter.TickChannels(ReactiveTestUtil.Dt, state.Channels);
                    if (t < 2f) continue;

                    for (int c = 0; c < ChannelState.SafeCount; c++)
                    {
                        float boosted = limiter.ChannelsSafe[c] * limiter.SafeMaxBoost;
                        min[c] = Mathf.Min(min[c], boosted);
                        max[c] = Mathf.Max(max[c], boosted);
                    }
                }

                for (int c = 0; c < ChannelState.SafeCount; c++)
                {
                    float swing = max[c] - min[c];
                    Assert.LessOrEqual(swing, 0.10f, $"{level}, {rateHz} Hz, midi {midi}, channel {c}: peak-to-trough {swing:F4}");
                }
            }
        }
    }
}
