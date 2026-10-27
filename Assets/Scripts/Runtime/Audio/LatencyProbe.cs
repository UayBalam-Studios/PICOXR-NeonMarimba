using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Audio
{
    /// <summary>
    /// Development builds only (AUD-02, Phase 12): logs the audio output's buffering (DSP buffer × buffers / sample rate,
    /// the latency the mixer adds) and, after LatencyProbeStrikes live strikes, the most frames between a strike's
    /// detection and its voice's Play() — 0 expected, since VoicePool plays in the strike's frame. Disabled in release
    /// builds.
    /// </summary>
    public sealed class LatencyProbe : MonoBehaviour
    {
        [SerializeField] PerformanceConfig _config;
        [SerializeField] VoicePool _voices;

        readonly LatencyStats _stats = new LatencyStats();
        StrikeBus _bus;
        bool _reported;

        void Awake()
        {
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
            enabled = false;
#endif
        }

        void Start()
        {
            if (!enabled) return;

            AudioSettings.GetDSPBufferSize(out int length, out int buffers);
            int rate = AudioSettings.outputSampleRate;
            float ms = rate > 0 ? 1000f * length * buffers / rate : 0f;
            Log.Info($"LatencyProbe: output buffering {length} × {buffers} samples at {rate} Hz ≈ {ms:F1} ms.");

            _bus = GameServices.Registry.Get<StrikeBus>();
            _bus.Struck += OnStruck;
            _voices.Played += OnPlayed;
        }

        void OnDestroy()
        {
            if (_bus != null) _bus.Struck -= OnStruck;
            if (_voices != null) _voices.Played -= OnPlayed;
        }

        void OnStruck(StrikeEvent strike)
        {
            if (!strike.FromLoop) _stats.Detected(Time.frameCount);
        }

        void OnPlayed()
        {
            _stats.Played(Time.frameCount);
            if (_reported || _stats.Measured < _config.LatencyProbeStrikes) return;

            _reported = true;
            string message = $"LatencyProbe: {_stats.Measured} strikes, detection → Play() at most {_stats.MaxFrames} frames (0 expected).";
            if (_stats.MaxFrames == 0) Log.Info(message);
            else Log.Error(message);
        }
    }
}
