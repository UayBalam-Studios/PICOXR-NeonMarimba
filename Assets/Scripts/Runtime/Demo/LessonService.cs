using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.UI;
using UayBalam.NeonMarimba.XR;
using UnityEngine;

namespace UayBalam.NeonMarimba.Demo
{
    /// <summary>
    /// Song lessons, "follow the lights" (GM-32): the adapter of a <see cref="LessonModel"/>. Pause › Songs › Learn begins
    /// one; each phrase is heard first (its notes through the DemoService, at the song's LessonBpm, moved by whole octaves
    /// to fit the marimba), then the next bar is lit and breathes, the look-ahead dimmer and every other bar dims
    /// (<see cref="InstrumentGlobals.SetLessonFocus"/>, every frame) and the cue floats over it; the player's strikes move it
    /// on. It fills the lesson stand, takes its buttons, keeps the progress flags (learnt songs, the how-to card) and posts
    /// the once-only songs hint. A pause hides the stand and the cue and restores the highlight. Registered for the menus.
    /// </summary>
    public sealed class LessonService : MonoBehaviour
    {
        [Localized] const string StatusHearing = "Listen to the phrase. Strike any bar to start at once.";
        [Localized] const string StatusPlaying = "Your turn: strike the glowing bar.";
        [Localized] const string StatusDone = "Well played! The next phrase is coming.";
        [Localized] const string StatusIntro = "Learn the song one phrase at a time.";
        [Localized] const string StatusLearnt = "You played the whole song. Play it again, or listen to it with the band.";
        [Localized] const string IntroEyebrow = "Lesson · How it works";
        [Localized] const string LearntEyebrow = "Lesson · Song learnt";
        [Localized] const string PhraseFormat = "Lesson · Phrase {0:0} of {1:0}";

        [SerializeField] DemoConfig _config;
        [SerializeField] InstrumentView _instrument;
        [SerializeField] InstrumentGlobals _globals;
        [SerializeField] LessonStandView _stand;
        [SerializeField] LessonCueView _cue;

        LessonModel _model;
        DemoPlayer _player;
        DemoService _demo;
        StrikeBus _bus;
        SessionState _session;
        GameFlow _flow;
        SettingsModel _settings;
        ProgressService _progress;
        NoticeView _notices;
        LocalizationService _localization;
        WarmupService _warmup;
        LooperService _looper;
        float _clock;
        float _hintWait;
        LessonState _shownState = (LessonState)(-1);
        int _shownNote = -1;
        int _shownPhrase = -1;

        public bool IsActive => _model != null && _model.IsActive;

        public LessonModel Model => _model;

        void Awake()
        {
            _model = new LessonModel(_config.PhraseDoneSeconds);
            int capacity = 1;
            foreach (DemoSong song in _config.Songs)
            {
                if (song != null) capacity = Mathf.Max(capacity, song.Melody.Length);
            }

            _player = new DemoPlayer(capacity, _config.LookaheadSeconds);
        }

        void OnEnable()
        {
            GameServices.Registry.Unregister<LessonService>();
            GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            if (GameServices.Registry.TryGet(out LessonService current) && current == this) GameServices.Registry.Unregister<LessonService>();
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _demo);
            if (GameServices.Registry.TryGet(out _bus)) _bus.Struck += OnStruck;
            if (GameServices.Registry.TryGet(out _session)) _session.Changed += OnSessionChanged;
            GameServices.Registry.TryGet(out _flow);
            GameServices.Registry.TryGet(out _settings);
            if (GameServices.Registry.TryGet(out _localization)) _localization.Changed += OnLanguageChanged;
            GameServices.Registry.TryGet(out _progress);
            GameServices.Registry.TryGet(out _notices);
            GameServices.Registry.TryGet(out _warmup);
            GameServices.Registry.TryGet(out _looper);
            _instrument.RangeChanged += OnRangeChanged;

            _stand.HearAgainPressed += OnHearAgain;
            _stand.RestartPressed += OnRestart;
            _stand.EndLessonPressed += End;
            _stand.NotNowPressed += OnNotNow;
            _stand.StartPressed += OnStart;
            _stand.PlayAgainPressed += OnRestart;
            _stand.ListenPressed += OnListen;
            _stand.DonePressed += OnDone;
        }

