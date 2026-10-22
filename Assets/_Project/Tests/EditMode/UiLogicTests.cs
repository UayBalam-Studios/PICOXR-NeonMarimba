using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Tests.Fakes;
using UayBalam.NeonMarimba.UI;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class ButtonStateModelTests
    {
        static readonly ButtonMetrics Metrics = new ButtonMetrics(10f, 2f, 1f);

        [Test]
        public void Hover_Lift2mm_RingOn()
        {
            ButtonVisualState rest = ButtonStateModel.Evaluate(true, false, false, Metrics);
            Assert.AreEqual(0f, rest.FaceOffset);
            Assert.AreEqual(10f, rest.BaseOffset, "the hard base sits 10 mm below the face");
            Assert.IsFalse(rest.RingVisible);

            ButtonVisualState hover = ButtonStateModel.Evaluate(true, true, false, Metrics);
            Assert.AreEqual(2f, hover.FaceOffset, "the face lifts 2 mm");
            Assert.AreEqual(12f, hover.BaseOffset);
            Assert.IsTrue(hover.RingVisible);
            Assert.IsTrue(hover.BaseVisible);
        }

        [Test]
        public void Pressed_Base1mm()
        {
            ButtonVisualState pressed = ButtonStateModel.Evaluate(true, true, true, Metrics);
            Assert.AreEqual(1f, pressed.BaseOffset, "the face drops onto its base");
            Assert.AreEqual(-9f, pressed.FaceOffset);
            Assert.IsTrue(pressed.BaseVisible);
        }

        [Test]
        public void Disabled_NoBase()
        {
            ButtonVisualState disabled = ButtonStateModel.Evaluate(false, true, true, Metrics);
            Assert.IsTrue(disabled.Disabled);
            Assert.IsFalse(disabled.BaseVisible);
            Assert.IsFalse(disabled.RingVisible);
            Assert.AreEqual(0f, disabled.FaceOffset);
        }
    }

    public class PanelPlacementTests
    {
        [Test]
        public void Select_1_5mAlongInstrumentForward()
        {
            var head = new Vector3(0.3f, 1.62f, -0.2f);
            Vector3 instrumentForward = Quaternion.Euler(10f, 90f, 0f) * Vector3.forward; // a slight tilt is ignored
            Pose pose = PanelPlacement.AlongForward(head, instrumentForward, 1.5f, 0.05f);

            Assert.AreEqual(head.x + 1.5f, pose.position.x, 1e-4f);
            Assert.AreEqual(head.z, pose.position.z, 1e-4f);
            Assert.AreEqual(1.67f, pose.position.y, 1e-4f, "eye height + 0.05");
            Assert.AreEqual(0f, Vector3.Angle(pose.rotation * Vector3.forward, Vector3.right), 1e-3f, "faces along the instrument");
            Assert.AreEqual(0f, Vector3.Angle(pose.rotation * Vector3.up, Vector3.up), 1e-3f, "upright");
        }

        [Test]
        public void Pause_1_2mYawOnly()
        {
            var head = new Vector3(0f, 1.5f, 0f);
            Pose pose = PanelPlacement.AheadOfHead(head, 180f, 1.2f, -0.15f);

            Assert.AreEqual(0f, pose.position.x, 1e-4f);
            Assert.AreEqual(-1.2f, pose.position.z, 1e-4f, "1.2 m along the head's yaw");
            Assert.AreEqual(1.35f, pose.position.y, 1e-4f, "0.15 below eye height");
            Assert.AreEqual(0f, Vector3.Angle(pose.rotation * Vector3.up, Vector3.up), 1e-3f, "yaw only: no pitch or roll");
            Assert.AreEqual(0f, Vector3.Angle(pose.rotation * Vector3.forward, Vector3.back), 1e-3f);
        }
    }

    public class CalibrationModelTests
    {
        static CalibrationModel Create() => new CalibrationModel(1.0f, 0.016f, 0.55f, 1.25f);

        [Test]
        public void Hold1s_SetsMeanHeightMinusRadius()
        {
            CalibrationModel model = Create();
            bool done = false;
            for (int i = 0; i < 10; i++)
            {
                float y = i % 2 == 0 ? 0.90f : 1.00f; // mean 0.95
                done |= model.Tick(true, true, y, 0.1f);
                if (i < 9) Assert.IsFalse(done, "not before 1 s");
            }

            Assert.IsTrue(done);
            Assert.IsTrue(model.HasHeight);
            Assert.AreEqual(0.95f - 0.016f, model.Height, 1e-4f);
            Assert.AreEqual(1f, model.Progress01);
            Assert.IsFalse(model.Tick(true, true, 1.2f, 0.1f), "holding on doesn't fire again");
        }

        [Test]
        public void ReleaseEarly_NoChange()
        {
            CalibrationModel model = Create();
            for (int i = 0; i < 6; i++) model.Tick(true, true, 0.9f, 0.1f);
            Assert.AreEqual(0.6f, model.Progress01, 1e-4f);

            Assert.IsFalse(model.Tick(false, true, 0.9f, 0.1f));
            Assert.IsFalse(model.HasHeight);
            Assert.AreEqual(0f, model.Progress01, "the hold starts over");

            for (int i = 0; i < 6; i++) model.Tick(true, true, 0.9f, 0.1f);
            model.Tick(true, false, 0.9f, 0.1f); // the mallets went untracked
            Assert.IsFalse(model.HasHeight);
        }

        [Test]
        public void Clamped()
        {
            CalibrationModel model = Create();
            for (int i = 0; i < 11; i++) model.Tick(true, true, 2.0f, 0.1f);
            Assert.AreEqual(1.25f, model.Height, "HeightMax");

            model.Reset();
            for (int i = 0; i < 11; i++) model.Tick(true, true, 0.1f, 0.1f);
            Assert.AreEqual(0.55f, model.Height, "HeightMin");
        }
    }

    public class NoticeQueueTests
    {
        [Test]
        public void NewerReplacesOlder()
        {
            var notices = new NoticeQueue(1.5f, 0.2f);
            notices.Post(NoticeKind.Height, 0.94f);
            notices.Tick(1.0f);
            int version = notices.Version;

            notices.Post(NoticeKind.Recentered);
            Assert.AreEqual(NoticeKind.Recentered, notices.Kind);
            Assert.AreEqual(version + 1, notices.Version);
            Assert.AreEqual(0f, notices.Alpha, "the new notice fades in from the start");
            notices.Tick(1.0f);
            Assert.IsTrue(notices.Visible, "its own 1.5 s, not what was left of the old one");
        }

        [Test]
        public void ExpiresAfter1_5s()
        {
            var notices = new NoticeQueue(1.5f, 0.2f);
            notices.Post(NoticeKind.Calibrated);
            notices.Tick(0.1f);
            Assert.AreEqual(0.5f, notices.Alpha, 1e-4f, "fading in");
            notices.Tick(0.5f);
            Assert.AreEqual(1f, notices.Alpha, 1e-4f);
            notices.Tick(0.8f); // 1.4 s
            Assert.IsTrue(notices.Visible);
            Assert.AreEqual(0.5f, notices.Alpha, 1e-3f, "fading out");
            notices.Tick(0.11f);
            Assert.IsFalse(notices.Visible);
            Assert.AreEqual(0f, notices.Alpha);
        }
    }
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
