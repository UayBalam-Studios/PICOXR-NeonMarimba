using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Tests.Fakes;
using UayBalam.NeonMarimba.UI;
using UnityEngine;
using MeshData = UayBalam.NeonMarimba.Scenarios.MeshGen.MeshData;

namespace UayBalam.NeonMarimba.Tests
{
    public class ButtonStateModelTests
    {
        static readonly ButtonMetrics Metrics = new ButtonMetrics(2f, 1f, 0.4f);

        [Test]
        public void Hover_FullHairline_Lift2()
        {
            ButtonVisualState rest = ButtonStateModel.Evaluate(true, false, false, Metrics);
            Assert.AreEqual(0f, rest.Offset);
            Assert.IsFalse(rest.Focused, "the hairline rests at its faint opacity");
            Assert.AreEqual(1f, rest.Opacity);

            ButtonVisualState hover = ButtonStateModel.Evaluate(true, true, false, Metrics);
            Assert.AreEqual(2f, hover.Offset, "lifts 2");
            Assert.IsTrue(hover.Focused, "Presence hairline at 100% with its ring");
            Assert.AreEqual(1f, hover.Opacity);
        }

        [Test]
        public void Pressed_Drop1()
        {
            ButtonVisualState pressed = ButtonStateModel.Evaluate(true, true, true, Metrics);
            Assert.AreEqual(-1f, pressed.Offset, "drops 1 below rest");
            Assert.IsTrue(pressed.Focused);
            Assert.IsFalse(pressed.Disabled);
        }

        [Test]
        public void Disabled_40PercentOpacity()
        {
            ButtonVisualState disabled = ButtonStateModel.Evaluate(false, true, true, Metrics);
            Assert.IsTrue(disabled.Disabled);
            Assert.AreEqual(0.4f, disabled.Opacity);
            Assert.IsFalse(disabled.Focused, "no hover look while disabled");
            Assert.AreEqual(0f, disabled.Offset);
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

        [Test]
        public void Menus_OpenAtEyeLevel_WhateverTheHeight()
        {
            // UI-15 (the playtest: "at the height of the person using the headset"): the center within a few cm of the eyes,
            // for a seated child and a tall standing adult alike.
            var ui = ScriptableObject.CreateInstance<UIConfig>();
            try
            {
                Assert.That(ui.MenuCenterBelowEye, Is.InRange(0f, 0.10f), "centered at eye level (m below the eyes)");
                foreach (float eye in new[] { 1.05f, 1.6f, 1.95f })
                {
                    var head = new Vector3(0.3f, eye, -0.2f);
                    Pose pose = PanelFollow.Place(head, 90f, FollowSettings.For(ui, ui.PauseDistance));
                    Assert.AreEqual(eye - ui.MenuCenterBelowEye, pose.position.y, 1e-4f);
                    Assert.AreEqual(ui.PauseDistance, Vector3.Distance(new Vector3(head.x, 0f, head.z), new Vector3(pose.position.x, 0f, pose.position.z)), 1e-4f);
                    Assert.Greater(pose.position.x, head.x, "ahead along the head's yaw");
                }
            }
            finally
            {
                Object.DestroyImmediate(ui);
            }
        }

        [Test]
        public void Menus_StayStillWhileRead_FollowATurnOrANewHeight_ThenSettle()
        {
            var ui = ScriptableObject.CreateInstance<UIConfig>();
            try
            {
                FollowSettings settings = FollowSettings.For(ui, ui.PauseDistance);
                var head = new Vector3(0f, 1.6f, 0f);
                Pose pose = PanelFollow.Place(head, 0f, settings);
                bool moving = false;

                // A glance and head bob: still.
                Assert.IsFalse(PanelFollow.Step(ref pose, ref moving, head + new Vector3(0.03f, 0.04f, 0f), ui.MenuFollowYaw - 5f, settings, 0.016f));
                Assert.IsFalse(moving);

                // Sitting down: it comes down to the new eye level and stops there.
                Vector3 seated = head + Vector3.down * 0.45f;
                Assert.IsTrue(PanelFollow.Step(ref pose, ref moving, seated, 0f, settings, 0.016f));
                for (int i = 0; i < 300 && moving; i++) PanelFollow.Step(ref pose, ref moving, seated, 0f, settings, 0.016f);
                Assert.IsFalse(moving, "it settles");
                Assert.AreEqual(seated.y - ui.MenuCenterBelowEye, pose.position.y, ui.MenuSettleHeight + 1e-4f);

                // Turning around: it glides around the head, never through it, and ends in front.
                float nearest = float.MaxValue;
                for (int i = 0; i < 400; i++)
                {
                    PanelFollow.Step(ref pose, ref moving, seated, 180f, settings, 0.016f);
                    nearest = Mathf.Min(nearest, Vector2.Distance(new Vector2(pose.position.x, pose.position.z), new Vector2(seated.x, seated.z)));
                }

                Assert.Greater(nearest, ui.PauseDistance * 0.7f, "around the player, not through them");
                Assert.Less(pose.position.z, seated.z - ui.PauseDistance * 0.9f, "in front again");
                Assert.AreEqual(180f, Mathf.Repeat(pose.rotation.eulerAngles.y, 360f), ui.MenuSettleYaw + 0.5f, "facing the same way as the player");
            }
            finally
            {
                Object.DestroyImmediate(ui);
            }
        }

        [Test]
        public void MenuHint_UntilTheMenuWasOpenedEnough_AlwaysAtTheToursMenuStep()
        {
            Assert.IsTrue(MenuHintView.ShouldShow(true, false, true, 0, 3, false));
            Assert.IsTrue(MenuHintView.ShouldShow(true, false, true, 2, 3, false));
            Assert.IsFalse(MenuHintView.ShouldShow(true, false, true, 3, 3, false), "learnt after three opens");
            Assert.IsTrue(MenuHintView.ShouldShow(true, false, true, 9, 3, true), "the tour's Menu step");
            Assert.IsFalse(MenuHintView.ShouldShow(true, true, true, 0, 3, true), "not while paused");
            Assert.IsFalse(MenuHintView.ShouldShow(false, false, true, 0, 3, true), "not in the safety notice or height setup");
            Assert.IsFalse(MenuHintView.ShouldShow(true, false, false, 0, 3, true), "not with the controller untracked");
        }
    }

