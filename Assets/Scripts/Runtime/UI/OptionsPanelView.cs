using System;
using TMPro;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Options (UI-06, mockup "Options"): a left rail (Practice, Instrument, Visuals, Sound, Comfort), "Settings save
    /// automatically" and Done, which returns to the pause menu at the same pose.
    /// PRACTICE: note labels, scale highlight, key chips, scale, and a preview of the whole marimba (<see cref="ScalePreview"/>).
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
        [Tooltip("The area the whole-marimba preview fills.")]
        [SerializeField] RectTransform _previewArea;
        [Tooltip("MarimbaPreviewLayout.MaxBars bars, each with a name label and a note-colour underline.")]
        [SerializeField] Image[] _previewBars = Array.Empty<Image>();
        [SerializeField, RuntimeText] TMP_Text[] _previewLabels = Array.Empty<TMP_Text>();
        [SerializeField] Image[] _previewDots = Array.Empty<Image>();
        [SerializeField, RuntimeText] TMP_Text _previewTitle;
        [SerializeField, RuntimeText] TMP_Text _previewSize;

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

        readonly PreviewBar[] _layout = new PreviewBar[MarimbaPreviewLayout.MaxBars];
        int _barCount;
        RangePreset _laidOut = (RangePreset)(-1);
        SettingsModel _settings;
        LocalizationService _localization;
        ScaleTexts _scaleTexts = new ScaleTexts();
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
            if (registry.TryGet(out _localization))
            {
                _localization.Changed += OnLanguageChanged;
                _scaleTexts.Localize(_localization);
            }

            ShowPage(0);
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
            if (_localization != null) _localization.Changed -= OnLanguageChanged;
        }

        /// <summary>UI-18: the preview's texts in the new language (the panel's own texts are its LocalizedPanel's).</summary>
        void OnLanguageChanged(GameLanguage language)
        {
            _scaleTexts.Localize(_localization);
            _laidOut = (RangePreset)(-1);
            if (IsVisible) Refresh();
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

        /// <summary>
        /// The whole marimba (GM-28): laid out again only when the size changes, then in-scale bars in lit wood and the rest
        /// dimmed. Naturals wide enough to read carry their names in the label mode; every bar shows its note colour.
        /// </summary>
        void RefreshPreview()
        {
            RangePreset range = _settings.Range;
            if (range != _laidOut)
            {
                _laidOut = range;
                _barCount = MarimbaPreviewLayout.Build(range, _previewArea.rect.size, _layout);
                for (int i = 0; i < _previewBars.Length; i++)
                {
                    bool used = i < _barCount;
                    if (used) MarimbaPreviewLayout.Place(_previewBars[i].rectTransform, _layout[i].Rect);
                    if (_previewBars[i].gameObject.activeSelf != used) _previewBars[i].gameObject.SetActive(used);
                }

                _previewSize.SetText(_scaleTexts.SizeLine(range));
            }

            NoteLabelMode mode = _settings.NoteLabels;
            for (int i = 0; i < _barCount; i++)
            {
                PreviewBar bar = _layout[i];
                int pc = NoteMath.PitchClass(bar.Midi);
                bool lit = ScalePreview.Lit(bar.Midi, _settings.ScaleHighlight, _settings.ScaleRoot, _settings.ScaleType);
                _previewBars[i].color = lit ? _theme.WoodLit : _theme.WoodDim;
                bool named = mode != NoteLabelMode.Off && !bar.Accidental && bar.Rect.width >= MarimbaPreviewLayout.MinLabelWidth;
                _previewLabels[i].enabled = named;
                if (named)
                {
                    _previewLabels[i].SetText(ScalePreview.Label(mode, pc, _scaleTexts.SolfegeSi));
                    _previewLabels[i].color = lit ? _theme.WoodText : UITheme.Fade(_theme.WoodText, 0.4f);
                }

                _previewDots[i].enabled = mode != NoteLabelMode.Off;
                _previewDots[i].color = UITheme.Fade(PitchColorMap.LaneColor(pc), lit ? 0.95f : 0.3f);
            }

            _previewTitle.SetText(_scaleTexts.Title(_settings.ScaleRoot, _settings.ScaleType));
        }

        static int Steps(float amount, float step) => step > 0f ? Mathf.RoundToInt(amount / step) : 0;

        static void ShowVolume(UiSlider slider, int step)
        {
            slider.Show(step, AudioGain.MaxStep);
            slider.ValueText.SetText("{0:0}%", step * 100f / AudioGain.MaxStep);
        }
    }
}
