using System;
using System.IO;
using ByteDance.PICO.XR;
using UayBalam.NeonMarimba.Config;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace UayBalam.NeonMarimba.Core
{
    /// <summary>The Phase 12 experiments one development build can switch on (neonmarimba_dev.json; see docs/PROGRESS.md).</summary>
    [Serializable]
    public sealed class DevExperimentSettings
    {
        [Tooltip("GM-05's prediction in ms (0, 10 or 20); below 0 keeps StrikeConfig's.")]
        public float PredictionMs = -1f;

        [Tooltip("The bloom experiment: URP Bloom (threshold 0.9, intensity 0.6, half resolution) on the camera.")]
        public bool Bloom;

        [Tooltip("A foveation level to try (None, Low, Med, High, TopHigh); empty keeps the project's.")]
        public string Foveation = "";

        public static DevExperimentSettings Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new DevExperimentSettings();
            return JsonUtility.FromJson<DevExperimentSettings>(json) ?? new DevExperimentSettings();
        }

        /// <summary>The foveation level named, if any.</summary>
        public bool TryGetFoveation(out FoveationLevel level)
        {
            level = FoveationLevel.None;
            return !string.IsNullOrWhiteSpace(Foveation) && Enum.TryParse(Foveation.Trim(), true, out level) &&
                   Enum.IsDefined(typeof(FoveationLevel), level);
        }
    }

    /// <summary>
    /// Development builds on a device only (Phase 12): reads <see cref="FileName"/> from the app's files folder (pushed with
    /// adb, beside the save) and applies its experiments — GM-05's prediction, the bloom experiment, a foveation level —
    /// logging what it applied. Without the file, or in release builds and the Editor, nothing changes.
    /// </summary>
    public sealed class DevExperiments : MonoBehaviour
    {
        public const string FileName = "neonmarimba_dev.json";

        // PXR_Manager applies the project's foveation once the display runs; a level to try goes on after it.
        const float FoveationDelaySeconds = 3f;

        [SerializeField] StrikeConfig _strike;
        [Tooltip("The disabled global Volume holding the bloom experiment's profile.")]
        [SerializeField] Behaviour _bloomVolume;
        [SerializeField] Camera _camera;

        FoveationLevel _foveation;
        bool _foveationPending;

        void Awake()
        {
#if !DEVELOPMENT_BUILD || UNITY_EDITOR
            enabled = false;
#endif
        }

        void Start()
        {
            if (!enabled) return;

            string path = Path.Combine(Application.persistentDataPath, FileName);
            if (!File.Exists(path))
            {
                Log.Info($"Dev experiments: none ({path} not found).");
                enabled = false;
                return;
            }

            DevExperimentSettings settings = DevExperimentSettings.Parse(File.ReadAllText(path));
            if (settings.PredictionMs >= 0f)
            {
                _strike.PredictionSeconds = settings.PredictionMs * 0.001f;
                Log.Info($"Dev experiments: prediction {settings.PredictionMs:F0} ms.");
            }

            if (settings.Bloom)
            {
                _bloomVolume.enabled = true;
                _camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                Log.Info("Dev experiments: bloom on.");
            }

            _foveationPending = settings.TryGetFoveation(out _foveation);
            if (!_foveationPending) enabled = false;
        }

        void Update()
        {
            if (!_foveationPending || Time.realtimeSinceStartup < FoveationDelaySeconds) return;

            _foveationPending = false;
            enabled = false;
            bool applied = PXR_FoveationRendering.SetFoveationLevel(_foveation, false);
            Log.Info($"Dev experiments: foveation {_foveation} ({(applied ? "applied" : "refused")}; now {PXR_FoveationRendering.GetFoveationLevel()}).");
        }
    }
}
