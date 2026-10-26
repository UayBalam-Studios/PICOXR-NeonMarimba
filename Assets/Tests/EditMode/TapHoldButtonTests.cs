using NUnit.Framework;
using UayBalam.NeonMarimba.XR;

namespace UayBalam.NeonMarimba.Tests
{
    public class TapHoldButtonTests
    {
        const float Frame = 1f / 72f;

        [Test]
        public void ShortPress_IsATapOnRelease()
        {
            var button = new TapHoldButton(1f);
            for (int i = 0; i < 20; i++) Assert.AreEqual(TapHoldResult.None, button.Update(true, Frame));
            Assert.Greater(button.Progress, 0.2f);

            Assert.AreEqual(TapHoldResult.Tap, button.Update(false, Frame));
            Assert.AreEqual(0f, button.Progress);
            Assert.AreEqual(TapHoldResult.None, button.Update(false, Frame));
        }

        [Test]
        public void Hold_FiresOnce_ReleaseFiresNothing()
        {
            var button = new TapHoldButton(1f);
            int holds = 0;
            for (int i = 0; i < 200; i++)
            {
                if (button.Update(true, Frame) == TapHoldResult.Hold) holds++;
            }

            Assert.AreEqual(1, holds);
            Assert.AreEqual(0f, button.Progress, "the fill empties once CLEAR fired");
            Assert.AreEqual(TapHoldResult.None, button.Update(false, Frame));
        }

        [Test]
        public void Hold_FiresAtHoldSeconds()
        {
            var button = new TapHoldButton(1f);
            int frames = 0;
            while (button.Update(true, 0.1f) != TapHoldResult.Hold) frames++;
            Assert.AreEqual(9, frames, "the tenth 0.1 s frame completes 1.0 s");
        }

        [Test]
        public void Reset_ForgetsThePress()
        {
            var button = new TapHoldButton(1f);
            button.Update(true, 0.5f);
            button.Reset();
            Assert.AreEqual(TapHoldResult.None, button.Update(false, Frame));
            Assert.IsFalse(button.IsDown);
        }
    }
}
