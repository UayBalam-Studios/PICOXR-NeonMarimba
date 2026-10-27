using ByteDance.PICO.XR;
using NUnit.Framework;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Core;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>Phase 12's development tools: frame-time intervals, strike-to-Play() frames, and the experiments file.</summary>
    public class DevToolsTests
    {
        [Test]
        public void FrameStats_ReportsTheInterval()
        {
            var stats = new FrameStats(1f, 1f / 90f);
            bool done = false;
            int frames = 0;
            while (!done)
            {
                frames++;
                done = stats.Add(frames == 10 ? 0.050f : 0.010f);
            }

            Assert.AreEqual(frames, stats.Frames);
            Assert.AreEqual(50f, stats.MaxMs, 1e-3f);
            Assert.AreEqual(1, stats.OverBudget, "only the 50 ms frame is over 11.1 ms + 1 ms");
            Assert.AreEqual((0.050f + (frames - 1) * 0.010f) / frames * 1000f, stats.AverageMs, 1e-3f);
            Assert.IsFalse(stats.Add(0.010f), "the next interval starts empty");
        }

        [Test]
        public void LatencyStats_SameFrameIsZero_LateIsCounted_NeverPlayedIsDropped()
        {
            var stats = new LatencyStats();
            stats.Detected(10);
            stats.Played(10);
            Assert.AreEqual(1, stats.Measured);
            Assert.AreEqual(0, stats.MaxFrames);

            stats.Detected(20); // no clip: never plays
            stats.Detected(200);
            stats.Played(200);
            Assert.AreEqual(2, stats.Measured);
            Assert.AreEqual(0, stats.MaxFrames, "the stale strike from frame 20 was dropped");

            stats.Detected(300);
            stats.Played(302);
            Assert.AreEqual(2, stats.MaxFrames);
        }

        [Test]
        public void DevExperimentSettings_Parse()
        {
            DevExperimentSettings settings = DevExperimentSettings.Parse("{\"PredictionMs\": 10, \"Bloom\": true, \"Foveation\": \"high\"}");
            Assert.AreEqual(10f, settings.PredictionMs);
            Assert.IsTrue(settings.Bloom);
            Assert.IsTrue(settings.TryGetFoveation(out FoveationLevel level));
            Assert.AreEqual(FoveationLevel.High, level);

            DevExperimentSettings empty = DevExperimentSettings.Parse("{}");
            Assert.Less(empty.PredictionMs, 0f, "keeps StrikeConfig's");
            Assert.IsFalse(empty.Bloom);
            Assert.IsFalse(empty.TryGetFoveation(out _));
            Assert.IsFalse(DevExperimentSettings.Parse("{\"Foveation\": \"Ultra\"}").TryGetFoveation(out _));
        }
    }
}
