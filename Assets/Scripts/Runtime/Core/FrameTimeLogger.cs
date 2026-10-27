using ByteDance.PICO.XR;
using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Core
{
    /// <summary>
    /// Development builds only (PERF-01, Phase 12): every FrameTimeLogIntervalSeconds logs the average and longest frame,
    /// the frames over the display rate's budget and the garbage collections since the last line, for adb logcat. The
    /// statistics allocate nothing; only the log line does, once per interval. Disabled in release builds.
    /// </summary>
    public sealed class FrameTimeLogger : MonoBehaviour
    {
        [SerializeField] PerformanceConfig _config;

        FrameStats _stats;
        int _collections;

        void Awake()
        {
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
            enabled = false;
            return;
#else
            _stats = new FrameStats(_config.FrameTimeLogIntervalSeconds, 1f / Mathf.Max(1f, _config.DisplayRefreshRateHz));
            _collections = System.GC.CollectionCount(0);
#endif
        }

        void Update()
        {
            if (!_stats.Add(Time.unscaledDeltaTime)) return;

            // The next interval's budget follows the rate the display runs at (XR-12 may fall back to 72 Hz).
            float rate = PXR_System.GetSystemDisplayFrequency();
            if (rate > 1f) _stats.BudgetSeconds = 1f / rate;

            int collections = System.GC.CollectionCount(0);
            Log.Info($"Frame time: average {_stats.AverageMs:F2} ms, longest {_stats.MaxMs:F2} ms, {_stats.OverBudget} of {_stats.Frames} " +
                     $"frames over {_stats.BudgetSeconds * 1000f:F1} ms, {collections - _collections} GC.");
            _collections = collections;
        }
    }
}
