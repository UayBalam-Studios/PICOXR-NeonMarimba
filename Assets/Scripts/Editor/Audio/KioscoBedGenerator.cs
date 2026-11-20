using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Bed = UayBalam.NeonMarimba.Editor.Audio.SelvaBedGenerator;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// Kiosco de Jovel's plaza bed (AUD-03, GM-35; the Kiosco feature, part 3): the fiesta night round the bandstand as a
    /// seeded mono 48 kHz loop of 24 s, Assets/Audio/Kiosco/Kiosco_PlazaBed.wav, peak −12 dBFS, closed with a 0.5 s
    /// equal-power crossfade. Every layer is filtered noise, so nothing in it has a pitch to clash with the marimba:
    /// - the crowd on the flagstones: a low murmur (brown noise under 350 Hz, swelling slowly) and its chatter, many short
    ///   overlapping bursts of noise in the voices' 300–1200 Hz band;
    /// - crickets in the planters: two of them, trains of 4–6 chirps of noise in a 4–6 kHz band gated at 14 Hz;
    /// - the night air in the palms: pink noise in a 300–1500 Hz band, swelling twice a loop;
    /// - distant cohetes: a low thump (noise under 180 Hz with a long ring) every 6–11 s, its crackle (2–4.5 kHz) after it.
    /// Imported like Selva's bed (mono, Compressed In Memory, Vorbis quality 60). Output is deterministic.
    /// </summary>
    public static class KioscoBedGenerator
    {
        public const string Path = "Assets/Audio/Kiosco/Kiosco_PlazaBed.wav";
        public const int SampleRate = Bed.SampleRate;
        public const float LoopSeconds = 24f;
        public const float PeakDbfs = -12f;
        const float CrossfadeSeconds = 0.5f;
        const int Seed = 6016;

        [MenuItem("Tools/NeonMarimba/Setup/Kiosco - Generate Plaza Bed")]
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

            float[] bed = Murmur(total, random);
            Bed.Mix(bed, Chatter(total, random), -8f);
            Bed.Mix(bed, Crickets(total, random), -20f);
            Bed.Mix(bed, Air(total, random), -18f);
            Bed.Mix(bed, Cohetes(total, random), -12f);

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

        static float[] Murmur(int length, System.Random random)
        {
            var samples = new float[length];
            double value = 0;
            var lp = new Bed.OnePole();
            for (int n = 0; n < length; n++)
            {
                value = (value + 0.02 * (random.NextDouble() * 2.0 - 1.0)) / 1.02;
                float swell = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * n / (LoopSeconds * SampleRate) * 3f);
                samples[n] = lp.LowPass((float)value * 3.5f, 350f) * swell;
            }

            Bed.Normalize(samples, 0f);
            return samples;
        }

        static float[] Chatter(int length, System.Random random)
        {
            var samples = new float[length];
            // Twelve talkers round the plaza, each a run of syllables (short bursts) with pauses between phrases.
            for (int talker = 0; talker < 12; talker++)
            {
                float gain = 0.4f + 0.6f * (float)random.NextDouble();
                double time = random.NextDouble() * 2.0;
                while (time * SampleRate < length)
                {
                    int syllables = 3 + random.Next(9);
                    for (int s = 0; s < syllables && time * SampleRate < length; s++)
                    {
                        float low = 300f + 250f * (float)random.NextDouble();
                        Bed.Burst(samples, (int)(time * SampleRate), 0.09f + 0.12f * (float)random.NextDouble(), low, low + 650f, 0.02f,
                            gain * (0.6f + 0.4f * (float)random.NextDouble()), random);
                        time += 0.12 + 0.12 * random.NextDouble();
                    }

                    time += 0.6 + 2.2 * random.NextDouble();
                }
            }

            Bed.Normalize(samples, 0f);
            return samples;
        }

        static float[] Crickets(int length, System.Random random)
        {
            var samples = new float[length];
            for (int cricket = 0; cricket < 2; cricket++)
            {
                float gain = cricket == 0 ? 1f : 0.6f;
                double period = 0.55 + 0.35 * random.NextDouble();
                for (double time = random.NextDouble() * period; time * SampleRate < length; time += period * (0.9 + 0.2 * random.NextDouble()))
                {
                    int chirps = 4 + random.Next(3);
                    for (int c = 0; c < chirps; c++)
                        Bed.Burst(samples, (int)((time + c / 14.0) * SampleRate), 0.03f, 4000f, 6000f, 0.005f, gain, random);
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
                float swell = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 2f * n / (LoopSeconds * SampleRate) + 1.3f);
                samples[n] = lp.LowPass(hp.HighPass(pink, 300f), 1500f) * swell;
            }

            Bed.Normalize(samples, 0f);
            return samples;
        }

        static float[] Cohetes(int length, System.Random random)
        {
            var samples = new float[length];
            for (double time = 1.5 + 2.0 * random.NextDouble(); time * SampleRate < length; time += 6.0 + 5.0 * random.NextDouble())
            {
                float gain = 0.6f + 0.4f * (float)random.NextDouble();
                Bed.Burst(samples, (int)(time * SampleRate), 0.03f, 30f, 180f, 0.9f, gain, random);
                for (int k = 0; k < 10; k++)
                {
                    double at = time + 0.25 + 0.6 * random.NextDouble();
                    Bed.Burst(samples, (int)(at * SampleRate), 0.008f, 2000f, 4500f, 0.02f, gain * 0.3f * (float)random.NextDouble(), random);
                }
            }

            Bed.Normalize(samples, 0f);
            return samples;
        }
    }
}
