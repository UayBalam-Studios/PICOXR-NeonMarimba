using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>Display and performance tunables (XR-12, PERF-01).</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Performance Config", fileName = "PerformanceConfig")]
    public sealed class PerformanceConfig : ScriptableObject
    {
        [Tooltip("XR-12: requested display refresh rate (Hz) when the device supports it.")]
        public float DisplayRefreshRateHz = 90f;

        [Tooltip("XR-12 (PRD v1.1): lowest acceptable fallback rate (Hz) when the requested one isn't supported.")]
        public float MinRefreshRateHz = 72f;
    }
}
