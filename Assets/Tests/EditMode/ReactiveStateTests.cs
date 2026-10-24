using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>Shared helpers for the reactive-engine tests: default configs and 90 Hz ticking.</summary>
    static class ReactiveTestUtil
    {
        public const float Dt = 1f / 90f;

        public static void Run(System.Action<float> tick, float seconds)
        {
            int frames = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < frames; i++) tick(Dt);
        }

        /// <summary>Strikes C4–E4–G4 (or the given notes) every <paramref name="interval"/> seconds for <paramref name="seconds"/>.</summary>
        public static void PlayChord(ReactiveState state, int[] midis, float interval, float seconds)
        {
            float sinceChord = interval;
            int frames = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < frames; i++)
            {
                if (sinceChord >= interval - 1e-4f)
                {
                    foreach (int midi in midis) state.Strike(midi, 1f, false);
                    sinceChord = 0f;
                }

                state.Tick(Dt);
                sinceChord += Dt;
            }
        }
    }

    public class ReactiveStateTests
    {
        ReactiveConfig _config;
        ReactiveState _state;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ReactiveConfig>();
            _state = new ReactiveState(_config, 0.6f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void Strike_FeedsPitchRegisterGlobalLanes()
        {
            _state.Strike(64, 0.5f, false); // E4: pitch class 4, Mid

            Assert.AreEqual(0.5f, _state.Raw[4], 1e-5f);
            Assert.AreEqual(0.5f, _state.Raw[ReactiveState.LaneMid], 1e-5f);
            Assert.AreEqual(0.25f, _state.Raw[ReactiveState.LaneGlobal], 1e-5f);
            Assert.AreEqual(0f, _state.Raw[0]);
            Assert.AreEqual(0f, _state.Raw[ReactiveState.LaneLow]);
            Assert.AreEqual(0f, _state.Raw[ReactiveState.LaneHigh]);
        }

        [Test]
        public void Lanes_ClampAt1_5()
        {
            for (int i = 0; i < 10; i++) _state.Strike(60, 1f, false);

            Assert.AreEqual(1.5f, _state.Raw[0], 1e-5f);
            Assert.AreEqual(1.5f, _state.Raw[ReactiveState.LaneMid], 1e-5f);
            Assert.AreEqual(1.5f, _state.Raw[ReactiveState.LaneGlobal], 1e-5f);
        }

        [Test]
        public void PitchLane_DecaysTau0_6()
        {
            _state.Strike(60, 1f, false);
            ReactiveTestUtil.Run(dt => _state.Tick(dt), 0.6f);

            Assert.AreEqual(Mathf.Exp(-1f), _state.Raw[0], 2e-3f);
            Assert.AreEqual(Mathf.Exp(-0.6f / 0.8f), _state.Raw[ReactiveState.LaneMid], 2e-3f, "Mid decays with τ 0.8");
        }

        [Test]
        public void LoopStrike_Scaled0_6()
        {
            _state.Strike(60, 1f, true);

            Assert.AreEqual(0.6f, _state.Raw[0], 1e-5f);
            Assert.AreEqual(0.6f, _state.Raw[ReactiveState.LaneMid], 1e-5f);
            Assert.AreEqual(0.3f, _state.Raw[ReactiveState.LaneGlobal], 1e-5f);
        }

        [Test]
        public void Paused_Frozen()
        {
            _state.Strike(60, 1f, false);
            _state.Paused = true;
            float mood = _state.Mood;
            ReactiveTestUtil.Run(dt => _state.Tick(dt, 1f), 2f);

            Assert.AreEqual(1f, _state.Raw[0], 1e-6f);
            Assert.AreEqual(mood, _state.Mood);
        }

        [Test]
        public void Register_C4IsMid_B3IsLow_C5IsHigh()
        {
            Assert.AreEqual(ReactiveState.LaneMid, ReactiveState.RegisterLane(60, _config));
            Assert.AreEqual(ReactiveState.LaneLow, ReactiveState.RegisterLane(59, _config));
            Assert.AreEqual(ReactiveState.LaneHigh, ReactiveState.RegisterLane(72, _config));
            Assert.AreEqual(ReactiveState.LaneMid, ReactiveState.RegisterLane(71, _config));
        }
    }

    public class HarmonyAnalyzerTests
    {
        ReactiveConfig _config;
        HarmonyAnalyzer _harmony;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ReactiveConfig>();
            _harmony = new HarmonyAnalyzer(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Add(params int[] pitchClasses)
        {
            foreach (int pc in pitchClasses) _harmony.AddNote(pc, 1f);
        }

        [Test]
        public void CEG_CMajor_Confidence1()
        {
            Add(0, 4, 7);
            _harmony.Tick(0.1f);

            Assert.AreEqual(0, _harmony.Root);
            Assert.AreEqual(ChordQuality.Major, _harmony.Quality);
            Assert.AreEqual(1f, _harmony.Confidence, 1e-4f);
        }

        [Test]
        public void ACE_AMinor()
        {
            Add(9, 0, 4);
            _harmony.Tick(0.1f);

            Assert.AreEqual(9, _harmony.Root);
            Assert.AreEqual(ChordQuality.Minor, _harmony.Quality);
            Assert.AreEqual(1f, _harmony.Confidence, 1e-4f);
        }

        [Test]
        public void SingleNote_BelowThreshold()
        {
            Add(2);
            _harmony.Tick(0.1f);
            Assert.Less(_harmony.Confidence, _config.ChordConfidenceThreshold);

            _harmony.Clear();
            _harmony.AddNote(2, 0.4f); // below HarmonyMinEnergy
            _harmony.Tick(0.1f);
            Assert.AreEqual(0f, _harmony.Confidence);
        }

        [Test]
        public void Decay_ForgetsOldChordAfter5s()
        {
            Add(0, 4, 7);
            ReactiveTestUtil.Run(_harmony.Tick, 5f);

            Assert.AreEqual(0f, _harmony.Confidence);
        }

        [Test]
        public void Tie_PrefersMajor()
        {
            Add(0, 7); // a bare fifth fits C major and C minor equally
            _harmony.Tick(0.1f);
            Assert.AreEqual(0, _harmony.Root);
            Assert.AreEqual(ChordQuality.Major, _harmony.Quality);

            _harmony.Clear();
            Add(0); // C alone fits C, F and Ab major (and minors) equally: Major, then the lowest root
            _harmony.Tick(0.1f);
            Assert.AreEqual(0, _harmony.Root);
            Assert.AreEqual(ChordQuality.Major, _harmony.Quality);
        }
    }

    public class KeyColorTests
    {
        static readonly int[] CMajor = { 60, 64, 67 }; // G last: its hue (210°) differs from C's (0°)

        ReactiveConfig _config;
        ReactiveState _state;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ReactiveConfig>();
            _state = new ReactiveState(_config, 0.6f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void ConfidentChord_UsesRootHue()
        {
            ReactiveTestUtil.PlayChord(_state, CMajor, 0.5f, 6f);

            Assert.AreEqual(60f, _state.LastNoteHue, 1e-3f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(210f, _state.KeyHue), 1f, "the root C (210°), not the last note G (60°)");
        }

        [Test]
        public void NoChord_UsesLastNoteHue()
        {
            _state.Strike(62, 1f, false); // D: hue 270°
            ReactiveTestUtil.Run(dt => _state.Tick(dt), 6f);

            Assert.AreEqual(270f, _state.KeyHue, 1f);
        }

        [Test]
        public void HueSmoothing_TakesShortestArc()
        {
            _state.Strike(76, 1f, false); // E: 330°
            ReactiveTestUtil.Run(dt => _state.Tick(dt), 8f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(330f, _state.KeyHue), 1f);

            _state.Strike(66, 1f, false); // F#: 30°, 60° away through 0°
            bool crossedZero = false;
            for (int i = 0; i < 720; i++)
            {
                _state.Tick(ReactiveTestUtil.Dt);
                float hue = _state.KeyHue;
                Assert.IsTrue(hue >= 329f || hue <= 31f, $"hue {hue} left the short arc");
                if (hue < 5f || hue > 355f) crossedZero = true;
            }

            Assert.IsTrue(crossedZero);
            Assert.AreEqual(30f, _state.KeyHue, 1f);
        }
    }

    public class MoodTests
    {
        ReactiveConfig _config;
        ReactiveState _state;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ReactiveConfig>();
            _state = new ReactiveState(_config, 0.6f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void MajorChords_RiseToward1()
        {
            Assert.AreEqual(0.5f, _state.Mood);
            ReactiveTestUtil.PlayChord(_state, new[] { 60, 64, 67 }, 0.5f, 8f);
            Assert.Greater(_state.Mood, 0.9f);

            ReactiveTestUtil.PlayChord(_state, new[] { 57, 60, 64 }, 0.5f, 10f); // A minor
            Assert.Less(_state.Mood, 0.1f);
        }

        [Test]
        public void Idle_DriftsTo0_5()
        {
            ReactiveTestUtil.PlayChord(_state, new[] { 60, 64, 67 }, 0.5f, 8f);
            ReactiveTestUtil.Run(dt => _state.Tick(dt, 1f), 30f);

            Assert.AreEqual(0.5f, _state.Mood, 0.02f);
        }
    }
}
