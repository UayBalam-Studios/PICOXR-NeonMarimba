using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class FlashLimiterTests
    {
        ReactiveConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<ReactiveConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <summary>
        /// GM-15 proof: v = 1 strikes on one note at <paramref name="rateHz"/> for 3 s; every channel of
        /// RegisterSafe × SafeMaxBoost must swing by at most 0.10 over the last second.
        /// </summary>
        void AssertTrainIsSafe(float rateHz, int midi)
        {
            foreach (ReactivityLevel level in new[] { ReactivityLevel.Calm, ReactivityLevel.Standard, ReactivityLevel.Vivid })
            {
                var state = new ReactiveState(_config, 0.6f);
                var limiter = new FlashLimiter(_config);
                state.SetLevel(level);
                limiter.SetLevel(level);

                var min = new Vector4(float.MaxValue, float.MaxValue, float.MaxValue, float.MaxValue);
                var max = new Vector4(float.MinValue, float.MinValue, float.MinValue, float.MinValue);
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
                    limiter.Tick(ReactiveTestUtil.Dt, state.Raw);
                    if (t < 2f) continue;

                    Vector4 boosted = limiter.RegisterSafe * limiter.SafeMaxBoost;
                    min = Vector4.Min(min, boosted);
                    max = Vector4.Max(max, boosted);
                }

                Vector4 swing = max - min;
                for (int c = 0; c < 4; c++)
                {
                    Assert.LessOrEqual(swing[c], 0.10f, $"{level} at {rateHz} Hz, channel {c}: peak-to-trough {swing[c]:F4}");
                }
            }
        }

        [Test]
        public void Train5Hz_PeakToTrough_Le0_10_AllLevels()
        {
            AssertTrainIsSafe(5f, 60);
            AssertTrainIsSafe(5f, 40);
            AssertTrainIsSafe(5f, 84);
        }

        [Test]
        public void Train10Hz_PeakToTrough_Le0_10_AllLevels()
        {
            AssertTrainIsSafe(10f, 60);
            AssertTrainIsSafe(10f, 40);
            AssertTrainIsSafe(10f, 84);
        }

        [Test]
        public void SingleStrike_OneLocalMax()
        {
            var state = new ReactiveState(_config, 0.6f);
            var limiter = new FlashLimiter(_config);
            state.Strike(60, 1f, false);

            var values = new List<float>();
            for (int frame = 0; frame < 450; frame++)
            {
                state.Tick(ReactiveTestUtil.Dt);
                limiter.Tick(ReactiveTestUtil.Dt, state.Raw);
                values.Add(limiter.RegisterSafe.w);
            }

            int maxima = 0;
            for (int i = 1; i < values.Count - 1; i++)
            {
                if (values[i] > values[i - 1] + 1e-7f && values[i] >= values[i + 1] - 1e-7f && values[i] > values[i + 1] + 1e-9f) maxima++;
            }

            Assert.AreEqual(1, maxima);
        }

        [Test]
        public void RiseRate_Limited()
        {
            var limiter = new FlashLimiter(_config);
            var raw = new float[ReactiveState.LaneCount];
            for (int i = 0; i < raw.Length; i++) raw[i] = _config.LaneMax;

            float previous = 0f;
            for (int frame = 0; frame < 180; frame++)
            {
                limiter.Tick(ReactiveTestUtil.Dt, raw);
                float w = limiter.RegisterSafe.w;
                Assert.LessOrEqual(w - previous, _config.SafeMaxRisePerSecond * ReactiveTestUtil.Dt + 1e-6f);
                previous = w;
            }

            Assert.Greater(previous, 0.9f, "it still gets there");
        }
    }

    public class RippleBufferTests
    {
        [Test]
        public void NinthOverwritesOldest()
        {
            var ripples = new RippleBuffer(0.6f);
            for (int i = 1; i <= 9; i++) ripples.Push(new Vector3(i, 0f, 0f), Color.white, 1f, i, false);

            Assert.AreEqual(9f, ripples.Origins[0].w, "the ninth replaced the first slot");
            Assert.AreEqual(9f, ripples.Origins[0].x);
            for (int slot = 1; slot < RippleBuffer.Capacity; slot++) Assert.AreEqual(slot + 1f, ripples.Origins[slot].w);
        }

        [Test]
        public void OriginProjectedToFloor()
        {
            var ripples = new RippleBuffer(0.6f);
            ripples.Push(new Vector3(1f, 1.2f, 3f), Color.red, 0.8f, 5f, false);

            Assert.AreEqual(new Vector4(1f, 0f, 3f, 5f), ripples.Origins[0]);
            Assert.AreEqual(new Vector4(1f, 0f, 0f, 0.8f), ripples.Colors[0]);
        }

        [Test]
        public void LoopStrength_Scaled()
        {
            var ripples = new RippleBuffer(0.6f);
            ripples.Push(Vector3.zero, Color.white, 1f, 0f, true);

            Assert.AreEqual(0.6f, ripples.Colors[0].w, 1e-6f);
        }
    }

    public class DensityMeterTests
    {
        ReactiveConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<ReactiveConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void EightPerSecond_Intensity1()
        {
            var density = new DensityMeter(_config);
            float nextStrike = 0f;
            for (int frame = 0; frame < 900; frame++)
            {
                float t = frame * ReactiveTestUtil.Dt;
                if (t >= nextStrike - 1e-4f)
                {
                    density.AddStrike(t);
                    nextStrike += 0.125f;
                }

                density.Tick(t, ReactiveTestUtil.Dt);
            }

            Assert.AreEqual(8f, density.Rate, 0.5f);
            Assert.Greater(density.Intensity, 0.97f);
        }

        [Test]
        public void WindowDropsOldStrikes()
        {
            var density = new DensityMeter(_config);
            for (int i = 0; i < 16; i++) density.AddStrike(i / 16f);

            density.Tick(1f, ReactiveTestUtil.Dt);
            Assert.AreEqual(8f, density.Rate, 1e-4f);

            density.Tick(3.5f, ReactiveTestUtil.Dt);
            Assert.AreEqual(0f, density.Rate);
        }
    }

    public class SurgeMeterTests
    {
        ReactiveConfig _config;
        SurgeMeter _surge;
        readonly List<float> _starts = new List<float>();
        float _now;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ReactiveConfig>();
            _surge = new SurgeMeter(_config);
            _starts.Clear();
            _now = 0f;
            _surge.SurgeStarted += () => _starts.Add(_now);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <summary>Plays live strikes of velocity <paramref name="v"/> at <paramref name="rateHz"/> for <paramref name="seconds"/>.</summary>
        void Play(float rateHz, float v, float seconds, bool fromLoop = false)
        {
            float end = _now + seconds;
            float nextStrike = _now;
            while (_now < end - 1e-4f)
            {
                if (rateHz > 0f && _now >= nextStrike - 1e-4f)
                {
                    _surge.AddStrike(v, fromLoop);
                    nextStrike += 1f / rateHz;
                }

                _surge.Tick(ReactiveTestUtil.Dt);
                _now += ReactiveTestUtil.Dt;
            }
        }

        [Test]
        public void Sustained8PerSecV0_7_TriggersWithin8s()
        {
            Play(8f, 0.7f, 8f);

            Assert.AreEqual(1, _starts.Count);
            Assert.LessOrEqual(_starts[0], 8f);
        }

        [Test]
        public void Casual2PerSecV0_5_NeverTriggers()
        {
            Play(2f, 0.5f, 120f);

            Assert.AreEqual(0, _starts.Count);
        }

        [Test]
        public void Cooldown30s_Blocks()
        {
            _surge.Force();
            _starts.Clear();
            Play(8f, 0.7f, 50f);

            Assert.AreEqual(1, _starts.Count, "exactly one surge after the cooldown");
            Assert.GreaterOrEqual(_starts[0], 1.5f + 5f + 1.5f + 30f, "not before attack + hold + release + cooldown");
            Assert.LessOrEqual(_starts[0], 38f + 8f);
        }

        [Test]
        public void Envelope_1_5_5_1_5()
        {
            _surge.Force();
            Play(0f, 0f, 0.75f);
            Assert.AreEqual(0.5f, _surge.Envelope, 0.02f, "half way up the attack");
            Play(0f, 0f, 0.80f);
            Assert.AreEqual(1f, _surge.Envelope, 1e-4f, "holding");
            Play(0f, 0f, 4.85f);
            Assert.AreEqual(1f, _surge.Envelope, 1e-4f, "still holding at 6.4 s");
            Play(0f, 0f, 0.85f);
            Assert.AreEqual(0.5f, _surge.Envelope, 0.02f, "half way down the release");
            Play(0f, 0f, 0.85f);
            Assert.AreEqual(0f, _surge.Envelope);
            Assert.AreEqual(SurgePhase.Cooldown, _surge.Phase);
        }

        [Test]
        public void LoopStrikes_DoNotFeed()
        {
            Play(10f, 1f, 10f, fromLoop: true);

            Assert.AreEqual(0f, _surge.Meter);
            Assert.AreEqual(0, _starts.Count);
        }

        [Test]
        public void Force_Triggers()
        {
            _surge.Force();

            Assert.AreEqual(1, _starts.Count);
            Assert.AreEqual(SurgePhase.Attack, _surge.Phase);
            Play(0f, 0f, 0.5f);
            Assert.Greater(_surge.Envelope, 0f);
        }
    }

    public class IdleTrackerTests
    {
        ReactiveConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<ReactiveConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void After8s_RisesOver3s()
        {
            var idle = new IdleTracker(_config);
            ReactiveTestUtil.Run(idle.Tick, 8f);
            Assert.AreEqual(0f, idle.Idle, 0.02f);
            ReactiveTestUtil.Run(idle.Tick, 1.5f);
            Assert.AreEqual(0.5f, idle.Idle, 0.02f);
            ReactiveTestUtil.Run(idle.Tick, 1.5f);
            Assert.AreEqual(1f, idle.Idle, 0.02f);
        }

        [Test]
        public void Strike_FallsOver0_3s()
        {
            var idle = new IdleTracker(_config);
            ReactiveTestUtil.Run(idle.Tick, 12f);
            Assert.AreEqual(1f, idle.Idle);

            idle.OnStrike();
            ReactiveTestUtil.Run(idle.Tick, 0.15f);
            Assert.AreEqual(0.5f, idle.Idle, 0.04f);
            ReactiveTestUtil.Run(idle.Tick, 0.15f);
            Assert.AreEqual(0f, idle.Idle, 0.04f);
        }
    }

    public class PaletteBlenderTests
    {
        static ScenarioPalette Palette(float keyInfluence) => new ScenarioPalette
        {
            MinorSkyTop = new Color(0.1f, 0.0f, 0.3f),
            MinorSkyHorizon = new Color(0.2f, 0.1f, 0.6f),
            MinorGround = new Color(0.05f, 0.02f, 0.1f),
            MinorLine = new Color(0.5f, 0.2f, 1.0f),
            MajorSkyTop = new Color(0.2f, 0.1f, 0.2f),
            MajorSkyHorizon = new Color(1.0f, 0.4f, 0.5f),
            MajorGround = new Color(0.1f, 0.0f, 0.1f),
            MajorLine = new Color(1.0f, 0.2f, 0.6f),
            KeyInfluence = keyInfluence,
        };

        static void AssertColor(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-4f, what + ".r");
            Assert.AreEqual(expected.g, actual.g, 1e-4f, what + ".g");
            Assert.AreEqual(expected.b, actual.b, 1e-4f, what + ".b");
        }

        [Test]
        public void Mood0_MinorColors_KeyInfluence0()
        {
            var blender = new PaletteBlender();
            ScenarioPalette palette = Palette(0f);
            blender.SetPalette(palette);
            blender.Update(0f, Color.green);

            AssertColor(palette.MinorSkyTop, blender.SkyTop, "SkyTop");
            AssertColor(palette.MinorSkyHorizon, blender.SkyHorizon, "SkyHorizon");
            AssertColor(palette.MinorGround, blender.Ground, "Ground");
            AssertColor(palette.MinorLine, blender.Line, "Line");
        }

        [Test]
        public void LineGetsFullKeyInfluence()
        {
            var blender = new PaletteBlender();
            ScenarioPalette palette = Palette(1f);
            blender.SetPalette(palette);
            Color key = Color.green;
            blender.Update(0f, key);

            Color line = key * (PaletteBlender.Luminance(palette.MinorLine) / PaletteBlender.Luminance(key));
            AssertColor(line, blender.Line, "Line is the key color at the base's luminance");

            Color top = Color.Lerp(palette.MinorSkyTop, key * (PaletteBlender.Luminance(palette.MinorSkyTop) / PaletteBlender.Luminance(key)), 0.3f);
            AssertColor(top, blender.SkyTop, "SkyTop leans 0.3 toward it");
        }
    }
}
