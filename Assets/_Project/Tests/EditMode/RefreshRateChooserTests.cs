using NUnit.Framework;
using UayBalam.NeonMarimba.XR;

namespace UayBalam.NeonMarimba.Tests
{
    public class RefreshRateChooserTests
    {
        [Test]
        public void Supported90_Picks90() =>
            Assert.AreEqual(90f, RefreshRateChooser.Choose(new[] { 72f, 90f, 120f }, 90f, 72f));

        [Test]
        public void No90_PicksClosestAtLeast72() =>
            Assert.AreEqual(96f, RefreshRateChooser.Choose(new[] { 60f, 72f, 96f, 120f }, 90f, 72f));

        [Test]
        public void OnlyBelowMinimum_ReturnsZero() =>
            Assert.AreEqual(0f, RefreshRateChooser.Choose(new[] { 60f }, 90f, 72f));
    }
}