    public class HeightSetupModelTests
    {
        TestConfigs _configs;
        SettingsModel _settings;

        [SetUp]
        public void SetUp()
        {
            _configs = new TestConfigs();
            _settings = new SettingsModel(null, _configs.Rules);
        }

        [TearDown]
        public void TearDown() => _configs.Dispose();

        HeightSetupModel Create() => new HeightSetupModel(_settings, 0.016f, _configs.Placement.HeightMin, _configs.Placement.HeightMax);

        [Test]
        public void Trigger_PlacesAtMeanMinusRadius()
        {
            HeightSetupModel model = Create();
            Assert.IsFalse(model.TryPlace(false, false, true, 0.95f), "no trigger, no placement");
            Assert.IsFalse(_settings.HasPlayHeight);

            Assert.IsFalse(model.TryPlace(true, true, true, 0.95f), "a trigger aimed at UI is a click");
            Assert.IsFalse(model.TryPlace(true, false, false, 0.95f), "no tracked mallet");
            Assert.IsFalse(_settings.HasPlayHeight);

            Assert.IsTrue(model.TryPlace(true, false, true, 0.95f));
            Assert.AreEqual(0.95f - 0.016f, _settings.PlayHeight, 1e-3f, "the bar tops meet the mallet heads");
        }

        [Test]
        public void Clamped()
        {
            HeightSetupModel model = Create();
            Assert.AreEqual(_configs.Placement.HeightMax, model.HeightFor(2.0f), 1e-5f, "HeightMax");
            Assert.AreEqual(_configs.Placement.HeightMin, model.HeightFor(0.1f), 1e-5f, "HeightMin");

            model.TryPlace(true, false, true, 2.0f);
            Assert.AreEqual(_configs.Placement.HeightMax, _settings.PlayHeight, 1e-5f);
        }

