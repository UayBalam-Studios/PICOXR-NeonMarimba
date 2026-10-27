using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.UI;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class LooperLaneTests
    {
        [Test]
        public void EventDashesAtOffsets()
        {
            var layer = new LoopLayer(8);
            layer.TryAdd(0.0, 60, 1f);
            layer.TryAdd(1.0, 62, 1f);
            layer.TryAdd(3.0, 64, 1f);
            layer.TryAdd(3.99, 65, 1f);
            var xs = new float[8];

            int count = LooperLane.Layout(layer, 4.0, 400f, 8f, xs);

            Assert.AreEqual(4, count);
            Assert.AreEqual(0f, xs[0], 1e-4f);
            Assert.AreEqual(100f, xs[1], 1e-4f, "x = offset / length × width");
            Assert.AreEqual(300f, xs[2], 1e-4f);
            Assert.AreEqual(392f, xs[3], 1e-4f, "a dash stays inside the lane");
        }

        [Test]
        public void NegativeOffset_ClampedToTheStart()
        {
            var layer = new LoopLayer(2);
            layer.TryAdd(-0.05, 60, 1f); // a strike just before the beat recording snapped to
            var xs = new float[2];
            LooperLane.Layout(layer, 32.0, 458f, 8f, xs);
            Assert.AreEqual(0f, xs[0]);
        }

        [Test]
        public void Playhead_FollowsThePhase()
        {
            Assert.AreEqual(229f, LooperLane.HeadX(2.0, 4.0, 458f), 1e-4f);
            Assert.AreEqual(458f, LooperLane.HeadX(5.0, 4.0, 458f), 1e-4f);
            Assert.AreEqual(0f, LooperLane.HeadX(1.0, 0.0, 458f));
        }
    }

    public class LooperFormatTests
    {
        [Test]
        public void Time_MinutesAndSeconds()
        {
            var buffer = new char[LooperFormat.TimeLength];
            int length = LooperFormat.WriteTime(7, 32, buffer);
            Assert.AreEqual("0:07 / 0:32", new string(buffer, 0, length));
            length = LooperFormat.WriteTime(LooperFormat.Seconds(12.999), LooperFormat.LengthSeconds(9.6), buffer);
            Assert.AreEqual("0:12 / 0:10", new string(buffer, 0, length));
            length = LooperFormat.WriteTime(75, 600, buffer);
            Assert.AreEqual("1:15 / 9:59", new string(buffer, 0, length), "clamped to one minute digit");
        }

        [Test]
        public void Status_PerState()
        {
            var format = new LooperFormat(4);
            Assert.AreEqual("Ready", format.Status(LoopState.Empty, 0));
            Assert.AreEqual("Armed · play a note", format.Status(LoopState.Armed, 0));
            Assert.AreEqual("Recording", format.Status(LoopState.Recording, 1));
            Assert.AreEqual("Overdub · layer 3", format.Status(LoopState.Overdubbing, 3));
            Assert.AreEqual("Playing · 2 of 4", format.Status(LoopState.Playing, 2));
            Assert.AreEqual("Stopped", format.Status(LoopState.Stopped, 2));
            Assert.AreSame(format.Status(LoopState.Playing, 2), format.Status(LoopState.Playing, 2), "built once");
        }
    }

    public class LoopReactiveTests
    {
        [Test]
        public void LoopStrike_GlowScaled0_6()
        {
            var looper = ScriptableObject.CreateInstance<LooperConfig>();
            var live = new BarGlowState(0.35f, 0.65f, 0.40f, 0.08f);
            var loop = new BarGlowState(0.35f, 0.65f, 0.40f, 0.08f);

            live.Strike(5, 0.8f);
            loop.Strike(5, 0.8f, looper.LoopVisualScale);

            Assert.AreEqual(0.6f, looper.LoopVisualScale);
            Assert.AreEqual(live.Values[5] * 0.6f, loop.Values[5], 1e-6f);
            Object.DestroyImmediate(looper);
        }
    }

    /// <summary>
    /// The console's stand stands under the console (UI-08): centered behind it at every distance and on either side,
    /// clear of the marimba, its post clear of the tilted panel and its bracket just behind it.
    /// </summary>
    public class LooperStandTests
    {
        // MarimbaHardware.looper_stand: the collar (radius 0.03) sits 0.04 below the post's top (radius 0.02). The bracket
        // is a plate tilted 20° from horizontal, rising away from the player: its top face's front edge is 0.0022 above
        // the post's top and 0.0443 toward the player, its back edge 0.033 above and 0.040 away (the baked module).
        const float CollarRadius = 0.03f;
        const float CollarBelowTop = 0.04f;
        const float PostRadius = 0.02f;
        static readonly Vector2 PlateFront = new Vector2(-0.0443f, 0.0022f);
        static readonly Vector2 PlateBack = new Vector2(0.040f, 0.033f);

        // MarimbaHardware: the front fascia's lip reaches 3 cm in front of the naturals' front edge; the front legs stand
        // under the front rail (InstrumentConfig.FrameRailInset 0.06 behind it).
        const float FasciaLip = 0.03f;

        [Test]
        public void StandUnderConsole([Values(0.20f, 0.45f)] float distance, [Values(-1f, 1f)] float side)
        {
            var ui = ScriptableObject.CreateInstance<UIConfig>();
            var visual = ScriptableObject.CreateInstance<MarimbaVisualConfig>();
            const float floorY = -0.9f;

            Pose console = SidePanelPose.BesidePlayer(distance, side, ui.LooperSize * ui.LooperScale, ui.LooperRadius,
                ui.LooperFrontClear, ui.LooperHeight, ui.LooperTilt);
            Pose stand = SidePanelPose.StandUnder(console, floorY, visual.StandBehind);
            Assert.AreEqual(floorY, stand.position.y, 1e-6f, "on the floor");
            Vector3 right = console.rotation * Vector3.right;
            Assert.AreEqual(0f, Vector3.Dot(stand.position - console.position, right), 1e-4f, "centered under the console");
            Assert.AreEqual(console.rotation.eulerAngles.y, stand.rotation.eulerAngles.y, 0.01f, "turned with it");
            Assert.Less(stand.position.z + visual.StandRadius, -FasciaLip, "its base clear of the marimba");

            // The panel faces its local −z; points behind it have a negative distance.
            Vector3 normal = console.rotation * Vector3.back;
            float horizontal = new Vector2(normal.x, normal.z).magnitude;
            float Behind(Vector3 point, float radius) => Vector3.Dot(point - console.position, normal) + radius * horizontal;

            var postTop = new Vector3(stand.position.x, visual.StandHeight, stand.position.z);
            var collar = new Vector3(stand.position.x, visual.StandHeight - CollarBelowTop, stand.position.z);
            Assert.LessOrEqual(Behind(postTop, PostRadius), -0.003f, "the post's top stays behind the panel");
            Assert.LessOrEqual(Behind(collar, CollarRadius), -0.003f, "the collar stays behind the panel");

            float top = visual.StandHeight - floorY;
            Vector3 front = stand.position + stand.rotation * new Vector3(0f, top + PlateFront.y, PlateFront.x);
            Vector3 back = stand.position + stand.rotation * new Vector3(0f, top + PlateBack.y, PlateBack.x);
            Assert.That(-Behind(front, 0f), Is.InRange(0.003f, 0.02f), "the bracket meets the panel's back just behind it");
            Assert.Greater(-Behind(back, 0f), -Behind(front, 0f), "and reaches away from it");

            Object.DestroyImmediate(ui);
            Object.DestroyImmediate(visual);
        }
    }
}
