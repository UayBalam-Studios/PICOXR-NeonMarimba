using System;
using System.IO;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// Placeholder ambience beds (AUD-03, Phase 4 task 4): five seeded mono 48 kHz loops, PH_Amb_&lt;ScenarioId&gt;.wav,
    /// peak −12 dBFS, each closed with a 0.5 s equal-power crossfade at the loop point. The loop end is chosen within
    /// ±5 ms of the nominal length where neighboring samples are closest, so the seam has no step. Imported mono,
    /// Compressed In Memory, Vorbis quality 60. Output is deterministic.
    /// </summary>
    public static class AmbienceGenerator
    {
        public const string Folder = "Assets/Audio/Placeholder/Ambience";
        public const int SampleRate = 48000;
        public const float PeakDbfs = -12f;
        public const float CrossfadeSeconds = 0.5f;
        const float SeamSearchSeconds = 0.005f;

        [MenuItem("Tools/NeonMarimba/Setup/Phase 4 - Generate Ambience")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            foreach (ScenarioId id in Enum.GetValues(typeof(ScenarioId)))
            {
                float[] loop = Render(id);
                WavWriter.Write(ClipPath(id), loop, loop.Length, SampleRate);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ApplyImportSettings();
            Debug.Log($"[Setup] Generated {Enum.GetValues(typeof(ScenarioId)).Length} ambience beds in {Folder}.");
        }

        /// <summary>Generates the beds only if any is missing (used by Run All before SetupPhase4).</summary>
        public static void GenerateIfMissing()
        {
            foreach (ScenarioId id in Enum.GetValues(typeof(ScenarioId)))
            {
                if (File.Exists(ClipPath(id))) continue;

                Run();
                return;
            }
        }

        public static string ClipPath(ScenarioId id) => $"{Folder}/PH_Amb_{id}.wav";

        public static float LoopSeconds(ScenarioId id) => id == ScenarioId.Celestial ? 16f : 12f;

        /// <summary>The finished loop for one scenario.</summary>
        public static float[] Render(ScenarioId id)
        {
            int nominal = Mathf.RoundToInt(LoopSeconds(id) * SampleRate);
            int crossfade = Mathf.RoundToInt(CrossfadeSeconds * SampleRate);
            int search = Mathf.RoundToInt(SeamSearchSeconds * SampleRate);
            float[] raw = RenderRaw(id, nominal + search + crossfade + 1, new System.Random((int)id * 1000 + 7));

            // The loop plays raw[0 .. end) with its head crossfaded into raw[end ..], so the sample after the last one
            // is raw[end]: pick the end where raw[end − 1] and raw[end] are closest.
            int end = nominal;
            float best = float.MaxValue;
            for (int candidate = nominal - search; candidate <= nominal + search; candidate++)
            {
                float step = Mathf.Abs(raw[candidate] - raw[candidate - 1]);
                if (step >= best) continue;

                best = step;
                end = candidate;
            }

            var loop = new float[end];
            Array.Copy(raw, loop, end);
            for (int n = 0; n < crossfade; n++)
            {
                float theta = 0.5f * Mathf.PI * n / crossfade;
                loop[n] = raw[n] * Mathf.Sin(theta) + raw[end + n] * Mathf.Cos(theta);
            }

            Normalize(loop, PeakDbfs);
            return loop;
        }

        static float[] RenderRaw(ScenarioId id, int length, System.Random random)
        {
            switch (id)
            {
                case ScenarioId.SynthHorizon:
                {
                    // Pink noise through a low-pass swept 500 ↔ 1100 Hz at 0.05 Hz.
                    float[] pink = Pink(length, random);
                    var lp = new OnePole();
                    for (int n = 0; n < length; n++)
                    {
                        float cutoff = 800f + 300f * Mathf.Sin(2f * Mathf.PI * 0.05f * n / SampleRate);
                        pink[n] = lp.LowPass(pink[n], cutoff);
                    }

                    return pink;
                }
                case ScenarioId.Abyss:
                {
                    // Brown noise low-passed at 300 Hz, plus bubble ticks every 1–4 s at −18 dB.
                    float[] bed = LowPassed(Brown(length, random), 300f);
                    Normalize(bed, 0f);
                    float[] ticks = Events(length, random, 1f, 4f, (buffer, start) => Bubble(buffer, start, random));
                    Normalize(ticks, 0f);
                    return Mix(bed, ticks, -18f);
                }
                case ScenarioId.CrystalCavern:
                {
                    // Brown noise low-passed at 120 Hz, plus drips every 0.5–3 s at −15 dB.
                    float[] bed = LowPassed(Brown(length, random), 120f);
                    Normalize(bed, 0f);
                    float[] drips = Events(length, random, 0.5f, 3f, (buffer, start) => Drip(buffer, start, random));
                    Normalize(drips, 0f);
                    return Mix(bed, drips, -15f);
                }
                case ScenarioId.Selva:
                {
                    // Insects: noise band-passed 3–7 kHz with a 9 Hz tremolo at −20 dB, over brown noise low-passed at 200 Hz.
                    float[] bed = LowPassed(Brown(length, random), 200f);
                    Normalize(bed, 0f);
                    float[] hiss = BandPassed(White(length, random), 3000f, 7000f);
                    for (int n = 0; n < length; n++) hiss[n] *= 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 9f * n / SampleRate);
                    Normalize(hiss, 0f);
                    return Mix(bed, hiss, -20f);
                }
                case ScenarioId.Pakal:
                {
                    // The crypt: brown noise low-passed at 90 Hz (the stone's hum), drips every 1.5–5 s at −20 dB, and air
                    // band-passed 200–600 Hz breathing at 0.04 Hz down the stairway (−28 dB). Unpitched, out of the bars' keys.
                    float[] bed = LowPassed(Brown(length, random), 90f);
                    Normalize(bed, 0f);
                    float[] drips = Events(length, random, 1.5f, 5f, (buffer, start) => Drip(buffer, start, random));
                    Normalize(drips, 0f);
                    float[] air = BandPassed(White(length, random), 200f, 600f);
                    for (int n = 0; n < length; n++) air[n] *= 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.04f * n / SampleRate);
                    Normalize(air, 0f);
                    return Mix(Mix(bed, drips, -20f), air, -28f);
                }
                default:
                {
                    // Celestial: brown noise low-passed at 150 Hz, plus noise band-passed 400–1200 Hz swelling at 0.03 Hz (−24 dB).
                    float[] bed = LowPassed(Brown(length, random), 150f);
                    Normalize(bed, 0f);
                    float[] air = BandPassed(White(length, random), 400f, 1200f);
                    for (int n = 0; n < length; n++) air[n] *= 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.03f * n / SampleRate);
                    Normalize(air, 0f);
                    return Mix(bed, air, -24f);
                }
            }
        }

        // ---------------------------------------------------------------- sources

        static float[] White(int length, System.Random random)
        {
            var samples = new float[length];
            for (int n = 0; n < length; n++) samples[n] = (float)(random.NextDouble() * 2.0 - 1.0);
            return samples;
        }

        /// <summary>Paul Kellet's economy pink noise filter.</summary>
        static float[] Pink(int length, System.Random random)
        {
            var samples = new float[length];
            double b0 = 0, b1 = 0, b2 = 0;
            for (int n = 0; n < length; n++)
            {
                double white = random.NextDouble() * 2.0 - 1.0;
                b0 = 0.99765 * b0 + white * 0.0990460;
                b1 = 0.96300 * b1 + white * 0.2965164;
                b2 = 0.57000 * b2 + white * 1.0526913;
                samples[n] = (float)((b0 + b1 + b2 + white * 0.1848) * 0.2);
            }

            return samples;
        }

        /// <summary>Leaky integrated white noise.</summary>
        static float[] Brown(int length, System.Random random)
        {
            var samples = new float[length];
            double value = 0;
            for (int n = 0; n < length; n++)
            {
                value = (value + 0.02 * (random.NextDouble() * 2.0 - 1.0)) / 1.02;
                samples[n] = (float)(value * 3.5);
            }

            return samples;
        }

        /// <summary>Places events at random intervals of <paramref name="minGap"/>–<paramref name="maxGap"/> seconds.</summary>
        static float[] Events(int length, System.Random random, float minGap, float maxGap, Action<float[], int> place)
        {
            var buffer = new float[length];
            double time = minGap + random.NextDouble() * (maxGap - minGap);
            while (time * SampleRate < length)
            {
                place(buffer, (int)(time * SampleRate));
                time += minGap + random.NextDouble() * (maxGap - minGap);
            }

            return buffer;
        }

        /// <summary>A bubble tick: an 8 ms burst of noise band-passed around 600–1200 Hz, Hann-windowed.</summary>
        static void Bubble(float[] buffer, int start, System.Random random)
        {
            float center = 600f + (float)random.NextDouble() * 600f;
            int length = Mathf.RoundToInt(0.008f * SampleRate);
            var hp = new OnePole();
            var lp = new OnePole();
            for (int n = 0; n < length && start + n < buffer.Length; n++)
            {
                float window = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * n / (length - 1));
                float x = (float)(random.NextDouble() * 2.0 - 1.0);
                buffer[start + n] += lp.LowPass(hp.HighPass(x, center * 0.8f), center * 1.25f) * window;
            }
        }

        /// <summary>A drip: a 5 ms broadband noise click high-passed at 2 kHz, ringing down with a 40 ms decay.</summary>
        static void Drip(float[] buffer, int start, System.Random random)
        {
            int burst = Mathf.RoundToInt(0.005f * SampleRate);
            int length = Mathf.RoundToInt(0.25f * SampleRate);
            var hp = new OnePole();
            for (int n = 0; n < length && start + n < buffer.Length; n++)
            {
                float t = (n - burst) / (float)SampleRate;
                float envelope = n < burst ? 1f : Mathf.Exp(-t / 0.04f);
                float x = (float)(random.NextDouble() * 2.0 - 1.0) * envelope;
                buffer[start + n] += hp.HighPass(x, 2000f);
            }
        }

        // ---------------------------------------------------------------- processing

        static float[] LowPassed(float[] samples, float cutoff)
        {
            var lp = new OnePole();
            for (int n = 0; n < samples.Length; n++) samples[n] = lp.LowPass(samples[n], cutoff);
            return samples;
        }

        static float[] BandPassed(float[] samples, float low, float high)
        {
            var hp = new OnePole();
            var lp = new OnePole();
            for (int n = 0; n < samples.Length; n++) samples[n] = lp.LowPass(hp.HighPass(samples[n], low), high);
            return samples;
        }

        /// <summary>bed + layer × dB(<paramref name="layerDb"/>); both are expected at unit peak.</summary>
        static float[] Mix(float[] bed, float[] layer, float layerDb)
        {
            float gain = Mathf.Pow(10f, layerDb / 20f);
            for (int n = 0; n < bed.Length; n++) bed[n] += layer[n] * gain;
            return bed;
        }

        static void Normalize(float[] samples, float peakDbfs)
        {
            float peak = 0f;
            foreach (float s in samples) peak = Mathf.Max(peak, Mathf.Abs(s));
            if (peak <= 0f) return;

            float gain = Mathf.Pow(10f, peakDbfs / 20f) / peak;
            for (int n = 0; n < samples.Length; n++) samples[n] *= gain;
        }

        /// <summary>A one-pole filter state: low-pass y += a (x − y), high-pass x − low-pass(x).</summary>
        sealed class OnePole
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

        static void ApplyImportSettings()
        {
            foreach (ScenarioId id in Enum.GetValues(typeof(ScenarioId)))
            {
                string path = ClipPath(id);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter importer))
                {
                    Debug.LogError($"[Setup] No AudioImporter for {path}.");
                    continue;
                }

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                bool changed = !importer.forceToMono ||
                               settings.loadType != AudioClipLoadType.CompressedInMemory ||
                               settings.compressionFormat != AudioCompressionFormat.Vorbis ||
                               !Mathf.Approximately(settings.quality, 0.6f);
                if (!changed) continue;

                importer.forceToMono = true;
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.6f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }
    }
}
