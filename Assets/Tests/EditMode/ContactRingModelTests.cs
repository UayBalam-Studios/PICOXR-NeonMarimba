using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>The contact ring under a mallet head (GM-11b).</summary>
    public class ContactRingModelTests
    {
        const float HeadRadius = 0.016f;
        const float Distance = 0.02f;
        const float Lift = 0.0008f;

        InstrumentConfig _config;
        InstrumentLayout _layout;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<InstrumentConfig>();
            _layout = InstrumentLayout.Build(_config, RangePreset.Standard);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void OverANatural_FadesWithHeight()
        {
            BarSpec bar = _layout[_layout.IndexOfMidi(60)];
            float plane = bar.TopY + HeadRadius;
            ContactRing atPlane = Solve(bar.X, plane, 0.05f);
            ContactRing halfway = Solve(bar.X, plane + Distance * 0.5f, 0.05f);
            ContactRing above = Solve(bar.X, plane + Distance * 1.01f, 0.05f);

            Assert.IsTrue(atPlane.Visible);
            Assert.AreEqual(bar.Index, atPlane.BarIndex);
            Assert.AreEqual(1f, atPlane.Strength, 1e-5f, "full at the hit plane");
            Assert.AreEqual(new Vector3(bar.X, bar.TopY + Lift, 0.05f), atPlane.Position);
            Assert.AreEqual(0.5f, halfway.Strength, 1e-5f, "smoothstep: half at half the distance");
            Assert.IsFalse(above.Visible, "hidden beyond the contact distance");
        }

        [Test]
        public void OverAnAccidental_UsesItsRaisedRow()
        {
            BarSpec bar = _layout[_layout.IndexOfMidi(61)];
            ContactRing ring = Solve(bar.X, bar.TopY + HeadRadius + 0.005f, bar.CenterLocal.z);
            Assert.IsTrue(ring.Visible);
            Assert.AreEqual(bar.Index, ring.BarIndex);
            Assert.AreEqual(bar.TopY + Lift, ring.Position.y, 1e-5f, "on the accidental's top");
        }

        [Test]
        public void OverTheGapBetweenTwoNaturals_StaysOnTheNearerBar()
        {
            BarSpec c4 = _layout[_layout.IndexOfMidi(60)];
            BarSpec d4 = _layout[_layout.IndexOfMidi(62)];
            float leftEdge = c4.X + c4.Width * 0.5f;
            float rightEdge = d4.X - d4.Width * 0.5f;
            float plane = c4.TopY + HeadRadius;

            ContactRing nearC4 = Solve(leftEdge + 0.001f, plane, 0.05f);
            ContactRing nearD4 = Solve(rightEdge - 0.001f, plane, 0.05f);
            Assert.IsTrue(nearC4.Visible, "no blink between the bars");
            Assert.AreEqual(c4.Index, nearC4.BarIndex);
            Assert.IsTrue(nearD4.Visible);
            Assert.AreEqual(d4.Index, nearD4.BarIndex);
        }

        [Test]
        public void OffTheBars_NoRing()
        {
            Assert.IsFalse(Solve(0f, 0.02f, -0.2f).Visible, "in front of the instrument");
            Assert.IsFalse(Solve(5f, 0.02f, 0.1f).Visible, "past its end");
        }

        ContactRing Solve(float x, float y, float z) => ContactRingModel.Solve(_layout, new Vector3(x, y, z), HeadRadius, Distance, Lift);
    }
}
