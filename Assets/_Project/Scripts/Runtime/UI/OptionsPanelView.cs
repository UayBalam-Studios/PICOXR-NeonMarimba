using System;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Options (UI-06): five tabs — INSTRUMENT (range, mallets, mallet angle, height, distance), PRACTICE (labels, scale
    /// highlight, root, scale), VISUALS (reactivity; the reactive debug panel in development builds), SOUND (four volume
    /// steppers, reverb, haptics) and COMFORT (seated mode, dominant hand). Every control writes SettingsModel, so changes
    /// apply at once and are saved; the panel refreshes from it whenever it's shown or a setting changes. It replaces the
    /// pause menu at the same pose; Back returns to it.
    /// </summary>
    public sealed class OptionsPanelView : PanelView
    {
        static readonly string[] RootNames = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };

        [SerializeField] UiSegmented _tabs;
        [Tooltip("One page per tab: Instrument, Practice, Visuals, Sound, Comfort.")]
        [SerializeField] GameObject[] _pages = Array.Empty<GameObject>();
        [SerializeField] UiButton _back;

        [Header("Instrument")]
        [SerializeField] UiSegmented _range;
        [SerializeField] UiSegmented _mallets;
        [SerializeField] StepperControl _angle;
        [SerializeField] StepperControl _height;
        [SerializeField] StepperControl _distance;

        [Header("Practice")]
        [SerializeField] UiSegmented _labels;
        [SerializeField] UiToggle _highlight;
        [SerializeField] StepperControl _root;
        [SerializeField] UiSegmented _scale;

        [Header("Visuals")]
        [SerializeField] UiSegmented _reactivity;
        [SerializeField] UiToggle _reactiveDebug;
        [Tooltip("Shown in development builds only.")]
        [SerializeField] GameObject _reactiveDebugRow;

        [Header("Sound")]
        [SerializeField] StepperControl _master;
        [SerializeField] StepperControl _instrumentVolume;
        [SerializeField] StepperControl _ambience;
        [SerializeField] StepperControl _clicks;
        [SerializeField] UiToggle _reverb;
        [SerializeField] UiToggle _haptics;

        [Header("Comfort")]
        [SerializeField] UiToggle _seated;
        [SerializeField] UiSegmented _hand;

        SettingsModel _settings;
        PanelRouter _router;
        InstrumentAnchor _anchor;
        NoticeView _notices;
        PlacementConfig _placement;
        StrikeConfig _strike;
        int _page;

        protected override void Awake()
        {
            base.Awake();
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
            _reactiveDebugRow.SetActive(false);
#endif
            _tabs.Changed += ShowPage;
            _back.onClick.AddListener(OnBack);

            _range.Changed += OnRange;
            _mallets.Changed += i => _settings.MalletHardness = (MalletHardness)i;
            _angle.Stepped += d => _settings.MalletAngleDeg += d * _strike.MalletAngleStep;
            _height.Stepped += OnHeight;
            _distance.Stepped += d => _settings.Distance += d * _placement.DistanceStep;

            _labels.Changed += i => _settings.NoteLabels = (NoteLabelMode)i;
            _highlight.Changed += on => _settings.ScaleHighlight = on;
            _root.Stepped += d => _settings.ScaleRoot += d;
            _scale.Changed += i => _settings.ScaleType = (ScaleType)i;

            _reactivity.Changed += i => _settings.Reactivity = (ReactivityLevel)i;
            _reactiveDebug.Changed += on => _settings.ReactiveDebug = on;

            _master.Stepped += d => _settings.MasterStep += d;
            _instrumentVolume.Stepped += d => _settings.InstrumentStep += d;
            _ambience.Stepped += d => _settings.AmbienceStep += d;
            _clicks.Stepped += d => _settings.ClicksStep += d;
            _reverb.Changed += on => _settings.ReverbEnabled = on;
            _haptics.Changed += on => _settings.HapticsEnabled = on;

            _seated.Changed += on => _settings.SeatedMode = on;
            _hand.Changed += i => _settings.DominantHand = (Handedness)i;
        }

        void Start()
        {
            ServiceRegistry registry = GameServices.Registry;
            registry.TryGet(out _router);
            registry.TryGet(out _anchor);
            registry.TryGet(out _notices);
            registry.TryGet(out _placement);
            registry.TryGet(out _strike);
            if (registry.TryGet(out _settings)) _settings.Changed += OnSettingChanged;
            ShowPage(0);
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        protected override void OnShown()
        {
            Refresh();
            _tabs.Select(_page, false);
        }

        void ShowPage(int page)
        {
            _page = page;
            for (int i = 0; i < _pages.Length; i++) _pages[i].SetActive(i == page);
        }

        void OnBack() => _router?.Back();

        void OnRange(int index)
        {
            _settings.Range = (RangePreset)index;
            _notices?.Post(NoticeKind.Range, index);
        }

        void OnHeight(int direction)
        {
            if (_anchor == null) return;

            _anchor.SetPlayHeight(_anchor.PlayHeight + direction * _placement.HeightNudgeStep);
        }

        void OnSettingChanged(SettingField field)
        {
            if (IsVisible) Refresh();
        }

        /// <summary>Shows every setting without raising the controls' events.</summary>
        void Refresh()
        {
            if (_settings == null) return;

            _range.Select((int)_settings.Range, false);
            _mallets.Select((int)_settings.MalletHardness, false);
            _angle.ValueText.SetText("{0:0}°", _settings.MalletAngleDeg);
            _angle.SetLimits(_settings.MalletAngleDeg > _strike.MalletAngleMin, _settings.MalletAngleDeg < _strike.MalletAngleMax);

            float height = _anchor != null ? _anchor.PlayHeight : _settings.PlayHeight;
            if (height >= 0f) _height.ValueText.SetText("{0:2} m", height);
            else _height.ValueText.SetText("-");
            _height.SetLimits(height > _placement.HeightMin, height >= 0f && height < _placement.HeightMax);
            _distance.ValueText.SetText("{0:3} m", _settings.Distance);
            _distance.SetLimits(_settings.Distance > _placement.DistanceMin + 1e-4f, _settings.Distance < _placement.DistanceMax - 1e-4f);

            _labels.Select((int)_settings.NoteLabels, false);
            _highlight.SetValue(_settings.ScaleHighlight, false);
            _root.ValueText.SetText(RootNames[_settings.ScaleRoot]);
            _scale.Select((int)_settings.ScaleType, false);

            _reactivity.Select((int)_settings.Reactivity, false);
            _reactiveDebug.SetValue(_settings.ReactiveDebug, false);

            SetVolume(_master, _settings.MasterStep);
            SetVolume(_instrumentVolume, _settings.InstrumentStep);
            SetVolume(_ambience, _settings.AmbienceStep);
            SetVolume(_clicks, _settings.ClicksStep);
            _reverb.SetValue(_settings.ReverbEnabled, false);
            _haptics.SetValue(_settings.HapticsEnabled, false);

            _seated.SetValue(_settings.SeatedMode, false);
            _hand.Select((int)_settings.DominantHand, false);
        }

        static void SetVolume(StepperControl stepper, int step)
        {
            stepper.ValueText.SetText("{0:0}", step);
            stepper.SetLimits(step > 0, step < Audio.AudioGain.MaxStep);
        }
    }
}
