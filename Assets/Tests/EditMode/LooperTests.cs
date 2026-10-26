using System;
using System.Linq;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.Tests.Fakes;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>The looper's recording side (GM-26, GM-27).</summary>
    public class LoopRecorderTests
    {
        LooperConfig _config;
        LoopRecorder _recorder;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<LooperConfig>();
            _recorder = new LoopRecorder(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <summary>A loop of <paramref name="length"/> s recorded from t = 0, one note at offset 0.</summary>
        void RecordLoop(double length)
        {
            _recorder.Rec(0, BeatGrid.Free);
            _recorder.Strike(0, 60, 1f, BeatGrid.Free);
            _recorder.Rec(length, BeatGrid.Free);
        }

        void Overdub(double at, int midi)
        {
            _recorder.Rec(at, BeatGrid.Free);
            _recorder.Strike(at + 0.1, midi, 1f, BeatGrid.Free);
            _recorder.Rec(at + 0.2, BeatGrid.Free);
        }

        [Test]
        public void Rec_Arms_FirstStrikeStarts()
        {
            Assert.AreEqual(LoopAction.Armed, _recorder.Rec(0, BeatGrid.Free));
            Assert.AreEqual(LoopState.Armed, _recorder.State);
            Assert.AreEqual(LoopAction.RecordingStarted, _recorder.Strike(2, 60, 0.8f, BeatGrid.Free));
            Assert.AreEqual(LoopState.Recording, _recorder.State);
            Assert.AreEqual(2.0, _recorder.LoopStart, 1e-9, "LoopStart is the first strike's DSP time");
            Assert.AreEqual(1, _recorder[0].Count);
            Assert.AreEqual(0.0, _recorder[0].Offset(0), 1e-9);
        }

        [Test]
        public void RecAgain_SetsLength_Plays()
        {
            _recorder.Rec(0, BeatGrid.Free);
            _recorder.Strike(2, 60, 1f, BeatGrid.Free);
            _recorder.Strike(3, 62, 1f, BeatGrid.Free);
            _recorder.Strike(4, 64, 1f, BeatGrid.Free);
            Assert.AreEqual(LoopAction.Closed, _recorder.Rec(5.5, BeatGrid.Free));
            Assert.AreEqual(LoopState.Playing, _recorder.State);
            Assert.AreEqual(3.5, _recorder.Length, 1e-9);
            Assert.AreEqual(new[] { 0.0, 1.0, 2.0 }, new[] { _recorder[0].Offset(0), _recorder[0].Offset(1), _recorder[0].Offset(2) });
        }

        [Test]
        public void MinMaxLength_Clamped()
        {
            RecordLoop(0.4);
            Assert.AreEqual(1.0, _recorder.Length, 1e-9, "MinLoopSeconds");
            _recorder.Clear();
            RecordLoop(40);
            Assert.AreEqual(32.0, _recorder.Length, 1e-9, "MaxLoopSeconds");
        }

        [Test]
        public void AutoCloseAt32s()
        {
            _recorder.Rec(0, BeatGrid.Free);
            _recorder.Strike(10, 60, 1f, BeatGrid.Free);
            Assert.AreEqual(LoopAction.None, _recorder.Tick(41.99, BeatGrid.Free));
            Assert.AreEqual(LoopAction.Closed, _recorder.Tick(42, BeatGrid.Free));
            Assert.AreEqual(LoopState.Playing, _recorder.State);
            Assert.AreEqual(32.0, _recorder.Length, 1e-9);
        }

        [Test]
        public void Overdub_AddsLayer_SameLength()
        {
            RecordLoop(4);
            Assert.AreEqual(LoopAction.OverdubStarted, _recorder.Rec(5, BeatGrid.Free));
            Assert.AreEqual(LoopState.Overdubbing, _recorder.State);
            Assert.AreEqual(2, _recorder.LayerCount);
            _recorder.Strike(9.5, 64, 1f, BeatGrid.Free);
            Assert.AreEqual(LoopAction.OverdubCommitted, _recorder.Rec(10, BeatGrid.Free));
            Assert.AreEqual(4.0, _recorder.Length, 1e-9, "the same length");
            Assert.AreEqual(1.5, _recorder[1].Offset(0), 1e-9, "(9.5 − LoopStart) mod 4");

            _recorder.Rebase(100);
            _recorder.Rec(100.5, BeatGrid.Free);
            _recorder.Strike(101.25, 65, 1f, BeatGrid.Free);
            Assert.AreEqual(1.25, _recorder[2].Offset(0), 1e-9, "offsets follow the rebased LoopStart");
        }

        [Test]
        public void FifthLayer_Refused()
        {
            RecordLoop(4);
            Overdub(5, 62);
            Overdub(6, 64);
            Overdub(7, 65);
            Assert.AreEqual(4, _recorder.LayerCount);
            Assert.AreEqual(LoopAction.MaxLayers, _recorder.Rec(8, BeatGrid.Free));
            Assert.AreEqual(LoopState.Playing, _recorder.State, "nothing changes");
            Assert.AreEqual(4, _recorder.LayerCount);
        }

        [Test]
        public void Undo_RemovesLast_EmptyWhenNone()
        {
            RecordLoop(4);
            Overdub(5, 62);
            Assert.AreEqual(LoopAction.Undone, _recorder.Undo());
            Assert.AreEqual(1, _recorder.LayerCount);
            Assert.AreEqual(LoopState.Playing, _recorder.State);
            Assert.AreEqual(LoopAction.Undone, _recorder.Undo());
            Assert.AreEqual(LoopState.Empty, _recorder.State);
            Assert.AreEqual(0.0, _recorder.Length);
            Assert.AreEqual(LoopAction.None, _recorder.Undo());
        }

        [Test]
        public void Clear_Empty()
        {
            RecordLoop(4);
            Overdub(5, 62);
            Assert.AreEqual(LoopAction.Cleared, _recorder.Clear());
            Assert.AreEqual(LoopState.Empty, _recorder.State);
            Assert.AreEqual(0, _recorder.LayerCount);
            Assert.AreEqual(LoopAction.None, _recorder.Clear());
        }

        [Test]
        public void EventsOver512_Dropped()
        {
            _recorder.Rec(0, BeatGrid.Free);
            for (int i = 0; i < 600; i++) _recorder.Strike(i * 0.01, 60, 1f, BeatGrid.Free);
            Assert.AreEqual(512, _recorder[0].Count);
        }

        [Test]
        public void OffsetsWrapModLength()
        {
            RecordLoop(4);
            _recorder.Rec(4.1, BeatGrid.Free);
            _recorder.Strike(4.2, 62, 1f, BeatGrid.Free);
            _recorder.Strike(11.9, 64, 1f, BeatGrid.Free);
            Assert.AreEqual(0.2, _recorder[1].Offset(0), 1e-9);
            Assert.AreEqual(3.9, _recorder[1].Offset(1), 1e-9);
        }

        [Test]
        public void EdgeCases_AsDecided()
        {
            _recorder.Rec(0, BeatGrid.Free);
            Assert.AreEqual(LoopAction.Disarmed, _recorder.Rec(0.5, BeatGrid.Free), "REC while Armed disarms");
            Assert.AreEqual(LoopState.Empty, _recorder.State);

            RecordLoop(4);
            Assert.AreEqual(LoopAction.OverdubStarted, _recorder.Rec(5, BeatGrid.Free));
            Assert.AreEqual(LoopAction.OverdubDropped, _recorder.Rec(6, BeatGrid.Free), "an overdub with no notes is dropped");
            Assert.AreEqual(1, _recorder.LayerCount);

            Assert.AreEqual(LoopAction.Stopped, _recorder.TogglePlay(7, BeatGrid.Free));
            Assert.AreEqual(LoopAction.OverdubStarted, _recorder.Rec(8, BeatGrid.Free), "REC while Stopped overdubs");
            Assert.AreEqual(LoopAction.Undone, _recorder.Undo(), "UNDO while Overdubbing drops that layer");
            Assert.AreEqual(LoopState.Playing, _recorder.State);
        }
    }

    /// <summary>The looper's playback on the DSP clock (GM-26).</summary>
    public class LoopPlayerTests
    {
        LooperConfig _config;
        FakeDspClock _clock;
        RecordingLoopSink _sink;
        LooperEngine _engine;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<LooperConfig>();
            _clock = new FakeDspClock();
            _sink = new RecordingLoopSink();
            _engine = new LooperEngine(_config, _clock, _sink, _sink);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void At(double time)
        {
            _clock.Now = time;
        }

        void Strike(double time, int midi)
        {
            At(time);
            _engine.OnLiveStrike(midi, 1f);
        }

        /// <summary>A 4 s loop from t = 0: midi 60 at offset 0, 62 at 1.0 (or <paramref name="second"/>), 64 at 2.5.</summary>
        void RecordLoop(double second = 1.0)
        {
            At(0);
            _engine.Rec();
            Strike(0, 60);
            Strike(second, 62);
            Strike(2.5, 64);
            At(4);
            _engine.Rec();
        }

        void Run(double from, double to)
        {
            for (double t = from; t <= to + 1e-9; t += 1.0 / 90.0)
            {
                At(t);
                _engine.Tick();
            }
        }

        [Test]
        public void SchedulesEachEventOncePerCycle()
        {
            RecordLoop();
            Run(4, 15.9);
            foreach (int midi in new[] { 60, 62, 64 })
            {
                double[] times = _sink.Scheduled.Where(s => s.Midi == midi).Select(s => s.Time).ToArray();
                Assert.AreEqual(3, times.Length, $"midi {midi}: once per cycle over three cycles");
                for (int i = 1; i < times.Length; i++) Assert.AreEqual(4.0, times[i] - times[i - 1], 1e-9);
            }
        }

        [Test]
        public void LookaheadWindow_0_06()
        {
            RecordLoop();
            At(4.939);
            _engine.Tick();
            Assert.IsFalse(_sink.Scheduled.Any(s => s.Midi == 62), "5.0 is beyond 4.939 + 0.06");
            At(4.941);
            _engine.Tick();
            Assert.AreEqual(5.0, _sink.Scheduled.Single(s => s.Midi == 62).Time, 1e-9, "scheduled ahead, at its own time");
        }

        [Test]
        public void VisualsFireAtEventTime()
        {
            RecordLoop();
            At(4.95);
            _engine.Tick();
            At(4.99);
            _engine.Tick();
            Assert.IsFalse(_sink.Due.Contains(62));
            At(5.0);
            _engine.Tick();
            At(5.01);
            _engine.Tick();
            Assert.AreEqual(1, _sink.Due.Count(m => m == 62), "once, when the DSP clock reaches it");
        }

        [Test]
        public void PauseResume_ContinuesFromOffset()
        {
            RecordLoop(1.5);
            Run(4, 5.0);
            _engine.Pause();
            At(10);
            _engine.Resume();
            Run(10, 10.6);
            Assert.AreEqual(10.5, _sink.Scheduled.Last(s => s.Midi == 62).Time, 1e-9, "paused at phase 1.0: offset 1.5 sounds 0.5 s after resuming");
        }

        [Test]
        public void StopThenPlay_RestartsAt0()
        {
            RecordLoop();
            Run(4, 6);
            At(6);
            Assert.AreEqual(LoopAction.Stopped, _engine.TogglePlay());
            Run(6, 9);
            int before = _sink.Scheduled.Count;
            At(9);
            Assert.AreEqual(LoopAction.Played, _engine.TogglePlay());
            Assert.AreEqual(before + 1, _sink.Scheduled.Count, "nothing while stopped; offset 0 at once on PLAY");
            Assert.AreEqual((60, 9.0), _sink.Scheduled.Last());
        }

        [Test]
        public void LongRun_NoDrift()
        {
            At(0);
            _engine.Rec();
            Strike(0, 60);
            At(3.7);
            _engine.Rec();
            for (int k = 1; k <= 10000; k++)
            {
                At(k * 3.7 - 0.03);
                _engine.Tick();
            }

            Assert.AreEqual(10000, _sink.Scheduled.Count);
            Assert.AreEqual(10000 * 3.7, _sink.Scheduled.Last().Time, 1e-6, "cycle 10,000 lands on time");
        }

        [Test]
        public void Undo_CancelsOnlyRemovedLayer()
        {
            RecordLoop();
            At(5);
            _engine.Rec();
            Strike(7.99, 70);
            At(8.5);
            _engine.Rec();
            At(11.95);
            _engine.Tick();
            Assert.AreEqual(11.99, _sink.Scheduled.Single(s => s.Midi == 70).Time, 1e-9);
            At(11.96);
            int due = _sink.Due.Count;
            _engine.Undo();
            Assert.AreEqual(1, _sink.Cancelled.Count, "only the overdub's note");
            Assert.AreEqual(11.99, _sink.Cancelled[0].Time, 1e-9);
            At(12);
            _engine.Tick();
            CollectionAssert.AreEqual(new[] { 60 }, _sink.Due.Skip(due).ToArray(), "the first layer's note still sounds, the undone one doesn't");
        }

        [Test]
        public void OverdubbedNote_NotReplayedOnItsOwnStrike()
        {
            RecordLoop();
            Run(4, 5);
            _engine.Rec();
            Strike(6.0, 72);
            Run(6, 6.5);
            Assert.IsFalse(_sink.Scheduled.Any(s => s.Midi == 72), "the live strike sounded; the loop replays it a cycle later");
            Run(6.5, 10.05);
            Assert.AreEqual(10.0, _sink.Scheduled.Single(s => s.Midi == 72).Time, 1e-9);
        }
    }

    /// <summary>The metronome and its grid (GM-27).</summary>
    public class MetronomeTests
    {
        LooperConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<LooperConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        RecordingLoopSink Run(double seconds)
        {
            var metronome = new Metronome(_config);
            var sink = new RecordingLoopSink();
            metronome.SetOn(true, 0, sink);
            for (double t = 0; t <= seconds; t += 1.0 / 90.0) metronome.Tick(t, sink);
            return sink;
        }

        [Test]
        public void Bpm100_BeatEvery0_6s()
        {
            RecordingLoopSink sink = Run(3);
            Assert.GreaterOrEqual(sink.Clicks.Count, 5);
            Assert.AreEqual(0.06, sink.Clicks[0].Time, 1e-6, "the first beat a lookahead (a float in the config) after turning on");
            for (int i = 1; i < sink.Clicks.Count; i++) Assert.AreEqual(0.6, sink.Clicks[i].Time - sink.Clicks[i - 1].Time, 1e-9);
        }

        [Test]
        public void AccentOnBeat1()
        {
            RecordingLoopSink sink = Run(5);
            for (int i = 0; i < sink.Clicks.Count; i++) Assert.AreEqual(i % 4 == 0, sink.Clicks[i].Accent, $"beat {i}");
        }

        [Test]
        public void SnapLength_ToNearestBar_Min1Bar()
        {
            var grid = new BeatGrid(0, 0, 0.6, 4);
            Assert.AreEqual(2.4, grid.SnapLength(3.5, 32), 1e-9);
            Assert.AreEqual(4.8, grid.SnapLength(3.7, 32), 1e-9);
            Assert.AreEqual(2.4, grid.SnapLength(0.5, 32), 1e-9, "at least a bar");
            Assert.AreEqual(31.2, grid.SnapLength(40, 32), 1e-9, "whole bars that fit in 32 s");
        }

        [Test]
        public void SnapStart_ToNearestBeat_NegativeWraps()
        {
            var recorder = new LoopRecorder(_config);
            var grid = new BeatGrid(0, 0, 0.6, 4);
            recorder.Rec(0, grid);
            recorder.Strike(0.55, 60, 1f, grid);
            Assert.AreEqual(0.6, recorder.LoopStart, 1e-9, "the nearest beat");
            recorder.Strike(1.0, 62, 1f, grid);
            recorder.Rec(3.0, grid);
            Assert.AreEqual(2.4, recorder.Length, 1e-9, "a whole bar");
            Assert.AreEqual(2.35, recorder[0].Offset(0), 1e-9, "the early strike wraps to the end");
            Assert.AreEqual(0.4, recorder[0].Offset(1), 1e-9);
        }

        [Test]
        public void BpmChange_KeepsTheCount()
        {
            var metronome = new Metronome(_config);
            var sink = new RecordingLoopSink();
            metronome.SetOn(true, 0, sink);
            for (double t = 0; t <= 1.0; t += 1.0 / 90.0) metronome.Tick(t, sink);
            metronome.SetBpm(120);
            for (double t = 1.0; t <= 4.0; t += 1.0 / 90.0) metronome.Tick(t, sink);
            Assert.AreEqual(0.5, sink.Clicks[sink.Clicks.Count - 1].Time - sink.Clicks[sink.Clicks.Count - 2].Time, 1e-9, "120 BPM");
            for (int i = 0; i < sink.Clicks.Count; i++) Assert.AreEqual(i % 4 == 0, sink.Clicks[i].Accent, $"beat {i}: the count goes on");
        }
    }

    /// <summary>The looper engine around pauses and PLAY (GM-26, GM-27).</summary>
    public class LooperEngineTests
    {
        LooperConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<LooperConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void PauseWhileRecording_ExcludesPause()
        {
            var clock = new FakeDspClock();
            var sink = new RecordingLoopSink();
            var engine = new LooperEngine(_config, clock, sink, sink);
            engine.Rec();
            clock.Now = 1;
            engine.OnLiveStrike(60, 1f);
            clock.Now = 2;
            engine.Pause();
            clock.Now = 12;
            engine.Resume();
            clock.Now = 13;
            engine.OnLiveStrike(62, 1f);
            clock.Now = 14;
            Assert.AreEqual(LoopAction.Closed, engine.Rec());
            Assert.AreEqual(3.0, engine.Recorder.Length, 1e-9, "13 s elapsed, 10 of them paused");
            Assert.AreEqual(2.0, engine.Recorder[0].Offset(1), 1e-9);
        }

        [Test]
        public void Paused_IgnoresCommandsAndStrikes()
        {
            var clock = new FakeDspClock();
            var sink = new RecordingLoopSink();
            var engine = new LooperEngine(_config, clock, sink, sink);
            engine.Pause();
            Assert.AreEqual(LoopAction.None, engine.Rec());
            Assert.AreEqual(LoopState.Empty, engine.State);
        }

        [Test]
        public void Play_RealignsTheMetronomeToTheRecordedBeat()
        {
            var clock = new FakeDspClock();
            var sink = new RecordingLoopSink();
            var engine = new LooperEngine(_config, clock, sink, sink);
            engine.SetMetronome(true);
            clock.Now = 0;
            engine.Rec();
            clock.Now = 0.06 + 0.6;
            engine.OnLiveStrike(60, 1f);
            Assert.AreEqual(1, engine.Recorder.StartBeatInBar, "the loop starts on beat 2");
            clock.Now = 0.66 + 2.4;
            engine.Rec();
            clock.Now = 4;
            engine.TogglePlay();
            clock.Now = 7;
            engine.TogglePlay();
            Assert.AreEqual(1, engine.Metronome.BeatInBar(7.0), "PLAY puts offset 0 back on beat 2");
        }
    }

    /// <summary>The looper allocates nothing per frame (PERF-05).</summary>
    public class LooperAllocationTests
    {
        [Test]
        public void LoopPlayer_4Layers_NoAlloc()
        {
            var config = ScriptableObject.CreateInstance<LooperConfig>();
            try
            {
                var clock = new FakeDspClock();
                var sink = new CountingLoopSink();
                var engine = new LooperEngine(config, clock, sink, sink);
                engine.SetMetronome(true);
                engine.Rec();
                for (int i = 0; i < 512; i++)
                {
                    clock.Now = i * 4.0 / 512;
                    engine.OnLiveStrike(48 + i % 37, 0.8f);
                }

                clock.Now = 4;
                engine.Rec();
                for (int layer = 1; layer < 4; layer++)
                {
                    clock.Now += 0.1;
                    engine.Rec();
                    for (int i = 0; i < 512; i++)
                    {
                        clock.Now += 4.0 / 512;
                        engine.OnLiveStrike(48 + (i + layer) % 37, 0.7f);
                    }

                    engine.Rec();
                }

                Assert.AreEqual(4, engine.Recorder.LayerCount);
                for (int i = 0; i < 200; i++)
                {
                    clock.Now += 1.0 / 90;
                    engine.Tick();
                }

                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 1000; i++)
                {
                    clock.Now += 1.0 / 90;
                    engine.Tick();
                }

                Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before);
                Assert.Greater(sink.Scheduled, 4000, "a dense loop sounded");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
