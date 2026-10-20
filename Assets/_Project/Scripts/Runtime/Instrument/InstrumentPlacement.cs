using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>Instrument anchor math in Camera Offset space (GM-03).</summary>
    public sealed class InstrumentPlacement
    {
        readonly PlacementConfig _config;

        public InstrumentPlacement(PlacementConfig config)
        {
            _config = config;
        }

        /// <summary>
        /// Anchor pose: the camera's floor point moved <paramref name="distance"/> along the camera's yaw-forward,
        /// at <paramref name="playHeight"/>, facing the camera's yaw.
        /// </summary>
        public static Pose AnchorPose(Vector3 cameraPosCO, float cameraYaw, float distance, float playHeight)
        {
            Quaternion yaw = Quaternion.Euler(0f, cameraYaw, 0f);
            Vector3 forward = yaw * Vector3.forward;
            var position = new Vector3(cameraPosCO.x, 0f, cameraPosCO.z) + forward * distance;
            position.y = playHeight;
            return new Pose(position, yaw);
        }

        /// <summary>First-run PlayHeight = clamp(eye height × HeightFromEyeRatio, HeightMin, HeightMax).</summary>
        public float DefaultHeight(float eyeHeight) =>
            ClampHeight(eyeHeight * _config.HeightFromEyeRatio);

        public float ClampHeight(float height) => Mathf.Clamp(height, _config.HeightMin, _config.HeightMax);

        /// <summary>The largest |SlideOffset|: max(0, TotalWidth / 2 − SlideEdgeMargin).</summary>
        public float MaxSlide(float totalWidth) => Mathf.Max(0f, totalWidth * 0.5f - _config.SlideEdgeMargin);

        public float ClampSlide(float offset, float totalWidth)
        {
            float max = MaxSlide(totalWidth);
            return Mathf.Clamp(offset, -max, max);
        }

        /// <summary>The SlideOffset after one flick: <paramref name="direction"/> (±1) octaves, clamped.</summary>
        public float SlideStep(float currentOffset, int direction, float totalWidth, float octaveWidth) =>
            ClampSlide(currentOffset + Mathf.Sign(direction) * octaveWidth, totalWidth);
    }
}
