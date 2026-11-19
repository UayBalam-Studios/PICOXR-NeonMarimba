using System;
using System.Linq;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Looper;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Feature — Drum loops (GM-34, UI-08's BEAT row, AUD-05's kit). Idempotent:
    /// - Synthesizes the kit's PH_Drum*.wav if missing (DrumSampleGenerator) and writes the four grooves
    ///   (DrumGrooveBuilder: Config/Drums/Groove_{Cumbia, Pop, Vals, Son}.asset).
    /// - Config/DrumConfig.asset: created with its defaults if missing; the grooves and the sounds' clips wired each run,
    ///   one sound per DrumVoice in its order, keeping tuned values.
    /// - Bootstrap: the Looper root gets ten 2D drum sources, and its LooperService the config and the sources.
    /// The console's BEAT row is built with the console (SetupPhase11, which asks <see cref="EnsureDrumConfig"/> for the
    /// grooves' names), and UIConfig version 7 makes the console a row taller.
    /// </summary>
    public static class SetupDrums
    {
        public const string DrumConfigPath = "Assets/Config/DrumConfig.asset";
        const int DrumSources = 10;

        [MenuItem("Tools/NeonMarimba/Setup/Drum loops")]
        public static void Run()
        {
            EnsureDrumConfig();
            AssetDatabase.SaveAssets();
            BuildBootstrapScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Drum loops complete.");
        }

        /// <summary>The kit's sounds, the grooves and the config that holds them.</summary>
        public static DrumConfig EnsureDrumConfig()
        {
            DrumSampleGenerator.GenerateIfMissing();
            DrumGroove[] grooves = DrumGrooveBuilder.Build();

            bool created = AssetDatabase.LoadAssetAtPath<DrumConfig>(DrumConfigPath) == null;
            var config = SetupUtils.EnsureAsset<DrumConfig>(DrumConfigPath);
            bool changed = created;

            DrumVoice[] voices = DrumSampleGenerator.Voices;
            DrumSound[] defaults = DrumConfig.DefaultSounds();
            DrumSound[] sounds = config.Sounds ?? Array.Empty<DrumSound>();
            if (sounds.Length != voices.Length || voices.Where((v, i) => sounds[i] == null || sounds[i].Voice != v).Any())
            {
                // One per voice in its order, keeping a tuned sound wherever it was.
                sounds = voices.Select((v, i) => config.Sounds?.FirstOrDefault(s => s != null && s.Voice == v) ?? defaults[i]).ToArray();
                config.Sounds = sounds;
                changed = true;
            }

            for (int i = 0; i < voices.Length; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(DrumSampleGenerator.PathOf(voices[i]));
                if (clip == null) throw new InvalidOperationException($"[Setup] Missing {DrumSampleGenerator.PathOf(voices[i])}.");
                if (sounds[i].Bands == null || sounds[i].Bands.Length != 6)
                {
                    sounds[i].Bands = defaults[i].Bands;
                    changed = true;
                }

                if (sounds[i].Clip == clip) continue;

                sounds[i].Clip = clip;
                changed = true;
            }

            if (config.Grooves == null || !config.Grooves.SequenceEqual(grooves))
            {
                config.Grooves = grooves;
                changed = true;
            }

            if (changed) EditorUtility.SetDirty(config);
            return config;
        }

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);

            // Load assets only now: opening a scene in Single mode unloads unreferenced assets.
            var config = AssetDatabase.LoadAssetAtPath<DrumConfig>(DrumConfigPath);
            if (config == null) throw new InvalidOperationException($"[Setup] Missing {DrumConfigPath}.");

            GameObject looperRoot = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "Looper");
            LooperService service = looperRoot != null ? looperRoot.GetComponent<LooperService>() : null;
            if (service == null) throw new InvalidOperationException("[Setup] Run SetupPhase11 first: no LooperService.");

            GameObject drumsRoot = SetupUtils.EnsureChild(looperRoot, "Drums");
            var sources = new Object[DrumSources];
            for (int i = 0; i < DrumSources; i++)
            {
                AudioSource source = SetupUtils.EnsureComponent<AudioSource>(SetupUtils.EnsureChild(drumsRoot, $"Drum{i}"));
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
                source.reverbZoneMix = 0f;
                source.priority = 32;
                sources[i] = source;
            }

            SetupUtils.Wire(service, "_drums", config);
            ScenarioSetupUtils.WireArray(service, "_drumSources", sources);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
