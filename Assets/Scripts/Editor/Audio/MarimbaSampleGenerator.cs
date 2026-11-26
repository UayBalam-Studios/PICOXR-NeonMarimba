using System.IO;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>
    /// Writes the 183 marimba clips (GM-10), Marimba_&lt;midi&gt;_&lt;S|M|H&gt;.wav for MIDI 36–96, synthesized by
    /// <see cref="ModalMarimbaSynth"/>, and
    /// applies the GM-10 import settings: mono, Decompress On Load, ADPCM, Preload Audio Data, preserved sample rate.
    /// Output is deterministic, so a rerun leaves the files unchanged.
    /// </summary>
    public static class MarimbaSampleGenerator
    {
        public const string Folder = "Assets/Audio/Marimba";
        const string InstrumentConfigPath = "Assets/Config/InstrumentConfig.asset";
        static readonly char[] LayerLetters = { 'S', 'M', 'H' };

        [MenuItem("Tools/NeonMarimba/Generate/Marimba Samples")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            var config = AssetDatabase.LoadAssetAtPath<InstrumentConfig>(InstrumentConfigPath);
            var synth = new ModalMarimbaSynth(config != null ? config.A4Hz : 440f, config != null ? config.CharleoGain : 0.09f);
            var buffer = new float[ModalMarimbaSynth.MaxLengthSamples];

            for (int midi = MarimbaSampleBank.LowMidi; midi <= MarimbaSampleBank.HighMidi; midi++)
            {
                for (int layer = 0; layer < MarimbaSampleBank.LayerCount; layer++)
                {
                    int length = synth.Render(midi, (SampleLayer)layer, buffer);
                    WavWriter.Write(ClipPath(midi, (SampleLayer)layer), buffer, length, ModalMarimbaSynth.SampleRate);
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ApplyImportSettings();
            Debug.Log($"[Setup] Generated {MarimbaSampleBank.ClipCount} marimba samples in {Folder}.");
        }

        /// <summary>Generates the clips only if any is missing (SetupInstrument runs it first).</summary>
        public static void GenerateIfMissing()
        {
            if (!AllPresent()) Run();
        }

        public static string ClipPath(int midi, SampleLayer layer) =>
            $"{Folder}/Marimba_{midi}_{LayerLetters[(int)layer]}.wav";

        public static bool AllPresent()
        {
            for (int midi = MarimbaSampleBank.LowMidi; midi <= MarimbaSampleBank.HighMidi; midi++)
            {
                for (int layer = 0; layer < MarimbaSampleBank.LayerCount; layer++)
                {
                    if (!File.Exists(ClipPath(midi, (SampleLayer)layer))) return false;
                }
            }

            return true;
        }

        static void ApplyImportSettings()
        {
            for (int midi = MarimbaSampleBank.LowMidi; midi <= MarimbaSampleBank.HighMidi; midi++)
            {
                for (int layer = 0; layer < MarimbaSampleBank.LayerCount; layer++)
                {
                    string path = ClipPath(midi, (SampleLayer)layer);
                    if (!(AssetImporter.GetAtPath(path) is AudioImporter importer))
                    {
                        Debug.LogError($"[Setup] No AudioImporter for {path}.");
                        continue;
                    }

                    AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                    bool changed = !importer.forceToMono ||
                                   settings.loadType != AudioClipLoadType.DecompressOnLoad ||
                                   settings.compressionFormat != AudioCompressionFormat.ADPCM ||
                                   !settings.preloadAudioData ||
                                   settings.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate;
                    if (!changed) continue;

                    importer.forceToMono = true;
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    settings.compressionFormat = AudioCompressionFormat.ADPCM;
                    settings.preloadAudioData = true;
                    settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
            }
        }
    }
}
