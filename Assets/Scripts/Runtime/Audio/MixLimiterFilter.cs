using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Audio
{
    /// <summary>
    /// AUD-08's adapter: on the AudioListener's GameObject (the XR camera), Unity runs OnAudioFilterRead over the whole
    /// mix on the audio thread, and this hands it to <see cref="MixLimiter"/>. The limiter is configured here on the main
    /// thread (at boot and when the output device changes); LimiterEnabled off passes the mix through. Adds no latency.
    /// </summary>
    public sealed class MixLimiterFilter : MonoBehaviour
    {
        [SerializeField] AudioConfig _audio;

        MixLimiter _limiter;
        volatile bool _enabled;

        /// <summary>The limiter's gain on the last frame it processed (1 when it isn't turning the mix down).</summary>
        public float Gain => _limiter?.Gain ?? 1f;

        void Awake()
        {
            _limiter = new MixLimiter(_audio.LimiterCeilingDb, _audio.LimiterReleaseSeconds, AudioSettings.outputSampleRate);
            _enabled = _audio.LimiterEnabled;
            AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
        }

        void OnDestroy() => AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;

        void OnAudioConfigurationChanged(bool deviceWasChanged)
        {
            _limiter.Configure(_audio.LimiterCeilingDb, _audio.LimiterReleaseSeconds, AudioSettings.outputSampleRate);
            _limiter.Reset();
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (_enabled) _limiter?.Process(data, channels);
        }
    }
}
