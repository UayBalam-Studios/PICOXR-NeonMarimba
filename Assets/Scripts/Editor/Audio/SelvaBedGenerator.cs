using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// Selva Lacandona's night bed (AUD-03, Phase 10): the demo's night jungle as a seeded mono 48 kHz loop of 24 s,
    /// Assets/Audio/Selva/Selva_NightBed.wav, peak −12 dBFS, closed with a 0.5 s equal-power crossfade. Every layer is
    /// filtered noise, so nothing in it has a pitch to clash with the marimba:
    /// - a low industrial rumble (brown noise under 140 Hz) breathing slowly;
    /// - crickets: trains of three 18 ms chirps of noise in a 4–5.5 kHz band, from four voices at their own rhythms;
    /// - katydids: rasps of four 45 ms pulses in a 6.5–9 kHz band, every 1.5–3.5 s;
    /// - frogs: pairs of 12 ms clicks in a 700–1600 Hz band with a short ring, every 2–5 s;
    /// - the canopy: pink noise in a 300–2000 Hz band swelling at 0.04 Hz.
    /// Imported mono, Compressed In Memory, Vorbis quality 60. Output is deterministic.
    /// </summary>
    public static class SelvaBedGenerator
    {
        public const string Path = "Assets/Audio/Selva/Selva_NightBed.wav";
        public const int SampleRate = 48000;
        public const float LoopSeconds = 24f;
        public const float PeakDbfs = -12f;
        const float CrossfadeSeconds = 0.5f;
        const int Seed = 3110;

        [MenuItem("Tools/NeonMarimba/Setup/Phase 10 - Generate Night Bed")]
        public static void Run()
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            float[] loop = Render();
            WavWriter.Write(Path, loop, loop.Length, SampleRate);
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
            ApplyImportSettings();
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

            float[] bed = Rumble(total, random);
            Mix(bed, Crickets(total, random), -14f);
            Mix(bed, Katydids(total, random), -20f);
            Mix(bed, Frogs(total, random), -17f);
            Mix(bed, Canopy(total, random), -24f);

            var loop = new float[length];
            Array.Copy(bed, loop, length);
            for (int n = 0; n < crossfade; n++)
            {
                float theta = 0.5f * Mathf.PI * n / crossfade;
                loop[n] = bed[n] * Mathf.Sin(theta) + bed[length + n] * Mathf.Cos(theta);
            }

            Normalize(loop, PeakDbfs);
            return loop;
        }

        // ---------------------------------------------------------------- layers (each at unit peak)

        static float[] Rumble(int length, System.Random random)
        {
            var samples = new float[length];
            double value = 0;
            var lp = new OnePole();
            for (int n = 0; n < length; n++)
            {
                value = (value + 0.02 * (random.NextDouble() * 2.0 - 1.0)) / 1.02;
                float breath = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * n / (LoopSeconds * SampleRate) * 3f);
                samples[n] = lp.LowPass((float)value * 3.5f, 140f) * breath;
            }

            Normalize(samples, 0f);
            return samples;
        }

        static float[] Crickets(int length, System.Random random)
        {
            var samples = new float[length];
            for (int voice = 0; voice < 4; voice++)
            {
                float centre = 4000f + 400f * voice;
                float period = 0.55f + 0.17f * voice;
                float gain = 1f - 0.18f * voice;
                for (double time = random.NextDouble() * period; time * SampleRate < length; time += period * (0.9 + 0.2 * random.NextDouble()))
                {
                    for (int pulse = 0; pulse < 3; pulse++)
                        Burst(samples, (int)((time + pulse * 0.032) * SampleRate), 0.018f, centre - 250f, centre + 250f, 0.004f, gain, random);
                }
            }

            Normalize(samples, 0f);
            return samples;
        }

        static float[] Katydids(int length, System.Random random)
        {
            var samples = new float[length];
            for (double time = 0.8 + random.NextDouble(); time * SampleRate < length; time += 1.5 + 2.0 * random.NextDouble())
            {
                for (int pulse = 0; pulse < 4; pulse++)
                    Burst(samples, (int)((time + pulse * 0.07) * SampleRate), 0.045f, 6500f, 9000f, 0.01f, 1f, random);
            }

            Normalize(samples, 0f);
            return samples;
        }

        static float[] Frogs(int length, System.Random random)
        {
            var samples = new float[length];
            for (double time = 1.2 + random.NextDouble(); time * SampleRate < length; time += 2.0 + 3.0 * random.NextDouble())
            {
                float gain = 0.6f + 0.4f * (float)random.NextDouble();
                Burst(samples, (int)(time * SampleRate), 0.012f, 700f, 1600f, 0.03f, gain, random);
                Burst(samples, (int)((time + 0.11) * SampleRate), 0.012f, 700f, 1600f, 0.03f, gain * 0.8f, random);
            }

            Normalize(samples, 0f);
            return samples;
        }

        static float[] Canopy(int length, System.Random random)
        {
            var samples = new float[length];
            double b0 = 0, b1 = 0, b2 = 0;
            var hp = new OnePole();
            var lp = new OnePole();
            for (int n = 0; n < length; n++)
            {
                double white = random.NextDouble() * 2.0 - 1.0;
                b0 = 0.99765 * b0 + white * 0.0990460;
                b1 = 0.96300 * b1 + white * 0.2965164;
                b2 = 0.57000 * b2 + white * 1.0526913;
                float pink = (float)((b0 + b1 + b2 + white * 0.1848) * 0.2);
                float swell = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.04f * n / SampleRate);
                samples[n] = lp.LowPass(hp.HighPass(pink, 300f), 2000f) * swell;
            }

            Normalize(samples, 0f);
            return samples;
        }

        /// <summary>A Hann-shaped burst of band-passed noise, ringing down for <paramref name="ring"/> seconds after it.</summary>
        internal static void Burst(float[] buffer, int start, float seconds, float low, float high, float ring, float gain, System.Random random)
        {
            int body = Mathf.RoundToInt(seconds * SampleRate);
            int tail = Mathf.RoundToInt(ring * SampleRate);
            var hp = new OnePole();
            var lp1 = new OnePole();
            var lp2 = new OnePole();
            for (int n = 0; n < body + tail && start + n < buffer.Length; n++)
            {
                float envelope = n < body
                    ? 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * n / Mathf.Max(1, body - 1))
                    : Mathf.Exp(-(n - body) / (ring * SampleRate * 0.25f));
                float x = (float)(random.NextDouble() * 2.0 - 1.0);
                buffer[start + n] += lp2.LowPass(lp1.LowPass(hp.HighPass(x, low), high), high) * envelope * gain;
            }
        }

        internal static void Mix(float[] bed, float[] layer, float layerDb)
        {
            float gain = Mathf.Pow(10f, layerDb / 20f);
            for (int n = 0; n < bed.Length; n++) bed[n] += layer[n] * gain;
        }

        internal static void Normalize(float[] samples, float peakDbfs)
        {
            float peak = 0f;
            foreach (float s in samples) peak = Mathf.Max(peak, Mathf.Abs(s));
            if (peak <= 0f) return;

            float gain = Mathf.Pow(10f, peakDbfs / 20f) / peak;
            for (int n = 0; n < samples.Length; n++) samples[n] *= gain;
        }

        /// <summary>A one-pole low-pass (and its high-pass complement) at <see cref="SampleRate"/>.</summary>
        internal sealed class OnePole
        {
            float _state;

            public float LowPass(float x, float cutoff)
            {
                float a = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / SampleRate);
                _state += a * (x - _state);
                return _state;
            }

            public float HighPass(float x, float cutoff) => x - LowPass(x, cutoff);
        }

        static void ApplyImportSettings() => ApplyImportSettings(Path);

        /// <summary>Mono, Compressed In Memory, Vorbis quality 60 (the beds, AUD-03).</summary>
        internal static void ApplyImportSettings(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is AudioImporter importer))
            {
                Debug.LogError($"[Setup] No AudioImporter for {path}.");
                return;
            }

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            bool changed = !importer.forceToMono || settings.loadType != AudioClipLoadType.CompressedInMemory ||
                           settings.compressionFormat != AudioCompressionFormat.Vorbis || !Mathf.Approximately(settings.quality, 0.6f);
            if (!changed) return;

            importer.forceToMono = true;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }
}
