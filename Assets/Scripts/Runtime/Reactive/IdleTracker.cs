using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// Idle (GM-17): rises linearly to 1 over IdleRise once IdleDelay seconds pass with no strike (live or loop), and
    /// falls to 0 over IdleFall on a strike.
    /// </summary>
    public sealed class IdleTracker
    {
        readonly ReactiveConfig _config;
        float _sinceStrike;

        public IdleTracker(ReactiveConfig config)
        {
            _config = config;
        }

        public float Idle { get; private set; }

        public void OnStrike() => _sinceStrike = 0f;

        public void Tick(float dt)
        {
            if (dt <= 0f) return;

            _sinceStrike += dt;
            Idle = _sinceStrike >= _config.IdleDelay
                ? Mathf.Min(1f, Idle + dt / _config.IdleRise)
                : Mathf.Max(0f, Idle - dt / _config.IdleFall);
        }

        public void Clear()
        {
            _sinceStrike = 0f;
            Idle = 0f;
        }
    }
}
