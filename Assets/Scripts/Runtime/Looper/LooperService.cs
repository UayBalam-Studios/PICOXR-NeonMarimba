using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.UI;
using UayBalam.NeonMarimba.XR;
using UnityEngine;

namespace UayBalam.NeonMarimba.Looper
{
    /// <summary>
    /// The looper's adapter (GM-26, GM-27): runs a <see cref="LooperEngine"/> on the audio DSP clock. Live strikes feed
    /// it; loop notes play through <see cref="VoicePool.PlayScheduled"/> at their bar (sound for every note, the nearest
    /// end bar when the range no longer has it) and, when each is heard, go back on the StrikeBus with FromLoop set for
    /// the bar glow, world and RESONADOR (only bars in range). Metronome clicks alternate between two 2D sources at
    /// Master × Clicks. Commands (from <see cref="LooperInputRouter"/> and the console) work only in Play while not
    /// paused; the loop keeps playing everywhere else, and a pause stops and later continues it. Each command posts its
    /// notice and, from a controller button, the LooperToggle haptic on that hand. Registered for the console.
    /// </summary>
    public sealed class LooperService : MonoBehaviour, ILoopSink, IClickSink
    {
        [SerializeField] LooperConfig _config;
        [SerializeField] AudioConfig _audio;
        [SerializeField] FeedbackConfig _feedback;
        [SerializeField] VoicePool _voices;
        [SerializeField] InstrumentView _instrument;
        [Tooltip("Two 2D sources the clicks alternate between.")]
        [SerializeField] AudioSource[] _clickSources = new AudioSource[0];
        [SerializeField] AudioClip _click;
        [SerializeField] AudioClip _clickAccent;

        LooperEngine _engine;
        StrikeBus _bus;
        SessionState _session;
        GameFlow _flow;
        SettingsModel _settings;
        HapticsService _haptics;
        NoticeView _notices;
        ProgressService _progress;
        int _nextClick;

        public LooperEngine Engine => _engine;

        public LooperConfig Config => _config;

        /// <summary>GM-26: commands only in Play while not paused.</summary>
        public bool InputActive => _session != null && !_session.IsPaused && (_flow == null || _flow.AllowsPlayInput);

        /// <summary>The metronome's BPM (the saved BpmLast).</summary>
        public int Bpm => _engine.Metronome.Bpm;

        void Awake()
        {
            _engine = new LooperEngine(_config, new AudioDspClock(), this, this);
        }

        void OnEnable()
        {
            GameServices.Registry.Unregister<LooperService>();
            GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            if (GameServices.Registry.TryGet(out LooperService current) && current == this)
            {
                GameServices.Registry.Unregister<LooperService>();
            }
        }

        void Start()
        {
            _bus = GameServices.Registry.Get<StrikeBus>();
            _session = GameServices.Registry.Get<SessionState>();
            GameServices.Registry.TryGet(out _flow);
            GameServices.Registry.TryGet(out _haptics);
            GameServices.Registry.TryGet(out _notices);
            GameServices.Registry.TryGet(out _progress);
            if (GameServices.Registry.TryGet(out _settings))
            {
                _engine.SetBpm(_settings.BpmLast);
                _settings.Changed += OnSettingChanged;
            }

            _bus.Struck += OnStruck;
            _session.Changed += OnSessionChanged;
            if (_session.IsPaused) _engine.Pause();
        }

