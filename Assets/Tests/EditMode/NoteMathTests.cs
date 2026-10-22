using NUnit.Framework;
using UayBalam.NeonMarimba.Instrument;

namespace UayBalam.NeonMarimba.Tests
{
    public class NoteMathTests
    {
        [Test]
        public void A4_440()
        {
            Assert.AreEqual(440f, NoteMath.MidiToHz(69, 440f), 0.01f);
        }

        [Test]
        public void C4_261_63()
        {
            Assert.AreEqual(261.63f, NoteMath.MidiToHz(60, 440f), 0.01f);
        }

        [Test]
        public void FifthsIndex_G1_D2_F11()
        {
            Assert.AreEqual(1, NoteMath.FifthsIndex(7));
            Assert.AreEqual(2, NoteMath.FifthsIndex(2));
            Assert.AreEqual(11, NoteMath.FifthsIndex(5));
            Assert.AreEqual(0, NoteMath.FifthsIndex(0));
        }

        [Test]
        public void IsAccidental_Set()
        {
            for (int pc = 0; pc < 12; pc++)
            {
                bool expected = pc == 1 || pc == 3 || pc == 6 || pc == 8 || pc == 10;
                Assert.AreEqual(expected, NoteMath.IsAccidentalPitchClass(pc), $"pitch class {pc}");
                Assert.AreEqual(expected, NoteMath.IsAccidental(60 + pc), $"midi {60 + pc}");
            }
        }

        [Test]
        public void T60_C2_3s_C7_0_55s()
        {
            Assert.AreEqual(3.0f, NoteMath.T60Fundamental(36), 1e-4f);
            Assert.AreEqual(0.55f, NoteMath.T60Fundamental(96), 1e-4f);
            Assert.Greater(NoteMath.T60Fundamental(60), NoteMath.T60Fundamental(72));
        }
    }
}
