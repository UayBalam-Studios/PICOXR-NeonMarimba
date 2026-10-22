using System;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// Placeholder marimba voice (GM-10): three decaying modal partials at ratios {1, 4, 9.9}, the Chiapas charleo (a
    /// copy of partial 1 through a tanh waveshaper and a band-pass around 6 f, after the reference demo), a filtered
    /// mallet noise burst, a linear attack, a 20 ms cosine fade and a −1 dBFS peak. Renders mono at 48 kHz into a
    /// preallocated buffer.
    /// </summary>
    public sealed class ModalMarimbaSynth
    {
        public const int SampleRate = 48000;
        public const float MaxSeconds = 3.2f;
        public const float FadeSeconds = 0.020f;
        public const float PeakDbfs = -1f;
        public const float MaxPartialHz = 16000f;

        /// <summary>The longest clip, for sizing render buffers.</summary>
        public static readonly int MaxLengthSamples = Mathf.CeilToInt(MaxSeconds * SampleRate);

        static readonly float[] Ratios = { 1.0f, 4.0f, 9.9f };

        // Per layer (Soft, Medium, Hard).
        static readonly float[][] Amplitudes =
        {
            new[] { 1f, 0.10f, 0.02f },
            new[] { 1f, 0.22f, 0.06f },
            new[] { 1f, 0.38f, 0.14f },
        };

        static readonly float[] AttackSeconds = { 0.0040f, 0.0025f, 0.0015f };
        static readonly float[] NoiseTauSeconds = { 0.006f, 0.004f, 0.004f };
        static readonly float[] NoiseAmplitude = { 0.04f, 0.07f, 0.12f };

        // T60 of partials 1, 2, 3 relative to the fundamental's.
        static readonly float[] DecayDivisor = { 1f, 3f, 6f };

        // The charleo (GM-10): partial 1's copy, its waveshaper and band-pass, and its level per layer.
        const double CharleoAmplitude = 0.9;
        const double CharleoDrive = 6.0;
        const double CharleoMaxHz = 5000.0;
        const double CharleoQ = 1.2;
        static readonly float[] CharleoLayerScale = { 0.6f, 1.0f, 1.3f };

        readonly float _a4Hz;
        readonly float _charleoGain;

        /// <param name="charleoGain">InstrumentConfig.CharleoGain; 0 renders without the buzz.</param>
        public ModalMarimbaSynth(float a4Hz, float charleoGain)
        {
            _a4Hz = a4Hz;
            _charleoGain = charleoGain;
        }

        /// <summary>The charleo's T60 (s): max(0.15, 0.55 − 0.25 k), k = clamp01((midi − 48) / 24).</summary>
        public static float CharleoT60(int midi) => Mathf.Max(0.15f, 0.55f - 0.25f * Mathf.Clamp01((midi - 48) / 24f));

        /// <summary>Clip length: min(T60Fundamental × 1.05, 3.2) s.</summary>
        public static int LengthSamples(int midi) =>
            Mathf.RoundToInt(Mathf.Min(NoteMath.T60Fundamental(midi) * 1.05f, MaxSeconds) * SampleRate);

        /// <summary>Renders one note into <paramref name="buffer"/> and returns its length in samples.</summary>
        public int Render(int midi, SampleLayer layer, float[] buffer)
        {
            int length = LengthSamples(midi);
            if (buffer.Length < length) throw new ArgumentException($"Buffer needs {length} samples.", nameof(buffer));

            int l = (int)layer;
            double f = NoteMath.MidiToHz(midi, _a4Hz);
            double t60 = NoteMath.T60Fundamental(midi);
            double dt = 1.0 / SampleRate;
            const double ln1000 = 6.907755278982137;

            // Modal partials with a linear attack.
            Array.Clear(buffer, 0, length);
            for (int k = 0; k < Ratios.Length; k++)
            {
                double partialHz = f * Ratios[k];
                if (partialHz > MaxPartialHz) continue;

                double amplitude = Amplitudes[l][k];
                double decay = ln1000 / (t60 / DecayDivisor[k]);
                double omega = 2.0 * Math.PI * partialHz;
                for (int n = 0; n < length; n++)
                {
                    double t = n * dt;
                    buffer[n] += (float)(amplitude * Math.Sin(omega * t) * Math.Exp(-decay * t));
                }
            }

            AddCharleo(buffer, length, midi, l, f);

            double attack = AttackSeconds[l];
            for (int n = 0; n < length; n++)
            {
                double t = n * dt;
                if (t >= attack) break;
                buffer[n] *= (float)(t / attack);
            }

            AddMalletNoise(buffer, length, midi, l, f);
            ApplyFade(buffer, length);
            Normalize(buffer, length);
            return length;
        }

        /// <summary>
        /// The membrane buzz: partial 1's copy (amplitude 0.9, its own T60) → tanh(drive 6) → RBJ band-pass at
        /// min(6 f, 5 kHz), Q 1.2, mixed at CharleoGain × the layer scale.
        /// </summary>
        void AddCharleo(float[] buffer, int length, int midi, int layer, double f)
        {
            double gain = _charleoGain * CharleoLayerScale[layer];
            if (gain <= 0.0) return;

            double dt = 1.0 / SampleRate;
            double omega = 2.0 * Math.PI * f;
            double decay = 6.907755278982137 / CharleoT60(midi);

            double w0 = 2.0 * Math.PI * Math.Min(6.0 * f, CharleoMaxHz) / SampleRate;
            double alpha = Math.Sin(w0) / (2.0 * CharleoQ);
            double a0 = 1.0 + alpha;
            double b0 = alpha / a0;
            double b2 = -alpha / a0;
            double a1 = -2.0 * Math.Cos(w0) / a0;
            double a2 = (1.0 - alpha) / a0;

            double x1 = 0.0, x2 = 0.0, y1 = 0.0, y2 = 0.0;
            for (int n = 0; n < length; n++)
            {
                double t = n * dt;
                double x = Math.Tanh(CharleoDrive * CharleoAmplitude * Math.Sin(omega * t) * Math.Exp(-decay * t));
                double y = b0 * x + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1;
                x1 = x;
                y2 = y1;
                y1 = y;
                buffer[n] += (float)(gain * y);
            }
        }

        /// <summary>Seeded white noise → one-pole high-pass at f → one-pole low-pass at min(6f, 9 kHz), decaying.</summary>
        static void AddMalletNoise(float[] buffer, int length, int midi, int layer, double f)
        {
            var random = new System.Random(midi * 10 + layer);
            double dt = 1.0 / SampleRate;
            double hpRc = 1.0 / (2.0 * Math.PI * f);
            double hpA = hpRc / (hpRc + dt);
            double lpRc = 1.0 / (2.0 * Math.PI * Math.Min(6.0 * f, 9000.0));
            double lpA = dt / (lpRc + dt);
            double tau = NoiseTauSeconds[layer];
            double amplitude = NoiseAmplitude[layer];

            double previousInput = 0.0;
            double highPassed = 0.0;
            double lowPassed = 0.0;
            int noiseLength = Math.Min(length, (int)(tau * 12.0 * SampleRate)); // e^-12 ≈ silent

            for (int n = 0; n < noiseLength; n++)
            {
                double input = random.NextDouble() * 2.0 - 1.0;
                highPassed = hpA * (highPassed + input - previousInput);
                previousInput = input;
                lowPassed += lpA * (highPassed - lowPassed);

                buffer[n] += (float)(amplitude * lowPassed * Math.Exp(-n * dt / tau));
            }
        }

        static void ApplyFade(float[] buffer, int length)
        {
            int fade = Math.Min(length, Mathf.RoundToInt(FadeSeconds * SampleRate));
            int start = length - fade;
            for (int k = 0; k < fade; k++)
            {
                double gain = 0.5 * (1.0 + Math.Cos(Math.PI * k / (fade - 1)));
                buffer[start + k] *= (float)gain;
            }

            buffer[length - 1] = 0f;
        }

        static void Normalize(float[] buffer, int length)
        {
            float peak = 0f;
            for (int n = 0; n < length; n++) peak = Mathf.Max(peak, Mathf.Abs(buffer[n]));
            if (peak <= 0f) return;

            float gain = Mathf.Pow(10f, PeakDbfs / 20f) / peak;
            for (int n = 0; n < length; n++) buffer[n] *= gain;
        }
    }
}
