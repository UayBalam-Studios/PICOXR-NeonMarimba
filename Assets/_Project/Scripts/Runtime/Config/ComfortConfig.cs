using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    public enum Handedness
    {
        Left,
        Right,
    }

    /// <summary>Comfort and session tunables (XR-03, XR-05, XR-14, GM-25).</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Comfort Config", fileName = "ComfortConfig")]
    public sealed class ComfortConfig : ScriptableObject
    {
        [Tooltip("XR-03: degrees per right-stick snap turn.")]
        public float SnapTurnDegrees = 45f;

        [Tooltip("XR-05: seated mode on first run.")]
        public bool SeatedModeDefault = false;

        [Tooltip("XR-05: seated eye height the Camera Offset raises the view to (m).")]
        public float SeatedTargetEyeHeight = 1.55f;

        [Tooltip("XR-14: decides which side the looper console stands on.")]
        public Handedness DominantHandDefault = Handedness.Right;

        [Tooltip("GM-25: scenario switch fade out (s).")]
        public float SceneFadeOutSeconds = 0.25f;

        [Tooltip("GM-25: scenario switch fade in (s).")]
        public float SceneFadeInSeconds = 0.35f;

        [Tooltip("GM-25: hold B/Y this long to quick-switch scenario (s).")]
        public float QuickSwitchHoldSeconds = 0.4f;
    }
}
