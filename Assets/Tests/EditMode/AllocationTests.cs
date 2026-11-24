using NUnit.Framework;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.UI;
using UnityEngine;
using UnityEngine.TestTools.Constraints; // AllocatingGCMemory()
using Is = UnityEngine.TestTools.Constraints.Is;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// PERF-05 (Phase 12's allocation audit): every per-frame and per-strike path not already covered elsewhere (the
    /// strike detector, channels, ripples, the looper engine, the note tint and the drones have their own) allocates
    /// nothing over 1,000 calls after a warm-up.
    /// </summary>
    public class AllocationTests
    {
        const int Calls = 1000;
        const float Dt = 1f / 90f;

        ReactiveConfig _reactive;
        StrikeConfig _strike;
        InstrumentConfig _instrument;

        [SetUp]
        public void SetUp()
        {
            _reactive = ScriptableObject.CreateInstance<ReactiveConfig>();
            _strike = ScriptableObject.CreateInstance<StrikeConfig>();
            _instrument = ScriptableObject.CreateInstance<InstrumentConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_reactive);
            Object.DestroyImmediate(_strike);
            Object.DestroyImmediate(_instrument);
        }

        static void AssertNoAlloc(System.Action call, string what)
        {
            for (int i = 0; i < 10; i++) call(); // warm-up: lazy statics, JIT
            Assert.That(() =>
            {
                for (int i = 0; i < Calls; i++) call();
            }, Is.Not.AllocatingGCMemory(), what);
        }

        [Test]
        public void DeadStrokeDetector_Step()
        {
            var detector = new DeadStrokeDetector(_strike);
            InstrumentLayout layout = InstrumentLayout.Build(_instrument, RangePreset.Standard);
            detector.SetLayout(layout);
            BarSpec bar = layout[layout.IndexOfMidi(60)];
            int frame = 0;
            AssertNoAlloc(() =>
            {
                float y = 0.012f + 0.004f * Mathf.Sin(frame++ * 0.3f); // resting on and lifting off the bar
                detector.Step(0, new Vector3(bar.X, y, bar.CenterLocal.z), Dt, out _);
            }, "DeadStrokeDetector.Step");
        }

        [Test]
        public void VoiceAllocator_AllocateScheduleFade()
        {
            var allocator = new VoiceAllocator(64, 2, 48);
            int note = 0;
            float time = 0f;
            AssertNoAlloc(() =>
            {
                int midi = 48 + note++ % 40;
                time += 0.05f;
                int voice = allocator.Allocate(midi, 0.8f, time);
                int scheduled = allocator.AllocateScheduled(midi + 1, 0.6f, time + 0.06f);
                allocator.MarkStarted(scheduled);
                allocator.EstimatedLevel(voice, time);
                if (note % 7 == 0) allocator.BeginFade(midi);
                if (note % 13 == 0) allocator.BeginFadeAll();
                if (note % 5 == 0) allocator.Release(voice);
            }, "VoiceAllocator");
        }

        [Test]
        public void MixLimiter_Process()
        {
            var limiter = new MixLimiter(-1f, 0.1f, 48000);
            var block = new float[512]; // one 256-frame stereo DSP buffer
            int frame = 0;
            AssertNoAlloc(() =>
            {
                for (int i = 0; i < block.Length; i++) block[i] = 1.5f * Mathf.Sin((frame + i / 2) * 0.05f);
                frame += 256;
                limiter.Process(block, 2);
            }, "MixLimiter.Process");
        }

        [Test]
        public void ReactiveState_StrikeAndTick_WithFlashLimiterAndMeters()
        {
            var state = new ReactiveState(_reactive, 0.6f);
            var limiter = new FlashLimiter(_reactive);
            var density = new DensityMeter(_reactive);
            var surge = new SurgeMeter(_reactive);
            int frame = 0;
            AssertNoAlloc(() =>
            {
                float time = frame * Dt;
                if (frame++ % 9 == 0)
                {
                    int midi = 40 + frame * 7 % 48;
                    state.Strike(midi, 0.8f, frame % 4 == 0);
                    density.AddStrike(time);
                    surge.AddStrike(0.8f, frame % 4 == 0);
                }

                state.Tick(Dt);
                limiter.Tick(Dt, state.Raw);
                density.Tick(time, Dt);
                surge.Tick(Dt);
            }, "ReactiveState, FlashLimiter, DensityMeter, SurgeMeter");
        }

        [Test]
        public void HarmonyAnalyzer_AddTickEvaluate()
        {
            var harmony = new HarmonyAnalyzer(_reactive);
            int frame = 0;
            AssertNoAlloc(() =>
            {
                if (frame++ % 6 == 0) harmony.AddNote(frame % 12, 0.7f);
                harmony.Tick(Dt);
                harmony.Evaluate();
            }, "HarmonyAnalyzer");
        }

        [Test]
        public void PaletteBlender_Update()
        {
            var blender = new PaletteBlender();
            blender.SetPalette(new ScenarioPalette { MinorSkyTop = Color.blue, MajorSkyTop = Color.cyan, KeyInfluence = 0.5f });
            int frame = 0;
            AssertNoAlloc(() => blender.Update(Mathf.PingPong(frame++ * 0.01f, 1f), Color.HSVToRGB(frame % 360 / 360f, 0.9f, 1f)),
                "PaletteBlender.Update");
        }

        [Test]
        public void BarGlowState_StrikeDampTick()
        {
            var glow = new BarGlowState(0.35f, 0.65f, 0.40f, 0.08f);
            int frame = 0;
            AssertNoAlloc(() =>
            {
                if (frame % 5 == 0) glow.Strike(frame % 52, 0.9f, frame % 3 == 0 ? 0.6f : 1f);
                if (frame % 11 == 0) glow.Damp(frame % 52);
                glow.Tick(Dt);
                frame++;
            }, "BarGlowState");
        }

        [Test]
        public void NoticeQueue_PostTick()
        {
            var queue = new NoticeQueue(1.5f, 0.2f);
            int frame = 0;
            AssertNoAlloc(() =>
            {
                if (frame++ % 60 == 0) queue.Post(NoticeKind.Height, 0.9f + frame * 0.001f);
                queue.Tick(Dt);
                _ = queue.Alpha;
            }, "NoticeQueue");
        }

        [Test]
        public void ScaleMath_MaskAndHighlight()
        {
            InstrumentLayout layout = InstrumentLayout.Build(_instrument, RangePreset.Concert);
            var highlight = new float[BarGlowState.Capacity];
            int call = 0;
            AssertNoAlloc(() =>
            {
                var type = (ScaleType)(call % 5);
                ScaleMath.PitchClassMask(true, call % 12, type);
                ScaleMath.FillHighlight(layout, call % 2 == 0, call % 12, type, highlight);
                call++;
            }, "ScaleMath");
        }

        [Test]
        public void LooperConsole_TimeAndLanes()
        {
            var buffer = new char[LooperFormat.TimeLength];
            var layer = new LoopLayer(64);
            for (int i = 0; i < 64; i++) layer.TryAdd(i * 0.07, 60 + i % 12, 0.8f);
            var xs = new float[64];
            var format = new LooperFormat(4);
            int frame = 0;
            AssertNoAlloc(() =>
            {
                double now = frame++ * Dt;
                LooperFormat.WriteTime(LooperFormat.Seconds(now), LooperFormat.LengthSeconds(4.8), buffer);
                LooperLane.Layout(layer, 4.8, 458f, 8f, xs);
                LooperLane.HeadX(now % 4.8, 4.8, 458f);
                format.Status((LoopState)(frame % 6), frame % 5);
            }, "LooperFormat, LooperLane");
        }
    }
}
