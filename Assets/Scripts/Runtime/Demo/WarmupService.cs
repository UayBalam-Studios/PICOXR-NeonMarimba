using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.UI;
using UayBalam.NeonMarimba.XR;
using UnityEngine;

namespace UayBalam.NeonMarimba.Demo
{
    /// <summary>
    /// The first-run warm-up (GM-33): the adapter of a <see cref="WarmupModel"/>. It begins once, after the height setup of
    /// a first launch (the run that showed the safety panel), and again from Pause › Songs › Warm-up. Each step lights what
    /// to strike (<see cref="InstrumentGlobals.SetLessonFocus"/>, every frame) with the lessons' cue, fills the lesson stand
    /// and takes its buttons; strikes, slides and the looper move it on. Finishing, ending or skipping its last step sets
    /// WarmupDone, LessonIntroSeen and SongsHintSeen. A pause hides the stand and the cue. Registered for the menus.
    /// </summary>
    public sealed class WarmupService : MonoBehaviour
    {
        static readonly string[] Titles = { "Strike", "Follow the lights", "Soft and loud", "Roll", "Slide", "Loop" };

        static readonly string[] Lines =
        {
            "Swing a mallet down onto the glowing bar.",
            "Strike the bright bar. The dimmer ones come next.",
            "Tap the bar gently for a soft note, then swing hard for a loud one.",
            "Alternate both mallets fast on the glowing bar: the marimba's roll.",
            "Flick the left stick → to bring the high notes to you, then ← back.",
            "Press A, play a few notes, press A again, then play along.",
        };

        static readonly WarmupStrip[] Strips =
        {
            WarmupStrip.None, WarmupStrip.Chips, WarmupStrip.Meter, WarmupStrip.Roll, WarmupStrip.Slide, WarmupStrip.Loop,
        };

        [SerializeField] DemoConfig _config;
        [SerializeField] StrikeConfig _strikes;
        [SerializeField] InstrumentView _instrument;
        [SerializeField] InstrumentAnchor _anchor;
        [SerializeField] InstrumentGlobals _globals;
        [SerializeField] LessonStandView _stand;
        [SerializeField] LessonCueView _cue;

        WarmupModel _model;
        StrikeBus _bus;
        SessionState _session;
        GameFlow _flow;
        SettingsModel _settings;
        ProgressService _progress;
        NoticeView _notices;
        LooperService _looper;
        LessonService _lessons;
        DemoService _demo;
        PanelRouter _router;
        LooperFormat _loopFormat;
        bool _firstLaunch;
        bool _doneRecorded;
        float _clock;
        float _lastSlideTarget;
        float _strength = -1f;
        Color _strengthColor = Color.white;
        WarmupStep _shownStep = (WarmupStep)(-1);
        bool _shownCelebrating;
        int _shownTune = -1;
        int _shownRoll = -1;
        int _shownSlide = -1;
        int _shownLoopState = -1;
        float _shownLoopHeard = -1f;
        int _shownStrike;
        int _strikeVersion;

        public bool IsActive => _model != null && _model.IsActive;

        public WarmupModel Model => _model;

        void Awake()
        {
            _model = new WarmupModel(_config);
        }

        void OnEnable()
        {
            GameServices.Registry.Unregister<WarmupService>();
            GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            if (GameServices.Registry.TryGet(out WarmupService current) && current == this) GameServices.Registry.Unregister<WarmupService>();
        }

        void Start()
        {
            if (GameServices.Registry.TryGet(out _bus)) _bus.Struck += OnStruck;
            GameServices.Registry.TryGet(out _session);
            if (GameServices.Registry.TryGet(out _flow))
            {
                _firstLaunch = _flow.State == FlowState.Safety;
                _flow.StateChanged += OnFlowChanged;
            }

            GameServices.Registry.TryGet(out _settings);
            GameServices.Registry.TryGet(out _progress);
            GameServices.Registry.TryGet(out _notices);
            GameServices.Registry.TryGet(out _lessons);
            GameServices.Registry.TryGet(out _demo);
            GameServices.Registry.TryGet(out _router);
            if (GameServices.Registry.TryGet(out _looper)) _loopFormat = new LooperFormat(_looper.Config.MaxLayers);
            _anchor.Adjusted += OnAdjusted;

            _stand.SkipStepPressed += OnSkip;
            _stand.EndWarmupPressed += End;
            _stand.PlayFreelyPressed += End;
            _stand.LearnSongPressed += OnLearnSong;
        }

