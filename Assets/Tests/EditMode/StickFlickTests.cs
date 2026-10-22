using NUnit.Framework;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class StickFlickTests
    {
        static StickFlick Create() => new StickFlick(0.75f, 0.25f);

        [Test]
        public void CrossThreshold_FiresOnce()
        {
            StickFlick flick = Create();

            Assert.AreEqual(FlickDirection.None, flick.Update(new Vector2(0.5f, 0f)));
            Assert.AreEqual(FlickDirection.Right, flick.Update(new Vector2(0.8f, 0f)));
            Assert.AreEqual(FlickDirection.None, flick.Update(new Vector2(1.0f, 0f)));
            Assert.AreEqual(FlickDirection.None, flick.Update(new Vector2(0.9f, 0f)));
        }

        [Test]
        public void NoRefireUntilRearm()
        {
            StickFlick flick = Create();
            flick.Update(new Vector2(-0.9f, 0f));

            Assert.AreEqual(FlickDirection.None, flick.Update(new Vector2(-0.5f, 0f)), "0.5 is above the re-arm level");
            Assert.AreEqual(FlickDirection.None, flick.Update(new Vector2(-0.9f, 0f)));
            Assert.AreEqual(FlickDirection.None, flick.Update(new Vector2(-0.1f, 0f)), "re-arms");
            Assert.AreEqual(FlickDirection.Left, flick.Update(new Vector2(-0.9f, 0f)));
        }

        [Test]
        public void DiagonalUsesDominantAxis()
        {
            Assert.AreEqual(FlickDirection.Up, Create().Update(new Vector2(0.6f, 0.8f)));
            Assert.AreEqual(FlickDirection.Down, Create().Update(new Vector2(-0.3f, -0.9f)));
            Assert.AreEqual(FlickDirection.Right, Create().Update(new Vector2(0.85f, -0.7f)));
        }
    }
}
