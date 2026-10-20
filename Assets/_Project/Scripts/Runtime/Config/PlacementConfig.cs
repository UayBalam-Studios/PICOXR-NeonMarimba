using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>Instrument placement tunables (GM-03, UI-03).</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Placement Config", fileName = "PlacementConfig")]
    public sealed class PlacementConfig : ScriptableObject
    {
        [Header("Distance (m)")]
        public float DistanceDefault = 0.30f;
        public float DistanceMin = 0.20f;
        public float DistanceMax = 0.45f;

        [Header("Height (m)")]
        [Tooltip("First-run PlayHeight = eye height × this, clamped.")]
        public float HeightFromEyeRatio = 0.58f;
        public float HeightMin = 0.55f;
        public float HeightMax = 1.25f;
        public float HeightNudgeStep = 0.01f;

        [Tooltip("GM-03: first-run height is measured once the camera is above this height (m)...")]
        public float FirstHeightMinCameraY = 0.5f;

        [Tooltip("...and tracking has been stable for this long (s).")]
        public float FirstHeightStableSeconds = 0.5f;

        [Header("Slide")]
        [Tooltip("|SlideOffset| <= max(0, TotalWidth / 2 - this).")]
        public float SlideEdgeMargin = 0.40f;
        public float SlideEaseSeconds = 0.12f;

        [Header("Left stick flicks")]
        public float FlickThreshold = 0.75f;
        public float FlickRearm = 0.25f;

        [Header("Calibration (UI-03)")]
        public float CalibrateHoldSeconds = 1.0f;

        [Header("Phase 1 placeholders (replaced by InstrumentLayout in Phase 2)")]
        [Tooltip("Placeholder instrument TotalWidth (m).")]
        public float PlaceholderWidth = 1.73f;

        [Tooltip("Placeholder OctaveWidth = 7 x InstrumentConfig.NaturalPitch (0.056) (m).")]
        public float PlaceholderOctaveWidth = 0.392f;
    }
}
