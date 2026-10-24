using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// NM_Lit's reactive emission in plain C# (Assets/Shaders/NM_LitEmission.hlsl, GM-18, GM-15, GM-28), so EditMode
    /// tests can audit what a material shows: the demo's drive x = min(1, value)^1.4, strength = lerp(idle,
    /// peak × 0.45, x), safe channels × SafeMaxBoost for large areas, and pitch-class channels at 45 % outside the
    /// highlighted scale. Keep it in step with the shader.
    /// </summary>
    public static class ReactiveEmissionModel
    {
        public const float PeakShare = 0.45f;
        public const float OutOfScale = 0.45f;
        public const float DrivePower = 1.4f;
        public const int SurgeChannel = ChannelState.Surge;

        public static float Drive(float value) => Mathf.Pow(Mathf.Clamp01(value), DrivePower);

        /// <summary>A slot's value: the safe channel × SafeMaxBoost when safeChannel ≥ 0, else the raw channel.</summary>
        public static float SlotValue(float[] channels, float[] channelsSafe, float safeMaxBoost, int channel, int safeChannel)
        {
            if (safeChannel >= 0) return safeChannel < channelsSafe.Length ? channelsSafe[safeChannel] * safeMaxBoost : 0f;
            return channel >= 0 && channel < channels.Length ? channels[channel] : 0f;
        }

        /// <summary>GM-28: a raw pitch-class channel (8–19) lights at 45 % outside the highlighted scale.</summary>
        public static float PitchClassDim(int channel, int scaleMask)
        {
            if (channel < 8 || channel >= 20) return 1f;
            return ((scaleMask >> (channel - 8)) & 1) != 0 ? 1f : OutOfScale;
        }

        /// <summary>One slot's emission strength (the colour aside).</summary>
        public static float SlotStrength(float idle, float peak, float value, int channel, int safeChannel, int scaleMask)
        {
            float dim = safeChannel < 0 ? PitchClassDim(channel, scaleMask) : 1f;
            return Mathf.Lerp(idle, peak * PeakShare, Drive(value)) * dim;
        }
    }
}
