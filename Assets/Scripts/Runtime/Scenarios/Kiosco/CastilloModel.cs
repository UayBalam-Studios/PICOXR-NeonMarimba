using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Kiosco
{
    /// <summary>
    /// The castillo's Surge (GM-35) in plain C#, after the standalone's per-frame tick: seconds into the Surge in,
    /// each piece's state out. The wheels light from the bottom tier up and spin fast while lit; the crown lights, rises
    /// and spins, and bursts in a ring of light at the top of its flight. Outside a Surge (seconds &lt; 0) everything rests:
    /// the wheels turn slowly, unlit.
    /// </summary>
    public static class CastilloModel
    {
        /// <summary>How lit wheel k (0 at the bottom) is, 0..1.</summary>
        public static float WheelOn(KioscoConfig c, int k, float seconds)
        {
            if (seconds < 0f || seconds >= c.WheelFadeEnd) return 0f;
            float up = Mathf.Clamp01((seconds - c.WheelStagger * k) / Mathf.Max(0.01f, c.WheelLightUp));
            return up * (1f - Smooth(c.WheelFadeStart, c.WheelFadeEnd, seconds));
        }

        /// <summary>Wheel k's spin (rad/s about its axis): slow always, fast while lit; alternate wheels the other way.</summary>
        public static float WheelSpin(KioscoConfig c, int k, float seconds) =>
            (c.WheelIdleSpin + WheelOn(c, k, seconds) * c.WheelSurgeSpin) * (k % 2 == 1 ? -1f : 1f);

        /// <summary>Wheel k's fire: its resting glow (dark: the cane shows) rising to its Surge glow as it lights.</summary>
        public static float WheelGlow(KioscoConfig c, int k, float seconds) => Mathf.Lerp(c.WheelRestGlow, c.WheelSurgeGlow, WheelOn(c, k, seconds));

        /// <summary>
        /// A standing castillo's fire (the visual-quality pass): one glow for its five wheels and its crown, dark at rest,
        /// lighting and fading with the middle wheel's timing.
        /// </summary>
        public static float OthersGlow(KioscoConfig c, float seconds) => Mathf.Lerp(c.WheelRestGlow, c.WheelSurgeGlow, WheelOn(c, 2, seconds));

        /// <summary>How far the crown has flown up (m).</summary>
        public static float CrownHeight(KioscoConfig c, float seconds) =>
            seconds < 0f || seconds >= c.CrownEnd ? 0f : c.CrownRise * Smooth(c.CrownRiseStart, c.CrownRiseEnd, seconds);

        /// <summary>The crown's spin (rad/s about the vertical): fast in its flight.</summary>
        public static float CrownSpin(KioscoConfig c, float seconds) =>
            seconds > c.CrownRiseStart - 0.6f && seconds < c.CrownEnd ? c.CrownSpin : c.CrownIdleSpin;

        /// <summary>The crown's fire: lit in its flight, otherwise its resting glow (dark: the cane shows).</summary>
        public static float CrownGlow(KioscoConfig c, float seconds) =>
            seconds > c.CrownLit && seconds < c.CrownEnd ? c.CrownSurgeGlow : c.CrownRestGlow;

        /// <summary>The burst's size (m) at the top of the crown's flight: a point until it bursts.</summary>
        public static float BurstSize(KioscoConfig c, float seconds)
        {
            float t = seconds - c.CrownRiseEnd;
            return seconds >= 0f && t > 0f && t < c.BurstSeconds ? 0.5f + c.BurstScale * Mathf.Sqrt(t) : 0.01f;
        }

        /// <summary>The burst's glow, fading out over its life.</summary>
        public static float BurstGlow(KioscoConfig c, float seconds)
        {
            float t = seconds - c.CrownRiseEnd;
            return seconds >= 0f && t > 0f && t < c.BurstSeconds ? c.BurstGlow * (1f - t / c.BurstSeconds) : 0f;
        }

        /// <summary>The whole show's length: after it the castillo rests until the next Surge.</summary>
        public static float Length(KioscoConfig c) => Mathf.Max(c.CrownEnd, Mathf.Max(c.WheelFadeEnd, c.CrownRiseEnd + c.BurstSeconds));

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }
}
