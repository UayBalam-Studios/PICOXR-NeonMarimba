using System.IO;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// Generates the placeholder UI sounds (AUD-05): PH_UiPress, a 20 ms 2 kHz sine at −12 dBFS with 2 ms fades so it
    /// doesn't click; and the metronome's PH_Click and PH_ClickAccent (GM-27), 8 ms ticks of seeded white noise through
    /// a band-pass biquad centered at 2 and 3 kHz, peak-normalized to −9 and −6 dBFS, with 1 ms fades. Mono, 48 kHz,
    /// imported as uncompressed PCM decompressed on load. Deterministic: rerunning writes the same files.
    /// </summary>
    public static class UiSoundGenerator
    {
        public const string Folder = "Assets/Audio/Placeholder/UI";
        public const string UiPressPath = Folder + "/PH_UiPress.wav";
        public const string ClickPath = Folder + "/PH_Click.wav";
        public const string ClickAccentPath = Folder + "/PH_ClickAccent.wav";
        public const int SampleRate = 48000;

        const float PressSeconds = 0.020f;
        const float PressHz = 2000f;
        const float PressDb = -12f;
        const float FadeSeconds = 0.002f;

        const float ClickSeconds = 0.008f;
        const float ClickFadeSeconds = 0.001f;
        const float ClickQ = 1.4f;
        const float ClickHz = 2000f;
        const float ClickDb = -9f;
        const int ClickSeed = 1107;
        const float AccentHz = 3000f;
        const float AccentDb = -6f;
        const int AccentSeed = 1108;

        [MenuItem("Tools/NeonMarimba/Setup/Phase 6 - Generate UI Sounds")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            Write(UiPressPath, RenderUiPress());
            Write(ClickPath, RenderClick(ClickHz, ClickDb, ClickSeed));
            Write(ClickAccentPath, RenderClick(AccentHz, AccentDb, AccentSeed));
        }

        public static void GenerateIfMissing()
        {
            if (!File.Exists(UiPressPath) || !File.Exists(ClickPath) || !File.Exists(ClickAccentPath)) Run();
        }

        static void Write(string path, float[] samples)
        {
            WavWriter.Write(path, samples, samples.Length, SampleRate);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ApplyImportSettings(path);
            Debug.Log($"[Setup] Generated {path}.");
        }

        public static float[] RenderUiPress()
        {
            int count = Mathf.RoundToInt(PressSeconds * SampleRate);
            int fade = Mathf.RoundToInt(FadeSeconds * SampleRate);
            float amplitude = Mathf.Pow(10f, PressDb / 20f);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float envelope = Mathf.Min(1f, Mathf.Min(i / (float)fade, (count - 1 - i) / (float)fade));
                samples[i] = amplitude * envelope * Mathf.Sin(2f * Mathf.PI * PressHz * i / SampleRate);
            }

            return samples;
        }

        /// <summary>
        /// A metronome tick (AUD-05): seeded white noise through an RBJ band-pass biquad at <paramref name="hz"/>, peak
        /// normalized to <paramref name="db"/> dBFS, 1 ms fades.
        /// </summary>
        public static float[] RenderClick(float hz, float db, int seed)
        {
            int count = Mathf.RoundToInt(ClickSeconds * SampleRate);
            int fade = Mathf.Max(1, Mathf.RoundToInt(ClickFadeSeconds * SampleRate));
            var random = new System.Random(seed);

            // RBJ cookbook band-pass (constant 0 dB peak gain).
            double w0 = 2.0 * System.Math.PI * hz / SampleRate;
            double alpha = System.Math.Sin(w0) / (2.0 * ClickQ);
            double a0 = 1.0 + alpha;
            double b0 = alpha / a0, b2 = -alpha / a0;
            double a1 = -2.0 * System.Math.Cos(w0) / a0, a2 = (1.0 - alpha) / a0;
            double x1 = 0.0, x2 = 0.0, y1 = 0.0, y2 = 0.0;

            var samples = new float[count];
            float peak = 0f;
            for (int i = 0; i < count; i++)
            {
                double x = random.NextDouble() * 2.0 - 1.0;
                double y = b0 * x + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1;
                x1 = x;
                y2 = y1;
                y1 = y;
                float envelope = Mathf.Min(1f, Mathf.Min(i / (float)fade, (count - 1 - i) / (float)fade));
                samples[i] = (float)y * envelope;
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }

            float gain = peak > 0f ? Mathf.Pow(10f, db / 20f) / peak : 0f;
            for (int i = 0; i < count; i++) samples[i] *= gain;
            return samples;
        }

        /// <summary>Mono, decompressed on load, uncompressed PCM (the UI sounds and the drum kit).</summary>
        public static void ApplyImportSettings(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is AudioImporter importer))
            {
                Debug.LogError($"[Setup] No AudioImporter for {path}.");
                return;
            }

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (importer.forceToMono && settings.loadType == AudioClipLoadType.DecompressOnLoad &&
                settings.compressionFormat == AudioCompressionFormat.PCM) return;

            importer.forceToMono = true;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }
}
