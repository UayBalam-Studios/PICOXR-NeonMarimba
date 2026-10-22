using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class DeadStrokeDetectorTests
    {
        const float Dt = 1f / 90f;

        InstrumentConfig _instrument;
        StrikeConfig _strike;
        InstrumentLayout _layout;
        DeadStrokeDetector _detector;
        BarSpec _c4;
        float _plane;

        [SetUp]
        public void SetUp()
        {
            _instrument = ScriptableObject.CreateInstance<InstrumentConfig>();
            _strike = ScriptableObject.CreateInstance<StrikeConfig>();
            _layout = InstrumentLayout.Build(_instrument, RangePreset.Standard);
            _detector = new DeadStrokeDetector(_strike);
            _detector.SetLayout(_layout);
            _c4 = _layout[_layout.IndexOfMidi(60)];
            _plane = _c4.TopY + _strike.HeadRadius;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_instrument);
            Object.DestroyImmediate(_strike);
        }

        int Rest(Vector3 head, int frames)
        {
            int damps = 0;
            for (int i = 0; i < frames; i++)
            {
                if (_detector.Step(0, head, Dt, out int bar))
                {
                    Assert.AreEqual(_c4.Index, bar);
                    damps++;
                }
            }

            return damps;
        }

        [Test]
        public void RestOnBar0_1s_DampsOnce()
        {
            Assert.AreEqual(1, Rest(new Vector3(_c4.X, _plane, _c4.CenterLocal.z), 45));
        }

        [Test]
        public void Moving_NoDamp()
        {
            const float speed = 0.2f; // above DampSpeedMax 0.08
            int damps = 0;
            for (int i = 0; i < 27; i++)
            {
                var head = new Vector3(_c4.X, _plane, 0.10f + speed * Dt * i);
                if (_detector.Step(0, head, Dt, out _)) damps++;
            }

            Assert.AreEqual(0, damps);
        }

        [Test]
        public void LeaveBand_Rearms()
        {
            var resting = new Vector3(_c4.X, _plane, _c4.CenterLocal.z);
            var lifted = new Vector3(_c4.X, _plane + 0.014f, _c4.CenterLocal.z); // outside ±DampContactBand

            Assert.AreEqual(1, Rest(resting, 18));
            Assert.AreEqual(0, Rest(lifted, 3));
            Assert.AreEqual(1, Rest(resting, 18), "re-armed after leaving the band");
        }
    }
}
