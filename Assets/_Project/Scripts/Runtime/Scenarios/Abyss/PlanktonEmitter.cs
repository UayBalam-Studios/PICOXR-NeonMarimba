using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Abyss
{
    /// <summary>
    /// Abyss high-note one-shots (GM-21): each strike at or above HighOneShotMinMidi emits a burst of plankton in the
    /// note color 2.5 m ahead of the instrument, shifted ±2 m toward the struck bar's side, 1.2–2.2 m up. Uses
    /// ParticleSystem.Emit with EmitParams, so nothing allocates.
    /// </summary>
    public sealed class PlanktonEmitter : MonoBehaviour
    {
        [SerializeField] ReactiveConfig _config;
        [SerializeField] ParticleSystem _particles;

        StrikeBus _bus;
        InstrumentAnchor _anchor;

        void Start()
        {
            GameServices.Registry.TryGet(out _anchor);
            if (GameServices.Registry.TryGet(out _bus)) _bus.Struck += OnStruck;
        }

        void OnDestroy()
        {
            if (_bus != null) _bus.Struck -= OnStruck;
        }

        void OnStruck(StrikeEvent strike)
        {
            if (strike.Midi < _config.HighOneShotMinMidi || _anchor == null) return;

            Transform anchor = _anchor.transform;
            Vector3 forward = Vector3.ProjectOnPlane(anchor.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float lateral = Mathf.Lerp(-AbyssLayout.PlanktonLateral, AbyssLayout.PlanktonLateral, _anchor.LateralFraction(strike.WorldPos));

            Vector3 position = new Vector3(anchor.position.x, 0f, anchor.position.z) + forward * AbyssLayout.PlanktonDistance + right * lateral;
            position.y = Random.Range(AbyssLayout.PlanktonMinHeight, AbyssLayout.PlanktonMaxHeight);

            var emit = new ParticleSystem.EmitParams
            {
                position = position,
                applyShapeToPosition = true,
                startColor = PitchColorMap.NoteColor(strike.Midi, _config.HueOffset),
            };
            _particles.Emit(emit, AbyssLayout.PlanktonPerStrike);
        }
    }
}
