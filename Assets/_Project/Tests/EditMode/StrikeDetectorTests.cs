using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;
using UnityEngine.TestTools.Constraints; // AllocatingGCMemory()

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>GM-05 – GM-07 on the Standard layout. The naturals' hit plane is at y = 0.016, the accidentals' at 0.038.</summary>
    public class StrikeDetectorTests
    {
        const float Dt = 1f / 90f;

        InstrumentConfig _instrument;
        StrikeConfig _strike;
        InstrumentLayout _layout;
        StrikeDetector _detector;

        [SetUp]
        public void SetUp()
        {
            _instrument = ScriptableObject.CreateInstance<InstrumentConfig>();
            _strike = ScriptableObject.CreateInstance<StrikeConfig>();
            _layout = InstrumentLayout.Build(_instrument, RangePreset.Standard);
            _detector = new StrikeDetector(_strike);
            _detector.SetLayout(_layout);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_instrument);
            Object.DestroyImmediate(_strike);
        }

        BarSpec Bar(int midi) => _layout[_layout.IndexOfMidi(midi)];

        static Vector3 Over(BarSpec bar, float y) => new Vector3(bar.X, y, bar.CenterLocal.z);

        bool Step(Vector3 p, float time, out StrikeHit hit, int mallet = 0, float dt = Dt) =>
            _detector.Step(mallet, p, dt, time, out hit);

        bool Step(Vector3 p, float time, int mallet = 0, float dt = Dt) => _detector.Step(mallet, p, dt, time, out _);

        [Test]
        public void Downward_OverC4Center_StrikesC4()
        {
            BarSpec c4 = Bar(60);

            Assert.IsFalse(Step(Over(c4, 0.05f), 0f));
            Assert.IsTrue(Step(Over(c4, 0.0f), Dt, out StrikeHit hit));
            Assert.AreEqual(c4.Index, hit.BarIndex);
            Assert.AreEqual(60, _layout[hit.BarIndex].Midi);
            Assert.AreEqual(1f, hit.Velocity01, 1e-4f, "0.05 m in one 90 Hz frame is 4.5 m/s, above MaxStrikeSpeed");
        }

        [Test]
        public void Upward_Crossing_NoStrike()
        {
            BarSpec c4 = Bar(60);

            Step(Over(c4, 0.0f), 0f);
            Assert.IsFalse(Step(Over(c4, 0.05f), Dt));
        }

        [Test]
        public void BelowMinSpeed_NoStrike()
        {
            BarSpec c4 = Bar(60);
            const float speed = 0.2f; // below MinStrikeSpeed 0.25

            Step(Over(c4, 0.017f), 0f);
            Assert.IsFalse(Step(Over(c4, 0.017f - speed * Dt), Dt));
        }

        [Test]
        public void FastSweep_11cmInOneFrame_Detected()
        {
            BarSpec c4 = Bar(60);

            Step(Over(c4, 0.08f), 0f);
            Assert.IsTrue(Step(Over(c4, -0.03f), Dt, out StrikeHit hit));
            Assert.AreEqual(c4.Index, hit.BarIndex);
        }

        [Test]
        public void OverlapRegion_HitsAccidental()
        {
            BarSpec c4 = Bar(60);
            BarSpec cSharp4 = Bar(61);
            var point = new Vector3(c4.X + 0.014f, 0f, 0.30f);
            Assert.IsTrue(c4.ContainsXZ(point.x, point.z, 0f), "precondition: inside C4");
            Assert.IsTrue(cSharp4.ContainsXZ(point.x, point.z, 0f), "precondition: inside C#4");

            Step(new Vector3(point.x, 0.10f, point.z), 0f);
            Assert.IsTrue(Step(new Vector3(point.x, -0.01f, point.z), Dt, out StrikeHit hit));
            Assert.AreEqual(cSharp4.Index, hit.BarIndex);
        }

        [Test]
        public void GapCenterBetweenNaturals_NoStrike()
        {
            BarSpec c4 = Bar(60);
            BarSpec d4 = Bar(62);
            float x = (c4.X + d4.X) * 0.5f;
            const float z = 0.05f; // in front of the accidentals

            Step(new Vector3(x, 0.05f, z), 0f);
            Assert.IsFalse(Step(new Vector3(x, 0.0f, z), Dt));
        }

        [Test]
        public void BeyondBackEdge_NoStrike()
        {
            BarSpec e4 = Bar(64); // no accidental behind E
            float z = e4.BackZ + 0.01f;

            Step(new Vector3(e4.X, 0.05f, z), 0f);
            Assert.IsFalse(Step(new Vector3(e4.X, 0.0f, z), Dt));
        }

        [Test]
        public void Disarmed_UntilRiseAboveRearm()
        {
            BarSpec c4 = Bar(60);
            float t = 0f;

            Step(Over(c4, 0.05f), t);
            Assert.IsTrue(Step(Over(c4, 0.0f), t += Dt), "first strike");

            // Rise above the hit plane (0.016) but not above the re-arm height (0.028), then come down again.
            Assert.IsFalse(Step(Over(c4, 0.02f), t += Dt));
            Assert.IsFalse(Step(Over(c4, 0.0f), t += Dt), "still disarmed");

            Assert.IsFalse(Step(Over(c4, 0.05f), t += Dt));
            Assert.IsTrue(Step(Over(c4, 0.0f), t += Dt), "re-armed above the plane + RearmHeight");
        }

        [Test]
        public void Restrike_Within25ms_Ignored()
        {
            BarSpec c4 = Bar(60);
            const float dt = 0.005f;

            Step(Over(c4, 0.05f), 0.000f, dt: dt);
            Assert.IsTrue(Step(Over(c4, 0.0f), 0.005f, dt: dt));
            Step(Over(c4, 0.05f), 0.010f, dt: dt);
            Assert.IsFalse(Step(Over(c4, 0.0f), 0.015f, dt: dt), "10 ms after the last strike");
            Step(Over(c4, 0.05f), 0.040f, dt: dt);
            Assert.IsTrue(Step(Over(c4, 0.0f), 0.045f, dt: dt), "40 ms after the last strike");
        }

        [Test]
        public void TwoMallets_SameBar_Alternating12PerSecond_AllDetected()
        {
            BarSpec c4 = Bar(60);
            float plane = _detector.HitPlaneY(BarRow.Natural);
            const float amplitude = 0.04f;
            const float frequency = 6f; // per mallet: 12 strikes per second in total
            int[] strikes = new int[2];

            for (int frame = 0; frame < 180; frame++)
            {
                float t = frame * Dt;
                for (int mallet = 0; mallet < 2; mallet++)
                {
                    float phase = 2f * Mathf.PI * frequency * (t - mallet / 12f);
                    Vector3 head = Over(c4, plane + amplitude * Mathf.Cos(phase));
                    if (Step(head, t, out StrikeHit hit, mallet))
                    {
                        Assert.AreEqual(c4.Index, hit.BarIndex);
                        strikes[mallet]++;
                    }
                }
            }

            Assert.AreEqual(12, strikes[0]);
            Assert.AreEqual(12, strikes[1]);
        }

        [Test]
        public void LateralMoveBelowPlane_IntoNeighbor_NoStrike()
        {
            BarSpec c4 = Bar(60);
            BarSpec d4 = Bar(62);

            Step(Over(c4, 0.005f), 0f);
            Assert.IsFalse(Step(Over(d4, 0.004f), Dt));
            Assert.IsFalse(Step(Over(d4, 0.000f), 2f * Dt));
        }

        [Test]
        public void Resample_AfterSlide_NoFalseStrike()
        {
            BarSpec c4 = Bar(60);

            Step(Over(c4, 0.05f), 0f);
            _detector.ResetAll(); // InstrumentAnchor.Moved
            Assert.IsFalse(Step(Over(c4, -0.05f), Dt));
            Assert.IsFalse(Step(Over(c4, -0.06f), 2f * Dt));
        }

        [Test]
        public void GlitchStep_Over0_5_NoStrike()
        {
            BarSpec c4 = Bar(60);

            Step(Over(c4, 0.30f), 0f);
            Assert.IsFalse(Step(new Vector3(c4.X + 0.45f, -0.30f, c4.CenterLocal.z), Dt));
            Assert.IsFalse(Step(new Vector3(c4.X + 0.45f, -0.31f, c4.CenterLocal.z), 2f * Dt));
        }

        [Test]
        public void NoAllocations_1000Frames()
        {
            BarSpec c4 = Bar(60);
            BarSpec cSharp4 = Bar(61);
            StrikeDetector detector = _detector;

            void Run()
            {
                for (int frame = 0; frame < 1000; frame++)
                {
                    float t = frame * Dt;
                    float y = 0.03f * Mathf.Cos(2f * Mathf.PI * 5f * t);
                    detector.Step(0, new Vector3(c4.X, y + 0.016f, c4.CenterLocal.z), Dt, t, out _);
                    detector.Step(1, new Vector3(cSharp4.X, y + 0.038f, cSharp4.CenterLocal.z), Dt, t, out _);
                }
            }

            Run(); // warm up
            Assert.That(Run, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }
    }

    public class VelocityTests
    {
        StrikeConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<StrikeConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void MinSpeed_0_02()
        {
            Assert.AreEqual(0.02f, StrikeDetector.Velocity01(0.25f, _config), 1e-5f);
            Assert.AreEqual(0.02f, StrikeDetector.Velocity01(0.26f, _config), 1e-5f, "tiny velocities are floored");
        }

        [Test]
        public void MaxSpeed_1()
        {
            Assert.AreEqual(1f, StrikeDetector.Velocity01(4.0f, _config), 1e-5f);
            Assert.AreEqual(1f, StrikeDetector.Velocity01(12f, _config), 1e-5f);
        }

        [Test]
        public void Midpoint_CurveExponent0_8()
        {
            float midpoint = (0.25f + 4.0f) * 0.5f;
            Assert.AreEqual(Mathf.Pow(0.5f, 0.8f), StrikeDetector.Velocity01(midpoint, _config), 1e-4f);
        }
    }
}
