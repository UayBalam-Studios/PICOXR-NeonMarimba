using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class InstrumentPlacementTests
    {
        const float Tolerance = 0.0015f;
        const float OctaveWidth = 7f * 0.056f; // InstrumentConfig.NaturalPitch (Phase 2)

        PlacementConfig _config;
        InstrumentPlacement _placement;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<PlacementConfig>();
            _placement = new InstrumentPlacement(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void Anchor_0_30AheadOfCameraFloorPoint_FacingCameraYaw()
        {
            var camera = new Vector3(1f, 1.6f, 2f);

            Pose pose = InstrumentPlacement.AnchorPose(camera, 90f, _config.DistanceDefault, 0.9f);

            Assert.AreEqual(1.30f, pose.position.x, 1e-4f);
            Assert.AreEqual(0.90f, pose.position.y, 1e-4f);
            Assert.AreEqual(2.00f, pose.position.z, 1e-4f);
            Assert.AreEqual(90f, pose.rotation.eulerAngles.y, 1e-3f);
        }

        [Test]
        public void DefaultHeight_Eye1_60_Is0_928() =>
            Assert.AreEqual(0.928f, _placement.DefaultHeight(1.60f), 1e-4f);

        [Test]
        public void DefaultHeight_ClampedToMinMax()
        {
            Assert.AreEqual(_config.HeightMin, _placement.DefaultHeight(0.5f), 1e-4f);
            Assert.AreEqual(_config.HeightMax, _placement.DefaultHeight(3.0f), 1e-4f);
        }

        [Test]
        public void Slide_Standard_FirstFlick0_392_SecondClampedTo0_464()
        {
            const float totalWidth = 1.727f;

            float first = _placement.SlideStep(0f, +1, totalWidth, OctaveWidth);
            float second = _placement.SlideStep(first, +1, totalWidth, OctaveWidth);

            Assert.AreEqual(0.392f, first, Tolerance);
            Assert.AreEqual(0.464f, second, Tolerance);
        }

        [Test]
        public void Slide_Compact_ClampedTo0_212() =>
            Assert.AreEqual(0.212f, _placement.SlideStep(0f, +1, 1.224f, OctaveWidth), Tolerance);

        [Test]
        public void Slide_Concert_ClampedTo0_604()
        {
            float first = _placement.SlideStep(0f, -1, 2.008f, OctaveWidth);
            float second = _placement.SlideStep(first, -1, 2.008f, OctaveWidth);

            Assert.AreEqual(-0.392f, first, Tolerance);
            Assert.AreEqual(-0.604f, second, Tolerance);
        }
    }
}
