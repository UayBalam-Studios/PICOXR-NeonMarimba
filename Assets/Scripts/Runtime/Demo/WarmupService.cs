using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.UI;
using UayBalam.NeonMarimba.XR;
using UnityEngine;

namespace UayBalam.NeonMarimba.Demo
{
    /// <summary>
    /// The first-run tour (GM-33): the adapter of a <see cref="WarmupModel"/>. It begins once, on its welcome card, after the
    /// height setup of a first launch (the run that showed the safety panel), and again at step 1 from Pause › Songs › Tour.
    /// At the marimba each step lights what to strike (<see cref="InstrumentGlobals.SetLessonFocus"/>, every frame) with the
    /// lessons' cue, which pops on every strike that counts, and fills the lesson stand; strikes, slides, the looper, the
    /// BEAT row, the Menu button, the Practice settings, the world-select panel and the Songs panel move it on. While paused
    /// the stand and the cue hide and the tour card under the menu (UI-17) says what to do there; at the Menu step the menu
    /// hint over the left controller breathes (UI-16). Finishing, ending or skipping its last step sets WarmupDone,
    /// LessonIntroSeen and SongsHintSeen. Registered for the menus.
    /// </summary>
    public sealed class WarmupService : MonoBehaviour
    {
        [Localized] static readonly string[] Titles =
        {
            "Strike", "Follow the lights", "Soft and loud", "Roll", "Slide", "Loop", "Play along to a beat", "Open the menu",
            "Note names", "Scales", "Change the world", "Songs",
        };

        /// <summary>What to do, at the marimba (the stand).</summary>
        [Localized] static readonly string[] Lines =
        {
            "Swing a mallet down onto the glowing bar.",
            "Strike the bright bar. The dimmer ones come next.",
            "Tap the glowing bar gently, then strike it firmly.",
            "Alternate both mallets on the glowing bar: left, right, left, right.",
            "Flick the left stick → to bring the high notes to you, then ← back.",
            "Press A, play a few notes, press A again, then play along.",
            "On the looper console, poke a beat in the BEAT row: Cumbia, Pop, Vals or Son.",
            "Press the Menu button on your left controller.",
            "Press Menu, then open Options › Practice › Note labels.",
            "Press Menu, then open Options › Practice › Scale highlight.",
            "Press Menu, then Choose a world and pick one.",
            "Press Menu, then open Songs.",
        };

        /// <summary>What to do, in the menu (the tour card); null: resume to carry on.</summary>
        [Localized] static readonly string[] MenuLines =
        {
            null, null, null, null, null, null, null, null,
            "Open Options, then Practice › Note labels: pick Letters or Solfège.",
            "In Options › Practice, turn Scale highlight on and pick a scale.",
            "Back in the pause menu, Choose a world, then pick one.",
            "Back in the pause menu, open Songs.",
        };

        [Localized] const string ResumeLine = "Resume to carry on with the tour.";
        [Localized] const string PickWorldLine = "Pick a world on the panel, or close it.";
        [Localized] const string WelcomeEyebrow = "Welcome";
        [Localized] const string WelcomeTitle = "Neon Marimba tour";
        [Localized] const string WelcomeLine = "Play the basics, then find the menu, note names, scales, worlds, beats and songs. About three minutes.";
        [Localized] const string StepFormat = "Tour · Step {0:0} of {1:0}";
        [Localized] const string DoneEyebrow = "Tour · Done";
        [Localized] const string DoneTitle = "You're all set";
        [Localized] const string DoneLine = "Everything lives in the menu: press Menu on the left controller. Learn a song, or just play.";
        [Localized] const string DoneCardLine = "Listen to a song or learn one — or Resume and just play.";
        [Localized] const string Nice = "Nice!";

        static readonly WarmupStrip[] Strips =
        {
            WarmupStrip.None, WarmupStrip.Chips, WarmupStrip.Meter, WarmupStrip.Roll, WarmupStrip.Slide, WarmupStrip.Loop,
            WarmupStrip.None, WarmupStrip.None, WarmupStrip.None, WarmupStrip.None, WarmupStrip.None, WarmupStrip.None,
        };

