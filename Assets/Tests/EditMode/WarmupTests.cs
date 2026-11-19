using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Demo;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Looper;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints; // AllocatingGCMemory()
using Is = UnityEngine.TestTools.Constraints.Is;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// The first-run tour (GM-33): the welcome card, each playing step's check — the cued bar (not the tune's first note),
    /// the five-note tune, soft and loud within a beginner's reach, the roll's alternation and gap, a slide each way or the
    /// skip where the marimba can't slide, the loop played back — the app steps (a beat, the Menu button, note names, a
    /// scale, a world, Songs), "Nice!" between steps, Skip step, End, and no allocations.
    /// </summary>
    public class WarmupTests
    {
        DemoConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<DemoConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        WarmupModel Begin(bool canSlide = true, bool welcome = false)
        {
            var warmup = new WarmupModel(_config);
            warmup.Begin(canSlide, welcome);
            return warmup;
        }

        static WarmupModel SkipTo(WarmupModel warmup, WarmupStep step)
        {
            while (warmup.Step != step && warmup.Step != WarmupStep.Done) warmup.Skip();
            Assert.AreEqual(step, warmup.Step);
            return warmup;
        }

        /// <summary>"Nice!", then the next step after WarmupStepDoneSeconds.</summary>
        void Celebrate(WarmupModel warmup, WarmupStep next)
        {
            Assert.IsTrue(warmup.Celebrating, "Nice!");
            Assert.AreEqual(-1, warmup.CueMidi, "no cue while celebrating");
            warmup.Tick(_config.WarmupStepDoneSeconds + 0.01f);
            Assert.AreEqual(next, warmup.Step);
            Assert.IsFalse(warmup.Celebrating);
        }

        static bool Strike(WarmupModel warmup, int midi, Hand hand = Hand.Right, float strength = 0.4f) => warmup.OnStrike(midi, hand, strength);

        [Test]
        public void Welcome_WaitsForStartTour_SkipTourEnds()
        {
            WarmupModel warmup = Begin(welcome: true);
            Assert.IsTrue(warmup.IsActive && warmup.AtWelcome);
            Assert.AreEqual(-1, warmup.CueMidi, "no bar lit on the welcome card");
            Assert.IsFalse(Strike(warmup, _config.WarmupStrikeMidi), "strikes don't count yet");
            warmup.Skip();
            Assert.IsTrue(warmup.AtWelcome, "Skip step isn't on the welcome card");
            warmup.StartTour();
            Assert.IsFalse(warmup.AtWelcome);
            Assert.AreEqual(WarmupStep.Strike, warmup.Step);
            Assert.AreEqual(_config.WarmupStrikeMidi, warmup.CueMidi);

            WarmupModel skipped = Begin(welcome: true);
            skipped.End();
            Assert.IsFalse(skipped.IsActive, "Skip tour ends it");
        }

        [Test]
        public void Step1_TheGlowingBar_ThenTheCueMovesOn()
        {
            WarmupModel warmup = Begin();
            Assert.AreEqual(WarmupStep.Strike, warmup.Step);
            Assert.AreEqual(1, warmup.StepNumber);
            Assert.AreEqual(_config.WarmupStrikeMidi, warmup.CueMidi);
            Assert.IsFalse(Strike(warmup, _config.WarmupStrikeMidi + 2));
            Assert.IsFalse(warmup.Celebrating, "another bar just sounds");
            Assert.IsTrue(Strike(warmup, _config.WarmupStrikeMidi), "it counts (the cue pops)");
            Celebrate(warmup, WarmupStep.Follow);
            Assert.AreNotEqual(_config.WarmupStrikeMidi, warmup.CueMidi,
                "the playtest: step 2 must not start on step 1's bar, or the cue looks stuck");
        }

        [Test]
        public void Step2_FollowTheLights()
        {
            WarmupModel warmup = SkipTo(Begin(), WarmupStep.Follow);
            int[] tune = _config.WarmupTune;
            Assert.AreEqual(tune[1], warmup.AheadMidi(1), "the look-ahead, like a lesson's");
            for (int i = 0; i < tune.Length; i++)
            {
                Assert.AreEqual(tune[i], warmup.CueMidi);
                Assert.IsFalse(Strike(warmup, tune[i] + 1));
                Assert.AreEqual(i, warmup.TuneIndex, "a wrong bar waits");
                Assert.IsTrue(Strike(warmup, tune[i]));
            }

            Celebrate(warmup, WarmupStep.SoftLoud);
        }

        [Test]
        public void Step3_SoftAndLoud_EitherOrder()
        {
            WarmupModel warmup = SkipTo(Begin(), WarmupStep.SoftLoud);
            int bar = _config.WarmupSoftLoudMidi;
            Assert.IsTrue(Strike(warmup, bar, strength: 0.9f));
            Assert.IsTrue(warmup.LoudDone);
            Assert.AreEqual(0.9f, warmup.LastStrength);
            Assert.IsFalse(Strike(warmup, bar + 1, strength: 0.1f));
            Assert.IsFalse(warmup.SoftDone, "only on the glowing bar");
            Assert.IsFalse(Strike(warmup, bar, strength: (_config.WarmupSoftMax + _config.WarmupLoudMin) * 0.5f));
            Assert.IsFalse(warmup.Celebrating, "a medium strike is neither");
            Assert.IsTrue(Strike(warmup, bar, strength: 0.1f));
            Celebrate(warmup, WarmupStep.Roll);
        }

        [Test]
        public void Step3_WithinABeginnersReach()
        {
            // The playtest: "loud" used to need the Hard sample layer, about 3 m/s with the default soft mallets.
            var strikes = AssetDatabase.LoadAssetAtPath<StrikeConfig>("Assets/Config/StrikeConfig.asset");
            var config = AssetDatabase.LoadAssetAtPath<DemoConfig>(SetupSongs.DemoConfigPath);
            Assert.LessOrEqual(StrikeDetector.Velocity01(0.9f, strikes), config.WarmupSoftMax, "a gentle 0.9 m/s tap is soft");
            Assert.GreaterOrEqual(StrikeDetector.Velocity01(2.2f, strikes), config.WarmupLoudMin, "a firm 2.2 m/s swing is loud");
            Assert.LessOrEqual(config.WarmupRollStrikes, 4, "a short roll");
            Assert.GreaterOrEqual(config.WarmupRollGap, 0.4f, "at a beginner's pace");
        }

        [Test]
        public void Step4_Roll_AlternatingMallets_AGapOrTheSameMalletStartsOver()
        {
            WarmupModel warmup = SkipTo(Begin(), WarmupStep.Roll);
            int bar = _config.WarmupRollMidi;
            Strike(warmup, bar, Hand.Left);
            warmup.Tick(0.1f);
            Strike(warmup, bar, Hand.Right);
            Assert.AreEqual(2, warmup.RollCount);
            warmup.Tick(0.1f);
            Strike(warmup, bar, Hand.Right);
            Assert.AreEqual(1, warmup.RollCount, "the same mallet twice starts over");
            warmup.Tick(_config.WarmupRollGap + 0.05f);
            Assert.AreEqual(0, warmup.RollCount, "a pause starts over");

            Hand hand = Hand.Left;
            for (int i = 0; i < _config.WarmupRollStrikes; i++)
            {
                Strike(warmup, bar, hand);
                hand = hand == Hand.Left ? Hand.Right : Hand.Left;
                warmup.Tick(0.08f);
            }

            Assert.AreEqual(WarmupStep.Roll, warmup.Step, "celebrating, then the next step");
            Celebrate(warmup, WarmupStep.Slide);
        }

        [Test]
        public void Step5_ASlideEachWay_OrSkippedWhenTheMarimbaCantSlide()
        {
            WarmupModel warmup = SkipTo(Begin(), WarmupStep.Slide);
            Assert.AreEqual(-1, warmup.CueMidi, "no bar to strike");
            warmup.OnSlide(+1);
            warmup.OnSlide(+1);
            Assert.IsTrue(warmup.SlidUp);
            Assert.IsFalse(warmup.Celebrating, "and back");
            warmup.OnSlide(-1);
            Celebrate(warmup, WarmupStep.Loop);

            WarmupModel compact = Begin(canSlide: false);
            for (int i = 0; i < 4; i++) compact.Skip();
            Assert.AreEqual(WarmupStep.Loop, compact.Step, "skipped where the marimba can't slide");

            WarmupModel changed = SkipTo(Begin(), WarmupStep.Slide);
            changed.SetCanSlide(false);
            Assert.AreEqual(WarmupStep.Loop, changed.Step, "a size change during the step skips it too");
        }

        [Test]
        public void Step6_ALoopPlayedBackInFull()
        {
            WarmupModel warmup = SkipTo(Begin(), WarmupStep.Loop);
            warmup.TickLoop(LoopState.Armed, 0, 0.0, 1f);
            warmup.TickLoop(LoopState.Recording, 1, 0.0, 1f);
            Assert.AreEqual(0f, warmup.LoopHeard, "recording isn't playing back");
            for (int i = 0; i < 3; i++) warmup.TickLoop(LoopState.Playing, 1, 2.0, 0.5f);
            Assert.AreEqual(0.75f, warmup.LoopHeard, 1e-4f);
            Assert.IsFalse(warmup.Celebrating);
            warmup.TickLoop(LoopState.Playing, 1, 2.0, 0.5f);
            Celebrate(warmup, WarmupStep.Beat);
        }

        [Test]
        public void AppSteps_ABeat_TheMenu_NoteNames_AScale_AWorld_Songs_ThenTheEndCard()
        {
            WarmupModel warmup = SkipTo(Begin(), WarmupStep.Beat);
            warmup.OnMenuOpened();
            Assert.IsFalse(warmup.Celebrating, "each app step waits for its own action");
            warmup.OnBeat(false);
            Assert.IsFalse(warmup.Celebrating, "the plain click isn't a beat");
            warmup.OnBeat(true);
            Celebrate(warmup, WarmupStep.Menu);

            warmup.OnMenuOpened();
            Celebrate(warmup, WarmupStep.NoteNames);
            Assert.IsTrue(WarmupModel.IsMenuStep(warmup.Step), "done in the menu: the tour card says how");
            warmup.OnNoteLabels();
            Celebrate(warmup, WarmupStep.Scale);

            warmup.OnScale(false);
            Assert.IsFalse(warmup.Celebrating, "highlighting has to be on");
            warmup.OnScale(true);
            Celebrate(warmup, WarmupStep.World);

            warmup.OnWorldChosen();
            Celebrate(warmup, WarmupStep.Songs);
            warmup.OnSongsOpened();
            Celebrate(warmup, WarmupStep.Done);
            Assert.AreEqual(WarmupModel.StepCount, warmup.StepNumber, "the end card");
            Assert.IsTrue(warmup.IsActive, "until Play freely, Learn a song or End tour");
        }

        [Test]
        public void SkipStep_EveryStep_ToTheEndCard_End()
        {
            WarmupModel warmup = Begin();
            for (int i = 0; i < WarmupModel.StepCount; i++) warmup.Skip();
            Assert.AreEqual(WarmupStep.Done, warmup.Step);
            warmup.Skip();
            Assert.AreEqual(WarmupStep.Done, warmup.Step);
            warmup.End();
            Assert.IsFalse(warmup.IsActive);
            Assert.IsFalse(Strike(warmup, _config.WarmupStrikeMidi));
            Assert.AreEqual(-1, warmup.CueMidi);
        }

        [Test]
        public void Steps_UseBarsOnEveryMarimba()
        {
            var config = AssetDatabase.LoadAssetAtPath<DemoConfig>(SetupSongs.DemoConfigPath);
            Assert.AreEqual(DemoConfig.CurrentVersion, config.Version, "SetupTour moved the asset on");
            Assert.AreNotEqual(config.WarmupTune[0], config.WarmupStrikeMidi, "step 1's bar isn't the tune's first");
            foreach (RangePreset preset in System.Enum.GetValues(typeof(RangePreset)))
            {
                int low = preset.LowMidi(), high = preset.HighMidi();
                Assert.That(config.WarmupStrikeMidi, Is.InRange(low, high), preset.ToString());
                Assert.That(config.WarmupSoftLoudMidi, Is.InRange(low, high), preset.ToString());
                Assert.That(config.WarmupRollMidi, Is.InRange(low, high), preset.ToString());
                foreach (int midi in config.WarmupTune) Assert.That(midi, Is.InRange(low, high), preset.ToString());
            }

            Assert.AreEqual(5, config.WarmupTune.Length, "a five-note tune");
        }

        [Test]
        public void Warmup_NoAllocations()
        {
            WarmupModel warmup = Begin();
            Assert.That(() =>
            {
                warmup.OnStrike(61, Hand.Left, 0.2f);
                warmup.OnSlide(1);
                warmup.OnBeat(true);
                warmup.OnScale(true);
                warmup.TickLoop(LoopState.Empty, 0, 0.0, 0.016f);
                warmup.Tick(0.016f);
                _ = warmup.CueMidi + warmup.AheadMidi(1);
            }, Is.Not.AllocatingGCMemory());
        }
    }
}
