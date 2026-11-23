using System;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;

namespace UayBalam.NeonMarimba.Persistence
{
    /// <summary>One entry per setting, for <see cref="SettingsModel.Changed"/>.</summary>
    public enum SettingField
    {
        Range,
        MalletHardness,
        MalletAngle,
        PlayHeight,
        Distance,
        NoteLabels,
        ScaleHighlight,
        ScaleRoot,
        ScaleType,
        Reactivity,
        ReverbEnabled,
        MasterStep,
        InstrumentStep,
        AmbienceStep,
        ClicksStep,
        HapticsEnabled,
        SeatedMode,
        DominantHand,
        BpmLast,
        SafetyNoticeSeen,
        CalibrationDone,
        ReactiveDebug,
        Language,
    }

    /// <summary>
    /// The live settings (§5.6, UI-06), plain C#: the only place anything writes them. Every new value is snapped to its
    /// control's grid (see <see cref="SettingsRules"/>), and <see cref="Changed"/> fires only when the stored value
    /// actually changes, so systems can apply settings in their Changed handler without feedback loops.
    /// </summary>
    public sealed class SettingsModel
    {
        readonly SettingsRules _rules;
        readonly SettingsData _data;

        public SettingsModel(SettingsData data, SettingsRules rules)
        {
            _rules = rules;
            _data = data ?? rules.CreateDefaults();
            rules.Sanitize(_data);
        }

        /// <summary>Raised once per real change, after the new value is stored.</summary>
        public event Action<SettingField> Changed;

        /// <summary>The stored values (SaveService serializes them as they are).</summary>
        public SettingsData Data => _data;

        public RangePreset Range
        {
            get => _data.Range;
            set
            {
                if (_data.Range == value) return;
                _data.Range = value;
                Raise(SettingField.Range);
            }
        }

        public MalletHardness MalletHardness
        {
            get => _data.MalletHardness;
            set
            {
                if (_data.MalletHardness == value) return;
                _data.MalletHardness = value;
                Raise(SettingField.MalletHardness);
            }
        }

        public float MalletAngleDeg
        {
            get => _data.MalletAngleDeg;
            set => SetFloat(ref _data.MalletAngleDeg, _rules.SnapAngle(value), SettingField.MalletAngle);
        }

        /// <summary>Camera Offset space (m); −1 = not set yet.</summary>
        public float PlayHeight
        {
            get => _data.PlayHeight;
            set => SetFloat(ref _data.PlayHeight, _rules.SnapPlayHeight(value), SettingField.PlayHeight);
        }

        public bool HasPlayHeight => _data.PlayHeight >= 0f;

        public float Distance
        {
            get => _data.Distance;
            set => SetFloat(ref _data.Distance, _rules.SnapDistance(value), SettingField.Distance);
        }

        public NoteLabelMode NoteLabels
        {
            get => _data.NoteLabels;
            set
            {
                if (_data.NoteLabels == value) return;
                _data.NoteLabels = value;
                Raise(SettingField.NoteLabels);
            }
        }

        public bool ScaleHighlight
        {
            get => _data.ScaleHighlight;
            set => SetBool(ref _data.ScaleHighlight, value, SettingField.ScaleHighlight);
        }

        /// <summary>Pitch class 0–11 (wraps).</summary>
        public int ScaleRoot
        {
            get => _data.ScaleRoot;
            set => SetInt(ref _data.ScaleRoot, SettingsRules.WrapRoot(value), SettingField.ScaleRoot);
        }

        public ScaleType ScaleType
        {
            get => _data.ScaleType;
            set
            {
                if (_data.ScaleType == value) return;
                _data.ScaleType = value;
                Raise(SettingField.ScaleType);
            }
        }

        public ReactivityLevel Reactivity
        {
            get => _data.Reactivity;
            set
            {
                if (_data.Reactivity == value) return;
                _data.Reactivity = value;
                Raise(SettingField.Reactivity);
            }
        }

        public bool ReverbEnabled
        {
            get => _data.ReverbEnabled;
            set => SetBool(ref _data.ReverbEnabled, value, SettingField.ReverbEnabled);
        }

        public int MasterStep
        {
            get => _data.MasterStep;
            set => SetInt(ref _data.MasterStep, SettingsRules.ClampStep(value), SettingField.MasterStep);
        }

        public int InstrumentStep
        {
            get => _data.InstrumentStep;
            set => SetInt(ref _data.InstrumentStep, SettingsRules.ClampStep(value), SettingField.InstrumentStep);
        }

        public int AmbienceStep
        {
            get => _data.AmbienceStep;
            set => SetInt(ref _data.AmbienceStep, SettingsRules.ClampStep(value), SettingField.AmbienceStep);
        }

        public int ClicksStep
        {
            get => _data.ClicksStep;
            set => SetInt(ref _data.ClicksStep, SettingsRules.ClampStep(value), SettingField.ClicksStep);
        }

        public bool HapticsEnabled
        {
            get => _data.HapticsEnabled;
            set => SetBool(ref _data.HapticsEnabled, value, SettingField.HapticsEnabled);
        }

        public bool SeatedMode
        {
            get => _data.SeatedMode;
            set => SetBool(ref _data.SeatedMode, value, SettingField.SeatedMode);
        }

        public Handedness DominantHand
        {
            get => _data.DominantHand;
            set
            {
                if (_data.DominantHand == value) return;
                _data.DominantHand = value;
                Raise(SettingField.DominantHand);
            }
        }

        public int BpmLast
        {
            get => _data.BpmLast;
            set => SetInt(ref _data.BpmLast, _rules.SnapBpm(value), SettingField.BpmLast);
        }

        public bool SafetyNoticeSeen
        {
            get => _data.SafetyNoticeSeen;
            set => SetBool(ref _data.SafetyNoticeSeen, value, SettingField.SafetyNoticeSeen);
        }

        public bool CalibrationDone
        {
            get => _data.CalibrationDone;
            set => SetBool(ref _data.CalibrationDone, value, SettingField.CalibrationDone);
        }

        public bool ReactiveDebug
        {
            get => _data.ReactiveDebug;
            set => SetBool(ref _data.ReactiveDebug, value, SettingField.ReactiveDebug);
        }

        /// <summary>UI-18: the chosen language, or System (follow the headset's).</summary>
        public GameLanguage Language
        {
            get => _data.Language;
            set
            {
                GameLanguage snapped = SettingsRules.SnapLanguage(value);
                if (_data.Language == snapped) return;
                _data.Language = snapped;
                Raise(SettingField.Language);
            }
        }

        void SetBool(ref bool field, bool value, SettingField which)
        {
            if (field == value) return;
            field = value;
            Raise(which);
        }

        void SetInt(ref int field, int value, SettingField which)
        {
            if (field == value) return;
            field = value;
            Raise(which);
        }

        void SetFloat(ref float field, float value, SettingField which)
        {
            if (field == value) return;
            field = value;
            Raise(which);
        }

        void Raise(SettingField which) => Changed?.Invoke(which);
    }
}
