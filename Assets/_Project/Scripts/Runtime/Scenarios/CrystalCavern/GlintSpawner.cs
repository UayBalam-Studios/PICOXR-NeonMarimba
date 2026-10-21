using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.CrystalCavern
{
    /// <summary>
    /// Crystal Cavern high-note one-shots (GM-22): each strike at or above HighOneShotMinMidi pops two star glints in the
    /// note color on random crystal tips of that pitch class's cluster. Tips are cached at Awake from the layout; the
    /// glints are particles from a 32-particle pool (Emit with EmitParams, no allocations) whose size pops 0 → 1 → 0.
    /// </summary>
    public sealed class GlintSpawner : MonoBehaviour
    {
        [SerializeField] ReactiveConfig _config;
        [SerializeField] ParticleSystem _particles;
        [SerializeField] int _layoutSeed;

        Vector3[] _tips;
        StrikeBus _bus;

        public void Configure(int layoutSeed) => _layoutSeed = layoutSeed;

        void Awake()
        {
            var layout = new CrystalCavernLayout(_layoutSeed);
            _tips = new Vector3[12 * CrystalCavernLayout.PrismsPerCluster];
            for (int pc = 0; pc < 12; pc++)
            {
                for (int p = 0; p < CrystalCavernLayout.PrismsPerCluster; p++)
                {
                    _tips[pc * CrystalCavernLayout.PrismsPerCluster + p] = layout.Clusters[pc].TipWorld(p);
                }
            }
        }

        void Start()
        {
            if (GameServices.Registry.TryGet(out _bus)) _bus.Struck += OnStruck;
        }

        void OnDestroy()
        {
            if (_bus != null) _bus.Struck -= OnStruck;
        }

        void OnStruck(StrikeEvent strike)
        {
            if (strike.Midi < _config.HighOneShotMinMidi) return;

            int pc = NoteMath.PitchClass(strike.Midi);
            Color color = PitchColorMap.NoteColor(strike.Midi, _config.HueOffset);
            for (int i = 0; i < CrystalCavernLayout.GlintsPerStrike; i++)
            {
                int prism = Random.Range(0, CrystalCavernLayout.PrismsPerCluster);
                var emit = new ParticleSystem.EmitParams
                {
                    position = _tips[pc * CrystalCavernLayout.PrismsPerCluster + prism],
                    startColor = color,
                };
                _particles.Emit(emit, 1);
            }
        }
    }
}