        void OnDestroy()
        {
            if (_bus != null) _bus.Struck -= OnStruck;
            if (_session != null) _session.Changed -= OnSessionChanged;
            if (_instrument != null) _instrument.RangeChanged -= OnRangeChanged;
            if (_localization != null) _localization.Changed -= OnLanguageChanged;
            if (_stand == null) return;

            _stand.HearAgainPressed -= OnHearAgain;
            _stand.RestartPressed -= OnRestart;
            _stand.EndLessonPressed -= End;
            _stand.NotNowPressed -= OnNotNow;
            _stand.StartPressed -= OnStart;
            _stand.PlayAgainPressed -= OnRestart;
            _stand.ListenPressed -= OnListen;
            _stand.DonePressed -= OnDone;
        }

        /// <summary>Pause › Songs › Learn: a lesson on song <paramref name="index"/> (the how-to card first, the first time).</summary>
        public void Begin(int index)
        {
            if (index < 0 || index >= _config.Songs.Length || _config.Songs[index] == null) return;

            _demo?.Stop();
            _warmup?.End();
            _looper?.StopMetronome(); // GM-34: the phrases keep their own tempo
            StopPhrase();
            DemoSong song = _config.Songs[index];
            song.MelodyRange(out int low, out int high);
            InstrumentLayout layout = _instrument.Layout;
            int shift = LessonCue.FitShift(low, high, layout.LowMidi, layout.HighMidi);
            bool intro = _progress == null || !_progress.LessonIntroSeen;
            _model.Begin(song, index, shift, intro);
            _shownState = (LessonState)(-1);
        }

        /// <summary>End lesson (and Listen, Learn elsewhere, the warm-up): the stand and the cue go.</summary>
        public void End()
        {
            if (!_model.IsActive) return;

            _model.End();
            StopPhrase();
            _stand.SetMode(StandMode.Hidden);
            _cue.Hide();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _clock += dt;
            bool inPlay = _flow == null || _flow.State == FlowState.Play;
            bool paused = _session != null && _session.IsPaused;
            if (!_model.IsActive)
            {
                TickHint(dt, inPlay && !paused);
                return;
            }

            if (_model.ConsumeStop()) StopPhrase();
            if (!inPlay || paused)
            {
                _stand.SetMode(StandMode.Hidden);
                _cue.Hide();
                return;
            }

            if (_model.ConsumeHear(out int first, out int count))
            {
                DemoNote[] melody = _model.Song.Melody;
                _player.Play(melody, first, count, _model.Song.LessonBpm, 12 * _model.Shift, melody[first].Beat,
                    AudioSettings.dspTime + _config.PhraseLeadInSeconds);
            }

            if (_player.IsPlaying && _demo != null) _player.Tick(AudioSettings.dspTime, _demo);
            if (_model.State == LessonState.Hearing && !_player.IsPlaying) _model.HeardDone();
            _model.Tick(dt);

            if (_model.ConsumeLearnt())
            {
                _progress?.MarkLearnt(_model.SongIndex);
                _notices?.Post(NoticeKind.Learnt, _model.SongIndex);
            }

            ShowCue(dt);
            RefreshStand();
        }

        void ShowCue(float dt)
        {
            int expected = _model.ExpectedMidi;
            if (expected < 0)
            {
                _cue.Hide();
                return;
            }

            InstrumentLayout layout = _instrument.Layout;
            int ahead0 = _config.LookAhead >= 1 ? layout.IndexOfMidi(_model.AheadMidi(1)) : -1;
            int ahead1 = _config.LookAhead >= 2 ? layout.IndexOfMidi(_model.AheadMidi(2)) : -1;
            float glow = LessonCue.Breath(_clock, _config.CueGlowMin, _config.CueGlowMax, _config.CuePulseHz);
            _globals.SetLessonFocus(new LessonFocus(layout.IndexOfMidi(expected), ahead0, ahead1, glow), _config.LookAheadHighlight,
                _config.RestHighlight);
            _cue.Show(expected, LessonCue.Name(expected, LabelMode, SolfegeSi), _model.RepeatsAhead, dt);
        }

        NoteLabelMode LabelMode => _settings != null ? _settings.NoteLabels : NoteLabelMode.Off;

        bool SolfegeSi => Languages.SolfegeSi(_localization.LanguageOrEnglish());

        /// <summary>UI-18: the stand again in the new language.</summary>
        void OnLanguageChanged(GameLanguage language) => _shownState = (LessonState)(-1);

