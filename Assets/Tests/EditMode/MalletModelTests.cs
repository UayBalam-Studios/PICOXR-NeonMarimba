using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class MalletModelTests
    {
        const float Tolerance = 1e-5f;

        StrikeConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<StrikeConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void Angle0_HeadOnForwardAxis_0_36()
        {
            var model = new MalletModel(_config) { AngleDegrees = 0f };
            Vector3 offset = model.HeadCenter - model.ShaftOrigin;

            Assert.AreEqual(0f, offset.x, Tolerance);
            Assert.AreEqual(0f, offset.y, Tolerance);
            Assert.AreEqual(0.36f, offset.z, Tolerance);
            Assert.AreEqual(new Vector3(0f, -0.01f, -0.02f), model.ShaftOrigin);
        }

        [Test]
        public void Angle20_HeadPitchedDown()
        {
            var model = new MalletModel(_config);
            Assert.AreEqual(20f, model.AngleDegrees);

            Vector3 direction = (model.HeadCenter - model.ShaftOrigin).normalized;
            Assert.AreEqual(0f, direction.x, Tolerance);
            Assert.AreEqual(-Mathf.Sin(20f * Mathf.Deg2Rad), direction.y, Tolerance);
            Assert.AreEqual(Mathf.Cos(20f * Mathf.Deg2Rad), direction.z, Tolerance);
            Assert.Less(model.HeadCenter.y, model.ShaftOrigin.y);
        }

        [Test]
        public void Tip_IsHeadPlusRadius()
        {
            var model = new MalletModel(_config);
            Vector3 tipOffset = model.Tip - model.HeadCenter;

            Assert.AreEqual(0.016f, tipOffset.magnitude, Tolerance);
            Assert.AreEqual(1f, Vector3.Dot(tipOffset.normalized, model.Direction), Tolerance);
        }
    }
}