        [SerializeField] DemoConfig _config;
        [SerializeField] InstrumentView _instrument;
        [SerializeField] InstrumentAnchor _anchor;
        [SerializeField] InstrumentGlobals _globals;
        [SerializeField] LessonStandView _stand;
        [SerializeField] LessonCueView _cue;
        [Tooltip("UI-17: the tour card under the pause menu.")]
        [SerializeField, OptionalReference] TourCardView _card;
        [Tooltip("UI-16: the menu hint, which breathes at the Menu step.")]
        [SerializeField, OptionalReference] MenuHintView _menuHint;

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
        ScenarioService _scenarios;
        LooperFormat _loopFormat;
        LocalizationService _localization;
        bool _firstLaunch;
        bool _doneRecorded;
        bool _selectWasOpen;
        float _clock;
        float _lastSlideTarget;
        float _strength = -1f;
        Color _strengthColor = Color.white;
        WarmupStep _shownStep = (WarmupStep)(-1);
        bool _shownCelebrating;
        bool _shownWelcome;
        bool _shownSelect;
        int _shownTune = -1;
        int _shownRoll = -1;
        int _shownSlide = -1;
        int _shownLoopState = -1;
        float _shownLoopHeard = -1f;
        int _shownStrike;
        int _strikeVersion;
        WarmupStep _cardStep = (WarmupStep)(-1);
        bool _cardCelebrating;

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
            if (GameServices.Registry.TryGet(out _session)) _session.MenuPressed += OnMenuPressed;
            if (GameServices.Registry.TryGet(out _flow))
            {
                _firstLaunch = _flow.State == FlowState.Safety;
                _flow.StateChanged += OnFlowChanged;
            }

            if (GameServices.Registry.TryGet(out _settings)) _settings.Changed += OnSettingChanged;
            if (GameServices.Registry.TryGet(out _scenarios)) _scenarios.ScenarioChanged += OnScenarioChanged;
            GameServices.Registry.TryGet(out _progress);
            GameServices.Registry.TryGet(out _notices);
            GameServices.Registry.TryGet(out _lessons);
            GameServices.Registry.TryGet(out _demo);
            GameServices.Registry.TryGet(out _router);
            if (GameServices.Registry.TryGet(out _localization)) _localization.Changed += OnLanguageChanged;
            if (GameServices.Registry.TryGet(out _looper)) _loopFormat = new LooperFormat(_looper.Config.MaxLayers, _localization);
            _anchor.Adjusted += OnAdjusted;

            _stand.SkipStepPressed += OnSkip;
            _stand.EndWarmupPressed += End;
            _stand.PlayFreelyPressed += End;
            _stand.LearnSongPressed += OnLearnSong;
            _stand.StartTourPressed += OnStartTour;
            _stand.SkipTourPressed += End;
            if (_card != null)
            {
                _card.SkipStepPressed += OnSkip;
                _card.EndTourPressed += End;
            }
        }

        void OnDestroy()
        {
            if (_bus != null) _bus.Struck -= OnStruck;
            if (_session != null) _session.MenuPressed -= OnMenuPressed;
            if (_flow != null) _flow.StateChanged -= OnFlowChanged;
            if (_settings != null) _settings.Changed -= OnSettingChanged;
            if (_localization != null) _localization.Changed -= OnLanguageChanged;
            if (_scenarios != null) _scenarios.ScenarioChanged -= OnScenarioChanged;
            if (_anchor != null) _anchor.Adjusted -= OnAdjusted;
            if (_card != null)
            {
                _card.SkipStepPressed -= OnSkip;
                _card.EndTourPressed -= End;
            }

            if (_stand == null) return;

            _stand.SkipStepPressed -= OnSkip;
            _stand.EndWarmupPressed -= End;
            _stand.PlayFreelyPressed -= End;
            _stand.LearnSongPressed -= OnLearnSong;
            _stand.StartTourPressed -= OnStartTour;
            _stand.SkipTourPressed -= End;
        }

        /// <summary>
        /// Starts the tour: on its welcome card when <paramref name="welcome"/> (a first launch), else at step 1 (Pause › Songs
        /// › Tour).
        /// </summary>
        public void Begin(bool welcome = false)
        {
            _demo?.Stop();
            _lessons?.End();
            _doneRecorded = false;
            _lastSlideTarget = _anchor.SlideTarget;
            _strength = -1f;
            _selectWasOpen = _router != null && _router.SelectOpen;
            _model.Begin(_anchor.CanSlide, welcome);
            _shownStep = (WarmupStep)(-1);
            _cardStep = (WarmupStep)(-1);
        }