        void OnDestroy()
        {
            if (_bus != null) _bus.Struck -= OnStruck;
            if (_flow != null) _flow.StateChanged -= OnFlowChanged;
            if (_anchor != null) _anchor.Adjusted -= OnAdjusted;
            if (_stand == null) return;

            _stand.SkipStepPressed -= OnSkip;
            _stand.EndWarmupPressed -= End;
            _stand.PlayFreelyPressed -= End;
            _stand.LearnSongPressed -= OnLearnSong;
        }

        /// <summary>Starts the warm-up from step 1 (after a first launch's height setup, or Pause › Songs › Warm-up).</summary>
        public void Begin()
        {
            _demo?.Stop();
            _lessons?.End();
            _doneRecorded = false;
            _lastSlideTarget = _anchor.SlideTarget;
            _strength = -1f;
            _model.Begin(_anchor.CanSlide);
            _shownStep = (WarmupStep)(-1);
        }

        /// <summary>End warm-up, Play freely (and Listen, Learn, the lessons): the stand and the cue go; it never returns by itself.</summary>
        public void End()
        {
            if (!_model.IsActive) return;

            _model.End();
            RecordDone(false);
            _stand.SetMode(StandMode.Hidden);
            _cue.Hide();
        }

        void Update()
        {
            if (!_model.IsActive) return;

            float dt = Time.unscaledDeltaTime;
            _clock += dt;
            bool inPlay = _flow == null || _flow.State == FlowState.Play;
            bool paused = _session != null && _session.IsPaused;
            if (!inPlay || paused)
            {
                _stand.SetMode(StandMode.Hidden);
                _cue.Hide();
                return;
            }

            _model.SetCanSlide(_anchor.CanSlide);
            _model.Tick(dt);
            if (_looper != null)
            {
                LoopRecorder recorder = _looper.Engine.Recorder;
                _model.TickLoop(recorder.State, recorder.LayerCount, recorder.Length, dt);
            }

            if (_model.Step == WarmupStep.Done) RecordDone(true);
            ShowCue(dt);
            RefreshStand();
        }

        void ShowCue(float dt)
        {
            int cue = _model.CueMidi;
            if (cue < 0)
            {
                _cue.Hide();
                return;
            }

            InstrumentLayout layout = _instrument.Layout;
            int ahead0 = _config.LookAhead >= 1 ? layout.IndexOfMidi(_model.AheadMidi(1)) : -1;
            int ahead1 = _config.LookAhead >= 2 ? layout.IndexOfMidi(_model.AheadMidi(2)) : -1;
            float glow = LessonCue.Breath(_clock, _config.CueGlowMin, _config.CueGlowMax, _config.CuePulseHz);
            _globals.SetLessonFocus(new LessonFocus(layout.IndexOfMidi(cue), ahead0, ahead1, glow), _config.LookAheadHighlight,
                _config.RestHighlight);
            _cue.Show(cue, LessonCue.Name(cue, LabelMode), dt);
        }

        NoteLabelMode LabelMode => _settings != null ? _settings.NoteLabels : NoteLabelMode.Off;

        void RefreshStand()
        {
            WarmupStep step = _model.Step;
            bool newStep = step != _shownStep || !_stand.IsVisible;
            if (newStep || _model.Celebrating != _shownCelebrating)
            {
                _shownStep = step;
                _shownCelebrating = _model.Celebrating;
                _shownTune = _shownRoll = _shownSlide = _shownLoopState = -1;
                _shownLoopHeard = -1f;
                _shownStrike = -1;
                if (step == WarmupStep.Done)
                {
                    _stand.SetMode(StandMode.WarmupDone);
                    _stand.SetSteps(WarmupModel.StepCount);
                    _stand.SetEyebrow("Warm-up · Done");
                    _stand.SetTitle("The basics");
                    _stand.SetStatus("You've got the basics. Learn a song one phrase at a time, or just play.");
                    return;
                }

                int index = (int)step;
                _stand.SetMode(StandMode.Warmup);
                _stand.SetStrip(Strips[index]);
                _stand.SetSteps(index);
                _stand.SetEyebrow("Warm-up · Step {0:0} of {1:0}", index + 1, WarmupModel.StepCount);
                _stand.SetTitle(Titles[index]);
                _stand.SetStatus(_model.Celebrating ? "Nice!" : Lines[index]);
                if (newStep && step == WarmupStep.SoftLoud) SetMeterMarks();
            }

            if (step == WarmupStep.Done) return;

            switch (step)
            {
                case WarmupStep.Follow:
                    if (_model.TuneIndex != _shownTune) ShowTune();
                    break;
                case WarmupStep.SoftLoud:
                    if (_strikeVersion != _shownStrike)
                    {
                        _shownStrike = _strikeVersion;
                        _stand.SetMeter(_strength, _strengthColor, _model.SoftDone, _model.LoudDone);
                    }

                    break;
                case WarmupStep.Roll:
                    if (_model.RollCount != _shownRoll)
                    {
                        _shownRoll = _model.RollCount;
                        _stand.SetRoll(_model.RollCount, _model.RollTarget);
                    }

                    break;
                case WarmupStep.Slide:
                    int slide = (_model.SlidUp ? 1 : 0) | (_model.SlidDown ? 2 : 0);
                    if (slide != _shownSlide)
                    {
                        _shownSlide = slide;
                        _stand.SetSlide(_model.SlidUp, _model.SlidDown);
                    }

                    break;
                case WarmupStep.Loop:
                    LoopState state = _looper != null ? _looper.Engine.State : LoopState.Empty;
                    int layers = _looper != null ? _looper.Engine.Recorder.LayerCount : 0;
                    int code = (int)state * 16 + layers;
                    if (code != _shownLoopState || Mathf.Abs(_model.LoopHeard - _shownLoopHeard) >= 0.02f)
                    {
                        _shownLoopState = code;
                        _shownLoopHeard = _model.LoopHeard;
                        _stand.SetLoop(_loopFormat != null ? _loopFormat.Status(state, layers) : string.Empty, _model.LoopHeard);
                    }

                    break;
            }
        }

