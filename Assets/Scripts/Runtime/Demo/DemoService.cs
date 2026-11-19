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
    /// The songs played hands-free (GM-31): a song plays the marimba so the world's reactions can be watched. It starts only
    /// from Pause › Songs › Listen (<see cref="Play"/>): nothing plays by itself (the attract mode is gone, so a song never
    /// cuts across a lesson, the tour or the player's own playing). A song turns the metronome and its drum loop off (GM-34),
    /// so they don't clash. It stops when the player strikes a bar, at a pause, or at its end. It fits the marimba it plays:
    /// moved by whole octaves to suit the range (<see cref="LessonCue.FitShift"/>), and any note still outside folded by
    /// octaves onto a bar (<see cref="LessonCue.Fold"/>), so every note sounds and lights on every size. Its notes sound on
    /// the DSP clock (<see cref="VoicePool.PlayScheduled"/>) and, when each is heard, go on the StrikeBus with FromDemo set:
    /// the bars light and the world answers as to live playing, the Surge included, without haptics, the mallets' flash,
    /// recording or the note count. It is also the sink the lessons' phrases play through. Registered for the menus.
    /// </summary>
    public sealed class DemoService : MonoBehaviour, ILoopSink
    {
        [SerializeField] DemoConfig _config;
        [SerializeField] VoicePool _voices;
        [SerializeField] InstrumentView _instrument;

        DemoPlayer _player;
        StrikeBus _bus;
        SessionState _session;
        LooperService _looper;
        NoticeView _notices;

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
            GameServices.Registry.TryGet(out _looper);
            GameServices.Registry.TryGet(out _notices);
        }

        /// <summary>Plays song <paramref name="index"/> from its start (after a short lead-in), stopping any song playing.</summary>
        public void Play(int index)
        {
            if (index < 0 || index >= _config.Songs.Length || _config.Songs[index] == null) return;

            Stop();
            _looper?.StopMetronome();
            DemoSong song = _config.Songs[index];
            song.NotesRange(out int low, out int high);
            InstrumentLayout layout = _instrument.Layout;
            int shift = LessonCue.FitShift(low, high, layout.LowMidi, layout.HighMidi);
            _player.Play(song.Notes, 0, song.Notes.Length, song.Bpm, 12 * shift, 0.0, AudioSettings.dspTime + _config.LeadInSeconds);
            Playing = index;
            _notices?.Post(NoticeKind.NowPlaying, index);
        }

        public void Stop()
        {
            _player.Stop(AudioSettings.dspTime, this);
            Playing = -1;
        }

        void Update()
        {
            if (!IsPlaying) return;

            _player.Tick(AudioSettings.dspTime, this);
            if (!IsPlaying) Playing = -1;
        }

        void OnStruck(StrikeEvent strike)
        {
            if (strike.IsPlayer && IsPlaying) Stop();
        }

        void OnSessionChanged(PauseReason previous, PauseReason next)
        {
            if (next != PauseReason.None && IsPlaying) Stop();
        }

        // ---------------------------------------------------------------- sink (the looper's)

        public int ScheduleNote(int midi, float velocity01, double dspTime)
        {
            InstrumentLayout layout = _instrument.Layout;
            midi = LessonCue.Fold(midi, layout.LowMidi, layout.HighMidi);
            int index = Mathf.Clamp(midi - layout.LowMidi, 0, layout.BarCount - 1);
            Vector3 position = _instrument.transform.TransformPoint(layout[index].CenterLocal);
            return _voices.PlayScheduled(midi, velocity01, position, dspTime);
        }

        public void CancelNote(int handle, double dspTime) => _voices.CancelScheduled(handle, dspTime);

        public void NoteDue(int midi, float velocity01)
        {
            InstrumentLayout layout = _instrument.Layout;
            midi = LessonCue.Fold(midi, layout.LowMidi, layout.HighMidi);
            int index = layout.IndexOfMidi(midi);
            if (index < 0) return;

            Vector3 position = _instrument.transform.TransformPoint(layout[index].CenterLocal);
            Hand hand = midi < 60 ? Hand.Left : Hand.Right;
            _bus?.PublishStrike(new StrikeEvent(midi, index, velocity01, hand, position, Time.unscaledTime, fromDemo: true));
        }
    }
}
