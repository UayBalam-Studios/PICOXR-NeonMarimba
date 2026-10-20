using NUnit.Framework;
using UayBalam.NeonMarimba.XR;

namespace UayBalam.NeonMarimba.Tests
{
    public class SeatedHeightMathTests
    {
        const float Target = 1.55f; // ComfortConfig.SeatedTargetEyeHeight

        [Test]
        public void Standing_Zero() => Assert.AreEqual(0f, SeatedHeightMath.CameraOffsetY(false, 1.10f, Target));

        [Test]
        public void Seated110_Offset45cm() =>
            Assert.AreEqual(0.45f, SeatedHeightMath.CameraOffsetY(true, 1.10f, Target), 1e-5f);

        [Test]
        public void EyeAboveTarget_Zero() => Assert.AreEqual(0f, SeatedHeightMath.CameraOffsetY(true, 1.70f, Target));
    }
}