        void ShowTune()
        {
            _shownTune = _model.TuneIndex;
            int[] tune = _config.WarmupTune;
            int shown = Mathf.Min(tune.Length, LessonStandView.ChipCount);
            _stand.ShowChips(shown);
            NoteLabelMode mode = LabelMode;
            for (int i = 0; i < shown; i++)
            {
                ChipState chip = i < _model.TuneIndex ? ChipState.Played : i == _model.TuneIndex && !_model.Celebrating ? ChipState.Next : ChipState.Rest;
                _stand.SetChip(i, LessonCue.Name(tune[i], mode), PitchColorMap.NoteColor(tune[i]), chip);
            }
        }

        /// <summary>Step 3's marks: where the mallet setting's Soft layer ends and its Hard layer starts (VoiceAllocator.SelectLayer).</summary>
        void SetMeterMarks()
        {
            MalletHardness hardness = _settings != null ? _settings.MalletHardness : _strikes.HardnessDefault;
            float bias = _strikes.HardnessBias(hardness);
            _stand.SetMeterMarks(_strikes.LayerThresholdMedium - bias, _strikes.LayerThresholdHard - bias);
            _stand.SetMeter(-1f, Color.white, false, false);
        }

        void RecordDone(bool finished)
        {
            if (_doneRecorded) return;

            _doneRecorded = true;
            if (_progress != null)
            {
                _progress.MarkWarmupDone();
                _progress.MarkLessonIntroSeen();
                _progress.MarkSongsHintSeen();
            }

            if (finished) _notices?.Post(NoticeKind.WarmupDone);
        }

        void OnFlowChanged(FlowState previous, FlowState next)
        {
            // GM-33: once, right after a first launch's height setup.
            if (previous != FlowState.HeightSetup || next != FlowState.Play || !_firstLaunch) return;

            _firstLaunch = false;
            if (_progress == null || !_progress.WarmupDone) Begin();
        }

        void OnStruck(StrikeEvent strike)
        {
            if (!strike.IsPlayer || !_model.IsActive) return;

            MalletHardness hardness = _settings != null ? _settings.MalletHardness : _strikes.HardnessDefault;
            SampleLayer layer = VoiceAllocator.SelectLayer(strike.Velocity01, hardness, _strikes);
            if (_model.Step == WarmupStep.SoftLoud && strike.Midi == _config.WarmupSoftLoudMidi)
            {
                _strength = strike.Velocity01;
                _strengthColor = PitchColorMap.NoteColor(strike.Midi);
                _strikeVersion++;
            }

            _model.OnStrike(strike.Midi, strike.Hand, layer == SampleLayer.Soft, layer == SampleLayer.Hard, strike.Velocity01);
        }

        void OnAdjusted(InstrumentAdjustment adjustment)
        {
            if (adjustment != InstrumentAdjustment.Slide) return;

            float target = _anchor.SlideTarget;
            int sign = target > _lastSlideTarget ? 1 : target < _lastSlideTarget ? -1 : 0;
            _lastSlideTarget = target;
            if (_model.IsActive && sign != 0) _model.OnSlide(sign);
        }

        void OnSkip()
        {
            if (_model.IsActive) _model.Skip();
        }

        void OnLearnSong()
        {
            if (!_model.IsActive) return;

            End();
            _router?.PauseIntoSongs();
        }
    }
}
