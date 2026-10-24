using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// The CEIBA·NET sign's live line (GM-20, UI-12): "CEIBA·NET // YAXCHÉ · RESONANCIA ACTIVA · lo–hi Hz", the marimba's
    /// range in the current size, rewritten (TMP SetText, no allocation) only when the size changes.
    /// </summary>
    public sealed class SelvaSignage : MonoBehaviour
    {
        public const string CeibaNetFormat = "CEIBA·NET // YAXCHÉ · RESONANCIA ACTIVA · {0:0}–{1:0} Hz";

        [SerializeField] TMP_Text _ceibaNet;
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
            _ceibaNet.SetText(CeibaNetFormat, NoteMath.MidiToHz(range.LowMidi(), a4), NoteMath.MidiToHz(range.HighMidi(), a4));
        }
    }
}
