using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;
using UnityEngine.TestTools.Constraints; // AllocatingGCMemory()

namespace UayBalam.NeonMarimba.Tests
{
    public class MalletVisualSolverTests
    {
        const float Tolerance = 1e-4f;

        InstrumentConfig _instrument;
        StrikeConfig _strike;
        MalletVisualSolver _solver;
        InstrumentLayout _layout;
        BarSpec _c4;
        float _plane;

        [SetUp]
        public void SetUp()
        {
            _instrument = ScriptableObject.CreateInstance<InstrumentConfig>();
            _strike = ScriptableObject.CreateInstance<StrikeConfig>();
            _layout = InstrumentLayout.Build(_instrument, RangePreset.Standard);
            _solver = new MalletVisualSolver(_strike);
            _solver.SetLayout(_layout);
            _c4 = _layout[_layout.IndexOfMidi(60)];
            _plane = _c4.TopY + _strike.HeadRadius;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_instrument);
            Object.DestroyImmediate(_strike);
        }

        /// <summary>A mallet at the default angle whose head center is <paramref name="depth"/> under C4's hit plane.</summary>
        (Vector3 grip, Vector3 head) Mallet(float depth, float angleDegrees = 20f)
        {
            Vector3 head = new Vector3(_c4.X, _plane - depth, _c4.CenterLocal.z);
            Vector3 shaft = Quaternion.Euler(angleDegrees, 0f, 0f) * Vector3.forward * _strike.ShaftLength;
            return (head - shaft, head);
        }

        /// <summary>The head as MalletRig draws it: the mallet turned about the grip, then moved along its length.</summary>
        static Vector3 Drawn(Vector3 grip, Vector3 head, MalletLift lift) =>
            grip + lift.Shift + Quaternion.AngleAxis(lift.Degrees, lift.Axis) * (head - grip);

        [Test]
        public void HeadBelowPlane_DrawnOnThePlane_StraightAboveTheTrackedHead()
        {
            (Vector3 grip, Vector3 head) = Mallet(0.01f);

            MalletLift lift = _solver.Solve(grip, head, Vector3.right);

            Assert.IsTrue(lift.Active);
            Assert.Greater(lift.Degrees, 0f, "turned up");
            Assert.LessOrEqual(lift.Degrees, _strike.VisualClampMaxDegrees);
            Assert.AreEqual(_plane, lift.Head.y, Tolerance);
            Assert.AreEqual(head.x, lift.Head.x, Tolerance);
            Assert.AreEqual(head.z, lift.Head.z, Tolerance, "not moved along the bar either");
            Assert.Less(Vector3.Distance(Drawn(grip, head, lift), lift.Head), Tolerance, "as MalletRig turns and slides the mallet");

            MalletLift above = _solver.Solve(grip + Vector3.up * 0.02f, head + Vector3.up * 0.02f, Vector3.right);
            Assert.IsFalse(above.Active, "above the plane: no clamp");
            Assert.AreEqual(head + Vector3.up * 0.02f, above.Head);
        }

        [Test]
        public void RolledWrist_NoSidewaysDrift()
        {
            // The Swan test (2026-11-21): an up-and-down stroke drew the mallet off to the right. The turn was about the
            // controller's right, which a rolled wrist tilts; now the turn's axis is level and across the shaft.
            (Vector3 grip, Vector3 head) = Mallet(0.05f);
            Vector3 rolledRight = Quaternion.AngleAxis(-45f, Vector3.forward) * Vector3.right; // tilted 45° down

            MalletLift lift = _solver.Solve(grip, head, rolledRight);

            Assert.AreEqual(0f, lift.Axis.y, Tolerance, "a level axis");
            Assert.AreEqual(0f, Vector3.Dot(lift.Axis, head - grip), Tolerance, "across the shaft");
            Assert.AreEqual(head.x, lift.Head.x, Tolerance, "no sideways drift");
            Assert.AreEqual(_plane, lift.Head.y, Tolerance);
        }

        [Test]
        public void PushedOnPastTheBar_TheHeadStaysWhereItLanded()
        {
            // "It doesn't stay still after the impact": the hand keeps going down after the hit, the drawn head mustn't move.
            Vector3 landed = new Vector3(_c4.X, _plane, _c4.CenterLocal.z);
            for (float depth = 0.005f; depth <= 0.06f; depth += 0.005f)
            {
                (Vector3 grip, Vector3 head) = Mallet(depth);
                MalletLift lift = _solver.Solve(grip, head, Vector3.right);
                Assert.Less(Vector3.Distance(lift.Head, landed), Tolerance, $"{depth * 100f:0.0} cm in");
                Assert.LessOrEqual(Mathf.Abs(lift.Shift.magnitude), _strike.VisualClampMaxSlide + Tolerance);
            }
        }

        [Test]
        public void ADiagonalMallet_StaysPutToo()
        {
            (Vector3 grip, Vector3 head) = Mallet(0.04f);
            grip = head + Quaternion.AngleAxis(35f, Vector3.up) * (grip - head); // the shaft comes in at 35° from the side

            MalletLift lift = _solver.Solve(grip, head, Vector3.right);

            Assert.AreEqual(head.x, lift.Head.x, Tolerance);
            Assert.AreEqual(head.z, lift.Head.z, Tolerance);
            Assert.AreEqual(_plane, lift.Head.y, Tolerance);
            Assert.Less(Vector3.Distance(Drawn(grip, head, lift), lift.Head), Tolerance);
        }

