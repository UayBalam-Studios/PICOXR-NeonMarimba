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

        [Test]
        public void RolledWrist_TheHeadLiftsWithoutSwingingSideways()
        {
            // A controller facing the bar, rolled 40° about its forward, the mallet 20° down from it, pushed 6 cm in.
            Quaternion controller = Quaternion.AngleAxis(40f, Vector3.forward);
            Vector3 shaft = controller * Quaternion.Euler(20f, 0f, 0f) * new Vector3(0f, 0f, _strike.ShaftLength);
            var head = new Vector3(_c4.X, _plane - 0.06f, _c4.CenterLocal.z);
            Vector3 pivot = head - shaft;
            Vector3 rolledRight = controller * Vector3.right;

            float tilted = _solver.SolvePitch(pivot, head, rolledRight);
            Vector3 swung = MalletVisualSolver.DrawnHead(pivot, head, rolledRight, tilted);
            Assert.Greater(Mathf.Abs(swung.x - head.x), 0.01f, "precondition: about the rolled right, the head swung sideways");

            Vector3 axis = MalletVisualSolver.LevelAxis(rolledRight, shaft);
            Assert.AreEqual(0f, axis.y, 1e-6f, "level");
            float degrees = _solver.SolvePitch(pivot, head, axis);
            Vector3 drawn = MalletVisualSolver.DrawnHead(pivot, head, axis, degrees);
            Assert.AreEqual(_plane, drawn.y, 1e-4f, "on the plane");
            Assert.AreEqual(head.x, drawn.x, 1e-4f, "not a millimetre to the side");
        }

        [Test]
        public void LevelAxis_ARightPointingUp_UsesTheAxisAcrossTheShaft()
        {
            Vector3 shaft = new Vector3(0f, -0.12f, 0.34f);
            Vector3 axis = MalletVisualSolver.LevelAxis(Vector3.up, shaft);
            Assert.AreEqual(0f, axis.y, 1e-6f);
            Assert.AreEqual(1f, axis.x, 1e-5f, "the right of a mallet pointing ahead");
        }

        [Test]
        public void ShaftPassingUpright_TheTurnNeverFlipsSides()
        {
            // The grip 25 cm over the plane, the head pushed 11 cm under C4, rocking 1 cm either side of straight below.
            float previous = 0f;
            float first = 0f;
            for (int frame = 0; frame <= 20; frame++)
            {
                float z = _c4.CenterLocal.z + 0.01f - 0.001f * frame;
                var head = new Vector3(_c4.X, _plane - 0.11f, z);
                var pivot = new Vector3(_c4.X, _plane + 0.25f, _c4.CenterLocal.z);
                float degrees = _solver.SolvePitch(pivot, head, Vector3.right, previous);
                Assert.AreNotEqual(0f, degrees, $"frame {frame}: clamped");
                if (frame == 0) first = degrees;
                Assert.AreEqual(Mathf.Sign(first), Mathf.Sign(degrees), $"frame {frame}: the same side as it began");
                previous = degrees;
            }

            // Taking the smaller turn each frame (no memory) flips it once the head passes under the grip.
            var behind = new Vector3(_c4.X, _plane - 0.11f, _c4.CenterLocal.z - 0.01f);
            var grip = new Vector3(_c4.X, _plane + 0.25f, _c4.CenterLocal.z);
            Assert.AreNotEqual(Mathf.Sign(first), Mathf.Sign(_solver.SolvePitch(grip, behind, Vector3.right)), "precondition: the old flip");
        }

        [Test]
        public void UpperRowSpace_TheHeadGlidesAtTheAccidentalsHeight()
        {
            BarSpec dSharp4 = _layout[_layout.IndexOfMidi(63)];
            BarSpec e4 = _layout[_layout.IndexOfMidi(64)];
            BarSpec f4 = _layout[_layout.IndexOfMidi(65)];
            BarSpec fSharp4 = _layout[_layout.IndexOfMidi(66)];
            float accidentalPlane = _layout.RowTopY(BarRow.Accidental) + _strike.HeadRadius;

            // In the E–F space of the raised row, past the naturals' far ends: nothing lies beneath.
            float x = (dSharp4.X + fSharp4.X) * 0.5f;
            float z = Mathf.Max(e4.BackZ, f4.BackZ) + 0.02f;
            Assert.Less(z, Mathf.Min(dSharp4.BackZ, fSharp4.BackZ), "precondition: within both accidentals' length");
            Assert.AreEqual(-1, _layout.FindBarBridged(BarRow.Accidental, x, z, _strike.FootprintMargin, _strike.GapBridge), "precondition: wider than a gap");
            Assert.AreEqual(-1, _layout.FindBarBridged(BarRow.Natural, x, z, _strike.FootprintMargin, _strike.GapBridge), "precondition: no natural beneath");

            var pivot = new Vector3(x, accidentalPlane + 0.12f, z - 0.33f);
            var head = new Vector3(x, accidentalPlane - 0.03f, z);
            float degrees = _solver.SolvePitch(pivot, head, Vector3.right);
            Assert.AreNotEqual(0f, degrees, "held, not sinking into the space");
            Assert.AreEqual(accidentalPlane, MalletVisualSolver.DrawnHead(pivot, head, Vector3.right, degrees).y, 1e-4f);
        }

        [Test]
        public void UpperRowSpace_OverANaturalsFarEnd_RestsOnTheNatural()
        {
            BarSpec dSharp4 = _layout[_layout.IndexOfMidi(63)];
            BarSpec e4 = _layout[_layout.IndexOfMidi(64)];
            BarSpec fSharp4 = _layout[_layout.IndexOfMidi(66)];

            // Under the E–F space but over E4's far end (the accidentals overlap it): E4 is what's there.
            float z = e4.BackZ - 0.025f;
            var head = new Vector3(e4.X, _plane - 0.02f, z);
            Assert.Greater(z, Mathf.Max(dSharp4.FrontZ, fSharp4.FrontZ), "precondition: alongside the accidentals");
            var pivot = new Vector3(e4.X, _plane + 0.12f, z - 0.33f);

            Assert.AreEqual(_plane, Rendered(pivot, head).y, 1e-4f, "on the natural, lower than the accidentals");
        }

        [Test]
        public void ATurnCarryingTheHeadOverAnAccidental_LiftsItOntoTheAccidental()
        {
            BarSpec cSharp4 = _layout[_layout.IndexOfMidi(61)];
            float accidentalPlane = _layout.RowTopY(BarRow.Accidental) + _strike.HeadRadius;

            // Over C4 just short of C#4's near end, pushed 12 cm in, the mallet 30° down: lifting it onto C4 carries the
            // head about 4 cm along its heading, onto C#4.
            float x = _c4.X + 0.014f;
            Assert.IsTrue(cSharp4.ContainsXZ(x, cSharp4.FrontZ + 0.01f, 0f), "precondition: in line with C#4");
            var head = new Vector3(x, _plane - 0.12f, cSharp4.FrontZ - 0.015f);
            Vector3 shaft = Quaternion.Euler(30f, 0f, 0f) * new Vector3(0f, 0f, _strike.ShaftLength);
            Vector3 pivot = head - shaft;

            float degrees = _solver.SolvePitch(pivot, head, Vector3.right);
            Vector3 drawn = MalletVisualSolver.DrawnHead(pivot, head, Vector3.right, degrees);
            Assert.IsTrue(cSharp4.ContainsXZ(drawn.x, drawn.z, 0f), "precondition: drawn over C#4");
            Assert.AreEqual(accidentalPlane, drawn.y, 1e-4f, "on C#4's top, not inside it at C4's height");
        }

        Vector3 Rendered(Vector3 pivot, Vector3 head) =>
            pivot + Quaternion.AngleAxis(_solver.SolvePitch(pivot, head, Vector3.right), Vector3.right) * (head - pivot);
    }
}
