using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.XR;
using UnityEngine;

namespace UayBalam.NeonMarimba.Audio
{
    /// <summary>
    /// Instrument voices (GM-09, GM-09c, AUD-01, TECH-09): a fixed pool of AudioSources created in Awake under
    /// Bootstrap/Audio/Voices. Plays live strikes in the frame they are detected and loop notes at their DSP time
    /// (<see cref="PlayScheduled"/>, GM-26: the looper schedules them ahead, so loop strikes on the bus aren't replayed
    /// here), damps dead strokes, and on pause cancels what's scheduled and fades everything out. Every note starts on a
    /// voice of its own and rings out: a voice the allocator takes back for a new note fades over StealFadeSeconds (from
    /// the moment the new note starts) instead of being cut. Volume ramps are per-frame writes; nothing allocates after
    /// Awake.
    /// </summary>
    public sealed class VoicePool : MonoBehaviour
    {
        // A scheduled voice counts as started this long after its DSP time, so the clip-ended check never sees it before
        // the audio thread has started it.
        const double StartMarginSeconds = 0.05;

        [SerializeField] AudioConfig _audio;
        [SerializeField] StrikeConfig _strike;
        [SerializeField] MarimbaSampleBank _bank;
        [SerializeField] Transform _voicesRoot;

        VoiceAllocator _allocator;
        AudioSource[] _sources;
        Transform[] _sourceTransforms;
        float[] _fadeFrom;
        float[] _fadeElapsed;
        float[] _fadeDuration;
        double[] _fadeStartDsp;
        double[] _scheduledDsp;
        StrikeBus _bus;
        SessionState _session;
        SettingsModel _settings;

        /// <summary>A live note started (after <see cref="Play"/>'s source.Play()): LatencyProbe's measure (Phase 12).</summary>
        public event System.Action Played;

        /// <summary>Mallet hardness (Options; follows the saved setting).</summary>
        public MalletHardness Hardness { get; set; }

        /// <summary>Volume steps 0–10 (Options, AUD-04; follow the saved settings).</summary>
        public int MasterStep { get; set; }

        public int InstrumentStep { get; set; }

        void Awake()
        {
            Hardness = _strike.HardnessDefault;
            MasterStep = _audio.DefaultMasterStep;
            InstrumentStep = _audio.DefaultInstrumentStep;
            if (GameServices.Registry.TryGet(out _settings))
            {
                ApplySettings();
                _settings.Changed += OnSettingChanged;
            }

            int count = _audio.VoiceCount;
            _allocator = new VoiceAllocator(count, _audio.MaxVoicesPerNote, _audio.Polyphony);
            _sources = new AudioSource[count];
            _sourceTransforms = new Transform[count];
            _fadeFrom = new float[count];
            _fadeElapsed = new float[count];
            _fadeDuration = new float[count];
            _fadeStartDsp = new double[count];
            _scheduledDsp = new double[count];

            for (int i = 0; i < count; i++)
            {
                var voice = new GameObject($"Voice{i:00}");
                voice.transform.SetParent(_voicesRoot, false);
                AudioSource source = voice.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = _audio.InstrumentSpatialBlend;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = _audio.InstrumentMinDistance;
                source.maxDistance = _audio.InstrumentMaxDistance;
                source.spread = _audio.InstrumentSpread;
                source.dopplerLevel = 0f;
                source.reverbZoneMix = 1f;
                _sources[i] = source;
                _sourceTransforms[i] = voice.transform;
            }
        }

        void Start()
        {
            _bus = GameServices.Registry.Get<StrikeBus>();
            _session = GameServices.Registry.Get<SessionState>();
            _bus.Struck += OnStruck;
            _bus.Damped += OnDamped;
            _session.Changed += OnSessionChanged;
        }

        void OnDestroy()
        {
            if (_bus != null)
            {
                _bus.Struck -= OnStruck;
                _bus.Damped -= OnDamped;
            }

            if (_session != null) _session.Changed -= OnSessionChanged;
            if (_settings != null) _settings.Changed -= OnSettingChanged;
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.MalletHardness || field == SettingField.MasterStep || field == SettingField.InstrumentStep) ApplySettings();
        }

        void ApplySettings()
        {
            Hardness = _settings.MalletHardness;
            MasterStep = _settings.MasterStep;
            InstrumentStep = _settings.InstrumentStep;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            double dsp = AudioSettings.dspTime;
            for (int i = 0; i < _sources.Length; i++)
            {
                VoiceState state = _allocator[i].State;
                if (state == VoiceState.Free) continue;

                if (state == VoiceState.Scheduled)
                {
                    if (dsp >= _scheduledDsp[i] + StartMarginSeconds) _allocator.MarkStarted(i);
                    continue;
                }

                if (state == VoiceState.Playing)
                {
                    if (!_sources[i].isPlaying) _allocator.Release(i); // the clip ended
                    continue;
                }

                // Fading: a voice taken back for a scheduled note holds until that note starts; one whose clip ended is free.
                if (dsp < _fadeStartDsp[i]) continue;
                if (!_sources[i].isPlaying)
                {
                    StopVoice(i);
                    continue;
                }

                _fadeElapsed[i] += dt;
                float t = _fadeDuration[i] > 0f ? _fadeElapsed[i] / _fadeDuration[i] : 1f;
                if (t >= 1f)
                {
                    StopVoice(i);
                    continue;
                }

                _sources[i].volume = _fadeFrom[i] * (1f - t);
            }
        }

