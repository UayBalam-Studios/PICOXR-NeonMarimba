namespace UayBalam.NeonMarimba.XR
{
    /// <summary>Seated-mode Camera Offset height (XR-05).</summary>
    public static class SeatedHeightMath
    {
        /// <summary>
        /// Camera Offset Y: standing → 0; seated → max(0, target eye height − measured camera floor height).
        /// </summary>
        public static float CameraOffsetY(bool seated, float cameraFloorHeight, float targetEyeHeight)
        {
            if (!seated) return 0f;

            float offset = targetEyeHeight - cameraFloorHeight;
            return offset > 0f ? offset : 0f;
        }
    }
}
