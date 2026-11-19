using NUnit.Framework;
using UayBalam.NeonMarimba.Audio;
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
    /// The first-run warm-up (GM-33): each step's check — the cued bar, the five-note tune, soft and loud by sample layer,
    /// the roll's alternation and gap, a slide each way or the skip where the marimba can't slide, the loop played back —
    /// "Nice!" between steps, Skip step, End, and no allocations.
    /// </summary>
    public class WarmupTests
    {
        DemoConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<DemoConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        WarmupModel Begin(bool canSlide = true)
        {
            var warmup = new WarmupModel(_config);
            warmup.Begin(canSlide);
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

        static void Strike(WarmupModel warmup, int midi, Hand hand = Hand.Right, bool soft = false, bool loud = false, float strength = 0.5f) =>
            warmup.OnStrike(midi, hand, soft, loud, strength);

        [Test]
        public void Step1_TheGlowingBar()
        {
            WarmupModel warmup = Begin();
            Assert.AreEqual(WarmupStep.Strike, warmup.Step);
            Assert.AreEqual(1, warmup.StepNumber);
            Assert.AreEqual(_config.WarmupStrikeMidi, warmup.CueMidi);
            Strike(warmup, _config.WarmupStrikeMidi + 2);
            Assert.IsFalse(warmup.Celebrating, "another bar just sounds");
            Strike(warmup, _config.WarmupStrikeMidi);
            Celebrate(warmup, WarmupStep.Follow);
        }

        [Test]
        public void Step2_FollowTheLights()
        {
            WarmupModel warmup = Begin();
            warmup.Skip();
            Assert.AreEqual(WarmupStep.Follow, warmup.Step);
            int[] tune = _config.WarmupTune;
            Assert.AreEqual(tune[1], warmup.AheadMidi(1), "the look-ahead, like a lesson's");
            for (int i = 0; i < tune.Length; i++)
            {
                Assert.AreEqual(tune[i], warmup.CueMidi);
                Strike(warmup, tune[i] + 1);
                Assert.AreEqual(i, warmup.TuneIndex, "a wrong bar waits");
                Strike(warmup, tune[i]);
            }

            Celebrate(warmup, WarmupStep.SoftLoud);
        }

        [Test]
        public void Step3_SoftAndLoud_ByTheSampleLayer_EitherOrder()
        {
            WarmupModel warmup = Begin();
            warmup.Skip();
            warmup.Skip();
            Assert.AreEqual(WarmupStep.SoftLoud, warmup.Step);
            int bar = _config.WarmupSoftLoudMidi;
            Strike(warmup, bar, loud: true, strength: 0.9f);
            Assert.IsTrue(warmup.LoudDone);
            Assert.AreEqual(0.9f, warmup.LastStrength);
            Strike(warmup, bar + 1, soft: true);
            Assert.IsFalse(warmup.SoftDone, "only on the glowing bar");
            Strike(warmup, bar, strength: 0.5f);
            Assert.IsFalse(warmup.Celebrating, "a medium strike is neither");
            Strike(warmup, bar, soft: true, strength: 0.1f);
            Celebrate(warmup, WarmupStep.Roll);

            var strikes = AssetDatabase.LoadAssetAtPath<StrikeConfig>("Assets/Config/StrikeConfig.asset");
            Assert.AreEqual(SampleLayer.Soft, VoiceAllocator.SelectLayer(0.05f, MalletHardness.Medium, strikes), "a gentle tap is soft");
            Assert.AreEqual(SampleLayer.Hard, VoiceAllocator.SelectLayer(0.95f, MalletHardness.Medium, strikes), "a hard swing is loud");
        }

        [Test]
        public void Step4_Roll_AlternatingMallets_AGapOrTheSameMalletStartsOver()
        {
            WarmupModel warmup = Begin();
            for (int i = 0; i < 3; i++) warmup.Skip();
            Assert.AreEqual(WarmupStep.Roll, warmup.Step);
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
            WarmupModel warmup = Begin();
            for (int i = 0; i < 4; i++) warmup.Skip();
            Assert.AreEqual(WarmupStep.Slide, warmup.Step);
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

            WarmupModel changed = Begin();
            for (int i = 0; i < 4; i++) changed.Skip();
            changed.SetCanSlide(false);
            Assert.AreEqual(WarmupStep.Loop, changed.Step, "a size change during the step skips it too");
        }

        [Test]
        public void Step6_ALoopPlayedBackInFull_ThenTheEndCard()
        {
            WarmupModel warmup = Begin();
            for (int i = 0; i < 5; i++) warmup.Skip();
            Assert.AreEqual(WarmupStep.Loop, warmup.Step);
            warmup.TickLoop(LoopState.Armed, 0, 0.0, 1f);
            warmup.TickLoop(LoopState.Recording, 1, 0.0, 1f);
            Assert.AreEqual(0f, warmup.LoopHeard, "recording isn't playing back");
            for (int i = 0; i < 3; i++) warmup.TickLoop(LoopState.Playing, 1, 2.0, 0.5f);
            Assert.AreEqual(0.75f, warmup.LoopHeard, 1e-4f);
            Assert.IsFalse(warmup.Celebrating);
            warmup.TickLoop(LoopState.Playing, 1, 2.0, 0.5f);
            Celebrate(warmup, WarmupStep.Done);
            Assert.AreEqual(WarmupModel.StepCount, warmup.StepNumber, "the end card");
            Assert.IsTrue(warmup.IsActive, "until Play freely or Learn a song");
        }

        [Test]
        public void SkipStep_FromTheLast_ToTheEndCard_End()
        {
            WarmupModel warmup = Begin();
            for (int i = 0; i < 6; i++) warmup.Skip();
            Assert.AreEqual(WarmupStep.Done, warmup.Step);
            warmup.Skip();
            Assert.AreEqual(WarmupStep.Done, warmup.Step);
            warmup.End();
            Assert.IsFalse(warmup.IsActive);
            Strike(warmup, _config.WarmupStrikeMidi);
            Assert.AreEqual(-1, warmup.CueMidi);
        }

        [Test]
        public void Steps_UseBarsWithinCompact()
        {
            var config = AssetDatabase.LoadAssetAtPath<DemoConfig>(SetupSongs.DemoConfigPath);
            int low = RangePreset.Compact.LowMidi(), high = RangePreset.Compact.HighMidi();
            Assert.That(config.WarmupStrikeMidi, Is.InRange(low, high));
            Assert.That(config.WarmupSoftLoudMidi, Is.InRange(low, high));
            Assert.That(config.WarmupRollMidi, Is.InRange(low, high));
            Assert.AreEqual(5, config.WarmupTune.Length, "a five-note tune");
            foreach (int midi in config.WarmupTune) Assert.That(midi, Is.InRange(low, high));
        }

        [Test]
        public void Warmup_NoAllocations()
        {
            WarmupModel warmup = Begin();
            Assert.That(() =>
            {
                warmup.OnStrike(61, Hand.Left, true, false, 0.2f);
                warmup.OnSlide(1);
                warmup.TickLoop(LoopState.Empty, 0, 0.0, 0.016f);
                warmup.Tick(0.016f);
                _ = warmup.CueMidi + warmup.AheadMidi(1);
            }, Is.Not.AllocatingGCMemory());
        }
    }
}
