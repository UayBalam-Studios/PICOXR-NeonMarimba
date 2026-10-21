using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Tests.Fakes;
using UayBalam.NeonMarimba.UI;

namespace UayBalam.NeonMarimba.Tests
{
    public class GameFlowTests
    {
        TestConfigs _configs;

        [SetUp]
        public void SetUp() => _configs = new TestConfigs();

        [TearDown]
        public void TearDown() => _configs.Dispose();

        [Test]
        public void FirstRun_SafetyThenCalibrateThenPlayWithSelect()
        {
            var settings = new SettingsModel(null, _configs.Rules);
            var flow = new GameFlow(settings, new ProgressService(null));
            var states = new List<FlowState>();
            flow.StateChanged += (from, to) => states.Add(to);

            Assert.AreEqual(FlowState.Safety, flow.State);
            Assert.IsFalse(flow.AllowsPlayInput);

            flow.AcceptSafety(false);
            Assert.AreEqual(FlowState.Calibrate, flow.State);
            Assert.IsTrue(settings.SafetyNoticeSeen);

            Assert.IsFalse(flow.CompleteCalibration(), "Done needs a height");
            settings.PlayHeight = 0.9f;
            Assert.IsTrue(flow.CompleteCalibration());

            Assert.AreEqual(FlowState.Play, flow.State);
            Assert.IsTrue(flow.AllowsPlayInput);
            Assert.IsTrue(settings.CalibrationDone);
            Assert.IsTrue(flow.SelectPending, "the first calibration opens the world-select panel");
            CollectionAssert.AreEqual(new[] { FlowState.Calibrate, FlowState.Play }, states);

            flow.ConsumeSelect();
            Assert.IsFalse(flow.SelectPending);
        }

        [Test]
        public void LaterRun_PlayDirect_LastScenario()
        {
            var settings = new SettingsModel(null, _configs.Rules) { SafetyNoticeSeen = true, CalibrationDone = true, PlayHeight = 0.95f };
            var progress = new ProgressService(null);
            progress.RecordScenario(ScenarioId.Selva);

            var flow = new GameFlow(settings, progress);
            Assert.AreEqual(FlowState.Play, flow.State, "no safety or calibration");
            Assert.AreEqual(ScenarioId.Selva, flow.BootScenario);
            Assert.IsFalse(flow.SelectPending);

            flow.BeginAdjust();
            Assert.AreEqual(FlowState.Calibrate, flow.State);
            Assert.IsTrue(flow.CompleteCalibration());
            Assert.AreEqual(FlowState.Play, flow.State);
            Assert.IsFalse(flow.SelectPending, "recalibrating doesn't reopen the select panel");
        }

        [Test]
        public void UseCalm_SetsCalm()
        {
            var settings = new SettingsModel(null, _configs.Rules);
            Assert.AreEqual(ReactivityLevel.Standard, settings.Reactivity);

            var flow = new GameFlow(settings, new ProgressService(null));
            flow.AcceptSafety(true);

            Assert.AreEqual(ReactivityLevel.Calm, settings.Reactivity);
            Assert.IsTrue(settings.SafetyNoticeSeen);
            Assert.AreEqual(FlowState.Calibrate, flow.State);
        }
    }
}
