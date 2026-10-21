using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Celestial
{
    /// <summary>
    /// Flare levels for a set of stars (GM-24), plain C#: a trigger ramps a star's level to 1 over the attack time,
    /// then it decays exponentially with time constant tau.
    /// </summary>
    public sealed class StarFlareState
    {
        const float Floor = 1e-3f;

        readonly float _attackSeconds;
        readonly float _decayTau;
        readonly float[] _levels;
        readonly bool[] _attacking;

        public StarFlareState(int count, float attackSeconds, float decayTau)
        {
            _attackSeconds = attackSeconds;
            _decayTau = decayTau;
            _levels = new float[count];
            _attacking = new bool[count];
        }

        public int Count => _levels.Length;

        /// <summary>True while any star is attacking or still above the floor.</summary>
        public bool Active { get; private set; }

        public float this[int index] => _levels[index];

        public void Trigger(int index)
        {
            _attacking[index] = true;
            Active = true;
        }

        public void Tick(float dt)
        {
            if (!Active || dt <= 0f) return;

            float decay = Mathf.Exp(-dt / _decayTau);
            bool any = false;
            for (int i = 0; i < _levels.Length; i++)
            {
                if (_attacking[i])
                {
                    _levels[i] += dt / _attackSeconds;
                    if (_levels[i] >= 1f - 1e-4f)
                    {
                        _levels[i] = 1f;
                        _attacking[i] = false;
                    }
                }
                else if (_levels[i] > 0f)
                {
                    _levels[i] *= decay;
                    if (_levels[i] < Floor) _levels[i] = 0f;
                }

                any |= _attacking[i] || _levels[i] > 0f;
            }

            Active = any;
        }
    }

    /// <summary>
    /// Celestial constellation stars (GM-24): 48 star quads on a 300 m sphere (persistent particles, one draw call).
    /// Each strike at or above HighOneShotMinMidi flares star midi mod 48 in the note color (scale 1 → 2.5, attack
    /// 0.03 s, decay tau 0.5 s). Particle sizes and colors are rewritten only while a flare is live, through a cached
    /// buffer, so nothing allocates. Freezes with reactive time on pause.
    /// </summary>
    public sealed class StarFlareSet : MonoBehaviour
    {
        const float StarLifetime = 1e6f; // effectively the scene's lifetime

        [SerializeField] ReactiveConfig _config;
        [SerializeField] ParticleSystem _particles;
        [SerializeField] int _layoutSeed;
        [SerializeField] Color _restColor = new Color(0.55f, 0.6f, 0.75f, 1f);

        StarFlareState _state;
        Vector3[] _positions;
        Color[] _colors;
        ParticleSystem.Particle[] _buffer;
        StrikeBus _bus;
        ReactiveGlobals _globals;
        float _lastTime;
        bool _dirty;

        public void Configure(int layoutSeed) => _layoutSeed = layoutSeed;

        public static int IndexFor(int midi) => ((midi % CelestialLayout.StarCount) + CelestialLayout.StarCount) % CelestialLayout.StarCount;

        void Awake()
        {
            _positions = new CelestialLayout(_layoutSeed).Stars;
            _state = new StarFlareState(_positions.Length, CelestialLayout.StarAttackSeconds, CelestialLayout.StarDecayTau);
            _colors = new Color[_positions.Length];
            _buffer = new ParticleSystem.Particle[_positions.Length];
        }

        void Start()
        {
            // The stars live as long as the scene: emit them once, in index order.
            for (int i = 0; i < _positions.Length; i++)
            {
                var emit = new ParticleSystem.EmitParams
                {
                    position = _positions[i],
                    startSize = CelestialLayout.StarSize,
                    startLifetime = StarLifetime,
                    startColor = _restColor,
                };
                _particles.Emit(emit, 1);
                _colors[i] = _restColor;
            }

            GameServices.Registry.TryGet(out _globals);
            if (GameServices.Registry.TryGet(out _bus)) _bus.Struck += OnStruck;
        }

        void OnDestroy()
        {
            if (_bus != null) _bus.Struck -= OnStruck;
        }

        void OnStruck(StrikeEvent strike)
        {
            if (strike.Midi < _config.HighOneShotMinMidi) return;

            int index = IndexFor(strike.Midi);
            _colors[index] = PitchColorMap.NoteColor(strike.Midi, _config.HueOffset);
            _state.Trigger(index);
            _dirty = true;
        }

        void Update()
        {
            if (_globals == null) return;

            float time = _globals.ReactiveTime;
            float dt = time - _lastTime;
            _lastTime = time;
            if (!_dirty) return;

            _state.Tick(dt);
            int count = _particles.GetParticles(_buffer);
            for (int i = 0; i < count; i++)
            {
                float level = _state[i];
                _buffer[i].startSize = CelestialLayout.StarSize * (1f + (CelestialLayout.StarFlareScale - 1f) * level);
                _buffer[i].startColor = Color.Lerp(_restColor, _colors[i], level);
            }

            _particles.SetParticles(_buffer, count);
            _dirty = _state.Active;
        }
    }
}
