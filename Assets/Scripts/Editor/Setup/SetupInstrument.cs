using System;
using System.Collections.Generic;
using System.Linq;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// The playable marimba: its config assets and the sample bank (from the generated clips), and in Bootstrap:
    /// InstrumentView, InstrumentController and InstrumentGlobals on the Instrument, its renderers, a MalletRig on each
    /// controller, the VoicePool under Audio, and the HapticsService. <see cref="SetupMarimbaKit"/> gives the renderers and
    /// the mallets their art. Idempotent.
    /// </summary>
    public static class SetupInstrument
    {
        const string ConfigFolder = "Assets/Config";
        const string InstrumentConfigPath = ConfigFolder + "/InstrumentConfig.asset";
        const string StrikeConfigPath = ConfigFolder + "/StrikeConfig.asset";
        const string AudioConfigPath = ConfigFolder + "/AudioConfig.asset";
        const string FeedbackConfigPath = ConfigFolder + "/FeedbackConfig.asset";
        const string SampleBankPath = ConfigFolder + "/MarimbaSampleBank.asset";

        [MenuItem("Tools/NeonMarimba/Setup/Instrument")]
        public static void Run()
        {
            MarimbaSampleGenerator.GenerateIfMissing();
            SetupUtils.EnsureAsset<InstrumentConfig>(InstrumentConfigPath);
            SetupUtils.EnsureAsset<StrikeConfig>(StrikeConfigPath);
            SetupUtils.EnsureAsset<AudioConfig>(AudioConfigPath);
            SetupUtils.EnsureAsset<FeedbackConfig>(FeedbackConfigPath);
            FillSampleBank();
            AssetDatabase.SaveAssets();

            BuildBootstrapScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Instrument complete.");
        }

        // ---------------------------------------------------------------- assets

        /// <summary>Fills MarimbaSampleBank from the generated clips; throws if any clip is missing.</summary>
        static void FillSampleBank()
        {
            var bank = SetupUtils.EnsureAsset<MarimbaSampleBank>(SampleBankPath);
            var clips = new AudioClip[MarimbaSampleBank.ClipCount];
            var missing = new List<string>();

            for (int midi = MarimbaSampleBank.LowMidi; midi <= MarimbaSampleBank.HighMidi; midi++)
            {
                for (int layer = 0; layer < MarimbaSampleBank.LayerCount; layer++)
                {
                    string path = MarimbaSampleGenerator.ClipPath(midi, (SampleLayer)layer);
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip == null) missing.Add(path);
                    clips[MarimbaSampleBank.IndexOf(midi, (SampleLayer)layer)] = clip;
                }
            }

            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    $"[Setup] {missing.Count} marimba samples are missing (first: {missing[0]}). Run " +
                    "Tools/NeonMarimba/Generate/Marimba Samples first.");
            }

            bool changed = bank.Clips == null || bank.Clips.Length != clips.Length;
            for (int i = 0; !changed && i < clips.Length; i++) changed = bank.Clips[i] != clips[i];
            if (!changed) return;

            bank.Clips = clips;
            EditorUtility.SetDirty(bank);
        }

        // ---------------------------------------------------------------- bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupProject.BootstrapScenePath);

            // Load every asset only now: opening a scene in Single mode unloads unreferenced assets.
            var instrumentConfig = AssetDatabase.LoadAssetAtPath<InstrumentConfig>(InstrumentConfigPath);
            var strikeConfig = AssetDatabase.LoadAssetAtPath<StrikeConfig>(StrikeConfigPath);
            var audioConfig = AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath);
            var feedbackConfig = AssetDatabase.LoadAssetAtPath<FeedbackConfig>(FeedbackConfigPath);
            var bank = AssetDatabase.LoadAssetAtPath<MarimbaSampleBank>(SampleBankPath);

            XROrigin origin = SetupUtils.FindOrigin(scene);
            GameObject services = SetupUtils.EnsureRootObject(scene, "GameServices");
            GameObject cameraOffset = origin.CameraFloorOffsetObject;
            Transform anchorTransform = cameraOffset.transform.Find("InstrumentAnchor");
            if (anchorTransform == null) throw new InvalidOperationException("[Setup] Run SetupXrRig first: no InstrumentAnchor.");

            InstrumentAnchor anchor = anchorTransform.GetComponent<InstrumentAnchor>();
            GameObject instrument = SetupUtils.EnsureChild(anchorTransform.gameObject, "Instrument");

            // Instrument meshes (built at runtime by InstrumentView; SetupMarimbaKit sets their materials).
            int instrumentLayer = LayerMask.NameToLayer("Instrument");
            MeshFilter bars = EnsureMeshObject(instrument, "Bars", instrumentLayer);
            MeshFilter resonatorsFrame = EnsureMeshObject(instrument, "ResonatorsFrame", instrumentLayer);

            InstrumentView view = SetupUtils.EnsureComponent<InstrumentView>(instrument);
            SetupUtils.Wire(view, "_config", instrumentConfig);
            SetupUtils.Wire(view, "_anchor", anchor);
            SetupUtils.Wire(view, "_bars", bars);
            SetupUtils.Wire(view, "_resonatorsFrame", resonatorsFrame);
            SetupUtils.Wire(anchor, "_view", view);

            // Mallets.
            Transform leftController = FindController(cameraOffset, "Left Controller");
            Transform rightController = FindController(cameraOffset, "Right Controller");
            MalletRig leftMallet = BuildMallet(leftController, Hand.Left, strikeConfig);
            MalletRig rightMallet = BuildMallet(rightController, Hand.Right, strikeConfig);

            InstrumentController controller = SetupUtils.EnsureComponent<InstrumentController>(instrument);
            SetupUtils.Wire(controller, "_config", strikeConfig);
            SetupUtils.Wire(controller, "_view", view);
            SetupUtils.Wire(controller, "_anchor", anchor);
            SetupUtils.Wire(controller, "_leftMallet", leftMallet);
            SetupUtils.Wire(controller, "_rightMallet", rightMallet);
            SetupUtils.Wire(controller, "_gripLeft", SetupUtils.ActionReference("GripLeft"));
            SetupUtils.Wire(controller, "_gripRight", SetupUtils.ActionReference("GripRight"));
            SetupUtils.Wire(controller, "_gripLeftValue", SetupUtils.ActionReference("GripLeftValue"));
            SetupUtils.Wire(controller, "_gripRightValue", SetupUtils.ActionReference("GripRightValue"));

            InstrumentGlobals globals = SetupUtils.EnsureComponent<InstrumentGlobals>(instrument);
            SetupUtils.Wire(globals, "_config", instrumentConfig);
            SetupUtils.Wire(globals, "_view", view);

            // Audio: Bootstrap/Audio (VoicePool) with Voices filled at boot.
            GameObject audioRoot = SetupUtils.EnsureRootObject(scene, "Audio");
            GameObject voices = SetupUtils.EnsureChild(audioRoot, "Voices");
            VoicePool pool = SetupUtils.EnsureComponent<VoicePool>(audioRoot);
            SetupUtils.Wire(pool, "_audio", audioConfig);
            SetupUtils.Wire(pool, "_strike", strikeConfig);
            SetupUtils.Wire(pool, "_bank", bank);
            SetupUtils.Wire(pool, "_voicesRoot", voices.transform);
            if (audioConfig.Polyphony >= audioConfig.VoiceCount)
            {
                Debug.LogWarning($"[Setup] AudioConfig.Polyphony {audioConfig.Polyphony} leaves no spare voice in {audioConfig.VoiceCount}: taken-back voices will be cut.");
            }

            // AUD-08: the mix limiter on the scene's only AudioListener (the XR camera's).
            AudioListener[] listeners = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<AudioListener>(true)).ToArray();
            if (listeners.Length != 1) throw new InvalidOperationException($"[Setup] Bootstrap needs exactly one AudioListener; it has {listeners.Length}.");
            MixLimiterFilter limiter = SetupUtils.EnsureComponent<MixLimiterFilter>(listeners[0].gameObject);
            SetupUtils.Wire(limiter, "_audio", audioConfig);

            // Haptics through each controller's HapticImpulsePlayer.
            HapticsService haptics = SetupUtils.EnsureComponent<HapticsService>(services);
            SetupUtils.Wire(haptics, "_config", feedbackConfig);
            SetupUtils.Wire(haptics, "_left", RequireComponent<HapticImpulsePlayer>(leftController));
            SetupUtils.Wire(haptics, "_right", RequireComponent<HapticImpulsePlayer>(rightController));

            // Configs for the registry.
            GameBootstrap bootstrap = services.GetComponent<GameBootstrap>();
            SetupUtils.Wire(bootstrap, "_instrument", instrumentConfig);
            SetupUtils.Wire(bootstrap, "_strike", strikeConfig);
            SetupUtils.Wire(bootstrap, "_audio", audioConfig);
            SetupUtils.Wire(bootstrap, "_feedback", feedbackConfig);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>
        /// Controller/Mallet (grip pivot) with MalletShaft and MalletHead (their meshes are the marimba kit's, from
        /// <see cref="SetupMarimbaKit"/>), and a MalletRig on the controller wired to its TrackedPoseDriver and its
        /// XRPokeInteractor's attach transform (XR-13).
        /// </summary>
        static MalletRig BuildMallet(Transform controller, Hand hand, StrikeConfig strike)
        {
            GameObject pivot = SetupUtils.EnsureChild(controller.gameObject, "Mallet");
            pivot.transform.localPosition = strike.GripLocalOffset;
            pivot.transform.localRotation = Quaternion.Euler(strike.MalletAngleDefault, 0f, 0f);

            MeshFilter shaft = EnsureMeshObject(pivot, "MalletShaft", pivot.layer);
            MeshFilter head = EnsureMeshObject(pivot, "MalletHead", pivot.layer);
            head.transform.localPosition = new Vector3(0f, 0f, strike.ShaftLength);

            XRPokeInteractor poke = controller.GetComponentInChildren<XRPokeInteractor>(true);
            if (poke == null || poke.attachTransform == null)
            {
                throw new InvalidOperationException($"[Setup] {controller.name} has no XRPokeInteractor attach transform.");
            }

            MalletRig rig = SetupUtils.EnsureComponent<MalletRig>(controller.gameObject);
            SetupUtils.Wire(rig, "_config", strike);
            SetupUtils.WireEnum(rig, "_hand", (int)hand);
            SetupUtils.Wire(rig, "_poseDriver", RequireComponent<TrackedPoseDriver>(controller));
            SetupUtils.Wire(rig, "_malletPivot", pivot.transform);
            SetupUtils.Wire(rig, "_shaft", shaft.transform);
            SetupUtils.Wire(rig, "_head", head.transform);
            SetupUtils.Wire(rig, "_pokeAttach", poke.attachTransform);
            return rig;
        }

        /// <summary>A child with a MeshFilter and a MeshRenderer on the layer (its mesh and material are set elsewhere).</summary>
        static MeshFilter EnsureMeshObject(GameObject parent, string name, int layer)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.layer = layer;
            MeshFilter filter = SetupUtils.EnsureComponent<MeshFilter>(go);
            SetupUtils.EnsureComponent<MeshRenderer>(go);
            return filter;
        }

        static Transform FindController(GameObject cameraOffset, string name)
        {
            Transform controller = cameraOffset.transform.Find(name);
            if (controller == null) throw new InvalidOperationException($"[Setup] The XR rig has no '{name}'.");
            return controller;
        }

        static T RequireComponent<T>(Transform transform) where T : Component
        {
            var component = transform.GetComponent<T>();
            if (component == null) throw new InvalidOperationException($"[Setup] {transform.name} has no {typeof(T).Name}.");
            return component;
        }
    }
}
