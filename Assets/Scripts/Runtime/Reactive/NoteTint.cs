using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// The world's note tint (GM-18, follow-up 3): the hue of the notes just played (each note's colour at full
    /// brightness, the recent ones weighted most: a memory of TintMemory seconds), eased toward over TintTau; and the
    /// swell, how strongly large areas lean toward it and lift while you play (the overall energy × SwellGain, eased over
    /// SwellTau). A melody shows each note's colour; fast playing blends them, so large areas never flicker (GM-15: a test
    /// runs alternating-note trains). Plain C#, allocation-free.
    /// </summary>
    public sealed class NoteTint
    {
        readonly ReactiveConfig _config;
        Vector3 _sum;
        float _weight;
        Vector3 _shown = Vector3.one;
        float _swell;

        public NoteTint(ReactiveConfig config) => _config = config;

        /// <summary>_NM_NoteTint: rgb the hue (its largest component 1), a the swell 0..1.</summary>
        public Vector4 Value => new Vector4(_shown.x, _shown.y, _shown.z, _swell);

        public float Swell => _swell;

        /// <param name="linearColor">The note's colour (PitchColorMap.NoteColor, linear).</param>
        /// <param name="strength">Its velocity, × LoopReactiveScale for a loop note.</param>
        public void Strike(Color linearColor, float strength)
        {
            _sum += Hue(linearColor) * strength;
            _weight += strength;
            // From rest the tint starts at the note's own hue (nothing shows it yet: the swell is near 0).
            if (_swell < 0.05f && _weight > 1e-4f) _shown = _sum / _weight;
        }

        public void Tick(float dt, float overallEnergy)
        {
            if (dt <= 0f) return;
            float memory = Mathf.Exp(-dt / _config.TintMemory);
            _sum *= memory;
            _weight *= memory;
            if (_weight > 1e-4f) _shown += (_sum / _weight - _shown) * (1f - Mathf.Exp(-dt / _config.TintTau));
            float target = Mathf.Clamp01(overallEnergy * _config.SwellGain);
            _swell += (target - _swell) * (1f - Mathf.Exp(-dt / _config.SwellTau));
        }

        public void Clear()
        {
            _sum = Vector3.zero;
            _weight = 0f;
            _shown = Vector3.one;
            _swell = 0f;
        }

        /// <summary>A colour's hue at full brightness: divided by its largest component (white when black).</summary>
        public static Vector3 Hue(Color color)
        {
            float peak = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
            return peak > 1e-4f ? new Vector3(color.r, color.g, color.b) / peak : Vector3.one;
        }
    }
}