        /// <summary>End tour, Skip tour, Play freely (and Listen, Learn, the lessons): everything goes; it never returns by itself.</summary>
        public void End()
        {
            if (!_model.IsActive) return;

            _model.End();
            RecordDone(false);
            _stand.SetMode(StandMode.Hidden);
            _cue.Hide();
            if (_card != null) _card.Wanted = false;
            if (_menuHint != null) _menuHint.Emphasis = false;
        }

        void Update()
        {
            if (!_model.IsActive) return;

            float dt = Time.unscaledDeltaTime;
            _clock += dt;
            bool inPlay = _flow == null || _flow.State == FlowState.Play;
            bool paused = _session != null && _session.IsPaused;

            _model.SetCanSlide(_anchor.CanSlide);
            _model.Tick(dt);
            WatchApp(inPlay, paused, dt);
            if (_model.Step == WarmupStep.Done && !_model.AtWelcome) RecordDone(true);
            if (!_model.IsActive) return;

            if (_menuHint != null) _menuHint.Emphasis = !_model.AtWelcome && _model.Step == WarmupStep.Menu && !_model.Celebrating;
            RefreshCard(paused);
            if (!inPlay || paused)
            {
                _stand.SetMode(StandMode.Hidden);
                _cue.Hide();
                return;
            }

            ShowCue(dt);
            RefreshStand();
        }

        /// <summary>The app-side steps: the looper, the BEAT row, the world-select panel and the Songs panel.</summary>
        void WatchApp(bool inPlay, bool paused, float dt)
        {
            if (_looper != null)
            {
                if (inPlay && !paused)
                {
                    LoopRecorder recorder = _looper.Engine.Recorder;
                    _model.TickLoop(recorder.State, recorder.LayerCount, recorder.Length, dt);
                }

                Metronome metronome = _looper.Engine.Metronome;
                _model.OnBeat(metronome.IsOn && metronome.Playing > 0);
            }

            if (_router == null) return;

            bool selectOpen = _router.SelectOpen;
            if (_selectWasOpen && !selectOpen) _model.OnWorldChosen();
            _selectWasOpen = selectOpen;
            if (paused && _router.Overlay == PanelOverlay.Songs && _router.OverlayShown) _model.OnSongsOpened();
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
            _cue.Show(cue, LessonCue.Name(cue, LabelMode, SolfegeSi), RepeatsAhead(), dt);
        }

        /// <summary>Step 2's tune can play a bar twice in a row; the cue says how many times.</summary>
        int RepeatsAhead()
        {
            if (_model.Step != WarmupStep.Follow) return 1;

            int[] tune = _config.WarmupTune;
            int index = _model.TuneIndex;
            int count = 1;
            while (index + count < tune.Length && tune[index + count] == tune[index]) count++;
            return count;
        }

        NoteLabelMode LabelMode => _settings != null ? _settings.NoteLabels : NoteLabelMode.Off;

        bool SolfegeSi => Languages.SolfegeSi(_localization.LanguageOrEnglish());

        /// <summary>UI-18: the stand, the cue and the card again in the new language.</summary>
        void OnLanguageChanged(GameLanguage language)
        {
            _loopFormat?.Localize(_localization);
            _shownWelcome = false;
            _shownStep = (WarmupStep)(-1);
            _cardStep = (WarmupStep)(-1);
        }

