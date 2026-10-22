using System.IO;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// Generates the placeholder UI sound (AUD-05): PH_UiPress, a 20 ms 2 kHz sine at −12 dBFS with 2 ms fades so it
    /// doesn't click. Mono, 48 kHz, imported as uncompressed PCM decompressed on load. Deterministic: rerunning writes
    /// the same file. The metronome clicks arrive with the metronome (Phase 7).
    /// </summary>
    public static class UiSoundGenerator
    {
        public const string Folder = "Assets/_Project/Audio/Placeholder/UI";
        public const string UiPressPath = Folder + "/PH_UiPress.wav";
        public const int SampleRate = 48000;

        const float PressSeconds = 0.020f;
        const float PressHz = 2000f;
        const float PressDb = -12f;
        const float FadeSeconds = 0.002f;

        [MenuItem("Tools/NeonMarimba/Setup/Phase 6 - Generate UI Sounds")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            float[] samples = RenderUiPress();
            WavWriter.Write(UiPressPath, samples, samples.Length, SampleRate);
            AssetDatabase.ImportAsset(UiPressPath, ImportAssetOptions.ForceSynchronousImport);
            ApplyImportSettings();
            Debug.Log($"[Setup] Generated {UiPressPath}.");
        }

        public static void GenerateIfMissing()
        {
            if (!File.Exists(UiPressPath)) Run();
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

        static void ApplyImportSettings()
        {
            if (!(AssetImporter.GetAtPath(UiPressPath) is AudioImporter importer))
            {
                Debug.LogError($"[Setup] No AudioImporter for {UiPressPath}.");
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