        [Test]
        public void SizeChoice_WritesRange()
        {
            HeightSetupModel model = Create();
            Assert.AreEqual(RangePreset.Standard, model.Size);

            model.ChooseSize(RangePreset.Compact);
            Assert.AreEqual(RangePreset.Compact, _settings.Range);
            model.ChooseSize(RangePreset.Concert);
            Assert.AreEqual(RangePreset.Concert, model.Size);
        }
    }

    public class ScalePreviewTests
    {
        [Test]
        public void CMajorPentatonic_LitBars()
        {
            // Standard (A2–C7): C D E G A in every octave are lit; F, B and the accidentals are dimmed.
            var bars = new PreviewBar[MarimbaPreviewLayout.MaxBars];
            int count = MarimbaPreviewLayout.Build(RangePreset.Standard, new Vector2(852f, 170f), bars);
            int lit = 0;
            for (int i = 0; i < count; i++)
            {
                if (ScalePreview.Lit(bars[i].Midi, true, 0, ScaleType.MajorPentatonic)) lit++;
            }

            Assert.AreEqual(22, lit, "C D E G A across 52 bars");
            Assert.IsTrue(ScalePreview.Lit(60, true, 0, ScaleType.MajorPentatonic), "C4");
            Assert.IsFalse(ScalePreview.Lit(65, true, 0, ScaleType.MajorPentatonic), "F4");
            Assert.IsFalse(ScalePreview.Lit(61, true, 0, ScaleType.MajorPentatonic), "C#4");
            Assert.IsTrue(ScalePreview.Lit(65, false, 0, ScaleType.MajorPentatonic), "every bar is lit while the highlight is off");
            Assert.AreEqual("C major pentatonic", new ScaleTexts().Title(0, ScaleType.MajorPentatonic));
            Assert.AreEqual("Preview · Standard · 52 bars", ScalePreview.SizeLine(RangePreset.Standard));
        }

        [Test]
        public void Labels_UseSharps()
        {
            Assert.AreEqual("F\u266F", ScalePreview.Label(NoteLabelMode.Letters, 6));
            Assert.AreEqual("Sol\u266F", ScalePreview.Label(NoteLabelMode.Solfege, 8));
            Assert.AreEqual(string.Empty, ScalePreview.Label(NoteLabelMode.Off, 0));
            Assert.AreEqual("A\u266F blues", new ScaleTexts().Title(10, ScaleType.Blues));
            Assert.AreEqual("Si", ScalePreview.Label(NoteLabelMode.Solfege, 11, true), "Spanish and Chinese");
            Assert.AreEqual("Ti", ScalePreview.Label(NoteLabelMode.Solfege, 11));
        }
    }

    public class MarimbaPreviewLayoutTests
    {
        [TestCase(RangePreset.Compact, 37)]
        [TestCase(RangePreset.Standard, 52)]
        [TestCase(RangePreset.Concert, 61)]
        public void WholeMarimba_FitsArea_NaturalsBelowAccidentals(RangePreset range, int expected)
        {
            var area = new Vector2(852f, 170f);
            var bars = new PreviewBar[MarimbaPreviewLayout.MaxBars];
            int count = MarimbaPreviewLayout.Build(range, area, bars);
            Assert.AreEqual(expected, count, "every bar of the size");

            float lastNaturalX = -1f;
            for (int i = 0; i < count; i++)
            {
                PreviewBar bar = bars[i];
                Rect r = bar.Rect;
                Assert.GreaterOrEqual(r.xMin, 0f);
                Assert.LessOrEqual(r.xMax, area.x + 0.01f);
                Assert.GreaterOrEqual(r.yMin, 0f);
                Assert.LessOrEqual(r.yMax, area.y + 0.01f);
                if (i > 0) Assert.AreEqual(bars[i - 1].Midi + 1, bar.Midi, "low to high, chromatic");
                Assert.AreEqual(NoteMath.IsAccidental(bar.Midi), bar.Accidental);
                if (bar.Accidental)
                {
                    Assert.AreEqual(0f, r.yMin, 1e-4f, "accidentals along the top");
                }
                else
                {
                    Assert.AreEqual(area.y, r.yMax, 1e-3f, "naturals along the bottom");
                    Assert.Greater(r.xMin, lastNaturalX);
                    lastNaturalX = r.xMin;
                }
            }

            Assert.Greater(bars[0].Rect.height, bars[count - 1].Rect.height, "graduated: low bars are longer");
        }
    }

