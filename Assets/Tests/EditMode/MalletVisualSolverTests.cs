using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class MalletVisualSolverTests
    {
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

        [Test]
        public void HeadBelowPlane_ClampedToPlane()
        {
            var pivot = new Vector3(_c4.X, 0.12f, _c4.CenterLocal.z - 0.33f);
            var head = new Vector3(_c4.X, _plane - 0.01f, _c4.CenterLocal.z);

            float degrees = _solver.SolvePitch(pivot, head, Vector3.right);
            Vector3 rendered = pivot + Quaternion.AngleAxis(degrees, Vector3.right) * (head - pivot);

            Assert.AreNotEqual(0f, degrees);
            Assert.LessOrEqual(Mathf.Abs(degrees), _strike.VisualClampMaxDegrees);
            Assert.AreEqual(_plane, rendered.y, 1e-4f);
            Assert.AreEqual(0f, _solver.SolvePitch(pivot, head + Vector3.up * 0.02f, Vector3.right), "above the plane: no clamp");
        }

        [Test]
        public void ThirtyOneDegreesDeep_StillOnThePlane()
        {
            var pivot = new Vector3(_c4.X, 0.12f, _c4.CenterLocal.z - 0.33f);
            var head = new Vector3(_c4.X, -0.20f, _c4.CenterLocal.z); // needs about 31° (25° was the limit before)

            Assert.AreEqual(_plane, Rendered(pivot, head).y, 1e-4f);
        }

        [Test]
        public void DeeperThanTheLimit_HeldAtTheLimit()
        {
            var pivot = new Vector3(_c4.X, 0.12f, _c4.CenterLocal.z - 0.33f);
            var head = new Vector3(_c4.X, -0.45f, _c4.CenterLocal.z);

            float degrees = _solver.SolvePitch(pivot, head, Vector3.right);
            Assert.AreEqual(_strike.VisualClampMaxDegrees, Mathf.Abs(degrees), 1e-3f, "held at the limit, not dropped");
            Assert.Greater(Rendered(pivot, head).y, head.y + 0.1f, "lifted as far as the limit allows");
        }

        [Test]
        public void OverTheGapBetweenTwoNaturals_HeldOnThePlane()
        {
            BarSpec d4 = _layout[_layout.IndexOfMidi(62)];
            float gap = (_c4.X + _c4.Width * 0.5f + d4.X - d4.Width * 0.5f) * 0.5f;
            var pivot = new Vector3(gap, 0.12f, 0.05f - 0.33f);
            var head = new Vector3(gap, _plane - 0.03f, 0.05f);

            Assert.AreEqual(_plane, Rendered(pivot, head).y, 1e-4f, "the head rests across the gap; it doesn't drop into it");
        }

        [Test]
        public void OffTheInstrument_Unclamped()
        {
            BarSpec last = _layout[_layout.BarCount - 1];
            var pivot = new Vector3(last.X + 0.30f, 0.12f, -0.33f);
            var head = new Vector3(last.X + 0.30f, _plane - 0.05f, 0.05f);

            Assert.AreEqual(0f, _solver.SolvePitch(pivot, head, Vector3.right));
        }

        [Test]
        public void TheRingSitsUnderTheDrawnHead_NotTheTrackedOne()
        {
            var pivot = new Vector3(_c4.X, 0.12f, _c4.CenterLocal.z - 0.33f);
            var head = new Vector3(_c4.X, _plane - 0.08f, _c4.CenterLocal.z); // pushed 8 cm in

            float degrees = _solver.SolvePitch(pivot, head, Vector3.right);
            Vector3 drawn = MalletVisualSolver.DrawnHead(pivot, head, Vector3.right, degrees);
            Assert.AreEqual(Rendered(pivot, head), drawn, "as MalletRig turns the mallet");
            Assert.Greater(Mathf.Abs(drawn.z - head.z), 0.01f, "precondition: the clamp moves the head along the bar, not only up");

            ContactRing ring = ContactRingModel.Solve(_layout, drawn, _strike.HeadRadius, 0.02f, 0.0008f);
            Assert.IsTrue(ring.Visible);
            Assert.AreEqual(drawn.x, ring.Position.x, 1e-5f);
            Assert.AreEqual(drawn.z, ring.Position.z, 1e-5f, "right under the head the player sees");
            Assert.AreEqual(head, MalletVisualSolver.DrawnHead(pivot, head, Vector3.right, 0f), "no clamp: the tracked head");
        }

        Vector3 Rendered(Vector3 pivot, Vector3 head) =>
            pivot + Quaternion.AngleAxis(_solver.SolvePitch(pivot, head, Vector3.right), Vector3.right) * (head - pivot);
    }
}
