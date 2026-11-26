using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// The project settings: PlayerSettings (5.2) and the app icon (AppIconSetup), ASTC, audio (AUD-06), the PICO loader
    /// and the URP Android asset (PERF-04). The Bootstrap scene itself is built by <see cref="SetupXrRig"/>. Idempotent.
    /// </summary>
    public static class SetupProject
    {
        public const string BootstrapScenePath = "Assets/Scenes/Bootstrap.unity";

        /// <summary>The app version (PlayerSettings.bundleVersion; PRD 5.2).</summary>
        public const string AppVersion = "1.1.6";

        /// <summary>
        /// AUD-06's Real Voices: above every AudioSource that can sound at once (the 64 instrument voices, the 2 ambience
        /// beds, 10 drums, 2 clicks and the UI's one-shots), so Unity never virtualizes, and so cuts, a voice.
        /// </summary>
        public const int RealVoices = 96;

        /// <summary>AUD-06's Virtual Voices: above Real Voices.</summary>
        public const int VirtualVoices = 128;

        const string PicoRuntimeAssembly = "ByteDance.PICO.XR";
        const string AndroidQualityLevel = "Mobile";

        [MenuItem("Tools/NeonMarimba/Setup/Project Settings")]
        public static void Run()
        {
            ApplyPlayerSettings();
            AppIconSetup.Apply();
            ApplyAudioSettings();
            AssignPicoLoader();
            ApplyUrpSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Project settings complete.");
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

            // The only quality level's asset is also the project's default pipeline.
            if (GraphicsSettings.defaultRenderPipeline != urp) GraphicsSettings.defaultRenderPipeline = urp;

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
    }
}