    public class SidePanelPoseTests
    {
        // MarimbaHardware.front_fascia: its lip reaches 3 cm in front of the naturals' front edge, the marimba's nearest
        // point to the player.
        const float FasciaLip = 0.03f;

        /// <summary>
        /// UI-08 / UI-12: the looper console and the RESONADOR stand beside the player, straight out to the side when the
        /// marimba leaves room, else swung back just enough; never past the fascia, at every distance; facing the player.
        /// </summary>
        [Test]
        public void BesideThePlayer_ClearOfTheMarimba_FacingThem([Values(true, false)] bool looper,
            [Values(-1f, 1f)] float side, [Values(0, 1, 2)] int distanceIndex)
        {
            var placement = ScriptableObject.CreateInstance<PlacementConfig>();
            var ui = ScriptableObject.CreateInstance<UIConfig>();
            try
            {
                float distance = distanceIndex == 0 ? placement.DistanceMin : distanceIndex == 1 ? placement.DistanceDefault : placement.DistanceMax;
                Vector2 size = looper ? ui.LooperSize * ui.LooperScale : ui.ResonadorSize * ui.ResonadorScale;
                float radius = looper ? ui.LooperRadius : ui.ResonadorRadius;
                float clear = looper ? ui.LooperFrontClear : ui.ResonadorFrontClear;
                float tilt = looper ? ui.LooperTilt : ui.ResonadorTilt;
                Pose pose = SidePanelPose.BesidePlayer(distance, side, size, radius, clear, 0.1f, tilt);
                Assert.GreaterOrEqual(clear - FasciaLip, 0.04f, "4 cm or more between the panel and the fascia");

                float nearest = float.MinValue;
                for (int corner = 0; corner < 4; corner++)
                {
                    var local = new Vector3((corner & 1) == 0 ? -0.5f : 0.5f, (corner & 2) == 0 ? -0.5f : 0.5f, 0f);
                    Vector3 p = pose.position + pose.rotation * Vector3.Scale(local, size);
                    nearest = Mathf.Max(nearest, p.z);
                }

                Assert.LessOrEqual(nearest, -clear + 1e-4f, "clear of the marimba");
                var fromPlayer = new Vector2(pose.position.x, pose.position.z + distance);
                Assert.AreEqual(radius, fromPlayer.magnitude, 1e-4f, "at its radius from the player");
                Assert.Greater(pose.position.x * side, 0f, "on its side");
                float angle = Vector2.Angle(Vector2.up, fromPlayer);
                if (distance - clear >= size.x * 0.5f) Assert.AreEqual(90f, angle, 0.01f, "straight out to the side");
                else Assert.AreEqual(-clear, nearest, 1e-4f, "swung back just enough");
                Assert.LessOrEqual(angle, 115f, "still a turn to the side");

                Vector3 facing = pose.rotation * Vector3.back;
                Assert.Greater(Vector2.Dot(new Vector2(facing.x, facing.z).normalized, -fromPlayer.normalized), 0.999f, "faces the player");
            }
            finally
            {
                Object.DestroyImmediate(placement);
                Object.DestroyImmediate(ui);
            }
        }
    }

    public class ResonadorFormatTests
    {
        [Test]
        public void Readouts_0To99()
        {
            var buffer = new char[2];
            Assert.AreEqual(0, ResonadorFormat.Readout(-1f));
            Assert.AreEqual(99, ResonadorFormat.Readout(1f));
            Assert.AreEqual(99, ResonadorFormat.Readout(3f));
            Assert.AreEqual(50, ResonadorFormat.Readout(0.505f));

            Assert.AreEqual(1, ResonadorFormat.Write(7, buffer));
            Assert.AreEqual('7', buffer[0]);
            Assert.AreEqual(2, ResonadorFormat.Write(92, buffer));
            Assert.AreEqual("92", new string(buffer, 0, 2));
        }

