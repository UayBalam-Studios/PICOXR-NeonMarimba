using System.Collections.Generic;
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
        public void IntoTheGapBetweenNaturals_StrikesTheNearerBar()
        {
            BarSpec c4 = Bar(60);
            BarSpec d4 = Bar(62);
            float leftEdge = c4.X + c4.Width * 0.5f;
            float rightEdge = d4.X - d4.Width * 0.5f;
            const float z = 0.05f; // in front of the accidentals

            // GM-05b: the 3.2 cm head can't fall through a gap of a few millimetres; it lands on the nearer bar.
            Step(new Vector3(leftEdge + 0.001f, 0.05f, z), 0f);
            Assert.IsTrue(Step(new Vector3(leftEdge + 0.001f, 0.0f, z), Dt, out StrikeHit nearC4));
            Assert.AreEqual(c4.Index, nearC4.BarIndex);

            Step(new Vector3(rightEdge - 0.001f, 0.05f, z), 2f * Dt, mallet: 1);
            Assert.IsTrue(Step(new Vector3(rightEdge - 0.001f, 0.0f, z), 3f * Dt, out StrikeHit nearD4, mallet: 1));
            Assert.AreEqual(d4.Index, nearD4.BarIndex);
        }

        [Test]
        public void IntoTheSpaceWithNoAccidental_NoStrike()
        {
            BarSpec dSharp4 = Bar(63);
            BarSpec fSharp4 = Bar(66);
            float x = (dSharp4.X + fSharp4.X) * 0.5f; // over E4 and F4, where no accidental is
            float z = Bar(64).BackZ + 0.01f; // past the naturals: nothing under the accidentals' plane here

            Step(new Vector3(x, 0.10f, z), 0f);
            Assert.IsFalse(Step(new Vector3(x, 0.0f, z), Dt), "a 6 cm space is a real space");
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
        public void LateralMoveBelowPlane_IntoNeighbor_WithTheGrip_Slides()
        {
            BarSpec c4 = Bar(60);
            BarSpec d4 = Bar(62);

            _detector.SetGrip(0, true);
            Step(Over(c4, 0.005f), 0f);
            Assert.IsTrue(Step(Over(d4, 0.004f), Dt, out StrikeHit hit), "GM-05b: sliding onto the neighbour sounds it");
            Assert.AreEqual(d4.Index, hit.BarIndex);
            Assert.IsTrue(hit.Dragged);
            Assert.IsFalse(Step(Over(d4, 0.000f), 2f * Dt), "staying on it doesn't");
        }

        [Test]
        public void LateralMoveBelowPlane_IntoNeighbor_WithoutTheGrip_Silent()
        {
            BarSpec c4 = Bar(60);
            BarSpec d4 = Bar(62);

            Step(Over(c4, 0.005f), 0f);
            Assert.IsFalse(Step(Over(d4, 0.004f), Dt), "GM-05b (2026-11-24): without the grip a mallet only strikes");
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

    /// <summary>
    /// GM-05b slides on the Standard layout, with mallet 0's grip held (as a slide needs since 2026-11-24): a head that
    /// stays at bar level (from 10 cm under a bar's top to just over it) and slides onto another bar sounds it; a gap
    /// narrower than the head belongs to the nearer bar. A slide's first note is as loud as the strike that began it (or,
    /// unstruck, as it slid), and each next bar a DragDecay fainter, down to DragMinVelocity01. In front of the
    /// accidentals (z = 0.05) the naturals' hit plane is at y = 0.016.
    /// </summary>
    public class SlideTests
    {
        const float Dt = 1f / 90f;
        const float FrontZ = 0.05f;
        const float BarLevel = 0.006f; // 1 cm below the naturals' hit plane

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
            _detector = NewDetector();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_instrument);
            Object.DestroyImmediate(_strike);
        }

        StrikeDetector NewDetector()
        {
            var detector = new StrikeDetector(_strike);
            detector.SetLayout(_layout);
            detector.SetGrip(0, true);
            return detector;
        }

        BarSpec Bar(int midi) => _layout[_layout.IndexOfMidi(midi)];

        /// <summary>
        /// Brings the head straight down onto <paramref name="bar"/> at <paramref name="speed"/> m/s, from 4 cm over
        /// BarLevel to BarLevel; returns the strike.
        /// </summary>
        StrikeHit StrikeDown(BarSpec bar, float speed, ref float t)
        {
            float y = BarLevel + 0.04f;
            _detector.Step(0, new Vector3(bar.X, y, FrontZ), Dt, t, out _);
            while (y > BarLevel)
            {
                y = Mathf.Max(BarLevel, y - speed * Dt);
                t += Dt;
                if (_detector.Step(0, new Vector3(bar.X, y, FrontZ), Dt, t, out StrikeHit hit)) return hit;
            }

            Assert.Fail($"no strike on {bar.Midi} at {speed} m/s");
            return default;
        }

        /// <summary>Slides along x from <paramref name="fromX"/> to <paramref name="toX"/> at y, z; returns the MIDI notes heard.</summary>
        List<int> Slide(float fromX, float toX, float y, float speed, ref float t, List<StrikeHit> hits = null, float z = FrontZ)
        {
            var heard = new List<int>();
            float direction = Mathf.Sign(toX - fromX);
            float x = fromX;
            if (t == 0f) _detector.Step(0, new Vector3(x, y, z), Dt, t, out _);
            while ((toX - x) * direction > 0f)
            {
                x += direction * Mathf.Min(speed * Dt, Mathf.Abs(toX - x));
                t += Dt;
                if (!_detector.Step(0, new Vector3(x, y, z), Dt, t, out StrikeHit hit)) continue;

                heard.Add(_layout[hit.BarIndex].Midi);
                hits?.Add(hit);
            }

            return heard;
        }

        [Test]
        public void AcrossTheNaturals_SoundsEachBarItReaches()
        {
            float t = 0f;
            var hits = new List<StrikeHit>();
            List<int> heard = Slide(Bar(60).X, Bar(65).X, BarLevel, 1.0f, ref t, hits);

            CollectionAssert.AreEqual(new[] { 62, 64, 65 }, heard, "C4 → F4: D4, E4 and F4 (it started on C4)");
            float expected = StrikeDetector.DragVelocity01(1.0f, _strike); // unstruck: the first note as it slid
            foreach (StrikeHit hit in hits)
            {
                Assert.IsTrue(hit.Dragged);
                Assert.AreEqual(1.0f, hit.Speed, 1e-3f);
                Assert.AreEqual(expected, hit.Velocity01, 1e-5f);
                expected = StrikeDetector.NextDragVelocity01(expected, _strike); // then each a little fainter
            }
        }

        [Test]
        public void BackAndForth_SoundsEachWay()
        {
            float t = 0f;
            CollectionAssert.AreEqual(new[] { 62 }, Slide(Bar(60).X, Bar(62).X, BarLevel, 0.8f, ref t));
            CollectionAssert.AreEqual(new[] { 60 }, Slide(Bar(62).X, Bar(60).X, BarLevel, 0.8f, ref t));
        }

        [Test]
        public void IntoTheGapAndBack_Silent()
        {
            float t = 0f;
            float nearC4 = Bar(60).X + Bar(60).Width * 0.5f + 0.001f; // in the gap, on the C4 side
            CollectionAssert.IsEmpty(Slide(Bar(60).X, nearC4, BarLevel, 0.8f, ref t));
            CollectionAssert.IsEmpty(Slide(nearC4, Bar(60).X, BarLevel, 0.8f, ref t), "back onto the bar it came from");
        }

        [Test]
        public void AcrossTheGap_TheNeighbourSoundsFromHalfway()
        {
            BarSpec c4 = Bar(60);
            BarSpec d4 = Bar(62);
            float leftEdge = c4.X + c4.Width * 0.5f;
            float rightEdge = d4.X - d4.Width * 0.5f;
            float t = 0f;
            float before = leftEdge + (rightEdge - leftEdge) * 0.4f;

            CollectionAssert.IsEmpty(Slide(c4.X, before, BarLevel, 0.3f, ref t), "still the C4 side");
            CollectionAssert.AreEqual(new[] { 62 }, Slide(before, rightEdge - 0.0005f, BarLevel, 0.3f, ref t),
                "D4 as soon as the head is nearer to it, before it is over D4 itself");
        }

        [Test]
        public void Slow_StillSounds()
        {
            float t = 0f;
            var hits = new List<StrikeHit>();
            CollectionAssert.AreEqual(new[] { 62, 64 }, Slide(Bar(60).X, Bar(64).X, BarLevel, 0.1f, ref t, hits), "a slow drag, one bar at a time");
            Assert.GreaterOrEqual(hits[0].Velocity01, _strike.DragMinVelocity01, "and audibly");
        }

        [Test]
        public void SlowerThanDragMinSpeed_Silent()
        {
            float t = 0f;
            CollectionAssert.IsEmpty(Slide(Bar(60).X, Bar(64).X, BarLevel, 0.03f, ref t), "below DragMinSpeed 0.05 m/s");
        }

        [Test]
        public void PushedDeepIntoTheBars_StillSlides()
        {
            float t = 0f;
            float y = _detector.HitPlaneY(BarRow.Natural) - 0.08f; // 8 cm through: the visual clamp still shows it on top
            CollectionAssert.AreEqual(new[] { 62, 64, 65 }, Slide(Bar(60).X, Bar(65).X, y, 0.6f, ref t));
        }

        [Test]
        public void WhileSinking_StillSlides()
        {
            BarSpec c4 = Bar(60);
            BarSpec d4 = Bar(62);
            float t = 0f;
            _detector.Step(0, new Vector3(c4.X, BarLevel, FrontZ), Dt, t, out _);

            // 0.2 m/s along the bars while sinking at 0.3 m/s: steeper than DragMaxSlope but slower than DragSteepSpeed.
            int notes = 0;
            for (int frame = 1; frame <= 30; frame++)
            {
                var head = new Vector3(c4.X + 0.2f * Dt * frame, BarLevel - 0.3f * Dt * frame, FrontZ);
                if (_detector.Step(0, head, Dt, t += Dt, out StrikeHit hit) && hit.BarIndex == d4.Index) notes++;
            }

            Assert.AreEqual(1, notes);
        }

        [Test]
        public void TooDeep_Silent()
        {
            float t = 0f;
            float y = _detector.HitPlaneY(BarRow.Natural) - _strike.DragDepth - 0.01f;
            CollectionAssert.IsEmpty(Slide(Bar(60).X, Bar(65).X, y, 1.0f, ref t), "through the bars, not on them");
        }

        [Test]
        public void Hovering_Silent()
        {
            float t = 0f;
            float y = _detector.HitPlaneY(BarRow.Natural) + 0.01f;
            CollectionAssert.IsEmpty(Slide(Bar(60).X, Bar(65).X, y, 1.0f, ref t), "1 cm above the bars");
        }

        [Test]
        public void FasterIsLouder_UpToDragMaxVelocity()
        {
            float soft = SlideVelocity(0.4f);
            float firm = SlideVelocity(1.2f);
            float fast = SlideVelocity(4.0f);

            Assert.Less(soft, firm);
            Assert.Less(firm, fast);
            Assert.Greater(soft, _strike.DragMinVelocity01, "every slide is audible");
            Assert.AreEqual(_strike.DragMaxVelocity01, fast, 1e-5f, "a slide never sounds louder than DragMaxVelocity01");
            Assert.Less(fast, StrikeDetector.Velocity01(_strike.MaxStrikeSpeed, _strike), "a full strike is louder than any slide");
        }

        float SlideVelocity(float speed)
        {
            _detector = NewDetector(); // a fresh one: the restrike lockout counts from the last run's notes
            float t = 0f;
            var hits = new List<StrikeHit>();
            Slide(Bar(60).X, Bar(62).X, BarLevel, speed, ref t, hits);
            Assert.AreEqual(1, hits.Count, $"one note at {speed} m/s");
            return hits[0].Velocity01;
        }

        [Test]
        public void OntoABarFromItsFrontEdge_Sounds()
        {
            BarSpec c4 = Bar(60);
            float t = 0f;
            _detector.Step(0, new Vector3(c4.X, BarLevel, c4.FrontZ - 0.03f), Dt, t, out _);
            bool heard = false;
            for (float z = c4.FrontZ - 0.03f; z < c4.FrontZ + 0.03f;)
            {
                z += 0.5f * Dt;
                t += Dt;
                if (_detector.Step(0, new Vector3(c4.X, BarLevel, z), Dt, t, out StrikeHit hit))
                {
                    Assert.IsFalse(heard, "once");
                    Assert.AreEqual(c4.Index, hit.BarIndex);
                    heard = true;
                }
            }

            Assert.IsTrue(heard);
        }

        [Test]
        public void StrikeThenSlide_SoundsTheStruckBarThenTheNewOne()
        {
            BarSpec c4 = Bar(60);
            float t = 0f;
            _detector.Step(0, new Vector3(c4.X, 0.05f, FrontZ), Dt, t, out _);
            Assert.IsTrue(_detector.Step(0, new Vector3(c4.X, BarLevel, FrontZ), Dt, t += Dt, out StrikeHit strike));
            Assert.IsFalse(strike.Dragged);
            Assert.AreEqual(c4.Index, strike.BarIndex);

            CollectionAssert.AreEqual(new[] { 62 }, Slide(c4.X, Bar(62).X, BarLevel, 0.8f, ref t));
        }

        [Test]
        public void StrokeFollowingThroughUnderTheAccidentals_OneNote()
        {
            BarSpec c4 = Bar(60);
            BarSpec cSharp4 = Bar(61);
            float x = c4.X + 0.014f; // under C#4's span too
            Assert.IsTrue(cSharp4.ContainsXZ(x, cSharp4.FrontZ + 0.01f, 0f), "precondition: under C#4");

            // Down at 2 m/s and away at 1 m/s, from 3 cm in front of C#4, on through C4's back end to 6 cm under the
            // naturals; then back up the same way.
            var path = new List<Vector3>();
            for (int frame = 0; frame <= 14; frame++)
            {
                path.Add(new Vector3(x, 0.06f - 2f * Dt * frame, cSharp4.FrontZ - 0.03f + 1f * Dt * frame));
            }

            for (int frame = 13; frame >= 0; frame--) path.Add(path[frame]);

            int notes = 0;
            float t = 0f;
            foreach (Vector3 head in path)
            {
                bool struck = _detector.Step(0, head, Dt, t, out StrikeHit hit);
                t += Dt;
                if (!struck) continue;

                notes++;
                Assert.AreEqual(c4.Index, hit.BarIndex, "the natural it came down on");
                Assert.IsFalse(hit.Dragged);
            }

            Assert.AreEqual(1, notes);
        }

        [Test]
        public void SteepOntoTheNeighbour_IsAFollowThroughNotASlide()
        {
            BarSpec c4 = Bar(60);
            BarSpec d4 = Bar(62);

            _detector.Step(0, new Vector3(c4.X + 0.02f, 0.014f, FrontZ), Dt, 0f, out _);
            Assert.IsFalse(_detector.Step(0, new Vector3(d4.X - 0.02f, -0.02f, FrontZ), Dt, Dt, out _),
                "1.6 cm along the bars and 3.4 cm down: steeper than DragMaxSlope");
        }

        [Test]
        public void WithoutTheGrip_NoSlide()
        {
            _detector.SetGrip(0, false);
            float t = 0f;
            CollectionAssert.IsEmpty(Slide(Bar(60).X, Bar(67).X, BarLevel, 1.0f, ref t), "a mallet whose grip isn't held only strikes");
        }

        [Test]
        public void WithoutTheGrip_TheStrikeSounds_ItsForceItsOwn()
        {
            _detector.SetGrip(0, false);
            float t = 0f;
            StrikeHit strike = StrikeDown(Bar(60), 3.0f, ref t);

            Assert.IsFalse(strike.Dragged);
            Assert.AreEqual(StrikeDetector.Velocity01(strike.Speed, _strike), strike.Velocity01, 1e-5f);
            CollectionAssert.IsEmpty(Slide(Bar(60).X, Bar(65).X, BarLevel, 1.0f, ref t), "dragged on without the grip: no more notes");
        }

        [Test]
        public void StruckWithTheGrip_TheForceCarriesIntoTheSlideAndFades()
        {
            float t = 0f;
            StrikeHit strike = StrikeDown(Bar(60), 4.0f, ref t);
            var hits = new List<StrikeHit>();
            CollectionAssert.AreEqual(new[] { 62, 64, 65, 67 }, Slide(Bar(60).X, Bar(67).X, BarLevel, 0.3f, ref t, hits));

            float expected = strike.Velocity01;
            foreach (StrikeHit hit in hits)
            {
                expected *= _strike.DragDecay;
                Assert.IsTrue(hit.Dragged);
                Assert.AreEqual(expected, hit.Velocity01, 1e-5f, "DragDecay of the note before, however fast it slid");
            }

            Assert.Greater(hits[0].Velocity01, _strike.DragMaxVelocity01, "a hard strike's slide is louder than any unstruck slide");
        }

        [Test]
        public void HarderStrike_LouderSlide()
        {
            float t = 0f;
            StrikeDown(Bar(60), 0.8f, ref t);
            var soft = new List<StrikeHit>();
            Slide(Bar(60).X, Bar(62).X, BarLevel, 0.5f, ref t, soft);

            _detector = NewDetector();
            t = 0f;
            StrikeDown(Bar(60), 3.0f, ref t);
            var hard = new List<StrikeHit>();
            Slide(Bar(60).X, Bar(62).X, BarLevel, 0.5f, ref t, hard);

            Assert.AreEqual(1, soft.Count);
            Assert.AreEqual(1, hard.Count);
            Assert.Greater(hard[0].Velocity01, soft[0].Velocity01);
        }

        [Test]
        public void ALongSlide_FadesToDragMinVelocity_AndStaysAudible()
        {
            float t = 0f;
            StrikeDown(Bar(48), 3.0f, ref t);
            var hits = new List<StrikeHit>();
            Slide(Bar(48).X, Bar(84).X, BarLevel, 0.8f, ref t, hits);

            Assert.AreEqual(21, hits.Count, "C3 → C6: every natural after C3");
            for (int i = 1; i < hits.Count; i++) Assert.LessOrEqual(hits[i].Velocity01, hits[i - 1].Velocity01, "never louder than the note before");
            Assert.AreEqual(_strike.DragMinVelocity01, hits[hits.Count - 1].Velocity01, 1e-5f, "it fades to the floor and stays there");
        }

        [Test]
        public void SoftStrike_ItsSlideNeverLouder()
        {
            float t = 0f;
            StrikeHit strike = StrikeDown(Bar(60), 0.3f, ref t);
            Assert.Less(strike.Velocity01, _strike.DragMinVelocity01, "precondition: softer than the floor");

            var hits = new List<StrikeHit>();
            Slide(Bar(60).X, Bar(64).X, BarLevel, 0.3f, ref t, hits);
            Assert.AreEqual(2, hits.Count);
            foreach (StrikeHit hit in hits) Assert.AreEqual(strike.Velocity01, hit.Velocity01, 1e-5f);
        }

        [Test]
        public void StruckWithoutTheGrip_ThenGripped_TheSlideStartsAfresh()
        {
            _detector.SetGrip(0, false);
            float t = 0f;
            StrikeDown(Bar(60), 3.0f, ref t);
            _detector.SetGrip(0, true);
            var hits = new List<StrikeHit>();
            Slide(Bar(60).X, Bar(62).X, BarLevel, 0.5f, ref t, hits);

            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual(StrikeDetector.DragVelocity01(0.5f, _strike), hits[0].Velocity01, 1e-5f, "the strike's force was its own note's");
        }

        [Test]
        public void LettingGoOfTheGrip_EndsTheSlide()
        {
            float t = 0f;
            StrikeDown(Bar(60), 3.0f, ref t);
            CollectionAssert.AreEqual(new[] { 62 }, Slide(Bar(60).X, Bar(62).X, BarLevel, 0.5f, ref t));

            _detector.SetGrip(0, false);
            CollectionAssert.IsEmpty(Slide(Bar(62).X, Bar(65).X, BarLevel, 0.5f, ref t), "let go: silent");

            _detector.SetGrip(0, true);
            var hits = new List<StrikeHit>();
            CollectionAssert.AreEqual(new[] { 67 }, Slide(Bar(65).X, Bar(67).X, BarLevel, 0.5f, ref t, hits));
            Assert.AreEqual(StrikeDetector.DragVelocity01(0.5f, _strike), hits[0].Velocity01, 1e-5f, "gripped again: a fresh slide");
        }

        [Test]
        public void LiftedOffTheBars_TheNextStrikeSetsANewForce()
        {
            float t = 0f;
            StrikeDown(Bar(60), 3.0f, ref t);
            Slide(Bar(60).X, Bar(64).X, BarLevel, 0.5f, ref t);

            StrikeHit second = StrikeDown(Bar(65), 1.5f, ref t); // lifted 4 cm over F4, then down more gently
            var hits = new List<StrikeHit>();
            Slide(Bar(65).X, Bar(67).X, BarLevel, 0.5f, ref t, hits);
            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual(StrikeDetector.NextDragVelocity01(second.Velocity01, _strike), hits[0].Velocity01, 1e-5f, "from the new strike, not the old slide");
        }

        [Test]
        public void SampleGrip_TheGripsTravelCounts_WithHysteresis()
        {
            _detector.SetGrip(0, false);
            _detector.SampleGrip(0, false, 0.29f);
            Assert.IsFalse(_detector.GripHeld(0), "under GripHoldValue 0.3");
            _detector.SampleGrip(0, false, 0.30f);
            Assert.IsTrue(_detector.GripHeld(0), "held lightly, the button not yet reporting pressed");
            _detector.SampleGrip(0, false, 0.16f);
            Assert.IsTrue(_detector.GripHeld(0), "still held until it eases under GripReleaseValue 0.15");
            _detector.SampleGrip(0, false, 0.14f);
            Assert.IsFalse(_detector.GripHeld(0));
            _detector.SampleGrip(0, true, 0f);
            Assert.IsTrue(_detector.GripHeld(0), "the button alone");
        }

        [Test]
        public void HardHit_FollowingThroughDeepUnderTheBars_TheSlideGoesOn()
        {
            float t = 0f;
            StrikeHit strike = StrikeDown(Bar(60), 4.0f, ref t);

            // The hand carries on 18 cm under the bars (past DragDepth 10 cm) before the drag begins.
            float deep = _detector.HitPlaneY(BarRow.Natural) - 0.18f;
            for (float y = BarLevel; y > deep;)
            {
                y = Mathf.Max(deep, y - 1.5f * Dt);
                t += Dt;
                Assert.IsFalse(_detector.Step(0, new Vector3(Bar(60).X, y, FrontZ), Dt, t, out _), "straight down: no more notes");
            }

            var hits = new List<StrikeHit>();
            CollectionAssert.AreEqual(new[] { 62, 64 }, Slide(Bar(60).X, Bar(64).X, deep, 0.5f, ref t, hits), "the slide goes on");
            Assert.AreEqual(strike.Velocity01 * _strike.DragDecay, hits[0].Velocity01, 1e-5f, "with the strike's force");
        }

        [Test]
        public void DeepUnderTheBars_NoSlideBegun_Silent()
        {
            float t = 0f;
            float deep = _detector.HitPlaneY(BarRow.Natural) - 0.18f;
            CollectionAssert.IsEmpty(Slide(Bar(60).X, Bar(65).X, deep, 0.5f, ref t), "past DragDepth a slide doesn't begin");
        }

        [Test]
        public void PastSlideHoldDepth_TheSlideEnds()
        {
            float t = 0f;
            StrikeDown(Bar(60), 4.0f, ref t);
            float plane = _detector.HitPlaneY(BarRow.Natural);
            float tooDeep = plane - _strike.SlideHoldDepth - 0.02f;
            float deep = plane - 0.18f;
            for (float y = BarLevel; y > tooDeep;)
            {
                y = Mathf.Max(tooDeep, y - 1.5f * Dt);
                t += Dt;
                _detector.Step(0, new Vector3(Bar(60).X, y, FrontZ), Dt, t, out _);
            }

            for (float y = tooDeep; y < deep;)
            {
                y = Mathf.Min(deep, y + 1.0f * Dt);
                t += Dt;
                _detector.Step(0, new Vector3(Bar(60).X, y, FrontZ), Dt, t, out _);
            }

            CollectionAssert.IsEmpty(Slide(Bar(60).X, Bar(65).X, deep, 0.5f, ref t), "through the bars: the slide ended");
        }

        [Test]
        public void SteepFollowThroughOntoTheNeighbour_ThenAlongIt_TheNeighbourSounds()
        {
            BarSpec c4 = Bar(60);
            BarSpec d4 = Bar(62);
            float t = 0f;
            StrikeHit strike = StrikeDown(c4, 3.0f, ref t);

            // One steep frame down onto D4 (8 cm down, about 5 cm along): a follow-through, not a slide...
            float y = BarLevel - 0.08f;
            t += Dt;
            Assert.IsFalse(_detector.Step(0, new Vector3(d4.X - 0.01f, y, FrontZ), Dt, t, out _));

            // ...but D4 isn't skipped: moving along it, it sounds, with the strike's force.
            var hits = new List<StrikeHit>();
            CollectionAssert.AreEqual(new[] { 62 }, Slide(d4.X - 0.01f, d4.X + 0.01f, y, 0.3f, ref t, hits));
            Assert.AreEqual(strike.Velocity01 * _strike.DragDecay, hits[0].Velocity01, 1e-5f);
        }

        [Test]
        public void NoAllocations_SlidingBackAndForth()
        {
            float left = Bar(60).X;
            float right = Bar(67).X;
            StrikeDetector detector = _detector;

            void Run()
            {
                for (int frame = 0; frame < 1000; frame++)
                {
                    float t = frame * Dt;
                    float x = Mathf.Lerp(left, right, Mathf.PingPong(t, 1f));
                    detector.SetGrip(0, frame % 200 < 150);
                    detector.Step(0, new Vector3(x, BarLevel, FrontZ), Dt, t, out _);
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

        [Test]
        public void Drag_MinSpeedToMaxSpeed_DragMinToDragMaxVelocity()
        {
            Assert.AreEqual(0.2f, StrikeDetector.DragVelocity01(0.05f, _config), 1e-5f, "DragMinVelocity01: always audible");
            Assert.AreEqual(0.7f, StrikeDetector.DragVelocity01(1.5f, _config), 1e-5f);
            Assert.AreEqual(0.7f, StrikeDetector.DragVelocity01(9f, _config), 1e-5f, "never above DragMaxVelocity01");
            Assert.AreEqual(Mathf.Lerp(0.2f, 0.7f, Mathf.Pow(0.5f, 0.8f)), StrikeDetector.DragVelocity01((0.05f + 1.5f) * 0.5f, _config), 1e-4f);
        }

        [Test]
        public void NextDrag_DragDecayOfTheNoteBefore_DownToDragMinVelocity()
        {
            Assert.AreEqual(0.9f, StrikeDetector.NextDragVelocity01(1f, _config), 1e-5f, "DragDecay 0.9");
            Assert.AreEqual(0.45f, StrikeDetector.NextDragVelocity01(0.5f, _config), 1e-5f);
            Assert.AreEqual(0.2f, StrikeDetector.NextDragVelocity01(0.21f, _config), 1e-5f, "not below DragMinVelocity01 0.2");
            Assert.AreEqual(0.2f, StrikeDetector.NextDragVelocity01(0.2f, _config), 1e-5f, "and stays there");
            Assert.AreEqual(0.1f, StrikeDetector.NextDragVelocity01(0.1f, _config), 1e-5f, "never louder than a softer note before");
        }
    }
}
