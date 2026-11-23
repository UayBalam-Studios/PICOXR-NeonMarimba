using System;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The looper console (UI-08, mockups "Looper console" / "Looper states"): an in-world panel beside the player on the
    /// dominant side, clear of the marimba (SidePanelPose.BesidePlayer), poked with a mallet tip or pointed at with the
    /// ray. Header LOOPER, the status chip and the time; lanes L1–L4 with each note's dash and a playhead; REC (round),
    /// UNDO, CLEAR (hold, with a fill that X's hold also drives) and PLAY/STOP; the metronome's toggle, BPM − value +,
    /// beat dots (one per beat of the bar playing) and caption; the BEAT row (GM-34: Click and the drum loops). It reads the <see cref="LooperService"/> each frame and changes only what changed, without
    /// allocating. Shown in Play (PanelRouter); it takes input only while the looper does (not paused).
    /// </summary>
    public sealed class LooperConsoleView : MonoBehaviour
    {
        const int LaneCount = 4;
        const int BeatCount = 4;
        const float BeatSpacing = 20f;

        [SerializeField] UIConfig _config;
        [SerializeField] UITheme _theme;
        [SerializeField] Canvas _canvas;
        [SerializeField] TrackedDeviceGraphicRaycaster _raycaster;
        [SerializeField] CanvasGroup _group;
        [Tooltip("The controller shortcuts, for X's hold fill.")]
        [SerializeField, OptionalReference] LooperInputRouter _router;

        [Header("Header")]
        [SerializeField] RectTransform _chip;
        [SerializeField] Image _chipFill;
        [SerializeField] Image _chipDot;
        [SerializeField, RuntimeText] TMP_Text _chipText;
        [SerializeField, RuntimeText] TMP_Text _time;

        [Header("Lanes")]
        [SerializeField] TMP_Text[] _laneLabels = Array.Empty<TMP_Text>();
        [SerializeField] LooperLaneGraphic[] _lanes = Array.Empty<LooperLaneGraphic>();
        [Tooltip("The recording fill of each lane, growing with the playhead.")]
        [SerializeField] RectTransform[] _laneFills = Array.Empty<RectTransform>();
        [SerializeField] RectTransform[] _heads = Array.Empty<RectTransform>();

        [Header("REC")]
        [SerializeField] UiButton _rec;
        [SerializeField] CanvasGroup _recDim;
        [SerializeField] Image _recFill;
        [SerializeField] Image _recLine;
        [SerializeField] Image _recGlow;
        [SerializeField] Image _recDot;
        [SerializeField] TMP_Text _recLabel;

        [Header("Tiles")]
        [SerializeField] UiButton _undo;
        [SerializeField] UiButton _clear;
        [SerializeField] Image _clearFill;
        [SerializeField] UiButton _play;
        [SerializeField] Image _playIcon;
        [SerializeField] Image _stopIcon;
        [SerializeField, RuntimeText] TMP_Text _playLabel;

        [Header("Metronome")]
        [SerializeField] UiToggle _metronome;
        [SerializeField] UiButton _slower;
        [SerializeField] UiButton _faster;
        [SerializeField, RuntimeText] TMP_Text _bpm;
        [SerializeField] Image[] _beats = Array.Empty<Image>();
        [SerializeField, RuntimeText] TMP_Text _snap;
        [Tooltip("BEAT: Click, then the drum loops in DrumConfig's order (GM-34).")]
        [SerializeField] UiSegmented _beatRow;

        [Localized] const string PlayLabel = "PLAY";
        [Localized] const string StopLabel = "STOP";

        readonly char[] _timeChars = new char[LooperFormat.TimeLength];
        readonly int[] _laneCounts = new int[LaneCount];
        readonly LaneLook[] _laneLooks = new LaneLook[LaneCount];
        LooperFormat _format;
        LocalizationService _localization;
        TapHoldButton _clearHold;
        LooperService _looper;
        SettingsModel _settings;
        InstrumentAnchor _anchor;
        float _laneWidth;
        bool _visible;
        bool _interactive;
        int _version = -1;
        LoopState _state = (LoopState)(-1);
        int _layers = -1;
        int _timeShown = -1;
        int _bpmShown = -1;
        int _beatShown = -2;
        int _metronomeShown = -1;
        int _selectedShown = -1;
        int _barShown = -1;
        float _firstBeatX;
        int _headsShown = -1;
        float _clearShown = -1f;

        void Awake()
        {
            if (GameServices.Registry.TryGet(out XROrigin origin) && origin.Camera != null) _canvas.worldCamera = origin.Camera;
            SetCanvas(false, false);
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _looper);
            if (GameServices.Registry.TryGet(out _settings)) _settings.Changed += OnSettingChanged;
            if (GameServices.Registry.TryGet(out _anchor)) _anchor.Moved += ApplyPose;
            if (_looper == null)
            {
                Log.Error("LooperConsoleView needs the LooperService.");
                enabled = false;
                return;
            }

            LooperConfig config = _looper.Config;
            if (GameServices.Registry.TryGet(out _localization)) _localization.Changed += OnLanguageChanged;
            _format = new LooperFormat(config.MaxLayers, _localization);
            _clearHold = new TapHoldButton(config.ClearHoldSeconds);
            for (int i = 0; i < _lanes.Length; i++) _lanes[i].Init(config.MaxEventsPerLayer);
            _laneWidth = _lanes.Length > 0 ? _lanes[0].rectTransform.rect.width : 0f;

            _rec.onClick.AddListener(OnRec);
            _undo.onClick.AddListener(OnUndo);
            _play.onClick.AddListener(OnPlay);
            _slower.onClick.AddListener(OnSlower);
            _faster.onClick.AddListener(OnFaster);
            _metronome.Changed += OnMetronome;
            if (_beatRow != null) _beatRow.Changed += OnBeat;
            if (_beats.Length > 0) _firstBeatX = _beats[0].rectTransform.anchoredPosition.x;
            ApplyPose();
        }

        void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= OnSettingChanged;
            if (_anchor != null) _anchor.Moved -= ApplyPose;
            if (_metronome != null) _metronome.Changed -= OnMetronome;
            if (_beatRow != null) _beatRow.Changed -= OnBeat;
            if (_localization != null) _localization.Changed -= OnLanguageChanged;
        }

        /// <summary>UI-18: the texts again in the new language, on the next frame (after the panel took its fonts).</summary>
        void OnLanguageChanged(GameLanguage language)
        {
            _format.Localize(_localization);
            _state = (LoopState)(-1);
            _metronomeShown = -1;
        }

        public bool IsVisible => _visible;

        /// <summary>Shown in Play (PanelRouter).</summary>
        public void SetVisible(bool visible)
        {
            if (_visible == visible) return;

            _visible = visible;
            _version = -1; // redraw everything
            _state = (LoopState)(-1);
            _timeShown = _bpmShown = _metronomeShown = _headsShown = _selectedShown = _barShown = -1;
            _beatShown = -2;
            _clearShown = -1f;
            SetCanvas(visible, _interactive);
        }

        void Update()
        {
            LooperEngine engine = _looper.Engine;
            bool interactive = _visible && _looper.InputActive;
            if (interactive != _interactive) SetCanvas(_visible, interactive);
            if (!_visible) return;

            double now = engine.Now;
            LoopRecorder recorder = engine.Recorder;
            LoopState state = recorder.State;
            int layers = recorder.LayerCount;
            if (state != _state || layers != _layers)
            {
                _state = state;
                _layers = layers;
                ShowState(state, layers, recorder.MaxLayers);
            }

            bool firstRecording = state == LoopState.Recording;
            double span = firstRecording || recorder.Length <= 0.0 ? _looper.Config.MaxLoopSeconds : recorder.Length;
            ShowLanes(recorder, span);
            ShowPlayhead(recorder, state, now, span);
            ShowTime(recorder, state, now);
            ShowMetronome(engine.Metronome, now);
            ShowClear();
        }

        // ---------------------------------------------------------------- state

        void ShowState(LoopState state, int layers, int maxLayers)
        {
            UITheme t = _theme;
            string status = _format.Status(state, layers);
            _chipText.SetText(status);
            Color fill, dot, text;
            switch (state)
            {
                case LoopState.Armed:
                    fill = UITheme.Fade(t.Low, t.ChipArmedAlpha);
                    dot = t.Low;
                    text = t.Value;
                    break;
                case LoopState.Recording:
                case LoopState.Overdubbing:
                    fill = UITheme.Fade(t.Low, t.ChipRecAlpha);
                    dot = t.Low;
                    text = t.Value;
                    break;
                case LoopState.Playing:
                    fill = UITheme.Fade(t.Presence, t.ChipPlayAlpha);
                    dot = t.Presence;
                    text = t.Tag;
                    break;
                default: // Ready, Stopped
                    fill = UITheme.Fade(t.ChipIdle, 1f);
                    dot = t.ChipIdleDot;
                    text = t.Soft;
                    break;
            }

            _chipFill.color = fill;
            _chipDot.color = dot;
            _chipText.color = text;

            // The chip grows leftward from its right edge to fit the text (on state changes only).
            RectTransform label = _chipText.rectTransform;
            float textWidth = Mathf.Ceil(_chipText.GetPreferredValues(status).x) + 2f;
            float width = label.anchoredPosition.x + textWidth + 12f;
            float right = _chip.anchoredPosition.x + _chip.sizeDelta.x;
            label.sizeDelta = new Vector2(textWidth, label.sizeDelta.y);
            _chip.sizeDelta = new Vector2(width, _chip.sizeDelta.y);
            _chip.anchoredPosition = new Vector2(right - width, _chip.anchoredPosition.y);

            // REC: rest, armed, hot (recording or overdubbing); dimmed at the layer limit.
            bool hot = state == LoopState.Recording || state == LoopState.Overdubbing;
            bool armed = state == LoopState.Armed;
            _recLine.color = hot || armed ? t.Low : UITheme.Fade(t.Low, t.RecLineAlpha);
            _recFill.color = hot ? t.Low : UITheme.Fade(t.Low, armed ? t.RecArmedFillAlpha : t.RecFillAlpha);
            _recGlow.color = hot ? UITheme.Fade(t.Low, t.RecHotGlowAlpha) : armed ? UITheme.Fade(t.Low, t.RecArmedGlowAlpha) : UITheme.Fade(t.Low, 0f);
            _recDot.color = hot ? Color.white : t.Low;
            _recLabel.color = hot ? Color.white : t.Value;
            bool full = layers >= maxLayers && (state == LoopState.Playing || state == LoopState.Stopped);
            _recDim.alpha = full ? t.RecFullOpacity : 1f;

            // UNDO and CLEAR need something to remove; PLAY/STOP needs a loop.
            bool editable = layers > 0 || armed;
            _undo.interactable = editable;
            _clear.interactable = editable;
            _play.interactable = layers > 0;
            bool stop = state == LoopState.Playing || state == LoopState.Overdubbing || state == LoopState.Recording;
            _playIcon.enabled = !stop;
            _stopIcon.enabled = stop;
            _playLabel.SetText(_localization.T(stop ? StopLabel : PlayLabel));
        }

        void ShowLanes(LoopRecorder recorder, double span)
        {
            int layers = recorder.LayerCount;
            int recording = recorder.RecordingLayer;
            bool rebuild = recorder.Version != _version;
            _version = recorder.Version;
            for (int i = 0; i < _lanes.Length; i++)
            {
                LaneLook look = i == recording ? LaneLook.Recording : i < layers ? LaneLook.Filled : LaneLook.Empty;
                LoopLayer layer = i < layers ? recorder[i] : null;
                int count = layer != null ? layer.Count : 0;
                if (!rebuild && look == _laneLooks[i] && count == _laneCounts[i] && _lanes[i].Look == look) continue;

                _laneLooks[i] = look;
                _laneCounts[i] = count;
                _lanes[i].Show(look, layer, span);
                _laneLabels[i].color = look == LaneLook.Recording ? _theme.LaneRecLabel : look == LaneLook.Filled ? _theme.Tag : _theme.LaneEmptyLabel;
            }
        }

        void ShowPlayhead(LoopRecorder recorder, LoopState state, double now, double span)
        {
            bool moving = state == LoopState.Recording || state == LoopState.Overdubbing || state == LoopState.Playing;
            int shown = moving ? 1 : 0;
            if (shown != _headsShown)
            {
                _headsShown = shown;
                for (int i = 0; i < _heads.Length; i++) _heads[i].gameObject.SetActive(moving);
                if (!moving)
                {
                    for (int i = 0; i < _laneFills.Length; i++) _laneFills[i].gameObject.SetActive(false);
                }
            }

            if (!moving) return;

            float x = LooperLane.HeadX(recorder.PhaseAt(now), span, _laneWidth);
            int recording = recorder.RecordingLayer;
            for (int i = 0; i < _heads.Length; i++)
            {
                Vector2 position = _heads[i].anchoredPosition;
                position.x = x;
                _heads[i].anchoredPosition = position;
            }

            for (int i = 0; i < _laneFills.Length; i++)
            {
                bool active = i == recording;
                if (_laneFills[i].gameObject.activeSelf != active) _laneFills[i].gameObject.SetActive(active);
                if (active) _laneFills[i].sizeDelta = new Vector2(x, _laneFills[i].sizeDelta.y);
            }
        }

        void ShowTime(LoopRecorder recorder, LoopState state, double now)
        {
            int seconds, total;
            int max = LooperFormat.LengthSeconds(_looper.Config.MaxLoopSeconds);
            switch (state)
            {
                case LoopState.Recording:
                    seconds = LooperFormat.Seconds(now - recorder.LoopStart);
                    total = max;
                    break;
                case LoopState.Playing:
                case LoopState.Overdubbing:
                    seconds = LooperFormat.Seconds(recorder.PhaseAt(now));
                    total = LooperFormat.LengthSeconds(recorder.Length);
                    break;
                case LoopState.Stopped:
                    seconds = 0;
                    total = LooperFormat.LengthSeconds(recorder.Length);
                    break;
                default:
                    seconds = 0;
                    total = max;
                    break;
            }

            int key = seconds * 1000 + total;
            if (key == _timeShown) return;

            _timeShown = key;
            _time.SetCharArray(_timeChars, 0, LooperFormat.WriteTime(seconds, total, _timeChars));
        }

        void ShowMetronome(Metronome metronome, double now)
        {
            int on = metronome.IsOn ? 1 : 0;
            if (on != _metronomeShown)
            {
                _metronomeShown = on;
                if (_metronome.Value != metronome.IsOn) _metronome.SetValue(metronome.IsOn, false);
                _bpm.color = metronome.IsOn ? _theme.Ink : _theme.Label;
                _snap.SetText(metronome.IsOn ? _format.SnapOnText : _format.SnapOffText);
                _beatShown = -2;
            }

            if (metronome.Bpm != _bpmShown)
            {
                _bpmShown = metronome.Bpm;
                _bpm.SetText("{0:0}", _bpmShown);
            }

            if (_beatRow != null && metronome.Selected != _selectedShown)
            {
                _selectedShown = metronome.Selected;
                _beatRow.Select(_selectedShown, false);
            }

            // One dot per beat of the bar playing (4, 3 for a vals, 2 for a son), centered where the four sit.
            int bar = Mathf.Clamp(metronome.BeatsPerBar, 1, BeatCount);
            if (bar != _barShown)
            {
                _barShown = bar;
                _beatShown = -2;
                float first = _firstBeatX + (BeatCount - bar) * BeatSpacing * 0.5f;
                for (int i = 0; i < _beats.Length && i < BeatCount; i++)
                {
                    bool shown = i < bar;
                    if (_beats[i].gameObject.activeSelf != shown) _beats[i].gameObject.SetActive(shown);
                    RectTransform dot = _beats[i].rectTransform;
                    dot.anchoredPosition = new Vector2(first + i * BeatSpacing, dot.anchoredPosition.y);
                }
            }

            int beat = metronome.BeatInBar(now);
            if (beat == _beatShown) return;

            _beatShown = beat;
            for (int i = 0; i < _beats.Length && i < bar; i++)
            {
                float alpha = !metronome.IsOn ? _theme.BeatOffAlpha : i == beat ? 1f : _theme.BeatOnAlpha;
                _beats[i].color = UITheme.Fade(_theme.Presence, alpha);
            }
        }

        /// <summary>CLEAR: held on the console or with X; the fill shows whichever is further along.</summary>
        void ShowClear()
        {
            if (_clearHold.Update(_interactive && _clear.IsHeld, Time.unscaledDeltaTime) == TapHoldResult.Hold) _looper.Clear();

            float progress = Mathf.Max(_clearHold.Progress, _router != null ? _router.ClearProgress : 0f);
            if (Mathf.Abs(progress - _clearShown) < 0.001f) return;

            _clearShown = progress;
            _clearFill.fillAmount = progress;
        }

        // ---------------------------------------------------------------- input

        void OnRec() => _looper.Rec();

        void OnUndo() => _looper.Undo();

        void OnPlay() => _looper.TogglePlay();

        void OnSlower() => _looper.StepBpm(-1);

        void OnFaster() => _looper.StepBpm(+1);

        void OnMetronome(bool on) => _looper.SetMetronome(on);

        void OnBeat(int beat)
        {
            _looper.SelectBeat(beat);
            _selectedShown = -1; // if the looper refused (not in Play), show its choice again
        }

        // ---------------------------------------------------------------- layout

        void SetCanvas(bool visible, bool interactive)
        {
            _interactive = visible && interactive;
            _canvas.enabled = visible;
            _raycaster.enabled = _interactive;
            _group.interactable = _interactive;
            _group.blocksRaycasts = _interactive;
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.DominantHand) ApplyPose();
        }

        /// <summary>Beside the player on the dominant side (UI-08, XR-14).</summary>
        void ApplyPose()
        {
            if (_anchor == null) return;

            bool onRight = _settings == null || _settings.DominantHand == Handedness.Right;
            Pose pose = SidePanelPose.BesidePlayer(_anchor.Distance, onRight ? 1f : -1f, _config.LooperSize * _config.LooperScale,
                _config.LooperRadius, _config.LooperFrontClear, _config.LooperHeight, _config.LooperTilt);
            transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
        }
    }
}