        [Test]
        public void NoAllocations()
        {
            var buffer = new char[2];
            int total = 0;
            ResonadorFormat.Write(ResonadorFormat.Readout(0.5f), buffer); // warm up
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) total += ResonadorFormat.Write(ResonadorFormat.Readout(i / 1000f), buffer);
            long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.Greater(total, 0);
            Assert.AreEqual(0, allocated, "the 30 Hz refresh allocates nothing");
        }
    }

    public class HeightGhostBuilderTests
    {
        [Test]
        public void DashesOutlineEveryBar()
        {
            using var configs = new TestConfigs();
            InstrumentLayout layout = InstrumentLayout.Build(configs.Instrument, RangePreset.Compact);
            var data = new MeshData();
            HeightGhostBuilder.Build(layout, 0.03f, 0.02f, 0.004f, data);

            Assert.GreaterOrEqual(data.TriangleCount, layout.BarCount * 8, "at least one dash per edge, two triangles each");
            Assert.AreEqual(data.VertexCount / 2, data.TriangleCount, "quads only");
            foreach (Vector3 v in data.Vertices)
            {
                Assert.GreaterOrEqual(v.z, layout[0].FrontZ - 0.01f);
                Assert.Greater(v.y, -0.001f, "on or above the bar tops");
            }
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
        public void FirstRun_SafetyThenHeightSetupThenPlay()
        {
            var settings = new SettingsModel(null, _configs.Rules);
            var flow = new GameFlow(settings, new ProgressService(null));
            var states = new List<FlowState>();
            flow.StateChanged += (from, to) => states.Add(to);

            Assert.AreEqual(FlowState.Safety, flow.State);
            Assert.IsFalse(flow.AllowsPlayInput);

            flow.AcceptSafety(false);
            Assert.AreEqual(FlowState.HeightSetup, flow.State);
            Assert.IsTrue(settings.SafetyNoticeSeen);

            Assert.IsFalse(flow.CompleteHeightSetup(), "placing needs a height");
            settings.PlayHeight = 0.9f;
            Assert.IsTrue(flow.CompleteHeightSetup());

            Assert.AreEqual(FlowState.Play, flow.State);
            Assert.IsTrue(flow.AllowsPlayInput);
            Assert.IsTrue(settings.CalibrationDone);
            CollectionAssert.AreEqual(new[] { FlowState.HeightSetup, FlowState.Play }, states);
            Assert.IsFalse(flow.MenuAtLaunch, "a first launch goes into the warm-up, not the menu (GM-33)");
        }

        [Test]
        public void MenuAtLaunch_OnlyWhenTheLaunchStartsInPlay()
        {
            var played = new SettingsModel(null, _configs.Rules) { SafetyNoticeSeen = true, CalibrationDone = true, PlayHeight = 0.95f };
            var unplaced = new SettingsModel(null, _configs.Rules) { SafetyNoticeSeen = true };

            Assert.IsTrue(new GameFlow(played, new ProgressService(null)).MenuAtLaunch, "UI-05: later launches open with the menu");
            Assert.IsFalse(new GameFlow(unplaced, new ProgressService(null)).MenuAtLaunch, "the height setup comes first");

            var flow = new GameFlow(played, new ProgressService(null));
            flow.BeginAdjust();
            Assert.IsTrue(flow.MenuAtLaunch, "fixed for the launch");
        }

        [Test]
        public void LaterRun_PlayDirect_LastScenario()
        {
            var settings = new SettingsModel(null, _configs.Rules) { SafetyNoticeSeen = true, CalibrationDone = true, PlayHeight = 0.95f };
            var progress = new ProgressService(null);
            progress.RecordScenario(ScenarioId.Selva);

            var flow = new GameFlow(settings, progress);
            Assert.AreEqual(FlowState.Play, flow.State, "no safety or height setup");
            Assert.AreEqual(ScenarioId.Selva, flow.BootScenario);

            flow.BeginAdjust();
            Assert.AreEqual(FlowState.HeightSetup, flow.State);
            Assert.IsTrue(flow.CompleteHeightSetup());
            Assert.AreEqual(FlowState.Play, flow.State);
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
            Assert.AreEqual(FlowState.HeightSetup, flow.State);
        }
    }
}
