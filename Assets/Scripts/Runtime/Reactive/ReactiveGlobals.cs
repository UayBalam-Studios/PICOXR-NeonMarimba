using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.XR;
using UnityEngine;
using UnityEngine.Serialization;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// The reactive engine's adapter (GM-13 – GM-18). Owns the plain C# state (ReactiveState, ChannelState,
    /// FlashLimiter, RippleBuffer, DensityMeter, SurgeMeter, IdleTracker, PaletteBlender), feeds it from StrikeBus (and the
    /// drum loops' hits, gently, from the LooperService: GM-34), ticks it with
    /// unscaled dt (frozen while paused) and writes every GM-18 global in LateUpdate. Array globals are set at full
    /// length in Awake, before anything draws. Registered in the service registry for reactors and debug tools.
    /// Allocates nothing per frame.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class ReactiveGlobals : MonoBehaviour
    {
        [SerializeField] ReactiveConfig _config;
        [SerializeField] LooperConfig _looper;
        [Tooltip("The fog and key light of a world whose definition has no World config (Selva Lacandona's SelvaConfig).")]
        [FormerlySerializedAs("_selva")] [SerializeField] ScriptableObject _defaultWorld;

        [Tooltip("Applied at boot; a loaded scenario's ScenarioRoot applies its own definition on enable.")]
        [SerializeField] ScenarioDefinition _startScenario;

        readonly Vector4[] _laneColors = new Vector4[ReactiveState.LaneCount];
        readonly Vector4[] _channelColors = new Vector4[ChannelState.SafeCount];
        Vector4 _keyLight;
        WorldLook _look;
        float _scaleMask = ScaleMath.AllPitchClasses;
        StrikeBus _bus;
        LooperService _looperService;
        SessionState _session;
        SettingsModel _settings;
        ReactivityLevelSettings _level;

        public ReactiveState State { get; private set; }
        public ChannelState Channels { get; private set; }
        public FlashLimiter Flash { get; private set; }
        public RippleBuffer Ripples { get; private set; }
        public DensityMeter Density { get; private set; }
        public SurgeMeter Surge { get; private set; }
        public IdleTracker Idle { get; private set; }
        public PaletteBlender Palette { get; private set; }
        public NoteTint Tint { get; private set; }

        /// <summary>Seconds of unpaused play: drives ripples and reactors; freezes on pause.</summary>
        public float ReactiveTime { get; private set; }

        /// <summary>Seconds since boot; never freezes.</summary>
        public float AmbientTime { get; private set; }

        public ReactivityLevel Level => _level.Level;

        /// <summary>How fast the ripples spread (m/s): things that answer a strike as its ripple reaches them use it.</summary>
        public float RippleSpeed => _config.RippleSpeed;

        void Awake()
        {
            State = new ReactiveState(_config, _looper.LoopReactiveScale);
            Channels = new ChannelState(_config, _looper.LoopReactiveScale, GameServices.Registry.Get<InstrumentConfig>().A4Hz);
            Flash = new FlashLimiter(_config);
            Ripples = new RippleBuffer(_looper.LoopReactiveScale);
            Density = new DensityMeter(_config);
            Surge = new SurgeMeter(_config);
            Idle = new IdleTracker(_config);
            Palette = new PaletteBlender();
            Tint = new NoteTint(_config);
            ReactivityLevel level = _config.ReactivityDefault;
            if (GameServices.Registry.TryGet(out _settings))
            {
                level = _settings.Reactivity;
                _settings.Changed += OnSettingChanged;
            }

            SetLevel(level);
            UpdateScaleMask();
            UseLook(null);
            ApplyScenario(_startScenario);

            ReactiveGlobalsWriter.FillPitchLaneColors(_laneColors);
            ReactiveGlobalsWriter.FillChannelColors(_config, _channelColors);
            Palette.Update(State.Mood, State.KeyColor);
            PushGlobals();

            GameServices.Registry.Unregister<ReactiveGlobals>();
            GameServices.Registry.Register(this);
        }

        void Start()
        {
            _bus = GameServices.Registry.Get<StrikeBus>();
            _session = GameServices.Registry.Get<SessionState>();
            _bus.Struck += OnStruck;
            if (GameServices.Registry.TryGet(out _looperService)) _looperService.DrumHeard += OnDrum;
        }

        void OnDestroy()
        {
            if (_bus != null) _bus.Struck -= OnStruck;
            if (_looperService != null) _looperService.DrumHeard -= OnDrum;
            if (_settings != null) _settings.Changed -= OnSettingChanged;
            if (GameServices.Registry.TryGet(out ReactiveGlobals current) && current == this)
            {
                GameServices.Registry.Unregister<ReactiveGlobals>();
            }
        }

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.Reactivity) SetLevel(_settings.Reactivity);
            if (field == SettingField.ScaleHighlight || field == SettingField.ScaleRoot || field == SettingField.ScaleType) UpdateScaleMask();
        }

        /// <summary>Reactivity level (XR-07; follows the saved setting).</summary>
        public void SetLevel(ReactivityLevel level)
        {
            _level = _config.GetLevel(level);
            State?.SetLevel(level);
            Channels?.SetLevel(level);
            Flash?.SetLevel(level);
        }

        /// <summary>GM-28: the in-scale pitch classes, so pitch-class elements dim with the bars.</summary>
        void UpdateScaleMask()
        {
            _scaleMask = _settings == null ? ScaleMath.AllPitchClasses
                : ScaleMath.PitchClassMask(_settings.ScaleHighlight, _settings.ScaleRoot, _settings.ScaleType);
        }

        /// <summary>Uses a scenario's palette, fog and key light and clears its ripples (GM-25 calls this on every switch).</summary>
        public void ApplyScenario(ScenarioDefinition definition)
        {
            if (definition == null) return;

            Palette.SetPalette(definition.Palette);
            UseLook(definition);
            Ripples.Clear();
        }

        /// <summary>The definition's world look, or the default world's when it has none (GM-18).</summary>
        void UseLook(ScenarioDefinition definition)
        {
            if (definition == null || !definition.TryGetLook(out _look)) WorldLook.TryRead(_defaultWorld, out _look);
            _keyLight = ReactiveGlobalsWriter.KeyLight(_look);
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            AmbientTime += dt;

            bool paused = _session != null && _session.IsPaused;
            State.Paused = paused;
            if (!paused)
            {
                ReactiveTime += dt;
                Idle.Tick(dt);
                State.Tick(dt, Idle.Idle);
                Channels.Tick(dt);
                Density.Tick(ReactiveTime, dt);
                Surge.Tick(dt);
                Flash.Tick(dt, State.Raw);
                Channels.SetMeters(Surge.Envelope, Idle.Idle, State.Mood, Density.Intensity);
                Flash.TickChannels(dt, Channels.Channels);
                Tint.Tick(dt, Channels.Energy[ChannelState.EnergyOverall]);
                Palette.Update(State.Mood, State.KeyColor);
            }

            PushGlobals();
        }

        void OnStruck(StrikeEvent strike)
        {
            State.Strike(strike.Midi, strike.Velocity01, strike.FromLoop);
            Channels.Strike(strike.Midi, strike.Velocity01, strike.FromLoop);
            Color noteColor = PitchColorMap.NoteColor(strike.Midi).linear;
            Ripples.Push(strike.WorldPos, noteColor, strike.Velocity01, ReactiveTime, strike.FromLoop, strike.Midi,
                Channels.FundamentalBand(strike.Midi));
            Tint.Strike(noteColor, strike.FromLoop ? strike.Velocity01 * _looper.LoopReactiveScale : strike.Velocity01);
            Density.AddStrike(ReactiveTime);
            Surge.AddStrike(strike.Velocity01, strike.FromLoop);
            Idle.OnStrike();
        }

        /// <summary>GM-34: a drum hit raises the bands and the onset a little; no ripple, Surge, density or idle reset.</summary>
        void OnDrum(DrumVoice voice, float velocity01)
        {
            DrumConfig config = _looperService.Drums;
            DrumSound sound = config != null ? config.Sound(voice) : null;
            if (sound == null || (_session != null && _session.IsPaused)) return;

            Channels.Hit(sound.Bands, velocity01 * config.WorldScale, velocity01 * config.WorldOnset);
        }

        void PushGlobals()
        {
            Color key = State.KeyColor.linear;
            for (int lane = 12; lane < ReactiveState.LaneCount; lane++) _laneColors[lane] = key;

            Shader.SetGlobalFloatArray(ShaderIds.LaneEnergy, State.Visible);
            Shader.SetGlobalVectorArray(ShaderIds.LaneColor, _laneColors);
            Shader.SetGlobalVector(ShaderIds.RegisterSafe, Flash.RegisterSafe);
            Shader.SetGlobalFloat(ShaderIds.SafeMaxBoost, _level.SafeMaxBoost);
            Shader.SetGlobalColor(ShaderIds.KeyColor, key);
            Shader.SetGlobalVector(ShaderIds.State, new Vector4(State.Mood, Density.Intensity, Surge.Envelope, Idle.Idle));
            ReactiveGlobalsWriter.WritePalette(Palette.SkyTop, Palette.SkyHorizon, Palette.Ground, Palette.Line);
            Shader.SetGlobalVectorArray(ShaderIds.Ripples, Ripples.Origins);
            Shader.SetGlobalVectorArray(ShaderIds.RippleColors, Ripples.Colors);
            Shader.SetGlobalVectorArray(ShaderIds.RippleNotes, Ripples.Notes);
            Shader.SetGlobalVector(ShaderIds.RippleShape,
                new Vector4(_config.RippleSpeed, _config.RippleWidth, _level.RippleLifetime, _level.RippleMaxAlpha));
            Shader.SetGlobalVector(ShaderIds.Time, new Vector4(ReactiveTime, AmbientTime, 0f, 0f));
            Shader.SetGlobalFloatArray(ShaderIds.Channels, Channels.Channels);
            Shader.SetGlobalFloatArray(ShaderIds.ChannelsSafe, Flash.ChannelsSafe);
            Shader.SetGlobalFloatArray(ShaderIds.Energy, Channels.Energy);
            Shader.SetGlobalVector(ShaderIds.PulseShape, ReactiveGlobalsWriter.PulseShape(_config));
            Shader.SetGlobalVector(ShaderIds.NoteTint, Tint.Value);
            Shader.SetGlobalVectorArray(ShaderIds.ChannelColor, _channelColors);
            Shader.SetGlobalVector(ShaderIds.Fog, ReactiveGlobalsWriter.Fog(_look, Palette.SkyHorizon, Idle.Idle));
            Shader.SetGlobalVector(ShaderIds.KeyLight, _keyLight);
            Shader.SetGlobalFloat(ShaderIds.ScaleMask, _scaleMask);
        }
    }
}
