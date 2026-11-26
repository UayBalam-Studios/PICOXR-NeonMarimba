using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Tests.Fakes;
using UayBalam.NeonMarimba.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools.Constraints; // AllocatingGCMemory()
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// The drum loops (GM-34): the four grooves and the kit as built, the metronome playing a groove on its grid (steps,
    /// the bar-line switch, the meters loops snap to, BPM changes, PLAY's realignment), a hit's gentle push on the world,
    /// and the wiring (the console's BEAT row, Bootstrap's drum sources).
    /// </summary>
    public class DrumLoopTests
    {
        const int Cumbia = 1, Pop = 2, Vals = 3, Son = 4;

        LooperConfig _config;

        static DrumConfig Drums => AssetDatabase.LoadAssetAtPath<DrumConfig>(SetupDrums.DrumConfigPath);

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<LooperConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        Metronome Make() => new Metronome(_config, Drums.Grooves);

        /// <summary>Beat 1 after turning on: the lookahead (a float in the config).</summary>
        double Lead => _config.LookaheadSeconds;

        static void Run(Metronome metronome, IClickSink sink, double from, double to)
        {
            for (double t = from; t <= to; t += 1.0 / 90.0) metronome.Tick(t, sink);
        }

        static bool OnGrid(double time, double origin, double step) =>
            Math.Abs((time - origin) / step - Math.Round((time - origin) / step)) < 1e-6;

        // ---------------------------------------------------------------- as built

        [Test]
        public void Grooves_AsBuilt_InTheConsolesOrder()
        {
            DrumConfig drums = Drums;
            Assert.IsNotNull(drums, SetupDrums.DrumConfigPath);
            CollectionAssert.AreEqual(new[] { "Cumbia", "Pop", "Vals", "Son" }, drums.Grooves.Select(g => g.Title).ToArray());
            CollectionAssert.AreEqual(new[] { "4/4", "4/4", "3/4", "6/8" }, drums.Grooves.Select(g => g.Meter).ToArray());
            CollectionAssert.AreEqual(new[] { 4, 4, 3, 2 }, drums.Grooves.Select(g => g.BeatsPerBar).ToArray(), "6/8 counts dotted quarters");
            CollectionAssert.AreEqual(new[] { 4, 4, 4, 3 }, drums.Grooves.Select(g => g.StepsPerBeat).ToArray(), "sixteenths, eighths in 6/8");

            foreach (DrumGroove groove in drums.Grooves)
            {
                Assert.Greater(groove.Hits.Length, 0, groove.Title);
                for (int i = 0; i < groove.Hits.Length; i++)
                {
                    DrumHit hit = groove.Hits[i];
                    Assert.That(hit.Step, NUnit.Framework.Is.InRange(0, groove.StepCount - 1), $"{groove.Title} hit {i}");
                    Assert.That(hit.Velocity, NUnit.Framework.Is.GreaterThan(0f).And.LessThanOrEqualTo(1f), $"{groove.Title} hit {i}");
                    if (i > 0) Assert.GreaterOrEqual(hit.Step, groove.Hits[i - 1].Step, $"{groove.Title}: sorted by step");
                    Assert.IsNotNull(drums.Sound(hit.Voice)?.Clip, $"{groove.Title}: {hit.Voice} has a sound");
                }

                Assert.IsTrue(groove.Hits.Any(h => h.Step == 0 && h.Voice == DrumVoice.Kick), $"{groove.Title}: the kick on beat 1");
                for (int bar = 1; bar < groove.Bars; bar++)
                {
                    int start = bar * groove.BeatsPerBar * groove.StepsPerBeat;
                    Assert.IsTrue(groove.Hits.Any(h => h.Step == start && h.Voice == DrumVoice.Kick), $"{groove.Title}: the kick on bar {bar + 1}");
                }
            }
        }

        [Test]
        public void Kit_OneSoundPerVoice_Synthesized()
        {
            DrumConfig drums = Drums;
            DrumVoice[] voices = DrumSampleGenerator.Voices;
            Assert.AreEqual(voices.Length, drums.Sounds.Length);
            for (int i = 0; i < voices.Length; i++)
            {
                DrumSound sound = drums.Sounds[i];
                Assert.AreEqual(voices[i], sound.Voice, "in DrumVoice order");
                Assert.AreEqual(DrumSampleGenerator.PathOf(voices[i]), AssetDatabase.GetAssetPath(sound.Clip), $"{voices[i]}'s clip");
                Assert.AreEqual(1, sound.Clip.channels, $"{voices[i]} is mono");
                Assert.AreEqual(DrumSampleGenerator.SampleRate, sound.Clip.frequency);
                Assert.Greater(sound.Gain, 0f);
                Assert.AreEqual(6, sound.Bands.Length, "a weight per band");
                Assert.Greater(sound.Bands.Max(), 0f, $"{voices[i]} moves some band");

                float[] samples = DrumSampleGenerator.Render(voices[i]);
                CollectionAssert.AreEqual(samples, DrumSampleGenerator.Render(voices[i]), $"{voices[i]}: deterministic");
                float peak = samples.Max(s => Mathf.Abs(s));
                Assert.That(peak, NUnit.Framework.Is.InRange(0.2f, 0.75f), $"{voices[i]}: normalized, with headroom");
                Assert.Less(Mathf.Abs(samples[samples.Length - 1]), 1e-3f, $"{voices[i]}: faded out");
            }

            Assert.That(drums.WorldScale, NUnit.Framework.Is.InRange(0.1f, 0.5f), "gently");
        }

        // ---------------------------------------------------------------- playing a groove

        [Test]
        public void Groove_HitsFallOnItsSteps_TheWholePattern()
        {
            Metronome metronome = Make();
            var sink = new RecordingLoopSink();
            metronome.Select(Cumbia);
            metronome.SetOn(true, 0, sink);
            Run(metronome, sink, 0, 4.9);

            DrumGroove cumbia = Drums.Grooves[0];
            double first = Lead;
            const double step = 0.15; // 100 BPM: a beat 0.6 s, a sixteenth 0.15 s
            Assert.AreEqual(0, sink.Clicks.Count, "no clicks under a groove");
            Assert.AreEqual(first, sink.Hits[0].Time, 1e-9, "beat 1 a lookahead after turning on");
            foreach (var hit in sink.Hits) Assert.IsTrue(OnGrid(hit.Time, first, step), $"{hit.Voice} at {hit.Time}");

            var pattern = sink.Hits.Where(h => h.Time < first + 2 * 2.4 - 1e-6).ToList();
            Assert.AreEqual(cumbia.Hits.Length, pattern.Count, "both bars, each hit once");
            foreach (DrumHit hit in cumbia.Hits)
            {
                double time = first + hit.Step * step;
                Assert.IsTrue(pattern.Any(h => h.Voice == hit.Voice && Math.Abs(h.Time - time) < 1e-9 && Mathf.Approximately(h.Velocity, hit.Velocity)),
                    $"{hit.Voice} on step {hit.Step}");
            }

            Assert.IsTrue(sink.Hits.Any(h => h.Voice == DrumVoice.Kick && Math.Abs(h.Time - (first + 4.8)) < 1e-9), "it loops");
        }

        [Test]
        public void Switch_WaitsForTheBarLine()
        {
            Metronome metronome = Make();
            var sink = new RecordingLoopSink();
            metronome.SetOn(true, 0, sink);
            Run(metronome, sink, 0, 1.0);
            metronome.Select(Pop);
            Assert.AreEqual(Metronome.Click, metronome.Playing, "the click plays on until the bar line");
            Run(metronome, sink, 1.0, 4.0);

            double barLine = Lead + 2.4;
            Assert.AreEqual(4, sink.Clicks.Count, "the first bar's four clicks");
            Assert.IsTrue(sink.Clicks.All(c => c.Time < barLine));
            Assert.AreEqual(barLine, sink.Hits.Min(h => h.Time), 1e-9, "the groove starts on the next bar");
            Assert.IsTrue(sink.Hits.Any(h => h.Voice == DrumVoice.Kick && Math.Abs(h.Time - barLine) < 1e-9));
            Assert.AreEqual(Pop, metronome.Playing);
        }

        [Test]
        public void Meters_SetTheBarsLoopsSnapTo([Values(Vals, Son)] int beat)
        {
            Metronome metronome = Make();
            var sink = new RecordingLoopSink();
            metronome.Select(beat);
            Assert.AreEqual(beat == Vals ? 3 : 2, metronome.BeatsPerBar, "shown before it plays");
            metronome.SetOn(true, 0, sink);
            Run(metronome, sink, 0, 4.0);

            BeatGrid grid = metronome.Grid;
            double bar = beat == Vals ? 1.8 : 1.2; // three quarters, or two dotted quarters, at 100 BPM
            Assert.AreEqual(bar, grid.BarSeconds, 1e-9);
            Assert.AreEqual(bar, grid.SnapLength(bar * 1.2, 32), 1e-9, "a loop rounds to its bars");
            double step = beat == Vals ? 0.15 : 0.2; // sixteenths; eighths in 6/8
            foreach (var hit in sink.Hits) Assert.IsTrue(OnGrid(hit.Time, Lead, step), $"{hit.Voice} at {hit.Time}");
            Assert.IsTrue(sink.Hits.Any(h => h.Voice == DrumVoice.Kick && Math.Abs(h.Time - (Lead + bar)) < 1e-9), "beat 1 of bar 2");
        }

        [Test]
        public void BpmChange_TheGrooveGoesOnFromItsNextStep()
        {
            Metronome metronome = Make();
            var sink = new RecordingLoopSink();
            metronome.Select(Cumbia);
            metronome.SetOn(true, 0, sink);
            Run(metronome, sink, 0, 1.0);
            double last = sink.Hits.Max(h => h.Time);
            metronome.SetBpm(120);
            Run(metronome, sink, 1.0, 4.0);

            double next = sink.Hits.Where(h => h.Time > last + 1e-9).Min(h => h.Time);
            Assert.AreEqual(last + 0.15, next, 1e-9, "the step due keeps its time");
            foreach (var hit in sink.Hits.Where(h => h.Time > next - 1e-9)) Assert.IsTrue(OnGrid(hit.Time, next, 0.125), $"{hit.Voice} at {hit.Time}: 120 BPM");
        }

        [Test]
        public void ChosenWhileOff_PlaysWhenTurnedOn_RealignStartsItsBar()
        {
            Metronome metronome = Make();
            var sink = new RecordingLoopSink();
            metronome.Select(Son);
            Assert.IsFalse(metronome.IsOn);
            Assert.AreEqual(Son, metronome.Playing);
            metronome.Select(99);
            Assert.AreEqual(Son, metronome.Selected, "an unknown beat is ignored");
            metronome.SetOn(true, 0, sink);
            Run(metronome, sink, 0, 2.0);
            Assert.AreEqual(0, sink.Clicks.Count);
            Assert.Greater(sink.Hits.Count, 0);

            sink.Hits.Clear();
            metronome.Realign(5.0, 0, 5.0, sink);
            Run(metronome, sink, 5.0, 5.5);
            Assert.AreEqual(5.0, sink.Hits.Min(h => h.Time), 1e-9);
            Assert.IsTrue(sink.Hits.Any(h => h.Voice == DrumVoice.Kick && Math.Abs(h.Time - 5.0) < 1e-9), "PLAY puts the pattern's beat 1 on the loop's");
        }

        [Test]
        public void ClickAlone_WithoutGrooves()
        {
            var metronome = new Metronome(_config);
            Assert.AreEqual(1, metronome.BeatChoices, "only the click");
            metronome.Select(Cumbia);
            Assert.AreEqual(Metronome.Click, metronome.Selected);
        }

        [Test]
        public void Grooves_NoAllocations()
        {
            Metronome metronome = Make();
            var sink = new CountingLoopSink();
            metronome.Select(Cumbia);
            metronome.SetOn(true, 0, sink);
            double t = 0;
            Run(metronome, sink, 0, 1.0);
            Assert.That(() =>
            {
                for (int i = 0; i < 2000; i++)
                {
                    t += 1.0 / 90.0;
                    if (i == 500) metronome.Select(Son);
                    if (i == 1000) metronome.SetBpm(140);
                    if (i == 1500) metronome.Select(Vals);
                    metronome.Tick(1.0 + t, sink);
                }
            }, Is.Not.AllocatingGCMemory());
            Assert.Greater(sink.Hits, 200);
        }

        // ---------------------------------------------------------------- the world

        [Test]
        public void Hit_RaisesTheBandsGently_NotTheEnergyOrPitchClasses()
        {
            var reactive = ScriptableObject.CreateInstance<ReactiveConfig>();
            try
            {
                var channels = new ChannelState(reactive, 0.6f, 440f);
                DrumConfig drums = Drums;
                DrumSound kick = drums.Sound(DrumVoice.Kick);
                channels.Hit(kick.Bands, drums.WorldScale, drums.WorldOnset);

                Assert.Greater(channels.Channels[ChannelState.BandLow], 0f, "the kick thumps the low band");
                Assert.AreEqual(0f, channels.Channels[ChannelState.BandClick], 1e-6f);
                Assert.Less(channels.Channels[ChannelState.Onset], 0.5f, "a note's onset is 1");
                for (int c = 0; c < ChannelState.EnergyCount; c++) Assert.AreEqual(0f, channels.Energy[c], $"energy {c}: drums alone don't build it");
                for (int pc = 0; pc < 12; pc++) Assert.AreEqual(0f, channels.Channels[ChannelState.PitchClassStart + pc], $"pitch class {pc}");

                var hat = new ChannelState(reactive, 0.6f, 440f);
                hat.Hit(drums.Sound(DrumVoice.Hat).Bands, drums.WorldScale, drums.WorldOnset);
                Assert.Greater(hat.Channels[ChannelState.BandClick], 0f, "the hi-hat lights the high bands");
                Assert.AreEqual(0f, hat.Channels[ChannelState.BandLow], 1e-6f);
            }
            finally
            {
                Object.DestroyImmediate(reactive);
            }
        }

        // ---------------------------------------------------------------- wiring

        [Test]
        public void Wired_ConsoleBeatRow_BootstrapDrums()
        {
            var ui = AssetDatabase.LoadAssetAtPath<UIConfig>("Assets/Config/UIConfig.asset");
            Assert.AreEqual(new Vector2(560f, 430f), ui.LooperSize, "a row taller for BEAT");

            var console = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/LooperConsole.prefab");
            var row = (UiSegmented)new SerializedObject(console.GetComponent<LooperConsoleView>()).FindProperty("_beatRow").objectReferenceValue;
            Assert.IsNotNull(row, "the console's BEAT row");
            Assert.AreEqual(1 + Drums.Grooves.Length, row.Count, "Click and the grooves");
            var titles = new List<string>();
            for (int i = 0; i < row.Count; i++) titles.Add(row.transform.Find($"Beat{i}/Body/Title").GetComponent<TMP_Text>().text);
            CollectionAssert.AreEqual(new[] { "Click", "Cumbia", "Pop", "Vals", "Son" }, titles);

            Scene scene = EditorSceneManager.OpenScene(SetupProject.BootstrapScenePath, OpenSceneMode.Additive);
            try
            {
                LooperService service = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<LooperService>(true)).FirstOrDefault(s => s != null);
                Assert.IsNotNull(service, "Bootstrap's Looper root");
                var serialized = new SerializedObject(service);
                Assert.AreEqual(Drums, serialized.FindProperty("_drums").objectReferenceValue);
                SerializedProperty sources = serialized.FindProperty("_drumSources");
                Assert.AreEqual(10, sources.arraySize, "ten drum sources");
                for (int i = 0; i < sources.arraySize; i++)
                {
                    var source = (AudioSource)sources.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.IsNotNull(source, $"drum source {i}");
                    Assert.AreEqual(0f, source.spatialBlend, "2D, like the clicks");
                    Assert.IsFalse(source.playOnAwake);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
