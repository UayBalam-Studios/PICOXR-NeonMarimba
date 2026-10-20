using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Per-bar glow (GM-11): a strike raises glow[i] to at least StrikeBase + StrikeScale × v; glow decays with
    /// BarGlowTau, or BarGlowDampedTau for a damped bar until it next sounds.
    /// </summary>
    public sealed class BarGlowState
    {
        public const int Capacity = 64;

        readonly float[] _glow = new float[Capacity];
        readonly bool[] _damped = new bool[Capacity];
        readonly float _strikeBase;
        readonly float _strikeScale;
        readonly float _tau;
        readonly float _dampedTau;

        public BarGlowState(InstrumentConfig config)
            : this(config.BarGlowStrikeBase, config.BarGlowStrikeScale, config.BarGlowTau, config.BarGlowDampedTau)
        {
        }

        public BarGlowState(float strikeBase, float strikeScale, float tau, float dampedTau)
        {
            _strikeBase = strikeBase;
            _strikeScale = strikeScale;
            _tau = tau;
            _dampedTau = dampedTau;
        }

        /// <summary>Glow per bar index; pushed to _NM_BarGlow.</summary>
        public float[] Values => _glow;

        /// <param name="scale">1 for live strikes; LooperConfig.LoopVisualScale for loop notes (Phase 7).</param>
        public void Strike(int index, float velocity01, float scale = 1f)
        {
            if (index < 0 || index >= Capacity) return;

            _glow[index] = Mathf.Max(_glow[index], (_strikeBase + _strikeScale * velocity01) * scale);
            _damped[index] = false;
        }

        public void Damp(int index)
        {
            if (index >= 0 && index < Capacity) _damped[index] = true;
        }

        public void Tick(float dt)
        {
            float normal = Mathf.Exp(-dt / _tau);
            float damped = Mathf.Exp(-dt / _dampedTau);
            for (int i = 0; i < Capacity; i++)
            {
                _glow[i] *= _damped[i] ? damped : normal;
            }
        }

        public void Clear()
        {
            System.Array.Clear(_glow, 0, Capacity);
            System.Array.Clear(_damped, 0, Capacity);
        }
    }
}
