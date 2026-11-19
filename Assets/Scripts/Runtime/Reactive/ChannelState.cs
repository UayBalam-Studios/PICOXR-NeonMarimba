using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// The reference demo's reactive channels (GM-13b): six frequency bands, rms, onset and the 12 pitch classes, fed by
    /// a strike model (each note's partials land in the bands they fall in) and decaying per channel; plus the Surge,
    /// Idle, Mood and Intensity meters copied in by <see cref="SetMeters"/>. <see cref="Energy"/> is the slower,
    /// musical envelope of the same strikes (_NM_Energy: bands 0–5, 6 overall, 7 onsets): strikes add to it, saturating,
    /// so it builds while you keep playing and falls over about a second and a half. <see cref="Channels"/> is the
    /// _NM_Channels layout (GM-18), scaled by the reactivity LaneGainScale and clamped to 0..1. Ticked with unscaled dt
    /// only while unpaused. Allocates nothing after construction.
    /// </summary>
    public sealed class ChannelState
    {
        public const int BandCount = 6;
        public const int BandLow = 0;
        public const int BandLowMid = 1;
        public const int BandMid = 2;
        public const int BandPresence = 3;
        public const int BandBrilliance = 4;
        public const int BandClick = 5;
        public const int Rms = 6;
        public const int Onset = 7;
        public const int PitchClassStart = 8;
        public const int Surge = 20;
        public const int Idle = 21;
        public const int Mood = 22;
        public const int Intensity = 23;
        public const int ChannelCount = 24;
        /// <summary>
        /// The harmony (GM-30, the ninth lord): the strongest pitch class's level. Not in the channel array: the shaders take
        /// it from the pitch classes (NM_HARMONY); a table row may name it as its channel.
        /// </summary>
        public const int Harmony = 24;

        /// <summary>The flash-limited channels (_NM_ChannelsSafe): the bands, rms and onset.</summary>
        public const int SafeCount = 8;

        /// <summary>_NM_Energy: the six bands, 6 overall, 7 onsets.</summary>
        public const int EnergyCount = 8;
        public const int EnergyOverall = 6;
        public const int EnergyOnset = 7;

        readonly ReactiveConfig _config;
        readonly float _loopScale;
        readonly float _a4Hz;
        readonly float[] _raw = new float[PitchClassStart + 12];
        readonly float[] _channels = new float[ChannelCount];
        readonly float[] _energyRaw = new float[EnergyCount];
        readonly float[] _energy = new float[EnergyCount];
        float _laneGainScale;

        public ChannelState(ReactiveConfig config, float loopReactiveScale, float a4Hz)
        {
            _config = config;
            _loopScale = loopReactiveScale;
            _a4Hz = a4Hz;
            SetLevel(config.ReactivityDefault);
        }

        /// <summary>The _NM_Channels values (GM-18), 0..1.</summary>
        public float[] Channels => _channels;

        /// <summary>The _NM_Energy values, 0..1: bands 0–5, 6 overall, 7 onsets.</summary>
        public float[] Energy => _energy;

        /// <summary>The band a MIDI note's fundamental falls in.</summary>
        public int FundamentalBand(int midi) => Band(NoteMath.MidiToHz(midi, _a4Hz));

        public void SetLevel(ReactivityLevel level) => _laneGainScale = _config.GetLevel(level).LaneGainScale;

        /// <summary>The band a frequency falls in: below the low band counts as low; above the click band, −1.</summary>
        public int Band(float hz)
        {
            float[] edges = _config.BandEdgesHz;
            for (int b = 0; b < BandCount; b++)
            {
                if (hz < edges[b + 1]) return b;
            }

            return -1;
        }

        public void Strike(int midi, float velocity01, bool fromLoop)
        {
            float v = fromLoop ? velocity01 * _loopScale : velocity01;
            float fundamental = NoteMath.MidiToHz(midi, _a4Hz);
            for (int p = 0; p < _config.PartialRatios.Length; p++)
            {
                int band = Band(fundamental * _config.PartialRatios[p]);
                if (band < 0) continue;
                Raise(band, _config.PartialWeights[p] * v);
                AddEnergy(band, _config.PartialWeights[p] * v);
            }

            Raise(BandClick, _config.ClickVelocity * v);
            AddEnergy(BandClick, _config.ClickVelocity * v);
            AddEnergy(EnergyOverall, v);
            Raise(Onset, fromLoop ? _loopScale : 1f);
            AddEnergy(EnergyOnset, fromLoop ? _loopScale : 1f);
            Raise(PitchClassStart + NoteMath.PitchClass(midi), v);
            Scale();
        }

        /// <summary>
        /// A drum loop's hit (GM-34), gently: it raises the six bands by <paramref name="amount"/> × its
        /// <paramref name="bands"/> and the onset to <paramref name="onset"/>; not the energy envelope or the pitch classes,
        /// so drums alone never build the world up.
        /// </summary>
        public void Hit(float[] bands, float amount, float onset)
        {
            for (int b = 0; b < BandCount && b < bands.Length; b++) Raise(b, bands[b] * amount);
            Raise(Onset, onset);
            Scale();
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;

            float bandMax = 0f;
            for (int b = 0; b < BandCount; b++) bandMax = Mathf.Max(bandMax, _raw[b]);

            // rms follows the loudest band (the demo's strike-model fallback), rising faster than it falls.
            float target = _config.RmsBandScale * bandMax;
            float rmsTau = target > _raw[Rms] ? _config.RmsRiseTau : _config.RmsFallTau;
            _raw[Rms] += (target - _raw[Rms]) * (1f - Mathf.Exp(-dt / rmsTau));

            for (int b = 0; b < BandCount; b++)
            {
                float tau = b == BandLow ? _config.BandDecayLow : b == BandClick ? _config.BandDecayClick : _config.BandDecayOther;
                _raw[b] *= Mathf.Exp(-dt / tau);
            }

            _raw[Onset] *= Mathf.Exp(-dt / _config.OnsetDecay);
            float pcDecay = Mathf.Exp(-dt / _config.PitchClassDecay);
            for (int pc = 0; pc < 12; pc++) _raw[PitchClassStart + pc] *= pcDecay;

            float energyDecay = Mathf.Exp(-dt / _config.EnergyDecay);
            for (int c = 0; c < EnergyOnset; c++) _energyRaw[c] *= energyDecay;
            _energyRaw[EnergyOnset] *= Mathf.Exp(-dt / _config.OnsetEnergyDecay);

            Scale();
        }

        /// <summary>Copies the GM-17 meters into channels 20–23.</summary>
        public void SetMeters(float surge, float idle, float mood, float intensity)
        {
            _channels[Surge] = surge;
            _channels[Idle] = idle;
            _channels[Mood] = mood;
            _channels[Intensity] = intensity;
        }

        public void Clear()
        {
            System.Array.Clear(_raw, 0, _raw.Length);
            System.Array.Clear(_energyRaw, 0, _energyRaw.Length);
            Scale();
        }

        void Raise(int channel, float value) => _raw[channel] = Mathf.Max(_raw[channel], value);

        void AddEnergy(int channel, float value) => _energyRaw[channel] = Mathf.Min(1f, _energyRaw[channel] + _config.EnergyGain * value);

        void Scale()
        {
            for (int c = 0; c < _raw.Length; c++) _channels[c] = Mathf.Clamp01(_raw[c] * _laneGainScale);
            for (int c = 0; c < EnergyCount; c++) _energy[c] = Mathf.Clamp01(_energyRaw[c] * _laneGainScale);
        }
    }
}
