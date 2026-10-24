using System;
using System.Collections.Generic;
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
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 2: the playable marimba. Config assets and the sample bank (from the generated clips; fails if any is
    /// missing), NM_Bars materials, PH_ mallet meshes, and in Bootstrap: InstrumentView, InstrumentController and
    /// InstrumentGlobals on the Instrument, a MalletRig on each controller, the VoicePool under Audio, and the
    /// HapticsService. Removes Phase 1's placeholder frame. Idempotent.
    /// </summary>
    public static class SetupPhase2
    {
        const string ConfigFolder = "Assets/Config";
        const string InstrumentConfigPath = ConfigFolder + "/InstrumentConfig.asset";
        const string StrikeConfigPath = ConfigFolder + "/StrikeConfig.asset";
        const string AudioConfigPath = ConfigFolder + "/AudioConfig.asset";
        const string FeedbackConfigPath = ConfigFolder + "/FeedbackConfig.asset";
        const string PlacementConfigPath = ConfigFolder + "/PlacementConfig.asset";
        const string SampleBankPath = ConfigFolder + "/MarimbaSampleBank.asset";

        const string PlaceholderFolder = "Assets/Art/Placeholder";
        const string MeshFolder = PlaceholderFolder + "/Meshes";
        const string MalletShaftMeshPath = MeshFolder + "/PH_MalletShaft.asset";
        const string MalletHeadMeshPath = MeshFolder + "/PH_MalletHead.asset";
        const string BarsMaterialPath = PlaceholderFolder + "/PH_BarsMat.mat";
        const string ResonatorsMaterialPath = PlaceholderFolder + "/PH_ResonatorsMat.mat";
        const string MalletShaftMaterialPath = PlaceholderFolder + "/PH_MalletShaftMat.mat";
        const string MalletHeadLeftMaterialPath = PlaceholderFolder + "/PH_MalletHeadLeftMat.mat";
        const string MalletHeadRightMaterialPath = PlaceholderFolder + "/PH_MalletHeadRightMat.mat";
        const string Phase1FrameMaterialPath = PlaceholderFolder + "/PH_InstrumentFrameMat.mat";
        const string BarsShader = "NeonMarimba/NM_Bars";

        // Mallet tessellation (visual detail only).
        const int ShaftSides = 10;
        const int HeadSegments = 16;
        const int HeadRings = 10;

        // NM_Bars _Mode values.
        const float ModeBar = 0f;
        const float ModeResonator = 1f;
        const float ModeMalletHead = 2f;
        const float ModeMalletShaft = 3f;

        [MenuItem("Tools/NeonMarimba/Setup/Phase 2 - Playable Marimba")]
        public static void Run()
        {
            var instrumentConfig = SetupUtils.EnsureAsset<InstrumentConfig>(InstrumentConfigPath);
            var strikeConfig = SetupUtils.EnsureAsset<StrikeConfig>(StrikeConfigPath);
            SetupUtils.EnsureAsset<AudioConfig>(AudioConfigPath);
            SetupUtils.EnsureAsset<FeedbackConfig>(FeedbackConfigPath);

            // Phase 2 removed PlacementConfig's placeholder widths: re-save so the asset drops them.
            var placement = AssetDatabase.LoadAssetAtPath<PlacementConfig>(PlacementConfigPath);
            if (placement != null) EditorUtility.SetDirty(placement);

            FillSampleBank();
            BuildMalletMeshes(instrumentConfig, strikeConfig);
            BuildMaterials(instrumentConfig);
            if (AssetDatabase.LoadAssetAtPath<Material>(Phase1FrameMaterialPath) != null)
            {
                AssetDatabase.DeleteAsset(Phase1FrameMaterialPath);
            }

            AssetDatabase.SaveAssets();

            BuildBootstrapScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 2 complete.");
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
                    "Tools/NeonMarimba/Setup/Phase 2 - Generate Marimba Samples first.");
            }

            bool changed = bank.Clips == null || bank.Clips.Length != clips.Length;
            for (int i = 0; !changed && i < clips.Length; i++) changed = bank.Clips[i] != clips[i];
            if (!changed) return;

            bank.Clips = clips;
            EditorUtility.SetDirty(bank);
        }

        static void BuildMalletMeshes(InstrumentConfig instrument, StrikeConfig strike)
        {
            var data = new MeshData(512);

            InstrumentMeshBuilder.BuildMalletShaft(instrument.MalletShaftRadius, strike.ShaftLength, ShaftSides, data);
            SaveMesh(data, "PH_MalletShaft", MalletShaftMeshPath);

            InstrumentMeshBuilder.BuildMalletHead(strike.HeadRadius, HeadSegments, HeadRings, data);
            SaveMesh(data, "PH_MalletHead", MalletHeadMeshPath);
        }

        static void SaveMesh(MeshData data, string name, string path)
        {
            var mesh = new Mesh { name = name };
            data.ApplyTo(mesh);
            Mesh saved = SetupUtils.SaveMeshAsset(mesh, path);
            if (saved != mesh) Object.DestroyImmediate(mesh);
        }

        static void BuildMaterials(InstrumentConfig config)
        {
            Material bars = EnsureBarsMaterial(BarsMaterialPath, ModeBar, config.BarBaseColor, config);
            SetFloat(bars, "_GlowScale", 1f);

            Material resonators = EnsureBarsMaterial(ResonatorsMaterialPath, ModeResonator, config.BarBaseColor, config);
            SetFloat(resonators, "_GlowScale", config.ResonatorGlowScale);

            EnsureBarsMaterial(MalletShaftMaterialPath, ModeMalletShaft, config.MalletShaftColor, config);

            Material headLeft = EnsureBarsMaterial(MalletHeadLeftMaterialPath, ModeMalletHead, config.MalletHeadBaseColor, config);
            SetFloat(headLeft, "_Hand", (float)Hand.Left);

            Material headRight = EnsureBarsMaterial(MalletHeadRightMaterialPath, ModeMalletHead, config.MalletHeadBaseColor, config);
            SetFloat(headRight, "_Hand", (float)Hand.Right);
        }

        static Material EnsureBarsMaterial(string path, float mode, Color baseColor, InstrumentConfig config)
        {
            Material material = SetupUtils.EnsureMaterial(path, BarsShader);
            if (material == null) throw new InvalidOperationException($"[Setup] Shader '{BarsShader}' is missing.");

            SetFloat(material, "_Mode", mode);
            SetColor(material, "_BaseColor", baseColor);
            SetColor(material, "_FrameColor", config.FrameColor);
            SetFloat(material, "_EdgeWidth", config.BarEdgeWidth);
            SetFloat(material, "_EdgeBase", config.BarEdgeBase);
            SetFloat(material, "_EdgeGlowScale", config.BarEdgeGlowScale);
            SetFloat(material, "_OutOfScaleScale", config.OutOfScaleScale);
            SetFloat(material, "_KeyColorWeight", config.MalletKeyColorWeight);
            return material;
        }

        static void SetFloat(Material material, string property, float value)
        {
            if (Mathf.Approximately(material.GetFloat(property), value)) return;

            material.SetFloat(property, value);
            EditorUtility.SetDirty(material);
        }

        static void SetColor(Material material, string property, Color value)
        {
            if (material.GetColor(property) == value) return;

            material.SetColor(property, value);
            EditorUtility.SetDirty(material);
        }

        // ---------------------------------------------------------------- bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);

            // Load every asset only now: opening a scene in Single mode unloads unreferenced assets.
            var instrumentConfig = AssetDatabase.LoadAssetAtPath<InstrumentConfig>(InstrumentConfigPath);
            var strikeConfig = AssetDatabase.LoadAssetAtPath<StrikeConfig>(StrikeConfigPath);
            var audioConfig = AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath);
            var feedbackConfig = AssetDatabase.LoadAssetAtPath<FeedbackConfig>(FeedbackConfigPath);
            var bank = AssetDatabase.LoadAssetAtPath<MarimbaSampleBank>(SampleBankPath);

            XROrigin origin = FindOrigin(scene);
            GameObject services = SetupUtils.EnsureRootObject(scene, "GameServices");
            GameObject cameraOffset = origin.CameraFloorOffsetObject;
            Transform anchorTransform = cameraOffset.transform.Find("InstrumentAnchor");
            if (anchorTransform == null) throw new InvalidOperationException("[Setup] Run SetupPhase1 first: no InstrumentAnchor.");

            InstrumentAnchor anchor = anchorTransform.GetComponent<InstrumentAnchor>();
            GameObject instrument = SetupUtils.EnsureChild(anchorTransform.gameObject, "Instrument");

            // Phase 1's placeholder frame is replaced by the generated instrument.
            Transform placeholder = instrument.transform.Find("PH_InstrumentFrame");
            if (placeholder != null) Object.DestroyImmediate(placeholder.gameObject);

            // Instrument meshes (built at runtime by InstrumentView).
            int instrumentLayer = LayerMask.NameToLayer("Instrument");
            MeshFilter bars = EnsureMeshObject(instrument, "Bars", null, LoadMaterial(BarsMaterialPath), instrumentLayer);
            MeshFilter resonatorsFrame = EnsureMeshObject(instrument, "ResonatorsFrame", null, LoadMaterial(ResonatorsMaterialPath), instrumentLayer);

            InstrumentView view = SetupUtils.EnsureComponent<InstrumentView>(instrument);
            SetupUtils.Wire(view, "_config", instrumentConfig);
            SetupUtils.Wire(view, "_anchor", anchor);
            SetupUtils.Wire(view, "_bars", bars);
            SetupUtils.Wire(view, "_resonatorsFrame", resonatorsFrame);
            SetupUtils.Wire(anchor, "_view", view);

            // Mallets.
            Transform leftController = FindController(cameraOffset, "Left Controller");
            Transform rightController = FindController(cameraOffset, "Right Controller");
            MalletRig leftMallet = BuildMallet(leftController, Hand.Left, strikeConfig, MalletHeadLeftMaterialPath);
            MalletRig rightMallet = BuildMallet(rightController, Hand.Right, strikeConfig, MalletHeadRightMaterialPath);

            InstrumentController controller = SetupUtils.EnsureComponent<InstrumentController>(instrument);
            SetupUtils.Wire(controller, "_config", strikeConfig);
            SetupUtils.Wire(controller, "_view", view);
            SetupUtils.Wire(controller, "_anchor", anchor);
            SetupUtils.Wire(controller, "_leftMallet", leftMallet);
            SetupUtils.Wire(controller, "_rightMallet", rightMallet);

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

            // Haptics through each controller's HapticImpulsePlayer (confirmed in task 1).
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
        /// Controller/Mallet (grip pivot) with MalletShaft and MalletHead (placeholder meshes here; Phase 9 swaps in the
        /// marimba kit's), and a MalletRig on the controller wired to its TrackedPoseDriver and its XRPokeInteractor's
        /// attach transform (XR-13).
        /// </summary>
        static MalletRig BuildMallet(Transform controller, Hand hand, StrikeConfig strike, string headMaterialPath)
        {
            GameObject pivot = SetupUtils.EnsureChild(controller.gameObject, "Mallet");
            pivot.transform.localPosition = strike.GripLocalOffset;
            pivot.transform.localRotation = Quaternion.Euler(strike.MalletAngleDefault, 0f, 0f);

            // The objects were PH_MalletShaft and PH_MalletHead before Phase 9.
            foreach (string legacy in new[] { "PH_MalletShaft", "PH_MalletHead" })
            {
                Transform old = pivot.transform.Find(legacy);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }

            var shaftMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MalletShaftMeshPath);
            var headMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MalletHeadMeshPath);
            MeshFilter shaft = EnsureMeshObject(pivot, "MalletShaft", shaftMesh, LoadMaterial(MalletShaftMaterialPath), pivot.layer);
            MeshFilter head = EnsureMeshObject(pivot, "MalletHead", headMesh, LoadMaterial(headMaterialPath), pivot.layer);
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

        static MeshFilter EnsureMeshObject(GameObject parent, string name, Mesh mesh, Material material, int layer)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.layer = layer;
            MeshFilter filter = SetupUtils.EnsureComponent<MeshFilter>(go);
            filter.sharedMesh = mesh;
            SetupUtils.ConfigureUnlitRenderer(SetupUtils.EnsureComponent<MeshRenderer>(go), material);
            return filter;
        }

        static Material LoadMaterial(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) throw new InvalidOperationException($"[Setup] Missing material {path}.");
            return material;
        }

        static XROrigin FindOrigin(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var origin = root.GetComponentInChildren<XROrigin>(true);
                if (origin != null) return origin;
            }

            throw new InvalidOperationException("[Setup] Run SetupPhase1 first: Bootstrap has no XR Origin.");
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
