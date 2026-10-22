using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>Development-build tunables.</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Debug Config", fileName = "DebugConfig")]
    public sealed class DebugConfig : ScriptableObject
    {
        [Tooltip("GM-17: dev builds, hold both grips this long to force a Surge (s).")]
        public float DevForceSurgeHoldSeconds = 1.0f;

        [Header("Reactive debug panel (dev builds)")]
        [Tooltip("Distance from the play position (m).")]
        public float DebugPanelDistance = 1.6f;
        [Tooltip("Azimuth from the rig's forward; negative is to the left (degrees).")]
        public float DebugPanelAzimuth = -40f;
        public float DebugPanelHeight = 1.4f;
        public float DebugPanelRefreshHz = 10f;
        [Tooltip("FPS smoothing time constant (s).")]
        public float DebugPanelFpsTau = 0.5f;
    }
}