        void OnDestroy()
        {
            if (_bus != null) _bus.Struck -= OnStruck;
            if (_session != null) _session.Changed -= OnSessionChanged;
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        void Update()
        {
            if (_engine.Tick() == LoopAction.Closed) Handle(LoopAction.Closed, null);
        }

        // ---------------------------------------------------------------- commands

        /// <summary>REC (A, or the console): arm, close, overdub or commit. <paramref name="hand"/>: the controller button's hand.</summary>
        public LoopAction Rec(Hand? hand = null) => InputActive ? Handle(_engine.Rec(), hand) : LoopAction.None;

        public LoopAction TogglePlay(Hand? hand = null) => InputActive ? Handle(_engine.TogglePlay(), hand) : LoopAction.None;

        public LoopAction Undo(Hand? hand = null) => InputActive ? Handle(_engine.Undo(), hand) : LoopAction.None;

        public LoopAction Clear(Hand? hand = null) => InputActive ? Handle(_engine.Clear(), hand) : LoopAction.None;

        public void SetMetronome(bool on)
        {
            if (InputActive) _engine.SetMetronome(on);
        }

        /// <summary>BPM − / + (GM-27): one BpmStep, saved as BpmLast.</summary>
        public void StepBpm(int direction)
        {
            if (!InputActive) return;

            int bpm = _engine.Metronome.Bpm + (direction < 0 ? -_config.BpmStep : _config.BpmStep);
            if (_settings != null) _settings.BpmLast = bpm; // snapped; OnSettingChanged applies it
            else _engine.SetBpm(Mathf.Clamp(bpm, _config.BpmMin, _config.BpmMax));
        }

        LoopAction Handle(LoopAction action, Hand? hand)
        {
            switch (action)
            {
                case LoopAction.None:
                    return action;
                case LoopAction.RecordingStarted:
                case LoopAction.OverdubStarted:
                    _notices?.Post(NoticeKind.LoopRecording);
                    break;
                case LoopAction.MaxLayers:
                    _notices?.Post(NoticeKind.LoopMaxLayers);
                    break;
                case LoopAction.Cleared:
                    _notices?.Post(NoticeKind.LoopCleared);
                    break;
                case LoopAction.Closed:
                case LoopAction.OverdubCommitted:
                    _progress?.RecordLoopLayers(_engine.Recorder.LayerCount);
                    break;
            }

            if (hand.HasValue) _haptics?.Play(_feedback.LooperToggle, hand.Value);
            return action;
        }

        // ---------------------------------------------------------------- events

        void OnStruck(StrikeEvent strike)
        {
            if (!strike.IsPlayer) return; // the demo song isn't recorded

            Handle(_engine.OnLiveStrike(strike.Midi, strike.Velocity01), null);
        }

        void OnSessionChanged(PauseReason previous, PauseReason next)
        {
            if (previous == PauseReason.None && next != PauseReason.None) _engine.Pause();
            else if (previous != PauseReason.None && next == PauseReason.None) _engine.Resume();
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.BpmLast) _engine.SetBpm(_settings.BpmLast);
        }

        // ---------------------------------------------------------------- sinks

        public int ScheduleNote(int midi, float velocity01, double dspTime)
        {
            InstrumentLayout layout = _instrument.Layout;
            int index = Mathf.Clamp(midi - layout.LowMidi, 0, layout.BarCount - 1);
            Vector3 position = _instrument.transform.TransformPoint(layout[index].CenterLocal);
            return _voices.PlayScheduled(midi, velocity01, position, dspTime);
        }

        public void CancelNote(int handle, double dspTime) => _voices.CancelScheduled(handle, dspTime);

        public void NoteDue(int midi, float velocity01)
        {
            InstrumentLayout layout = _instrument.Layout;
            int index = layout.IndexOfMidi(midi);
            if (index < 0) return; // out of range: heard, not shown (GM-26)

            Vector3 position = _instrument.transform.TransformPoint(layout[index].CenterLocal);
            _bus.PublishStrike(new StrikeEvent(midi, index, velocity01, Hand.Right, position, Time.unscaledTime, true));
        }

        public void ScheduleClick(double dspTime, bool accent)
        {
            if (_clickSources.Length == 0) return;

            AudioSource source = _clickSources[_nextClick];
            _nextClick = (_nextClick + 1) % _clickSources.Length;
            source.clip = accent ? _clickAccent : _click;
            source.volume = _settings != null
                ? AudioGain.StepGain(_settings.MasterStep) * AudioGain.StepGain(_settings.ClicksStep)
                : AudioGain.StepGain(_audio.DefaultMasterStep) * AudioGain.StepGain(_audio.DefaultClicksStep);
            source.PlayScheduled(dspTime);
        }

        public void CancelClicks()
        {
            for (int i = 0; i < _clickSources.Length; i++) _clickSources[i].Stop();
        }
    }
}
