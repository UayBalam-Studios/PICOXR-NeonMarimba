using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// Selva Neón high-note one-shots (GM-23): each strike at or above HighOneShotMinMidi opens flower
    /// (midi − 72) mod 24 (petal scale 0.5 → 1.0 over 0.15 s), holds it 1.5 s and closes it over 1.5 s. Each flower is
    /// lane-stamped with its pitch class, so it glows in the note's color. Freezes with reactive time on pause.
    /// </summary>
    public sealed class FlowerBloom : MonoBehaviour
    {
        [SerializeField] ReactiveConfig _config;
        [Tooltip("The 24 flowers, by flower index.")]
        [SerializeField] Transform[] _flowers = System.Array.Empty<Transform>();

        BloomTimeline[] _timelines;
        Vector3[] _baseScales;
        StrikeBus _bus;
        ReactiveGlobals _globals;
        float _lastTime;
        bool _active;

        /// <summary>The flower a high note opens: (midi − lowest) mod 24, so C5 → 0, B6 → 23 and C7 → 0 again.</summary>
        public static int IndexFor(int midi, int lowestMidi) =>
            ((midi - lowestMidi) % SelvaLayout.FlowerCount + SelvaLayout.FlowerCount) % SelvaLayout.FlowerCount;

        void Awake()
        {
            _timelines = new BloomTimeline[_flowers.Length];
            _baseScales = new Vector3[_flowers.Length];
            for (int i = 0; i < _flowers.Length; i++)
            {
                _timelines[i] = new BloomTimeline(SelvaLayout.FlowerOpenSeconds, SelvaLayout.FlowerHoldSeconds, SelvaLayout.FlowerCloseSeconds);
                _baseScales[i] = _flowers[i].localScale;
                _flowers[i].localScale = _baseScales[i] * SelvaLayout.FlowerClosedScale;
            }
        }

        void Start()
        {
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

            int index = IndexFor(strike.Midi, _config.HighOneShotMinMidi);
            if (index >= _timelines.Length) return;

            _timelines[index].Trigger();
            _active = true;
        }

        void Update()
        {
            if (_globals == null) return;

            float time = _globals.ReactiveTime;
            float dt = time - _lastTime;
            _lastTime = time;
            if (!_active || dt <= 0f) return;

            bool anyOpen = false;
            for (int i = 0; i < _timelines.Length; i++)
            {
                BloomTimeline timeline = _timelines[i];
                if (timeline.IsIdle) continue;

                float open = timeline.Update(dt);
                _flowers[i].localScale = _baseScales[i] * Mathf.Lerp(SelvaLayout.FlowerClosedScale, 1f, open);
                anyOpen |= !timeline.IsIdle;
            }

            _active = anyOpen;
        }
    }
}
