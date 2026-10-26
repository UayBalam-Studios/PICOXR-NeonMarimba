using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// The signs' live lines (GM-20, UI-12), the marimba's range in the current size, rewritten (TMP SetText, no
    /// allocation) only when the size changes: the CEIBA·NET board's "CEIBA·NET // YAXCHÉ · RESONANCIA ACTIVA · lo–hi Hz"
    /// and the temple screen's "RESONANCIA ACTIVA · lo – hi Hz" (one decimal, as in the demo). Either may be absent.
    /// </summary>
    public sealed class SelvaSignage : MonoBehaviour
    {
        public const string CeibaNetFormat = "CEIBA·NET // YAXCHÉ · RESONANCIA ACTIVA · {0:0}–{1:0} Hz";
        public const string ResonanceFormat = "RESONANCIA ACTIVA · {0:0.0} – {1:0.0} Hz";

        [SerializeField, OptionalReference] TMP_Text _ceibaNet;
        [SerializeField, OptionalReference] TMP_Text _resonance;
        [SerializeField] InstrumentConfig _instrument;

        SettingsModel _settings;

        void Start()
        {
            if (GameServices.Registry.TryGet(out _settings)) _settings.Changed += OnSettingChanged;
            Show();
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.Range) Show();
        }

        void Show()
        {
            RangePreset range = _settings != null ? _settings.Range : RangePreset.Standard;
            float a4 = _instrument != null ? _instrument.A4Hz : 440f;
            float low = NoteMath.MidiToHz(range.LowMidi(), a4), high = NoteMath.MidiToHz(range.HighMidi(), a4);
            if (_ceibaNet != null) _ceibaNet.SetText(CeibaNetFormat, low, high);
            if (_resonance != null) _resonance.SetText(ResonanceFormat, low, high);
        }
    }
}
