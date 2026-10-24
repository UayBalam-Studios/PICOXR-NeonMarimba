using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// The 96 fireflies (GM-20), in plain C#: each drifts around its home (SelvaLacandonaLayout.Fireflies) on a slow
    /// Lissajous path that widens in Idle, and glows with its set's channel — set A on click, B on brilliance, C on onset
    /// (the demo's AR_Firefly rows) — from its idle level toward 45 % of its peak, the demo's drive, with a gentle
    /// per-firefly flicker. Evaluate writes into caller-owned arrays: no allocations per frame.
    /// </summary>
    public sealed class FireflyField
    {
        public static readonly int[] SetChannels = { 5, 4, 7 };   // click, brilliance, onset

        readonly Vector3[] _homes;
        readonly int[] _sets;
        readonly float[] _phases;
        readonly float _drift, _idleDrift, _hz;

        public int Count => _homes.Length;

        public FireflyField(Vector3[] homes, int[] sets, float[] phases, float drift, float idleDrift, float hz)
        {
            _homes = homes;
            _sets = sets;
            _phases = phases;
            _drift = drift;
            _idleDrift = idleDrift;
            _hz = hz;
        }

        public int Set(int i) => _sets[i];

        /// <summary>Firefly i's position at <paramref name="time"/> with the Idle level <paramref name="idle"/> (0..1).</summary>
        public Vector3 Position(int i, float time, float idle)
        {
            float reach = _drift + _idleDrift * Mathf.Clamp01(idle);
            float t = 2f * Mathf.PI * (_hz * time + _phases[i]);
            return _homes[i] + new Vector3(Mathf.Sin(t), 0.5f * Mathf.Sin(1.7f * t + 1.3f), Mathf.Sin(1.3f * t + 0.7f)) * reach;
        }

        /// <summary>Firefly i's glow strength: lerp(idle, peak × 0.45, drive) × a flicker of ±20 %.</summary>
        public float Brightness(int i, float[] channels, float idleLevel, float peak, float time)
        {
            int channel = SetChannels[_sets[i]];
            float value = channel < channels.Length ? channels[channel] : 0f;
            float drive = Mathf.Pow(Mathf.Clamp01(value), 1.4f);
            float flicker = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * (0.7f * time + 3.1f * _phases[i]));
            return Mathf.Lerp(idleLevel, peak * 0.45f, drive) * flicker;
        }
    }
}