        /// <summary>Fills the stand when the lesson's state, phrase or note changed.</summary>
        void RefreshStand()
        {
            LessonState state = _model.State;
            if (state == _shownState && _model.NoteIndex == _shownNote && _model.Phrase == _shownPhrase && _stand.IsVisible) return;

            _shownState = state;
            _shownNote = _model.NoteIndex;
            _shownPhrase = _model.Phrase;
            DemoSong song = _model.Song;
            _stand.SetTitle(song.Title);
            switch (state)
            {
                case LessonState.Intro:
                    _stand.SetMode(StandMode.Intro);
                    _stand.SetEyebrow(_localization.T(IntroEyebrow));
                    _stand.SetStatus(_localization.T(StatusIntro));
                    return;
                case LessonState.Learnt:
                    _stand.SetMode(StandMode.Learnt);
                    _stand.SetEyebrow(_localization.T(LearntEyebrow));
                    _stand.SetStatus(_localization.T(StatusLearnt));
                    return;
            }

            _stand.SetMode(StandMode.Lesson);
            _stand.SetEyebrow(_localization.T(PhraseFormat), _model.Phrase + 1, _model.PhraseCount);
            _stand.SetStatus(_localization.T(state == LessonState.Hearing ? StatusHearing : state == LessonState.PhraseDone ? StatusDone : StatusPlaying));
            _stand.SetProgress(_model.Progress);

            int length = _model.PhraseLength;
            int played = state == LessonState.PhraseDone ? length : state == LessonState.Hearing ? 0 : _model.PlayedInPhrase;
            int window = Mathf.Clamp(played - 3, 0, Mathf.Max(0, length - LessonStandView.ChipCount));
            int shown = Mathf.Min(length - window, LessonStandView.ChipCount);
            _stand.ShowChips(shown);
            NoteLabelMode mode = LabelMode;
            for (int i = 0; i < shown; i++)
            {
                int note = window + i;
                int midi = _model.MidiAt(_model.PhraseFirst + note);
                ChipState chip = note < played ? ChipState.Played : note == played && state == LessonState.Playing ? ChipState.Next : ChipState.Rest;
                _stand.SetChip(i, LessonCue.Name(midi, mode, SolfegeSi), PitchColorMap.NoteColor(midi), chip);
            }
        }

        void StopPhrase()
        {
            if (_player.IsPlaying && _demo != null) _player.Stop(AudioSettings.dspTime, _demo);
        }

        /// <summary>The once-only notice "Learn a song · Pause › Songs", after SongsHintDelaySeconds in Play.</summary>
        void TickHint(float dt, bool canHint)
        {
            if (_progress == null || _progress.SongsHintSeen) return;

            bool guided = _warmup != null && _warmup.IsActive;
            if (!canHint || guided) return;

            _hintWait += dt;
            if (_hintWait < _config.SongsHintDelaySeconds) return;

            _notices?.Post(NoticeKind.SongsHint, 0f, _config.SongsHintSeconds);
            _progress.MarkSongsHintSeen();
        }

        void OnStruck(StrikeEvent strike)
        {
            if (strike.IsPlayer && _model.IsActive && _model.OnStrike(strike.Midi)) _cue.Pop();
        }

        /// <summary>GM-32: a range change mid-lesson moves the tune by whole octaves to fit the new marimba.</summary>
        void OnRangeChanged(InstrumentLayout layout)
        {
            if (!_model.IsActive || _model.Song == null) return;

            _model.Song.MelodyRange(out int low, out int high);
            _model.SetShift(LessonCue.FitShift(low, high, layout.LowMidi, layout.HighMidi));
        }

        void OnSessionChanged(PauseReason previous, PauseReason next)
        {
            if (previous == PauseReason.None && next != PauseReason.None && _model.IsActive) _model.Pause();
        }

        void OnHearAgain()
        {
            if (_model.IsActive) _model.HearAgain();
        }

        void OnRestart()
        {
            if (_model.IsActive) _model.Restart();
        }

        void OnNotNow()
        {
            if (_model.State == LessonState.Intro) End();
        }

        void OnStart()
        {
            if (_model.State != LessonState.Intro) return;

            _progress?.MarkLessonIntroSeen();
            _model.AcceptIntro();
        }

        void OnListen()
        {
            if (_model.State != LessonState.Learnt) return;

            int song = _model.SongIndex;
            End();
            _demo?.Play(song);
        }

        void OnDone()
        {
            if (_model.State == LessonState.Learnt) End();
        }
    }
}
