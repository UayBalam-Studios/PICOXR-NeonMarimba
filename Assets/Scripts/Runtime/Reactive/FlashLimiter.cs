using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// Flash safety (GM-15, XR-07): turns raw lanes 12–15 into RegisterSafe (Low, Mid, High, Global, each 0..1) with a
    /// first-order low-pass (τ = the reactivity SafeSmoothing) and a rise slew limit (SafeMaxRisePerSecond); falls are
    /// unlimited. Large-area elements read only RegisterSafe × SafeMaxBoost.
    /// </summary>
    public sealed class FlashLimiter
    {
        readonly ReactiveConfig _config;
        readonly float[] _lowPass = new float[4];
        readonly float[] _output = new float[4];
        float _smoothing;

        public FlashLimiter(ReactiveConfig config)
        {
            _config = config;
            SetLevel(config.ReactivityDefault);
        }

        public float SafeMaxBoost { get; private set; }

        public Vector4 RegisterSafe => new Vector4(_output[0], _output[1], _output[2], _output[3]);

        public void SetLevel(ReactivityLevel level)
        {
            ReactivityLevelSettings settings = _config.GetLevel(level);
            _smoothing = Mathf.Max(0.0001f, settings.SafeSmoothing);
            SafeMaxBoost = settings.SafeMaxBoost;
        }

        /// <param name="rawLanes">ReactiveState.Raw (16 lanes); lanes 12–15 are read.</param>
        public void Tick(float dt, float[] rawLanes)
        {
            if (dt <= 0f) return;

            float follow = 1f - Mathf.Exp(-dt / _smoothing);
            float maxRise = _config.SafeMaxRisePerSecond * dt;
            for (int c = 0; c < 4; c++)
            {
                float x = Mathf.Clamp01(rawLanes[ReactiveState.LaneLow + c] / _config.LaneMax);
                _lowPass[c] += (x - _lowPass[c]) * follow;
                _output[c] = _lowPass[c] > _output[c] ? Mathf.Min(_lowPass[c], _output[c] + maxRise) : _lowPass[c];
            }
        }

        public void Clear()
        {
            System.Array.Clear(_lowPass, 0, 4);
            System.Array.Clear(_output, 0, 4);
        }
    }
}