        [Test]
        public void PastTheSlide_TurnsFurtherAndStaysOnThePlane()
        {
            (Vector3 grip, Vector3 head) = Mallet(0.10f, 40f); // the steepest mallet angle, pushed 10 cm in: more than the slide

            MalletLift lift = _solver.Solve(grip, head, Vector3.right);

            Assert.AreEqual(_strike.VisualClampMaxSlide, lift.Shift.magnitude, Tolerance, "slid as far as it goes");
            Assert.AreEqual(_plane, lift.Head.y, Tolerance, "still on top of the bar");
            Assert.AreEqual(head.x, lift.Head.x, Tolerance, "still no sideways drift");
            Assert.Less(Mathf.Abs(lift.Head.z - head.z), 0.03f, "a little along the bar only");
            Assert.Less(Vector3.Distance(Drawn(grip, head, lift), lift.Head), Tolerance);
        }

        [Test]
        public void PushedFarIn_StillOnThePlane()
        {
            var grip = new Vector3(_c4.X, 0.12f, _c4.CenterLocal.z - 0.33f);
            var head = new Vector3(_c4.X, -0.20f, _c4.CenterLocal.z); // needs about 30°

            MalletLift lift = _solver.Solve(grip, head, Vector3.right);

            Assert.Less(lift.Degrees, _strike.VisualClampMaxDegrees);
            Assert.AreEqual(_plane, lift.Head.y, Tolerance);
        }

        [Test]
        public void DeeperThanTheLimit_HeldAtTheLimit()
        {
            var grip = new Vector3(_c4.X, 0.12f, _c4.CenterLocal.z - 0.33f);
            var head = new Vector3(_c4.X, -0.45f, _c4.CenterLocal.z);

            MalletLift lift = _solver.Solve(grip, head, Vector3.right);

            Assert.AreEqual(_strike.VisualClampMaxDegrees, lift.Degrees, 1e-3f, "held at the limit, not dropped");
            Assert.Greater(lift.Head.y, head.y + 0.1f, "lifted as far as the limit allows");
        }

        [Test]
        public void StraightDown_NoHeading_StillOnThePlane()
        {
            var head = new Vector3(_c4.X, _plane - 0.02f, _c4.CenterLocal.z);
            Vector3 grip = head + Vector3.up * _strike.ShaftLength;

            MalletLift lift = _solver.Solve(grip, head, Vector3.right);

            Assert.IsFalse(float.IsNaN(lift.Head.y));
            Assert.AreEqual(0f, lift.Degrees, Tolerance);
            Assert.AreEqual(Vector3.right, lift.Axis, "the levelled controller right");
            Assert.Less(Vector3.Distance(lift.Head, head + Vector3.up * 0.02f), Tolerance, "slid back up onto the plane");
        }

        [Test]
        public void OverTheGapBetweenTwoNaturals_HeldOnThePlane()
        {
            BarSpec d4 = _layout[_layout.IndexOfMidi(62)];
            float gap = (_c4.X + _c4.Width * 0.5f + d4.X - d4.Width * 0.5f) * 0.5f;
            var grip = new Vector3(gap, 0.12f, 0.05f - 0.33f);
            var head = new Vector3(gap, _plane - 0.03f, 0.05f);

            Assert.AreEqual(_plane, _solver.Solve(grip, head, Vector3.right).Head.y, Tolerance, "the head rests across the gap; it doesn't drop into it");
        }

        [Test]
        public void OnTheRaisedAccidentals_HeldOnTheirPlane()
        {
            BarSpec cSharp4 = _layout[_layout.IndexOfMidi(61)];
            float plane = cSharp4.TopY + _strike.HeadRadius;
            var head = new Vector3(cSharp4.X, plane - 0.03f, cSharp4.CenterLocal.z);
            Vector3 grip = head - Quaternion.Euler(20f, 0f, 0f) * Vector3.forward * _strike.ShaftLength;

            MalletLift lift = _solver.Solve(grip, head, Vector3.right);

            Assert.Less(Vector3.Distance(lift.Head, new Vector3(head.x, plane, head.z)), Tolerance);
        }

        [Test]
        public void OffTheInstrument_Unclamped()
        {
            BarSpec last = _layout[_layout.BarCount - 1];
            var grip = new Vector3(last.X + 0.30f, 0.12f, -0.33f);
            var head = new Vector3(last.X + 0.30f, _plane - 0.05f, 0.05f);

            MalletLift lift = _solver.Solve(grip, head, Vector3.right);

            Assert.IsFalse(lift.Active);
            Assert.AreEqual(head, lift.Head, "no clamp: the tracked head");
        }

        [Test]
        public void TheRingSitsUnderTheDrawnHead()
        {
            (Vector3 grip, Vector3 head) = Mallet(0.08f); // pushed 8 cm in

            MalletLift lift = _solver.Solve(grip, head, Vector3.right);
            ContactRing ring = ContactRingModel.Solve(_layout, lift.Head, _strike.HeadRadius, 0.02f, 0.0008f);

            Assert.IsTrue(ring.Visible);
            Assert.AreEqual(lift.Head.x, ring.Position.x, 1e-5f);
            Assert.AreEqual(lift.Head.z, ring.Position.z, 1e-5f, "right under the head the player sees");
        }

        [Test]
        public void Solve_NoAllocations()
        {
            (Vector3 grip, Vector3 head) = Mallet(0.03f);
            MalletVisualSolver solver = _solver;

            void Run()
            {
                for (int i = 0; i < 1000; i++) solver.Solve(grip, head + Vector3.right * (i * 0.0001f), Vector3.right);
            }

            Run(); // warm up
            Assert.That(Run, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }
    }
}
