using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;

namespace UayBalam.NeonMarimba.Audio
{
    /// <summary>
    /// The marimba's room (AUD-02): one AudioReverbZone on the XR Origin, large enough that the listener is always
    /// inside it, with the active scenario's preset. The Reverb setting (Options) off sets the preset to Off.
    /// </summary>
    [RequireComponent(typeof(AudioReverbZone))]
    public sealed class ReverbController : MonoBehaviour
    {
        [SerializeField] AudioReverbZone _zone;

        AudioReverbPreset _preset = AudioReverbPreset.Off;
        bool _enabled = true;
        SettingsModel _settings;

        public AudioReverbPreset Preset => _preset;

        public bool ReverbEnabled
        {
            get => _enabled;
            set
            {
                _enabled = value;
                Apply();
            }
        }

        void Awake()
        {
            if (!GameServices.Registry.TryGet(out _settings)) return;

            _enabled = _settings.ReverbEnabled;
            _settings.Changed += OnSettingChanged;
            Apply();
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        public void SetPreset(AudioReverbPreset preset)
        {
            _preset = preset;
            Apply();
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.ReverbEnabled) ReverbEnabled = _settings.ReverbEnabled;
        }

        void Apply() => _zone.reverbPreset = _enabled ? _preset : AudioReverbPreset.Off;
    }
}
