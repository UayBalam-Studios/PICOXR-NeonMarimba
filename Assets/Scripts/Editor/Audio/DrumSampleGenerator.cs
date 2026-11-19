using System;
using System.IO;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Setup;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// Synthesizes the drum loops' placeholder kit (GM-34, AUD-05), so nothing is licensed: PH_Drum{Kick, Snare, Rim,
    /// Hat, Shaker, Scrape, ScrapeShort, Conga}.wav — a pitch-swept sine kick with a click, a tone-and-noise snare, a woody
    /// rim click, a metallic closed hi-hat (six square waves and noise, high-passed), a shaker, a guacharaca's scrape
    /// (band-passed noise in ridges) long and short, and a conga's open tone with its slap. Seeded white noise through RBJ
    /// biquads, peak-normalized, with short fades. Mono, 48 kHz, imported as uncompressed PCM decompressed on load.
    /// Deterministic: rerunning writes the same files.
    /// </summary>
    public static class DrumSampleGenerator
    {
        public const string Folder = "Assets/Audio/Placeholder/Drums";
        public const int SampleRate = 48000;
        const int SeedBase = 3400;
        const float FadeInSeconds = 0.0003f;
        const float FadeOutSeconds = 0.004f;

        public static string PathOf(DrumVoice voice) => $"{Folder}/PH_Drum{voice}.wav";

        public static DrumVoice[] Voices => (DrumVoice[])Enum.GetValues(typeof(DrumVoice));

        [MenuItem("Tools/NeonMarimba/Setup/Drum loops - Generate Drum Sounds")]
        public static void Run()
        {
            SetupUtils.EnsureFolder(Folder);
            foreach (DrumVoice voice in Voices) Write(PathOf(voice), Render(voice));
        }

        public static void GenerateIfMissing()
        {
            foreach (DrumVoice voice in Voices)
            {
                if (File.Exists(PathOf(voice))) continue;

                Run();
                return;
            }
        }

        static void Write(string path, float[] samples)
        {
            WavWriter.Write(path, samples, samples.Length, SampleRate);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            UiSoundGenerator.ApplyImportSettings(path);
            Debug.Log($"[Setup] Generated {path}.");
        }

        /// <summary>The sound of <paramref name="voice"/>, peak-normalized.</summary>
        public static float[] Render(DrumVoice voice)
        {
            var noise = new System.Random(SeedBase + (int)voice);
            switch (voice)
            {
                case DrumVoice.Kick: return Kick(noise);
                case DrumVoice.Snare: return Snare(noise);
                case DrumVoice.Rim: return Rim(noise);
                case DrumVoice.Hat: return Hat(noise);
                case DrumVoice.Shaker: return Shaker(noise);
                case DrumVoice.Scrape: return Scrape(noise, 0.18f, 85f, -8f);
                case DrumVoice.ScrapeShort: return Scrape(noise, 0.065f, 95f, -10f);
                case DrumVoice.Conga: return Conga(noise);
                default: throw new ArgumentOutOfRangeException(nameof(voice));
            }
        }

        // ---------------------------------------------------------------- the kit

        /// <summary>A sine falling from 158 to 48 Hz, decaying over 0.18 s, with a 4 ms high click on top.</summary>
        static float[] Kick(System.Random noise)
        {
            float[] s = Buffer(0.45f);
            Biquad click = Biquad.HighPass(3000f, 0.7f);
            double phase = 0.0;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                phase += 2.0 * Math.PI * (48.0 + 110.0 * Math.Exp(-t / 0.03)) / SampleRate;
                float body = (float)Math.Sin(phase) * Mathf.Exp(-t / 0.18f);
                s[i] = body + 0.25f * click.Process(White(noise)) * Mathf.Exp(-t / 0.004f);
            }

            return Finish(s, -3f);
        }

        /// <summary>185 and 330 Hz tones under band-passed noise at 2.2 kHz.</summary>
        static float[] Snare(System.Random noise)
        {
            float[] s = Buffer(0.28f);
            Biquad band = Biquad.BandPass(2200f, 0.8f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float tone = 0.55f * Sine(185f, t) * Mathf.Exp(-t / 0.06f) + 0.3f * Sine(330f, t) * Mathf.Exp(-t / 0.035f);
                s[i] = tone + 1.2f * band.Process(White(noise)) * Mathf.Exp(-t / 0.075f);
            }

            return Finish(s, -4f);
        }

        /// <summary>A woody click: 1.7 and 2.85 kHz pings and a 3 ms tick of noise.</summary>
        static float[] Rim(System.Random noise)
        {
            float[] s = Buffer(0.09f);
            Biquad band = Biquad.BandPass(4000f, 1.5f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                s[i] = 0.8f * Sine(1700f, t) * Mathf.Exp(-t / 0.014f) + 0.45f * Sine(2850f, t) * Mathf.Exp(-t / 0.009f)
                       + 0.3f * band.Process(White(noise)) * Mathf.Exp(-t / 0.003f);
            }

            return Finish(s, -6f);
        }

        static readonly float[] HatPartials = { 205.3f, 304.4f, 369.6f, 522.7f, 540f, 800f };

        /// <summary>Six square waves at inharmonic ratios with noise, high-passed at 7 kHz, closing over 22 ms.</summary>
        static float[] Hat(System.Random noise)
        {
            float[] s = Buffer(0.1f);
            Biquad high = Biquad.HighPass(7000f, 0.7f);
            Biquad higher = Biquad.HighPass(7000f, 0.7f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float metal = 0f;
                foreach (float hz in HatPartials) metal += Mathf.Sign(Sine(hz * 2.5f, t));
                float mix = 0.1f * metal + 0.6f * White(noise);
                s[i] = higher.Process(high.Process(mix)) * Mathf.Exp(-t / 0.022f);
            }

            return Finish(s, -9f);
        }

        /// <summary>Band-passed noise at 6.5 kHz rising over 18 ms, then falling.</summary>
        static float[] Shaker(System.Random noise)
        {
            float[] s = Buffer(0.12f);
            Biquad band = Biquad.BandPass(6500f, 1f);
            const float rise = 0.018f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float envelope = t < rise ? t / rise : Mathf.Exp(-(t - rise) / 0.032f);
                s[i] = band.Process(White(noise)) * envelope;
            }

            return Finish(s, -10f);
        }

        /// <summary>A guacharaca's scrape: noise band-passed at 3.3 kHz in ridges at <paramref name="ridgeHz"/>.</summary>
        static float[] Scrape(System.Random noise, float seconds, float ridgeHz, float db)
        {
            float[] s = Buffer(seconds);
            Biquad band = Biquad.BandPass(3300f, 1.8f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float ridge = Mathf.Max(0f, Sine(ridgeHz, t));
                ridge *= ridge;
                float window = Mathf.Pow(Mathf.Sin(Mathf.PI * t / seconds), 0.6f);
                s[i] = band.Process(White(noise)) * (0.35f + 0.65f * ridge * ridge) * window;
            }

            return Finish(s, db);
        }

        /// <summary>An open tone at 205 Hz (a little sharp as it's struck) with a 1.47× partial and a 5 ms slap.</summary>
        static float[] Conga(System.Random noise)
        {
            float[] s = Buffer(0.32f);
            Biquad band = Biquad.BandPass(1200f, 1.2f);
            double phase = 0.0;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                phase += 2.0 * Math.PI * 205.0 * (1.0 + 0.12 * Math.Exp(-t / 0.015)) / SampleRate;
                float tone = (float)Math.Sin(phase) * Mathf.Exp(-t / 0.11f) + 0.25f * (float)Math.Sin(phase * 1.47) * Mathf.Exp(-t / 0.05f);
                s[i] = tone + 0.5f * band.Process(White(noise)) * Mathf.Exp(-t / 0.005f);
            }

            return Finish(s, -5f);
        }

        // ---------------------------------------------------------------- helpers

        static float[] Buffer(float seconds) => new float[Mathf.RoundToInt(seconds * SampleRate)];

        static float White(System.Random random) => (float)(random.NextDouble() * 2.0 - 1.0);

        static float Sine(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);

        /// <summary>Fades in and out (no clicks) and scales the peak to <paramref name="db"/> dBFS.</summary>
        static float[] Finish(float[] s, float db)
        {
            int fadeIn = Mathf.Max(1, Mathf.RoundToInt(FadeInSeconds * SampleRate));
            int fadeOut = Mathf.Max(1, Mathf.RoundToInt(FadeOutSeconds * SampleRate));
            float peak = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float envelope = Mathf.Min(1f, Mathf.Min(i / (float)fadeIn, (s.Length - 1 - i) / (float)fadeOut));
                s[i] *= envelope;
                peak = Mathf.Max(peak, Mathf.Abs(s[i]));
            }

            float gain = peak > 0f ? Mathf.Pow(10f, db / 20f) / peak : 0f;
            for (int i = 0; i < s.Length; i++) s[i] *= gain;
            return s;
        }

        /// <summary>An RBJ cookbook biquad (direct form I).</summary>
        struct Biquad
        {
            double _b0, _b1, _b2, _a1, _a2;
            double _x1, _x2, _y1, _y2;

            public static Biquad BandPass(float hz, float q)
            {
                Coefficients(hz, q, out double cos, out double alpha);
                double a0 = 1.0 + alpha;
                return new Biquad { _b0 = alpha / a0, _b1 = 0.0, _b2 = -alpha / a0, _a1 = -2.0 * cos / a0, _a2 = (1.0 - alpha) / a0 };
            }

            public static Biquad HighPass(float hz, float q)
            {
                Coefficients(hz, q, out double cos, out double alpha);
                double a0 = 1.0 + alpha;
                return new Biquad
                {
                    _b0 = (1.0 + cos) / 2.0 / a0, _b1 = -(1.0 + cos) / a0, _b2 = (1.0 + cos) / 2.0 / a0,
                    _a1 = -2.0 * cos / a0, _a2 = (1.0 - alpha) / a0,
                };
            }

            static void Coefficients(float hz, float q, out double cos, out double alpha)
            {
                double w0 = 2.0 * Math.PI * hz / SampleRate;
                cos = Math.Cos(w0);
                alpha = Math.Sin(w0) / (2.0 * q);
            }

            public float Process(float x)
            {
                double y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
                _x2 = _x1;
                _x1 = x;
                _y2 = _y1;
                _y1 = y;
                return (float)y;
            }
        }
    }
}
