using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>Display, performance, save-timing and development-probe tunables (XR-12, PERF-01, TECH-08, Phase 12).</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Performance Config", fileName = "PerformanceConfig")]
    public sealed class PerformanceConfig : ScriptableObject
    {
        [Tooltip("XR-12: requested display refresh rate (Hz) when the device supports it.")]
        public float DisplayRefreshRateHz = 90f;

        [Tooltip("XR-12 (PRD v1.1): lowest acceptable fallback rate (Hz) when the requested one isn't supported.")]
        public float MinRefreshRateHz = 72f;

        [Header("Saving (TECH-08, §5.6)")]
        [Tooltip("A settings change is written this long after the last change (s), so stepper presses become one write.")]
        public float SaveDebounceSeconds = 0.5f;

        [Tooltip("While playing, progress is written this often (s), and only if TotalNotes changed.")]
        public float SavePeriodSeconds = 60f;

        [Header("Development builds (Phase 12)")]
        [Tooltip("FrameTimeLogger logs the average and longest frame, and the frames over budget, this often (s).")]
        public float FrameTimeLogIntervalSeconds = 10f;

        [Tooltip("LatencyProbe reports after this many live strikes: the frames from detection to the voice's Play() (0 expected).")]
        public int LatencyProbeStrikes = 200;
    }
}
