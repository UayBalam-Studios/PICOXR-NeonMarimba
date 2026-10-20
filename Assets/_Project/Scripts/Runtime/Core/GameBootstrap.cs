using ByteDance.PICO.XR;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.XR;
using UnityEngine;

namespace UayBalam.NeonMarimba.Core
{
    /// <summary>
    /// Boot (TECH-03, TECH-04, TECH-05): builds the service registry, registers the configs, SessionState and StrikeBus,
    /// requests the display refresh rate (XR-12), logs the audio configuration (AUD-06), and boots the first
    /// scenario through ScenarioService.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] ComfortConfig _comfort;
        [SerializeField] PerformanceConfig _performance;
        [SerializeField] PlacementConfig _placement;
        [SerializeField] DebugConfig _debug;
        [SerializeField] InstrumentConfig _instrument;
        [SerializeField] StrikeConfig _strike;
        [SerializeField] AudioConfig _audio;
        [SerializeField] FeedbackConfig _feedback;
        [SerializeField] ReactiveConfig _reactive;
        [SerializeField] LooperConfig _looper;

        float _pendingRefreshRate = -1f;

        void Awake()
        {
            ServiceRegistry registry = GameServices.Reset();
            registry.Register(_comfort);
            registry.Register(_performance);
            registry.Register(_placement);
            registry.Register(_debug);
            registry.Register(_instrument);
            registry.Register(_strike);
            registry.Register(_audio);
            registry.Register(_feedback);
            registry.Register(_reactive);
            registry.Register(_looper);
            registry.Register(new SessionState());
            registry.Register(new StrikeBus());
        }

        void Start()
        {
            PXR_Plugin.System.DisplayRefreshRateChangedAction += OnRefreshRateChanged;
            RequestRefreshRate();
            LogAudioConfiguration();
            BootFirstScenario();
        }

        void OnDestroy()
        {
            PXR_Plugin.System.DisplayRefreshRateChangedAction -= OnRefreshRateChanged;
        }

        void Update()
        {
            // The PICO event can arrive from a native thread; log it on the main thread.
            if (_pendingRefreshRate < 0f) return;

            Log.Info($"Display refresh rate changed to {_pendingRefreshRate:F0} Hz.");
            _pendingRefreshRate = -1f;
        }

        void RequestRefreshRate()
        {
            float[] supported = PXR_System.GetDisplayFrequenciesAvailable();
            float chosen = RefreshRateChooser.Choose(supported, _performance.DisplayRefreshRateHz, _performance.MinRefreshRateHz);
            string list = supported == null ? "none" : string.Join(", ", supported);

            if (chosen <= 0f)
            {
                Log.Warning($"No supported refresh rate >= {_performance.MinRefreshRateHz:F0} Hz (supported: {list}); keeping the system default.");
                return;
            }

            int result = PXR_Plugin.System.UPxr_SetSystemDisplayFrequency(chosen);
            Log.Info($"Refresh rate: supported [{list}], requested {chosen:F0} Hz (result {result}), " +
                     $"current {PXR_System.GetSystemDisplayFrequency():F0} Hz.");
        }

        static void LogAudioConfiguration()
        {
            AudioSettings.GetDSPBufferSize(out int bufferLength, out int numBuffers);
            Log.Info($"Audio: DSP buffer {bufferLength} x {numBuffers}, output {AudioSettings.outputSampleRate} Hz.");
        }

        /// <summary>The first scenario loads through ScenarioService (GM-25), behind a black fade.</summary>
        static void BootFirstScenario()
        {
            if (GameServices.Registry.TryGet(out ScenarioService scenarios)) scenarios.Boot();
            else Log.Error("No ScenarioService in Bootstrap; no scenario loaded.");
        }

        void OnRefreshRateChanged(float rate) => _pendingRefreshRate = rate;
    }
}
