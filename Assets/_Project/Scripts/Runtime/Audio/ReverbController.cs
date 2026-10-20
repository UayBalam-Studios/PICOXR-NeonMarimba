using UnityEngine;

namespace UayBalam.NeonMarimba.Audio
{
    /// <summary>
    /// The marimba's room (AUD-02): one AudioReverbZone on the XR Origin, large enough that the listener is always
    /// inside it, with the active scenario's preset. Turning reverb off (Options, Phase 6) sets the preset to Off.
    /// </summary>
    [RequireComponent(typeof(AudioReverbZone))]
    public sealed class ReverbController : MonoBehaviour
    {
        [SerializeField] AudioReverbZone _zone;

        AudioReverbPreset _preset = AudioReverbPreset.Off;
        bool _enabled = true;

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

        public void SetPreset(AudioReverbPreset preset)
        {
            _preset = preset;
            Apply();
        }

        void Apply() => _zone.reverbPreset = _enabled ? _preset : AudioReverbPreset.Off;
    }
}
