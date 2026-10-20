using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.SynthHorizon
{
    /// <summary>
    /// Synth Horizon's high-note one-shots (GM-20): each strike at or above HighOneShotMinMidi launches a shooting
    /// star 250 m away, in the direction of its bar (rig forward ± 60° across the instrument's width), 20–55° up,
    /// travelling down and sideways at 70 m/s for 0.9 s in the note color. At most 8 per second.
    /// </summary>
    public sealed class SynthHorizonShootingStars : MonoBehaviour
    {
        [SerializeField] ReactiveConfig _config;
        [SerializeField] TrailSpawner _spawner;

        StrikeBus _bus;
        InstrumentAnchor _anchor;

        void Start()
        {
            _spawner.MaxPerSecond = SynthHorizonLayout.ShootingStarMaxPerSecond;
            GameServices.Registry.TryGet(out _anchor);
            if (!GameServices.Registry.TryGet(out _bus)) return;

            _bus.Struck += OnStruck;
        }

        void OnDestroy()
        {
            if (_bus != null) _bus.Struck -= OnStruck;
        }

        void OnStruck(StrikeEvent strike)
        {
            if (strike.Midi < _config.HighOneShotMinMidi || _anchor == null) return;

            // The bar's x across the instrument: anchor-local x plus the slide offset.
            Transform anchor = _anchor.transform;
            float barX = anchor.InverseTransformPoint(strike.WorldPos).x + _anchor.SlideOffset;
            float lateral = _anchor.TotalWidth > 0f ? Mathf.Clamp01(barX / _anchor.TotalWidth + 0.5f) : 0.5f;

            float azimuth = anchor.eulerAngles.y + Mathf.Lerp(-SynthHorizonLayout.ShootingStarLateralDegrees,
                SynthHorizonLayout.ShootingStarLateralDegrees, lateral);
            float elevation = Random.Range(SynthHorizonLayout.ShootingStarMinElevation, SynthHorizonLayout.ShootingStarMaxElevation);
            Vector3 position = Quaternion.Euler(-elevation, azimuth, 0f) * Vector3.forward * SynthHorizonLayout.ShootingStarDistance;

            // Down and sideways, toward the instrument side the note came from.
            float side = lateral < 0.5f ? -1f : 1f;
            Vector3 sideways = Quaternion.Euler(0f, azimuth, 0f) * Vector3.right * side;
            Vector3 velocity = (sideways * 0.8f + Vector3.down * 0.6f).normalized * SynthHorizonLayout.ShootingStarSpeed;

            Color color = PitchColorMap.NoteColor(strike.Midi, _config.HueOffset);
            _spawner.TrySpawn(position, velocity, SynthHorizonLayout.ShootingStarLifetime, color);
        }
    }
}
