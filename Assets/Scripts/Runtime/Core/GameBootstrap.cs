using ByteDance.PICO.XR;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.UI;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace UayBalam.NeonMarimba.Core
{
    /// <summary>
    /// Boot (TECH-03 – TECH-05, TECH-08): re-registers the PICO event guard (TECH-14); builds the service registry; registers the configs, the XR Origin,
    /// SessionState and StrikeBus; loads the save into SettingsModel and ProgressService (registered with SaveService,
    /// GameFlow and the UI-18 LocalizationService), all in Awake, before any other component's Awake reads them; requests the display refresh rate
    /// (XR-12), logs the audio configuration (AUD-06), and boots the last world through ScenarioService.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] XROrigin _origin;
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
        [SerializeField] ScenarioCatalog _scenarios;
        [Tooltip("UI-18: the string table and each language's fonts.")]
        [SerializeField] LocalizationConfig _localization;

        float _pendingRefreshRate = -1f;

        void Awake()
        {
            // TECH-14: again here in case XR initialized after the guard's own install.
            PicoEventGuard.Install();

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
            if (_origin != null) registry.Register(_origin);
            else Log.Error("GameBootstrap has no XR Origin; run Tools/NeonMarimba/Setup/Run All.");
            registry.Register(new SessionState());
            registry.Register(new StrikeBus());
            RegisterPersistence(registry);
        }

        /// <summary>Loads the save (§5.6, TECH-08); a missing, corrupt or unknown save starts from the config defaults.</summary>
        void RegisterPersistence(ServiceRegistry registry)
        {
            var rules = new SettingsRules(_instrument, _strike, _placement, _reactive, _audio, _feedback, _comfort, _looper);
            var storage = new FileSaveStorage(Application.persistentDataPath);
            SaveData save = SaveSerializer.Load(storage, rules.CreateDefaultSave(), out LoadStatus status);
            Log.Info($"Save {status}: {storage.SavePath}");

            var settings = new SettingsModel(save.Settings, rules);
            var progress = new ProgressService(save.Progress);
            registry.Register(rules);
            registry.Register(settings);
            registry.Register(progress);
            registry.Register(new SaveService(storage, settings, progress, _performance.SaveDebounceSeconds, _performance.SavePeriodSeconds));
            registry.Register(new GameFlow(settings, progress, _scenarios == null || _scenarios.ShippingCount > 1));
            registry.Register(CreateLocalization(settings));
        }

        /// <summary>UI-18: the string table (parsed once) in the saved language, or the headset's.</summary>
        LocalizationService CreateLocalization(SettingsModel settings)
        {
            StringTable table = StringTable.Empty;
            if (_localization != null && _localization.Table != null)
            {
                var errors = new System.Collections.Generic.List<string>();
                table = StringTable.Parse(_localization.Table.text, errors);
                foreach (string error in errors) Log.Warning($"Strings.txt: {error}");
            }
            else
            {
                Log.Error("GameBootstrap has no string table; run Tools/NeonMarimba/Setup/Run All.");
            }

            var localization = new LocalizationService(table, Application.systemLanguage, settings, _localization != null ? _localization.Fonts : null);
            Log.Info($"Language {Languages.Code(localization.Current)} (setting {localization.Setting}, system {Application.systemLanguage}).");
            return localization;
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

        /// <summary>The last world played loads through ScenarioService (GM-25), behind a black fade.</summary>
        static void BootFirstScenario()
        {
            if (!GameServices.Registry.TryGet(out ScenarioService scenarios))
            {
                Log.Error("No ScenarioService in Bootstrap; no scenario loaded.");
                return;
            }

            ScenarioId boot = GameServices.Registry.TryGet(out GameFlow flow) ? flow.BootScenario : ScenarioId.Selva;
            scenarios.Boot(boot);
        }

        void OnRefreshRateChanged(float rate) => _pendingRefreshRate = rate;
    }
}
