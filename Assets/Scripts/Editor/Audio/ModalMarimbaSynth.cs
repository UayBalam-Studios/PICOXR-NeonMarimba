using System;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// Placeholder marimba voice (GM-10): three decaying modal partials at ratios {1, 4, 9.9} plus a filtered mallet
    /// noise burst, a linear attack, a 20 ms cosine fade and a −1 dBFS peak. Renders mono at 48 kHz into a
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

        readonly float _a4Hz;

        public ModalMarimbaSynth(float a4Hz = 440f)
        {
            _a4Hz = a4Hz;
        }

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