        void RefreshStand()
        {
            if (_model.AtWelcome)
            {
                if (_shownWelcome && _stand.IsVisible) return;

                _shownWelcome = true;
                _shownStep = (WarmupStep)(-1);
                _stand.SetMode(StandMode.TourWelcome);
                _stand.SetEyebrow(_localization.T(WelcomeEyebrow));
                _stand.SetTitle(_localization.T(WelcomeTitle));
                _stand.SetStatus(_localization.T(WelcomeLine));
                return;
            }

            _shownWelcome = false;
            WarmupStep step = _model.Step;
            bool selectOpen = _router != null && _router.SelectOpen;
            bool newStep = step != _shownStep || !_stand.IsVisible;
            if (newStep || _model.Celebrating != _shownCelebrating || selectOpen != _shownSelect)
            {
                _shownStep = step;
                _shownCelebrating = _model.Celebrating;
                _shownSelect = selectOpen;
                _shownTune = _shownRoll = _shownSlide = _shownLoopState = -1;
                _shownLoopHeard = -1f;
                _shownStrike = -1;
                if (step == WarmupStep.Done)
                {
                    _stand.SetMode(StandMode.WarmupDone);
                    _stand.SetSteps(WarmupModel.StepCount);
                    _stand.SetEyebrow(_localization.T(DoneEyebrow));
                    _stand.SetTitle(_localization.T(DoneTitle));
                    _stand.SetStatus(_localization.T(DoneLine));
                    return;
                }

                int index = (int)step;
                _stand.SetMode(StandMode.Warmup);
                _stand.SetStrip(Strips[index]);
                _stand.SetSteps(index);
                _stand.SetEyebrow(_localization.T(StepFormat), index + 1, WarmupModel.StepCount);
                _stand.SetTitle(_localization.T(Titles[index]));
                _stand.SetStatus(_localization.T(_model.Celebrating ? Nice : step == WarmupStep.World && selectOpen ? PickWorldLine : Lines[index]));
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

        /// <summary>UI-17: while paused, the tour card under the menu says what to do there (or to resume).</summary>
        void RefreshCard(bool paused)
        {
            if (_card == null) return;

            bool wanted = paused && !_model.AtWelcome;
            _card.Wanted = wanted;
            if (!wanted)
            {
                _cardStep = (WarmupStep)(-1);
                return;
            }

            WarmupStep step = _model.Step;
            if (step == _cardStep && _model.Celebrating == _cardCelebrating) return;

            _cardStep = step;
            _cardCelebrating = _model.Celebrating;
            if (step == WarmupStep.Done)
            {
                _card.SetEyebrow(_localization.T(DoneEyebrow));
                _card.SetTitle(_localization.T(DoneTitle));
                _card.SetLine(_localization.T(DoneCardLine));
                _card.SetSkipVisible(false);
                return;
            }

            int index = (int)step;
            _card.SetEyebrow(_localization.T(StepFormat), index + 1, WarmupModel.StepCount);
            _card.SetTitle(_localization.T(Titles[index]));
            _card.SetLine(_localization.T(_model.Celebrating ? Nice : MenuLines[index] ?? ResumeLine));
            _card.SetSkipVisible(true);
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
                _stand.SetChip(i, LessonCue.Name(tune[i], mode, SolfegeSi), PitchColorMap.NoteColor(tune[i]), chip);
            }
        }

        /// <summary>Step 3's marks: where a soft strike ends and a loud one starts (DemoConfig.WarmupSoftMax, WarmupLoudMin).</summary>
        void SetMeterMarks()
        {
            _stand.SetMeterMarks(_config.WarmupSoftMax, _config.WarmupLoudMin);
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
            // GM-33: once, right after a first launch's height setup, on its welcome card.
            if (previous != FlowState.HeightSetup || next != FlowState.Play || !_firstLaunch) return;

            _firstLaunch = false;
            if (_progress == null || !_progress.WarmupDone) Begin(true);
        }

        void OnStruck(StrikeEvent strike)
        {
            if (!strike.IsPlayer || !_model.IsActive) return;

            if (_model.Step == WarmupStep.SoftLoud && strike.Midi == _config.WarmupSoftLoudMidi)
            {
                _strength = strike.Velocity01;
                _strengthColor = PitchColorMap.NoteColor(strike.Midi);
                _strikeVersion++;
            }

            if (_model.OnStrike(strike.Midi, strike.Hand, strike.Velocity01)) _cue.Pop();
        }

        void OnMenuPressed()
        {
            if (_model.IsActive) _model.OnMenuOpened();
        }

        void OnSettingChanged(SettingField field)
        {
            if (!_model.IsActive) return;

            if (field == SettingField.NoteLabels) _model.OnNoteLabels();
            else if (field == SettingField.ScaleHighlight || field == SettingField.ScaleRoot || field == SettingField.ScaleType)
            {
                _model.OnScale(_settings.ScaleHighlight);
            }
        }

        void OnScenarioChanged(ScenarioDefinition definition)
        {
            if (_model.IsActive) _model.OnWorldChosen();
        }

        void OnAdjusted(InstrumentAdjustment adjustment)
        {
            if (adjustment != InstrumentAdjustment.Slide) return;

            float target = _anchor.SlideTarget;
            int sign = target > _lastSlideTarget ? 1 : target < _lastSlideTarget ? -1 : 0;
            _lastSlideTarget = target;
            if (_model.IsActive && sign != 0) _model.OnSlide(sign);
        }

        void OnStartTour() => _model.StartTour();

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
