using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// GM-05's prediction (a development experiment, StrikeConfig.PredictionSeconds): off by default; on, a head coming down
    /// at 1 m/s strikes one frame before it crosses, exactly once; a head that stops 2 cm above the bar never strikes.
    /// The Standard layout's naturals' hit plane is at y = 0.016.
    /// </summary>
    public class StrikePredictionTests
    {
        const float Dt = 1f / 90f;

        InstrumentConfig _instrument;
        StrikeConfig _strike;
        InstrumentLayout _layout;
        BarSpec _c4;

        [SetUp]
        public void SetUp()
        {
            _instrument = ScriptableObject.CreateInstance<InstrumentConfig>();
            _strike = ScriptableObject.CreateInstance<StrikeConfig>();
            _layout = InstrumentLayout.Build(_instrument, RangePreset.Standard);
            _c4 = _layout[_layout.IndexOfMidi(60)];
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_instrument);
            Object.DestroyImmediate(_strike);
        }

        /// <summary>Runs the head through <paramref name="heights"/> over C4, one per frame; returns the frames that struck.</summary>
        int[] Strikes(float predictionSeconds, params float[] heights)
        {
            _strike.PredictionSeconds = predictionSeconds;
            var detector = new StrikeDetector(_strike);
            detector.SetLayout(_layout);
            var struck = new System.Collections.Generic.List<int>();
            for (int frame = 0; frame < heights.Length; frame++)
            {
                var head = new Vector3(_c4.X, heights[frame], _c4.CenterLocal.z);
                if (detector.Step(0, head, Dt, frame * Dt, out StrikeHit hit))
                {
                    Assert.AreEqual(_c4.Index, hit.BarIndex);
                    struck.Add(frame);
                }
            }

            return struck.ToArray();
        }

        // 1 m/s down from 5 cm: 0.0500, 0.0389, 0.0278, 0.0167 (above the plane), 0.0056 (past it), then resting.
        static readonly float[] Descent = { 0.05f, 0.05f - Dt, 0.05f - 2f * Dt, 0.05f - 3f * Dt, 0.05f - 4f * Dt, 0.004f, 0.004f, 0.004f };

        [Test]
        public void Prediction0_Unchanged()
        {
            Assert.AreEqual(0f, ScriptableObject.CreateInstance<StrikeConfig>().PredictionSeconds, "off by default");
            CollectionAssert.AreEqual(new[] { 4 }, Strikes(0f, Descent), "the frame that crosses the plane");
        }

        [Test]
        public void Prediction10ms_TriggersOneFrameEarly_NoDouble()
        {
            CollectionAssert.AreEqual(new[] { 3 }, Strikes(0.010f, Descent), "one frame early, and the real crossing doesn't strike again");
        }

        [Test]
        public void Prediction_StoppingAbove_NoPhantomWithin2cm()
        {
            // Coming down at up to 0.9 m/s and easing to a stop 2 cm above the hit plane.
            float[] stop = { 0.06f, 0.05f, 0.042f, 0.037f, 0.0362f, 0.036f, 0.036f, 0.036f };
            Assert.IsEmpty(Strikes(0.010f, stop), "10 ms");
            Assert.IsEmpty(Strikes(0.020f, stop), "20 ms");
        }
    }
}
