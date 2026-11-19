using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.UI;
using UayBalam.NeonMarimba.XR;
using UnityEngine;

namespace UayBalam.NeonMarimba.Demo
{
    /// <summary>
    /// The songs played hands-free (GM-31): a song plays the marimba so the world's reactions can be watched. It starts from
    /// Pause › Songs › Listen (<see cref="Play"/>) or by itself after DemoConfig.AttractIdleSeconds in Play without a strike,
    /// with no loop sounding, the metronome off and no lesson or warm-up on (the attract mode, which plays the songs in turn).
    /// A song turns the metronome and its drum loop off (GM-34), so they don't clash. It stops when the
    /// player strikes a bar, at a pause, or at its end. Its notes sound on the DSP clock (<see cref="VoicePool.PlayScheduled"/>,
    /// the nearest end bar's place when the range doesn't have one) and, when each is heard, go on the StrikeBus with FromDemo
    /// set: the bars light and the world answers as to live playing, the Surge included, without haptics, the mallets' flash,
    /// recording or the note count. It is also the sink the lessons' phrases play through. Registered for the menus.
    /// </summary>
    public sealed class DemoService : MonoBehaviour, ILoopSink
    {
        [SerializeField] DemoConfig _config;
        [SerializeField] VoicePool _voices;
        [SerializeField] InstrumentView _instrument;

        DemoPlayer _player;
        AttractTimer _attract;
        StrikeBus _bus;
        SessionState _session;
        GameFlow _flow;
        LooperService _looper;
        NoticeView _notices;
        LessonService _lessons;
        WarmupService _warmup;
        int _nextAttract;

        public bool IsPlaying => _player != null && _player.IsPlaying;

        /// <summary>The song playing (index in DemoConfig.Songs), or −1.</summary>
        public int Playing { get; private set; } = -1;

        public DemoConfig Config => _config;

        void Awake()
        {
            int capacity = 1;
            foreach (DemoSong song in _config.Songs)
            {
                if (song != null) capacity = Mathf.Max(capacity, song.Notes.Length);
            }

            _player = new DemoPlayer(capacity, _config.LookaheadSeconds);
            _attract = new AttractTimer(_config.AttractIdleSeconds);
        }

        void OnEnable()
        {
            GameServices.Registry.Unregister<DemoService>();
            GameServices.Registry.Register(this);
        }

        void OnDisable()
        {
            GameServices.Registry.Unregister<DemoService>();
            if (_bus != null) _bus.Struck -= OnStruck;
            if (_session != null) _session.Changed -= OnSessionChanged;
            _bus = null;
            _session = null;
        }

        void Start()
        {
            if (GameServices.Registry.TryGet(out _bus)) _bus.Struck += OnStruck;
            if (GameServices.Registry.TryGet(out _session)) _session.Changed += OnSessionChanged;
            GameServices.Registry.TryGet(out _flow);
            GameServices.Registry.TryGet(out _looper);
            GameServices.Registry.TryGet(out _notices);
            GameServices.Registry.TryGet(out _lessons);
            GameServices.Registry.TryGet(out _warmup);
        }

        /// <summary>Plays song <paramref name="index"/> from its start (after a short lead-in), stopping any song playing.</summary>
        public void Play(int index)
        {
            if (index < 0 || index >= _config.Songs.Length || _config.Songs[index] == null) return;

            Stop();
            _looper?.StopMetronome();
            _player.Play(_config.Songs[index], AudioSettings.dspTime + _config.LeadInSeconds);
            Playing = index;
            _nextAttract = (index + 1) % _config.Songs.Length;
            _attract.Reset();
            _notices?.Post(NoticeKind.NowPlaying, index);
        }

        public void Stop()
        {
            _player.Stop(AudioSettings.dspTime, this);
            Playing = -1;
            _attract.Reset();
        }

        void Update()
        {
            if (IsPlaying)
            {
                _player.Tick(AudioSettings.dspTime, this);
                if (!IsPlaying) Playing = -1;
                return;
            }

            bool inPlay = _flow == null || _flow.State == FlowState.Play;
            bool paused = _session != null && _session.IsPaused;
            LoopState loop = _looper != null ? _looper.Engine.State : LoopState.Empty;
            bool loopQuiet = (loop == LoopState.Empty || loop == LoopState.Stopped) && (_looper == null || !_looper.Engine.Metronome.IsOn);
            bool guided = (_lessons != null && _lessons.IsActive) || (_warmup != null && _warmup.IsActive);
            if (_attract.Tick(Time.unscaledDeltaTime, inPlay && !paused && loopQuiet && !guided && _config.Songs.Length > 0)) Play(_nextAttract);
        }

        void OnStruck(StrikeEvent strike)
        {
            if (!strike.IsPlayer) return;

            _attract.Reset();
            if (IsPlaying) Stop();
        }

        void OnSessionChanged(PauseReason previous, PauseReason next)
        {
            if (next != PauseReason.None && IsPlaying) Stop();
        }

        // ---------------------------------------------------------------- sink (the looper's)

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
            if (index < 0) return; // out of range: heard, not shown

            Vector3 position = _instrument.transform.TransformPoint(layout[index].CenterLocal);
            Hand hand = midi < 60 ? Hand.Left : Hand.Right;
            _bus?.PublishStrike(new StrikeEvent(midi, index, velocity01, hand, position, Time.unscaledTime, fromDemo: true));
        }
    }
}
