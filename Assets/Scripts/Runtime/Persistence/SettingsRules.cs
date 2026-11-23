using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;
using UnityEngine;

namespace UayBalam.NeonMarimba.Persistence
{
    /// <summary>
    /// First-run values and valid ranges for every setting (§5.6, UI-06), from the configs. Loaded saves are clamped to
    /// these ranges, and <see cref="SettingsModel"/> snaps every new value to its control's grid, so the same press
    /// always lands on the same stored value.
    /// </summary>
    public sealed class SettingsRules
    {
        readonly InstrumentConfig _instrument;
        readonly StrikeConfig _strike;
        readonly PlacementConfig _placement;
        readonly ReactiveConfig _reactive;
        readonly AudioConfig _audio;
        readonly FeedbackConfig _feedback;
        readonly ComfortConfig _comfort;
        readonly LooperConfig _looper;

        public SettingsRules(InstrumentConfig instrument, StrikeConfig strike, PlacementConfig placement, ReactiveConfig reactive,
            AudioConfig audio, FeedbackConfig feedback, ComfortConfig comfort, LooperConfig looper)
        {
            _instrument = instrument;
            _strike = strike;
            _placement = placement;
            _reactive = reactive;
            _audio = audio;
            _feedback = feedback;
            _comfort = comfort;
            _looper = looper;
        }

        public SettingsData CreateDefaults() => new SettingsData
        {
            Range = _instrument.RangeDefault,
            MalletHardness = _strike.HardnessDefault,
            MalletAngleDeg = SnapAngle(_strike.MalletAngleDefault),
            PlayHeight = -1f,
            Distance = SnapDistance(_placement.DistanceDefault),
            NoteLabels = _instrument.NoteLabelsDefault,
            ScaleHighlight = _instrument.ScaleHighlightDefault,
            ScaleRoot = WrapRoot(_instrument.ScaleRootDefault),
            ScaleType = _instrument.ScaleTypeDefault,
            Reactivity = _reactive.ReactivityDefault,
            ReverbEnabled = true,
            MasterStep = ClampStep(_audio.DefaultMasterStep),
            InstrumentStep = ClampStep(_audio.DefaultInstrumentStep),
            AmbienceStep = ClampStep(_audio.DefaultAmbienceStep),
            ClicksStep = ClampStep(_audio.DefaultClicksStep),
            HapticsEnabled = _feedback.HapticsEnabledDefault,
            SeatedMode = _comfort.SeatedModeDefault,
            DominantHand = _comfort.DominantHandDefault,
            BpmLast = SnapBpm(_looper.BpmDefault),
            SafetyNoticeSeen = false,
            CalibrationDone = false,
            ReactiveDebug = false,
        };

        public SaveData CreateDefaultSave() => new SaveData { Settings = CreateDefaults(), Progress = new ProgressData() };

        /// <summary>Brings every loaded value back into range; anything out of range takes its default.</summary>
        public void Sanitize(SettingsData data)
        {
            SettingsData defaults = CreateDefaults();
            if (!InRange((int)data.Range, 2)) data.Range = defaults.Range;
            if (!InRange((int)data.MalletHardness, 2)) data.MalletHardness = defaults.MalletHardness;
            if (!InRange((int)data.NoteLabels, 2)) data.NoteLabels = defaults.NoteLabels;
            if (!InRange((int)data.ScaleType, 4)) data.ScaleType = defaults.ScaleType;
            if (!InRange((int)data.Reactivity, 2)) data.Reactivity = defaults.Reactivity;
            if (!InRange((int)data.DominantHand, 1)) data.DominantHand = defaults.DominantHand;

            data.MalletAngleDeg = float.IsNaN(data.MalletAngleDeg) ? defaults.MalletAngleDeg : SnapAngle(data.MalletAngleDeg);
            data.PlayHeight = float.IsNaN(data.PlayHeight) ? -1f : SnapPlayHeight(data.PlayHeight);
            data.Distance = float.IsNaN(data.Distance) ? defaults.Distance : SnapDistance(data.Distance);
            data.ScaleRoot = WrapRoot(data.ScaleRoot);
            data.MasterStep = ClampStep(data.MasterStep);
            data.InstrumentStep = ClampStep(data.InstrumentStep);
            data.AmbienceStep = ClampStep(data.AmbienceStep);
            data.ClicksStep = ClampStep(data.ClicksStep);
            data.BpmLast = SnapBpm(data.BpmLast);
            data.Language = SnapLanguage(data.Language);
        }

        /// <summary>Negative = not set (−1); otherwise rounded to 1 mm and clamped to the placement limits.</summary>
        public float SnapPlayHeight(float height) =>
            height < 0f ? -1f : Mathf.Clamp(Mathf.Round(height * 1000f) / 1000f, _placement.HeightMin, _placement.HeightMax);

        public float SnapDistance(float distance) =>
            SnapToGrid(distance, _placement.DistanceMin, _placement.DistanceMax, _placement.DistanceStep);

        public float SnapAngle(float degrees) =>
            SnapToGrid(degrees, _strike.MalletAngleMin, _strike.MalletAngleMax, _strike.MalletAngleStep);

        public int SnapBpm(int bpm)
        {
            int step = Mathf.Max(1, _looper.BpmStep);
            int clamped = Mathf.Clamp(bpm, _looper.BpmMin, _looper.BpmMax);
            return Mathf.Clamp(_looper.BpmMin + Mathf.RoundToInt((clamped - _looper.BpmMin) / (float)step) * step, _looper.BpmMin, _looper.BpmMax);
        }

        /// <summary>UI-18: a known language or System; anything else reads as System.</summary>
        public static GameLanguage SnapLanguage(GameLanguage language) =>
            language >= GameLanguage.English && (int)language < Languages.Count ? language : GameLanguage.System;

        public static int ClampStep(int step) => Mathf.Clamp(step, 0, AudioGain.MaxStep);

        public static int WrapRoot(int root) => NoteMath.PitchClass(root);

        static float SnapToGrid(float value, float min, float max, float step)
        {
            float clamped = Mathf.Clamp(value, min, max);
            if (step <= 0f) return clamped;

            float snapped = min + Mathf.Round((clamped - min) / step) * step;
            // Round away float noise (0.30000001) so equal presses store equal values.
            return Mathf.Clamp(Mathf.Round(snapped * 10000f) / 10000f, min, max);
        }

        static bool InRange(int value, int max) => value >= 0 && value <= max;
    }
}
