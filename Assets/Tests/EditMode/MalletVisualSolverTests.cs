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
        BarSpec _c4;
        float _plane;

        [SetUp]
        public void SetUp()
        {
            _instrument = ScriptableObject.CreateInstance<InstrumentConfig>();
            _strike = ScriptableObject.CreateInstance<StrikeConfig>();
            InstrumentLayout layout = InstrumentLayout.Build(_instrument, RangePreset.Standard);
            _solver = new MalletVisualSolver(_strike);
            _solver.SetLayout(layout);
            _c4 = layout[layout.IndexOfMidi(60)];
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
        public void BeyondMaxDegrees_Unclamped()
        {
            var pivot = new Vector3(_c4.X, 0.12f, _c4.CenterLocal.z - 0.33f);
            var head = new Vector3(_c4.X, -0.20f, _c4.CenterLocal.z); // needs about 31°

            Assert.AreEqual(0f, _solver.SolvePitch(pivot, head, Vector3.right));
        }
    }
}
