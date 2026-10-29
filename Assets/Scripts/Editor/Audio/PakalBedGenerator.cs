using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Bed = UayBalam.NeonMarimba.Editor.Audio.SelvaBedGenerator;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// Tumba de Pakal's crypt bed (AUD-03, GM-30, Phase 16): the standalone's crypt as a seeded mono 48 kHz loop of 24 s,
    /// Assets/Audio/Pakal/Pakal_CryptBed.wav, peak −12 dBFS, closed with a 0.5 s equal-power crossfade. Every layer is
    /// filtered noise, so nothing in it has a pitch to clash with the marimba:
    /// - the stone's hum: brown noise under 90 Hz, breathing slowly;
    /// - drips: 14 ms ticks of noise in a 1.8–3.2 kHz band with a short ring, from three spots every 1.2–4 s, each answered
    ///   by the vault (three echoes at 90, 210 and 370 ms, −8, −14 and −20 dB);
    /// - air down the stairway: pink noise in a 200–900 Hz band swelling twice a loop;
    /// - the lid's struts: a slow hydraulic sigh (noise in a 900–2600 Hz band over 1.6 s) every 7–12 s;
    /// - the LEDs' hiss: noise above 6 kHz, flickering at 0.3 Hz.
    /// Imported like Selva's bed (mono, Compressed In Memory, Vorbis quality 60). Output is deterministic.
    /// </summary>
    public static class PakalBedGenerator
    {
        public const string Path = "Assets/Audio/Pakal/Pakal_CryptBed.wav";
        public const int SampleRate = Bed.SampleRate;
        public const float LoopSeconds = 24f;
        public const float PeakDbfs = -12f;
        const float CrossfadeSeconds = 0.5f;
        const int Seed = 5016;

        [MenuItem("Tools/NeonMarimba/Setup/Phase 16 - Generate Crypt Bed")]
        public static void Run()
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            float[] loop = Render();
            WavWriter.Write(Path, loop, loop.Length, SampleRate);
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
            Bed.ApplyImportSettings(Path);
            Debug.Log($"[Setup] Generated {Path}.");
        }

        /// <summary>Generates the bed only if it is missing.</summary>
        public static void GenerateIfMissing()
        {
            if (!File.Exists(Path)) Run();
        }

        /// <summary>The finished loop.</summary>
        public static float[] Render()
        {
            int length = Mathf.RoundToInt(LoopSeconds * SampleRate);
            int crossfade = Mathf.RoundToInt(CrossfadeSeconds * SampleRate);
            var random = new System.Random(Seed);
            int total = length + crossfade;

            float[] bed = Hum(total, random);
            Bed.Mix(bed, Drips(total, random), -14f);
            Bed.Mix(bed, Air(total, random), -22f);
            Bed.Mix(bed, Sighs(total, random), -26f);
            Bed.Mix(bed, Hiss(total, random), -34f);

            var loop = new float[length];
            Array.Copy(bed, loop, length);
            for (int n = 0; n < crossfade; n++)
            {
                float theta = 0.5f * Mathf.PI * n / crossfade;
                loop[n] = bed[n] * Mathf.Sin(theta) + bed[length + n] * Mathf.Cos(theta);
            }

            Bed.Normalize(loop, PeakDbfs);
            return loop;
        }

        // ---------------------------------------------------------------- layers (each at unit peak)

        static float[] Hum(int length, System.Random random)
        {
            var samples = new float[length];
            double value = 0;
            var lp = new Bed.OnePole();
            for (int n = 0; n < length; n++)
            {
                value = (value + 0.02 * (random.NextDouble() * 2.0 - 1.0)) / 1.02;
                float breath = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * n / (LoopSeconds * SampleRate) * 2f);
                samples[n] = lp.LowPass((float)value * 3.5f, 90f) * breath;
            }

            Bed.Normalize(samples, 0f);
            return samples;
        }

        static float[] Drips(int length, System.Random random)
        {
            var samples = new float[length];
            float[] echoes = { 0.09f, 0.21f, 0.37f };
            float[] echoDb = { -8f, -14f, -20f };
            for (int spot = 0; spot < 3; spot++)
            {
                float gain = 1f - 0.25f * spot;
                for (double time = 0.4 + 1.5 * random.NextDouble(); time * SampleRate < length; time += 1.2 + 2.8 * random.NextDouble())
                {
                    float level = gain * (0.7f + 0.3f * (float)random.NextDouble());
                    Bed.Burst(samples, (int)(time * SampleRate), 0.014f, 1800f, 3200f, 0.04f, level, random);
                    for (int e = 0; e < echoes.Length; e++)
                    {
                        Bed.Burst(samples, (int)((time + echoes[e]) * SampleRate), 0.02f, 1500f, 2800f, 0.08f,
                            level * Mathf.Pow(10f, echoDb[e] / 20f), random);
                    }
                }
            }

            Bed.Normalize(samples, 0f);
            return samples;
        }

        static float[] Air(int length, System.Random random)
        {
            var samples = new float[length];
            double b0 = 0, b1 = 0, b2 = 0;
            var hp = new Bed.OnePole();
            var lp = new Bed.OnePole();
            for (int n = 0; n < length; n++)
            {
                double white = random.NextDouble() * 2.0 - 1.0;
                b0 = 0.99765 * b0 + white * 0.0990460;
                b1 = 0.96300 * b1 + white * 0.2965164;
                b2 = 0.57000 * b2 + white * 1.0526913;
                float pink = (float)((b0 + b1 + b2 + white * 0.1848) * 0.2);
                float swell = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 2f * n / (LoopSeconds * SampleRate));
                samples[n] = lp.LowPass(hp.HighPass(pink, 200f), 900f) * swell;
            }

            Bed.Normalize(samples, 0f);
            return samples;
        }

        static float[] Sighs(int length, System.Random random)
        {
            var samples = new float[length];
            for (double time = 2.0 + 3.0 * random.NextDouble(); time * SampleRate < length; time += 7.0 + 5.0 * random.NextDouble())
                Bed.Burst(samples, (int)(time * SampleRate), 1.6f, 900f, 2600f, 0.3f, 1f, random);

            Bed.Normalize(samples, 0f);
            return samples;
        }

        static float[] Hiss(int length, System.Random random)
        {
            var samples = new float[length];
            var hp = new Bed.OnePole();
            for (int n = 0; n < length; n++)
            {
                float x = (float)(random.NextDouble() * 2.0 - 1.0);
                float flicker = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 0.3f * n / SampleRate);
                samples[n] = hp.HighPass(x, 6000f) * flicker;
            }

            Bed.Normalize(samples, 0f);
            return samples;
        }
    }
}
