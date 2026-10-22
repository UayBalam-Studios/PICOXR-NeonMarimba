using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// Flash safety (GM-15, XR-07): turns raw lanes 12–15 into RegisterSafe (Low, Mid, High, Global, each 0..1), and
    /// the channels' bands, rms and onset (GM-13b) into ChannelsSafe, with a first-order low-pass (τ = the reactivity
    /// SafeSmoothing) and a rise slew limit (SafeMaxRisePerSecond); falls are unlimited. Large-area elements read only
    /// RegisterSafe or ChannelsSafe × SafeMaxBoost.
    /// </summary>
    public sealed class FlashLimiter
    {
        readonly ReactiveConfig _config;
        readonly float[] _lowPass = new float[4];
        readonly float[] _output = new float[4];
        readonly float[] _channelLowPass = new float[ChannelState.SafeCount];
        readonly float[] _channelsSafe = new float[ChannelState.SafeCount];
        float _smoothing;

        public FlashLimiter(ReactiveConfig config)
        {
            _config = config;
            SetLevel(config.ReactivityDefault);
        }

        public float SafeMaxBoost { get; private set; }

        public Vector4 RegisterSafe => new Vector4(_output[0], _output[1], _output[2], _output[3]);

        /// <summary>_NM_ChannelsSafe: flash-limited bands 0–5, rms 6, onset 7, each 0..1.</summary>
        public float[] ChannelsSafe => _channelsSafe;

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
                Limit(_lowPass, _output, c, Mathf.Clamp01(rawLanes[ReactiveState.LaneLow + c] / _config.LaneMax), follow, maxRise);
            }
        }

        /// <param name="channels">ChannelState.Channels; channels 0–7 are read.</param>
        public void TickChannels(float dt, float[] channels)
        {
            if (dt <= 0f) return;

            float follow = 1f - Mathf.Exp(-dt / _smoothing);
            float maxRise = _config.SafeMaxRisePerSecond * dt;
            for (int c = 0; c < ChannelState.SafeCount; c++)
            {
                Limit(_channelLowPass, _channelsSafe, c, Mathf.Clamp01(channels[c]), follow, maxRise);
            }
        }

        static void Limit(float[] lowPass, float[] output, int c, float x, float follow, float maxRise)
        {
            lowPass[c] += (x - lowPass[c]) * follow;
            output[c] = lowPass[c] > output[c] ? Mathf.Min(lowPass[c], output[c] + maxRise) : lowPass[c];
        }

        public void Clear()
        {
            System.Array.Clear(_lowPass, 0, 4);
            System.Array.Clear(_output, 0, 4);
            System.Array.Clear(_channelLowPass, 0, _channelLowPass.Length);
            System.Array.Clear(_channelsSafe, 0, _channelsSafe.Length);
        }
    }
}