        /// <summary>Plays a note at <paramref name="worldPos"/> now.</summary>
        public void Play(int midi, float velocity01, Vector3 worldPos)
        {
            SampleLayer layer = VoiceAllocator.SelectLayer(velocity01, Hardness, _strike);
            AudioClip clip = _bank.Get(midi, layer);
            if (clip == null) return;

            float volume = AudioGain.InstrumentVolume(velocity01, MasterStep, InstrumentStep, _audio);
            int voice = _allocator.Allocate(midi, volume, Time.unscaledTime);
            _fadeDuration[voice] = 0f;
            StartPendingFades(_audio.StealFadeSeconds, 0d); // the voice it took back, if any

            AudioSource source = _sources[voice];
            source.Stop();
            source.clip = clip;
            source.volume = volume;
            _sourceTransforms[voice].position = worldPos;
            source.Play();
            Played?.Invoke();
        }

        /// <summary>
        /// Plays a note at <paramref name="dspTime"/> on the DSP clock (a loop note, GM-26): the voice is reserved from now
        /// (it counts toward its note's limit, GM-09) and starts sample-accurately. Returns the voice, or −1 without a clip.
        /// </summary>
        public int PlayScheduled(int midi, float velocity01, Vector3 worldPos, double dspTime)
        {
            SampleLayer layer = VoiceAllocator.SelectLayer(velocity01, Hardness, _strike);
            AudioClip clip = _bank.Get(midi, layer);
            if (clip == null) return -1;

            float volume = AudioGain.InstrumentVolume(velocity01, MasterStep, InstrumentStep, _audio);
            float start = Time.unscaledTime + (float)(dspTime - AudioSettings.dspTime);
            int voice = _allocator.AllocateScheduled(midi, volume, start);
            _fadeDuration[voice] = 0f;
            _scheduledDsp[voice] = dspTime;
            StartPendingFades(_audio.StealFadeSeconds, dspTime); // the voice it took back fades as it starts

            AudioSource source = _sources[voice];
            source.Stop();
            source.clip = clip;
            source.volume = volume;
            _sourceTransforms[voice].position = worldPos;
            source.PlayScheduled(dspTime);
            return voice;
        }

        /// <summary>Cancels a note scheduled for <paramref name="dspTime"/> on <paramref name="voice"/> if it hasn't started.</summary>
        public void CancelScheduled(int voice, double dspTime)
        {
            if (voice < 0 || voice >= _sources.Length) return;
            if (_allocator[voice].State != VoiceState.Scheduled || _scheduledDsp[voice] != dspTime) return;
            StopVoice(voice);
        }

        /// <summary>Cancels every note scheduled and not yet started.</summary>
        public void CancelAllScheduled()
        {
            for (int i = 0; i < _sources.Length; i++)
            {
                if (_allocator[i].State == VoiceState.Scheduled) StopVoice(i);
            }
        }

        /// <summary>Ramps this note's voices to silence over DampFadeSeconds, then stops them (GM-08).</summary>
        public void Damp(int midi)
        {
            if (_allocator.BeginFade(midi) > 0) StartPendingFades(_strike.DampFadeSeconds, 0d);
        }

        /// <summary>Ramps every voice to silence over <paramref name="fadeSeconds"/>, then stops it.</summary>
        public void StopAll(float fadeSeconds)
        {
            _allocator.BeginFadeAll();
            StartPendingFades(fadeSeconds, 0d);
        }

        /// <summary>
        /// Starts a ramp of <paramref name="seconds"/> on every voice the allocator marked as fading that has no ramp yet,
        /// from <paramref name="startDsp"/> on the DSP clock (0: now).
        /// </summary>
        void StartPendingFades(float seconds, double startDsp)
        {
            for (int i = 0; i < _sources.Length; i++)
            {
                if (_allocator[i].State != VoiceState.Fading || _fadeDuration[i] > 0f) continue;

                if (seconds <= 0f)
                {
                    StopVoice(i);
                    continue;
                }

                _fadeFrom[i] = _sources[i].volume;
                _fadeElapsed[i] = 0f;
                _fadeDuration[i] = seconds;
                _fadeStartDsp[i] = startDsp;
            }
        }

        void StopVoice(int voice)
        {
            _sources[voice].Stop();
            _fadeDuration[voice] = 0f;
            _allocator.Release(voice);
        }

        void OnStruck(StrikeEvent strike)
        {
            if (strike.IsPlayer) Play(strike.Midi, strike.Velocity01, strike.WorldPos); // loop and demo notes are scheduled
        }

        void OnDamped(DampEvent damp) => Damp(damp.Midi);

        void OnSessionChanged(PauseReason previous, PauseReason next)
        {
            if (previous != PauseReason.None || next == PauseReason.None) return;
            CancelAllScheduled(); // GM-26: the looper reschedules from where it paused
            StopAll(_audio.StopAllFadeSeconds); // XR-09
        }
    }
}
