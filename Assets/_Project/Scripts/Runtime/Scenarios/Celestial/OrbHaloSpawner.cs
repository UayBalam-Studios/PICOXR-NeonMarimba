using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Celestial
{
    /// <summary>
    /// Celestial orb halos (GM-24): a hard hit (velocity ≥ 0.6) throws a halo ring in the note color around that pitch
    /// class's orb, expanding from 1× to 3× the orb's radius over 1.2 s while it fades; at SurgeStarted every orb throws
    /// one in its lane color. Halos are particles from a pool of 12 (size and fade come from the particle system's
    /// lifetime curves; NM_Glow draws the ring); Emit with EmitParams, so nothing allocates.
    /// </summary>
    public sealed class OrbHaloSpawner : MonoBehaviour
    {
        [SerializeField] ReactiveConfig _config;
        [SerializeField] ParticleSystem _particles;
        [SerializeField] int _layoutSeed;

        Vector3[] _centers;
        float[] _radii;
        StrikeBus _bus;
        ReactiveGlobals _globals;

        public void Configure(int layoutSeed) => _layoutSeed = layoutSeed;

        void Awake()
        {
            var layout = new CelestialLayout(_layoutSeed);
            _centers = new Vector3[12];
            _radii = new float[12];
            for (int pc = 0; pc < 12; pc++)
            {
                _centers[pc] = layout.Orbs[pc].Position;
                _radii[pc] = layout.Orbs[pc].Radius;
            }
        }

        void Start()
        {
            if (GameServices.Registry.TryGet(out _bus)) _bus.Struck += OnStruck;
            if (GameServices.Registry.TryGet(out _globals)) _globals.Surge.SurgeStarted += OnSurgeStarted;
        }

        void OnDestroy()
        {
            if (_bus != null) _bus.Struck -= OnStruck;
            if (_globals != null) _globals.Surge.SurgeStarted -= OnSurgeStarted;
        }

        void OnStruck(StrikeEvent strike)
        {
            if (strike.Velocity01 < CelestialLayout.HaloMinVelocity) return;

            Emit(NoteMath.PitchClass(strike.Midi), PitchColorMap.NoteColor(strike.Midi, _config.HueOffset));
        }

        void OnSurgeStarted()
        {
            // Every orb fires once: make room in the pool.
            _particles.Clear();
            for (int pc = 0; pc < 12; pc++) Emit(pc, PitchColorMap.LaneColor(pc, _config.HueOffset));
        }

        void Emit(int pitchClass, Color color)
        {
            var emit = new ParticleSystem.EmitParams
            {
                position = _centers[pitchClass],
                startSize = 2f * _radii[pitchClass] * CelestialLayout.HaloStartScale / CelestialLayout.HaloRingUvRadius,
                startLifetime = CelestialLayout.HaloSeconds,
                startColor = color,
            };
            _particles.Emit(emit, 1);
        }
    }
}
