using System;
using System.Linq;
using System.Reflection;
using ByteDance.PICO.XR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 0: PlayerSettings (5.2) and the app icon (AppIconSetup), ASTC, audio (AUD-06), PICO loader, URP Android
    /// asset (PERF-04), and the Bootstrap scene with an XR Origin (Floor, PXR_Manager, head-tracked camera) and PH_Cube.
    /// Idempotent.
    /// </summary>
    public static class SetupPhase0
    {
        public const string BootstrapScenePath = "Assets/Scenes/Bootstrap.unity";

        /// <summary>The app version (PlayerSettings.bundleVersion; PRD 5.2): 1.1.6 since 2026-11-25 (the garland-ring
        /// feature, at the human's request), 1.1.3 from 2026-11-20, 0.1.0 before.</summary>
        public const string AppVersion = "1.1.6";

        /// <summary>
        /// AUD-06's Real Voices: above every AudioSource that can sound at once (since GM-09c the 64 instrument voices, the
        /// 2 ambience beds, 10 drums, 2 clicks and the UI's one-shots), so Unity never virtualizes, and so cuts, a voice.
        /// 48 before GM-09c.
        /// </summary>
        public const int RealVoices = 96;

        /// <summary>AUD-06's Virtual Voices: above Real Voices (64 before GM-09c).</summary>
        public const int VirtualVoices = 128;
        const string CubeMaterialPath = "Assets/Art/Placeholder/PH_CubeMat.mat";
        const string PicoRuntimeAssembly = "ByteDance.PICO.XR";
        const string AndroidQualityLevel = "Mobile";
        const string HmdPositionPath = "<XRHMD>/centerEyePosition";
        const string HmdRotationPath = "<XRHMD>/centerEyeRotation";

        [MenuItem("Tools/NeonMarimba/Setup/Phase 0 - Project Setup")]
        public static void Run()
        {
            ApplyPlayerSettings();
            AppIconSetup.Apply();
            ApplyAudioSettings();
            AssignPicoLoader();
            AlignUrpAssetVersions();
            ApplyUrpSettings();
            BuildBootstrapScene();
            SetupUtils.SetBuildScenes(BootstrapScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 0 complete.");
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Uay Balam Studios";
            PlayerSettings.productName = "Neon Marimba";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.uaybalam.marimba");
            PlayerSettings.bundleVersion = AppVersion;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC; // local (Library), checked by PICO
            if (PlayerSettings.Android.textureCompressionFormats.Length != 1 ||
                PlayerSettings.Android.textureCompressionFormats[0] != TextureCompressionFormat.ASTC)
            {
                PlayerSettings.Android.textureCompressionFormats = new[] { TextureCompressionFormat.ASTC }; // project-level
            }

            Debug.Log($"[Setup] PlayerSettings applied. Android min API level: {PlayerSettings.Android.minSdkVersion}.");
        }

        /// <summary>AUD-06 through the AudioManager SerializedObject (persists to ProjectSettings/AudioManager.asset).</summary>
        internal static void ApplyAudioSettings()
        {
            var audioManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
            audioManager.FindProperty("m_SampleRate").intValue = 48000;
            audioManager.FindProperty("m_DSPBufferSize").intValue = 256; // "Best latency"
            audioManager.FindProperty("m_RequestedDSPBufferSize").intValue = 256;
            audioManager.FindProperty("m_RealVoiceCount").intValue = RealVoices;
            audioManager.FindProperty("m_VirtualVoiceCount").intValue = VirtualVoices;
            audioManager.FindProperty("m_SpatializerPlugin").stringValue = string.Empty;
            audioManager.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Setup] Audio settings applied through the AudioManager SerializedObject.");
        }

        static void AssignPicoLoader()
        {
            Type loaderType = TypeCache.GetTypesDerivedFrom<XRLoader>()
                .FirstOrDefault(t => !t.IsAbstract && t.Assembly.GetName().Name == PicoRuntimeAssembly);
            if (loaderType == null)
            {
                Debug.LogError($"[Setup] No XRLoader found in assembly {PicoRuntimeAssembly}.");
                return;
            }

            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
            XRGeneralSettings android = perTarget != null
                ? XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android)
                : null;
            if (android == null || android.Manager == null)
            {
                Debug.LogError("[Setup] XR Plug-in Management has no Android settings. Open Project Settings > XR Plug-in Management once.");
                return;
            }

            android.InitManagerOnStart = true;
            EditorUtility.SetDirty(android);
            if (!XRPackageMetadataStore.IsLoaderAssigned(loaderType.FullName, BuildTargetGroup.Android))
            {
                XRPackageMetadataStore.AssignLoader(android.Manager, loaderType.FullName, BuildTargetGroup.Android);
            }

            Debug.Log($"[Setup] Android XR loader: {loaderType.FullName}, Initialize XR on Startup on.");
        }

        /// <summary>
        /// The PICOXR template's URP assets were saved by URP 17.3 (Unity 6.3): asset version 13, global settings 10.
        /// URP 17.0.4 knows up to 12 / 8 and fails the build ("is not at last version"). 17.3's 12→13 step only bumps
        /// the number, and its 9/10 steps add 6.3-only settings that 17.0.4 drops on load, so lowering the serialized
        /// versions to this URP's last version loses nothing.
        /// </summary>
        static void AlignUrpAssetVersions()
        {
            // UniversalRenderPipelineGlobalSettings is internal in URP 17.0, so it is reached by name.
            Type globalSettingsType = typeof(UniversalRenderPipelineAsset).Assembly
                .GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineGlobalSettings");
            int assetLast = LastVersionOf(typeof(UniversalRenderPipelineAsset), "k_LastVersion");
            int globalLast = globalSettingsType != null ? LastVersionOf(globalSettingsType, "k_LastVersion") : -1;

            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                ClampVersion(asset, assetLast, "k_AssetVersion", "k_AssetPreviousVersion");
            }

            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineGlobalSettings", new[] { "Assets" }))
            {
                UnityEngine.Object settings = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (settings != null && settings.GetType() == globalSettingsType) ClampVersion(settings, globalLast, "m_AssetVersion");
            }
        }

        static int LastVersionOf(Type type, string constantName)
        {
            var field = type.GetField(constantName, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
            return field != null ? Convert.ToInt32(field.GetRawConstantValue()) : -1;
        }

        static void ClampVersion(UnityEngine.Object asset, int lastVersion, params string[] properties)
        {
            if (asset == null || lastVersion < 0) return;

            var serialized = new SerializedObject(asset);
            bool changed = false;
            foreach (string name in properties)
            {
                SerializedProperty property = serialized.FindProperty(name);
                if (property == null || property.intValue <= lastVersion) continue;

                Debug.Log($"[Setup] {asset.name}: {name} {property.intValue} -> {lastVersion} (URP {lastVersion} is this editor's latest).");
                property.intValue = lastVersion;
                changed = true;
            }

            if (changed) serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ApplyUrpSettings()
        {
            int level = Array.IndexOf(QualitySettings.names, AndroidQualityLevel);
            var urp = level >= 0 ? QualitySettings.GetRenderPipelineAssetAt(level) as UniversalRenderPipelineAsset : null;
            if (urp == null)
            {
                Debug.LogError($"[Setup] Quality level '{AndroidQualityLevel}' with a URP asset not found.");
                return;
            }

            urp.msaaSampleCount = 4;
            urp.supportsHDR = false;
            urp.renderScale = 1f;
            urp.useSRPBatcher = true;
            urp.supportsCameraDepthTexture = false;
            urp.supportsCameraOpaqueTexture = false;
            EditorUtility.SetDirty(urp);

            var qualitySettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            SerializedProperty defaults = qualitySettings.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < defaults.arraySize; i++)
            {
                SerializedProperty entry = defaults.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("first").stringValue != "Android") continue;
                entry.FindPropertyRelative("second").intValue = level;
            }
            qualitySettings.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log($"[Setup] URP '{urp.name}' (quality level {level}, Android default) configured.");
        }

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(BootstrapScenePath);

            // PICO Project Validation requires exactly one XR Origin holding the only MainCamera, with PXR_Manager
            // on its root (XR-01). Phase 0 uses XRI's "XR Origin (VR)"; Phase 1 swaps in the Starter Assets rig.
            RemoveStandaloneCameras(scene);
            XROrigin origin = EnsureXROrigin(scene);
            if (origin == null) return;

            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            SetupUtils.EnsureComponent<PXR_Manager>(origin.gameObject);

            Camera camera = origin.Camera;
            camera.tag = "MainCamera";
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 1000f;
            SetupUtils.EnsureComponent<AudioListener>(camera.gameObject);
            SetupUtils.EnsureComponent<UniversalAdditionalCameraData>(camera.gameObject).renderPostProcessing = false;

            TrackedPoseDriver poseDriver = SetupUtils.EnsureComponent<TrackedPoseDriver>(camera.gameObject);
            poseDriver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            // XRI binds these already; only replace an action whose binding is missing, so reruns keep action ids.
            if (!HasBinding(poseDriver.positionInput, HmdPositionPath))
            {
                poseDriver.positionInput = new InputActionProperty(
                    new InputAction("Position", InputActionType.Value, HmdPositionPath, expectedControlType: "Vector3"));
            }
            if (!HasBinding(poseDriver.rotationInput, HmdRotationPath))
            {
                poseDriver.rotationInput = new InputActionProperty(
                    new InputAction("Rotation", InputActionType.Value, HmdRotationPath, expectedControlType: "Quaternion"));
            }

            GameObject cube = SetupUtils.EnsureRootObject(scene, "PH_Cube");
            cube.transform.SetPositionAndRotation(new Vector3(0f, 1.5f, 2f), Quaternion.identity);
            cube.transform.localScale = Vector3.one * 0.3f;
            MeshFilter filter = SetupUtils.EnsureComponent<MeshFilter>(cube);
            filter.sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            MeshRenderer renderer = SetupUtils.EnsureComponent<MeshRenderer>(cube);
            renderer.sharedMaterial = SetupUtils.EnsureMaterial(CubeMaterialPath, "Universal Render Pipeline/Unlit");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Deletes root cameras outside an XR Origin (the Phase 0 v1 standalone "Main Camera").</summary>
        static void RemoveStandaloneCameras(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponent<Camera>() != null && root.GetComponentInChildren<XROrigin>(true) == null)
                {
                    Debug.Log($"[Setup] Removing standalone camera '{root.name}'.");
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }

        static XROrigin EnsureXROrigin(Scene scene)
        {
            XROrigin origin = FindInScene<XROrigin>(scene);
            if (origin != null) return origin;

            SceneManager.SetActiveScene(scene);
            Selection.activeObject = null; // XRI parents new objects under the selection
            if (!EditorApplication.ExecuteMenuItem("GameObject/XR/XR Origin (VR)"))
            {
                Debug.LogError("[Setup] Menu item 'GameObject/XR/XR Origin (VR)' not found (XR Interaction Toolkit).");
                return null;
            }

            origin = FindInScene<XROrigin>(scene);
            if (origin == null) Debug.LogError("[Setup] XR Origin (VR) was not created.");
            return origin;
        }

        static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T component = root.GetComponentInChildren<T>(true);
                if (component != null) return component;
            }
            return null;
        }

        static bool HasBinding(InputActionProperty property, string path)
        {
            InputAction action = property.action;
            if (action == null) return false;
            foreach (InputBinding binding in action.bindings)
            {
                if (binding.path == path) return true;
            }
            return false;
        }
    }
}
