using System;
using TMPro;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Options (UI-06, mockup "Options"): a left rail (Practice, Instrument, Visuals, Sound, Comfort), "Settings save
    /// automatically" and Done, which returns to the pause menu at the same pose.
    /// PRACTICE: note labels, scale highlight, key chips, scale, and a one-octave preview (<see cref="ScalePreview"/>).
    /// INSTRUMENT: size, mallets, mallet angle, height and distance sliders, Redo height setup.
    /// VISUALS: reactivity cards; reactive debug in development builds. SOUND: four volume sliders, world reverb and
    /// vibration. COMFORT: seated mode and handedness. Every control writes SettingsModel, so changes apply at once and
    /// are saved; the panel refreshes from it when shown and whenever a setting changes.
    /// </summary>
    public sealed class OptionsPanelView : PanelView
    {
        [SerializeField] UiSegmented _tabs;
        [Tooltip("One page per rail tab: Practice, Instrument, Visuals, Sound, Comfort.")]
        [SerializeField] GameObject[] _pages = Array.Empty<GameObject>();
        [SerializeField] UiButton _done;

        [Header("Practice")]
        [SerializeField] UiSegmented _labels;
        [SerializeField] UiToggle _highlight;
        [SerializeField] UiSegmented _keys;
        [SerializeField] UiSegmented _scale;
        [Tooltip("Preview bars by pitch class (C … B): wood, label, note-colour underline.")]
        [SerializeField] Image[] _previewBars = Array.Empty<Image>();
        [SerializeField] TMP_Text[] _previewLabels = Array.Empty<TMP_Text>();
        [SerializeField] Image[] _previewDots = Array.Empty<Image>();
        [SerializeField] TMP_Text _previewTitle;

        [Header("Instrument")]
        [SerializeField] UiSegmented _size;
        [SerializeField] UiSegmented _mallets;
        [SerializeField] UiSlider _angle;
        [SerializeField] UiSlider _height;
        [SerializeField] UiSlider _distance;
        [SerializeField] UiButton _redo;

        [Header("Visuals")]
        [SerializeField] UiSegmented _reactivity;
        [SerializeField] UiToggle _reactiveDebug;
        [Tooltip("Shown in development builds only.")]
        [SerializeField] GameObject _reactiveDebugRow;

        [Header("Sound")]
        [SerializeField] UiSlider _master;
        [SerializeField] UiSlider _instrumentVolume;
        [SerializeField] UiSlider _ambience;
        [SerializeField] UiSlider _clicks;
        [SerializeField] UiToggle _reverb;
        [SerializeField] UiToggle _haptics;

        [Header("Comfort")]
        [SerializeField] UiToggle _seated;
        [SerializeField] UiSegmented _hand;

        [Header("Colours")]
        [SerializeField] UITheme _theme;

        readonly bool[] _lit = new bool[ScalePreview.BarCount];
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
            _done.onClick.AddListener(OnDone);

            _labels.Changed += i => _settings.NoteLabels = (NoteLabelMode)i;
            _highlight.Changed += on => _settings.ScaleHighlight = on;
            _keys.Changed += i => _settings.ScaleRoot = i;
            _scale.Changed += i => _settings.ScaleType = (ScaleType)i;

            _size.Changed += OnSize;
            _mallets.Changed += i => _settings.MalletHardness = (MalletHardness)i;
            _angle.Changed += i => _settings.MalletAngleDeg = _strike.MalletAngleMin + i * _strike.MalletAngleStep;
            _height.Changed += OnHeight;
            _distance.Changed += i => _settings.Distance = _placement.DistanceMin + i * _placement.DistanceStep;
            _redo.onClick.AddListener(OnRedo);

            _reactivity.Changed += i => _settings.Reactivity = (ReactivityLevel)i;
            _reactiveDebug.Changed += on => _settings.ReactiveDebug = on;

            _master.Changed += i => _settings.MasterStep = i;
            _instrumentVolume.Changed += i => _settings.InstrumentStep = i;
            _ambience.Changed += i => _settings.AmbienceStep = i;
            _clicks.Changed += i => _settings.ClicksStep = i;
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

        void OnDone() => _router?.Back();

        void OnRedo() => _router?.Adjust();

        void OnSize(int index)
        {
            _settings.Range = (RangePreset)index;
            _notices?.Post(NoticeKind.Range, index);
        }

        void OnHeight(int index)
        {
            if (_anchor == null) return;

            _anchor.SetPlayHeight(_placement.HeightMin + index * _placement.HeightNudgeStep);
        }

        void OnSettingChanged(SettingField field)
        {
            if (IsVisible) Refresh();
        }

        /// <summary>Shows every setting without raising the controls' events.</summary>
        void Refresh()
        {
            if (_settings == null) return;

            _labels.Select((int)_settings.NoteLabels, false);
            _highlight.SetValue(_settings.ScaleHighlight, false);
            _keys.Select(_settings.ScaleRoot, false);
            _scale.Select((int)_settings.ScaleType, false);
            RefreshPreview();

            _size.Select((int)_settings.Range, false);
            _mallets.Select((int)_settings.MalletHardness, false);
            float angle = _settings.MalletAngleDeg;
            _angle.Show(Steps(angle - _strike.MalletAngleMin, _strike.MalletAngleStep), Steps(_strike.MalletAngleMax - _strike.MalletAngleMin, _strike.MalletAngleStep));
            if (angle > 0f) _angle.ValueText.SetText("+{0:0}°", angle);
            else _angle.ValueText.SetText("{0:0}°", angle);

            float height = _anchor != null ? _anchor.PlayHeight : _settings.PlayHeight;
            float heightRange = _placement.HeightMax - _placement.HeightMin;
            _height.Show(Steps(height - _placement.HeightMin, _placement.HeightNudgeStep), Steps(heightRange, _placement.HeightNudgeStep));
            _height.ValueText.SetText("{0:0} cm", Mathf.Round(height * 100f));
            float distance = _settings.Distance;
            _distance.Show(Steps(distance - _placement.DistanceMin, _placement.DistanceStep), Steps(_placement.DistanceMax - _placement.DistanceMin, _placement.DistanceStep));
            _distance.ValueText.SetText("{0:0} cm", Mathf.Round(distance * 100f));

            _reactivity.Select((int)_settings.Reactivity, false);
            _reactiveDebug.SetValue(_settings.ReactiveDebug, false);

            ShowVolume(_master, _settings.MasterStep);
            ShowVolume(_instrumentVolume, _settings.InstrumentStep);
            ShowVolume(_ambience, _settings.AmbienceStep);
            ShowVolume(_clicks, _settings.ClicksStep);
            _reverb.SetValue(_settings.ReverbEnabled, false);
            _haptics.SetValue(_settings.HapticsEnabled, false);

            _seated.SetValue(_settings.SeatedMode, false);
            _hand.Select((int)_settings.DominantHand, false);
        }

        /// <summary>The mini marimba (GM-28): in-scale bars in lit wood, the rest dimmed; labels per the label mode.</summary>
        void RefreshPreview()
        {
            ScalePreview.Fill(_settings.ScaleHighlight, _settings.ScaleRoot, _settings.ScaleType, _lit);
            NoteLabelMode mode = _settings.NoteLabels;
            for (int pc = 0; pc < ScalePreview.BarCount; pc++)
            {
                bool lit = _lit[pc];
                _previewBars[pc].color = lit ? _theme.WoodLit : _theme.WoodDim;
                _previewLabels[pc].SetText(ScalePreview.Label(mode, pc));
                _previewLabels[pc].color = lit ? _theme.WoodText : UITheme.Fade(_theme.WoodText, 0.4f);
                _previewDots[pc].enabled = mode != NoteLabelMode.Off;
                _previewDots[pc].color = UITheme.Fade(PitchColorMap.LaneColor(pc), lit ? 0.95f : 0.3f);
            }

            _previewTitle.SetText(ScalePreview.Title(_settings.ScaleRoot, _settings.ScaleType));
        }

        static int Steps(float amount, float step) => step > 0f ? Mathf.RoundToInt(amount / step) : 0;

        static void ShowVolume(UiSlider slider, int step)
        {
            slider.Show(step, AudioGain.MaxStep);
            slider.ValueText.SetText("{0:0}%", step * 100f / AudioGain.MaxStep);
        }
    }
}
