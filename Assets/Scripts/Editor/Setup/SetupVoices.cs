using System;
using System.Linq;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Feature — Independent voices (GM-09c, AUD-06, AUD-08; a feature, not a numbered phase). Idempotent:
    /// - AudioConfig.VoiceCount still at its old 32 takes the new default (64: Polyphony 48 plus spares for the voices
    ///   fading out); a value tuned to anything else stays. The new fields (Polyphony, StealFadeSeconds, the limiter's)
    ///   are written with their defaults.
    /// - The AudioManager's Real and Virtual Voices (SetupPhase0.RealVoices, VirtualVoices) cover every source.
    /// - Bootstrap's AudioListener gets the MixLimiterFilter, wired to AudioConfig; the scene saves only when it changed.
    /// The rest of the feature is code (VoiceAllocator, VoicePool, MixLimiter).
    /// </summary>
    public static class SetupVoices
    {
        const string AudioConfigPath = "Assets/Config/AudioConfig.asset";
        const int OldVoiceCount = 32;

        [MenuItem("Tools/NeonMarimba/Setup/Voices - Independent Voices and the Mix Limiter")]
        public static void Run()
        {
            var audio = AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath);
            if (audio == null) throw new InvalidOperationException("[Setup] Run SetupPhase2 first: no AudioConfig.");

            bool configChanged = false;
            if (audio.VoiceCount == OldVoiceCount)
            {
                var defaults = ScriptableObject.CreateInstance<AudioConfig>();
                audio.VoiceCount = defaults.VoiceCount;
                Object.DestroyImmediate(defaults);
                EditorUtility.SetDirty(audio);
                configChanged = true;
            }

            // A field new to the class loads with its default; writing the asset puts it in the file.
            string text = AssetText(AudioConfigPath);
            if (!text.Contains("Polyphony:") || !text.Contains("LimiterCeilingDb:"))
            {
                EditorUtility.SetDirty(audio);
                configChanged = true;
            }

            if (audio.Polyphony >= audio.VoiceCount)
            {
                Debug.LogWarning($"[Setup] AudioConfig.Polyphony {audio.Polyphony} leaves no spare voice in {audio.VoiceCount}: taken-back voices will be cut.");
            }

            SetupPhase0.ApplyAudioSettings();
            if (configChanged) AssetDatabase.SaveAssets();

            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);
            audio = AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath); // reload: the scene open unloads unreferenced assets
            bool sceneChanged = AddLimiter(scene, audio);
            if (sceneChanged)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Setup] Voices complete ({audio.VoiceCount} voices, polyphony {audio.Polyphony}, real voices {SetupPhase0.RealVoices}" +
                      $"{(configChanged ? ", AudioConfig saved" : "")}{(sceneChanged ? ", limiter added" : "")}).");
        }

        /// <summary>Puts a MixLimiterFilter, wired to <paramref name="audio"/>, on the scene's only AudioListener.</summary>
        static bool AddLimiter(Scene scene, AudioConfig audio)
        {
            AudioListener[] listeners = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<AudioListener>(true)).ToArray();
            if (listeners.Length != 1) throw new InvalidOperationException($"[Setup] Bootstrap needs exactly one AudioListener; it has {listeners.Length}.");

            GameObject listener = listeners[0].gameObject;
            MixLimiterFilter filter = listener.GetComponent<MixLimiterFilter>();
            bool changed = false;
            if (filter == null)
            {
                filter = listener.AddComponent<MixLimiterFilter>();
                changed = true;
            }

            var serialized = new SerializedObject(filter);
            if (serialized.FindProperty("_audio").objectReferenceValue != audio)
            {
                SetupUtils.Wire(filter, "_audio", audio);
                changed = true;
            }

            return changed;
        }

        static string AssetText(string path)
        {
            string full = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath) ?? ".", path);
            return System.IO.File.Exists(full) ? System.IO.File.ReadAllText(full) : string.Empty;
        }
    }
}
