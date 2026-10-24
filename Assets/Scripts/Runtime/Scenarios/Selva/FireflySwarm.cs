using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// Draws the fireflies (<see cref="FireflyField"/>) as the particles of one ParticleSystem that never simulates on
    /// its own: each frame the swarm writes their positions, colours and sizes into a cached Particle[] and hands it
    /// back (SetParticles), so it allocates nothing. Homes, sets and the three sets' colours are wired by the setup.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class FireflySwarm : MonoBehaviour
    {
        [SerializeField] Vector3[] _homes = System.Array.Empty<Vector3>();
        [SerializeField] int[] _sets = System.Array.Empty<int>();
        [SerializeField] float[] _phases = System.Array.Empty<float>();
        [Tooltip("Linear colours of sets A, B and C (the AR_Firefly rows).")]
        [SerializeField] Color[] _colors = { Color.white, Color.white, Color.white };
        [SerializeField] float _idleLevel = 2f;
        [SerializeField] float _peak = 12f;
        [SerializeField] float _brightnessScale = 0.12f;
        [SerializeField] float _size = 0.06f;
        [SerializeField] float _drift = 0.25f;
        [SerializeField] float _idleDrift = 0.6f;
        [SerializeField] float _driftHz = 0.05f;

        FireflyField _field;
        ParticleSystem _system;
        ParticleSystem.Particle[] _particles;
        ReactiveGlobals _globals;
        float[] _silent;

        void Awake()
        {
            _field = new FireflyField(_homes, _sets, _phases, _drift, _idleDrift, _driftHz);
            _system = GetComponent<ParticleSystem>();
            _particles = new ParticleSystem.Particle[_homes.Length];
            _silent = new float[ChannelState.ChannelCount];
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _globals);
            for (int i = 0; i < _particles.Length; i++)
            {
                _particles[i].startLifetime = float.MaxValue;
                _particles[i].remainingLifetime = float.MaxValue;
                _particles[i].startSize = _size;
            }
        }

        void LateUpdate()
        {
            float time = _globals != null ? _globals.ReactiveTime : Time.time;
            float idle = _globals != null ? _globals.Idle.Idle : 0f;
            float[] channels = _globals != null ? _globals.Channels.Channels : _silent;
            for (int i = 0; i < _particles.Length; i++)
            {
                _particles[i].position = _field.Position(i, time, idle);
                float glow = _field.Brightness(i, channels, _idleLevel, _peak, time) * _brightnessScale;
                Color color = _colors[_field.Set(i)] * glow;
                color.a = 1f;
                _particles[i].startColor = color;
            }

            _system.SetParticles(_particles, _particles.Length);
        }
    }
}
