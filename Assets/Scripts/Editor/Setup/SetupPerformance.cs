using System;
using System.IO;
using System.Linq;
using ByteDance.PICO.XR;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEditor.U2D;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Performance and comfort (PERF-01 – PERF-09). Idempotent:
    /// - PICO: fixed foveated rendering at Med (PXR_ProjectSetting; PXR_Manager applies it once the display runs).
    /// - URP: no main-light shadows on Mobile_RPAsset (PERF-03: no realtime shadows; nothing casts them).
    /// - UI: the shape sprites and line icons packed in one uncompressed Sprite Atlas (UI_Atlas, Sprite Atlas V2), so a
    ///   panel draws in a few batches (PERF-07); the Sprite Packer mode is set to Sprite Atlas V2.
    /// - Bootstrap: a DevTools root with FrameTimeLogger, LatencyProbe and DevExperiments (each inert in release builds).
    /// </summary>
    public static class SetupPerformance
    {
        const string ConfigFolder = "Assets/Config";
        const string MobileRpAssetPath = "Assets/Settings/Mobile_RPAsset.asset";
        public const string UiAtlasPath = "Assets/Art/UI/UI_Atlas.spriteatlasv2";
        const string UiFolder = "Assets/Art/UI";

        [MenuItem("Tools/NeonMarimba/Setup/Performance")]
        public static void Run()
        {
            ApplyFoveation();
            DisableMainLightShadows();
            EnsureUiAtlas();
            AssetDatabase.SaveAssets();
            BuildBootstrapScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Performance complete.");
        }

        static void ApplyFoveation()
        {
            PXR_ProjectSetting settings = PXR_ProjectSetting.GetProjectConfig();
            if (settings.foveationLevel == FoveationLevel.Med && !settings.enableETFR) return;

            settings.foveationLevel = FoveationLevel.Med;
            settings.enableETFR = false;
            EditorUtility.SetDirty(settings);
            Debug.Log("[Setup] Fixed foveated rendering at Med (PERF-04).");
        }

        static void DisableMainLightShadows()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobileRpAssetPath);
            if (asset == null) throw new InvalidOperationException($"[Setup] Missing {MobileRpAssetPath}.");

            var serialized = new SerializedObject(asset);
            SerializedProperty shadows = serialized.FindProperty("m_MainLightShadowsSupported");
            if (!shadows.boolValue) return;

            shadows.boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Setup] Main-light shadows off (PERF-03).");
        }

        /// <summary>
        /// One atlas for every UI sprite under Assets/Art/UI (the shape sprites and the line icons; the bar-label atlas and
        /// fonts aren't sprites): uncompressed, no mipmaps, no rotation or tight packing (the 9-slices keep their borders).
        /// </summary>
        static void EnsureUiAtlas()
        {
            if (EditorSettings.spritePackerMode != SpritePackerMode.SpriteAtlasV2)
            {
                EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
                Debug.Log("[Setup] Sprite Packer mode: Sprite Atlas V2.");
            }

            if (!File.Exists(UiAtlasPath))
            {
                var asset = new SpriteAtlasAsset();
                asset.Add(new[] { AssetDatabase.LoadAssetAtPath<Object>(UiFolder) });
                SpriteAtlasAsset.Save(asset, UiAtlasPath);
                AssetDatabase.ImportAsset(UiAtlasPath, ImportAssetOptions.ForceSynchronousImport);
                Debug.Log($"[Setup] Created {UiAtlasPath}.");
            }

            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(UiAtlasPath);
            bool changed = false;
            SpriteAtlasPackingSettings packing = importer.packingSettings;
            if (packing.enableRotation || packing.enableTightPacking || packing.padding != 4)
            {
                packing.enableRotation = false;
                packing.enableTightPacking = false;
                packing.padding = 4;
                importer.packingSettings = packing;
                changed = true;
            }

            SpriteAtlasTextureSettings texture = importer.textureSettings;
            if (texture.generateMipMaps || texture.readable || !texture.sRGB || texture.filterMode != FilterMode.Bilinear)
            {
                texture.generateMipMaps = false;
                texture.readable = false;
                texture.sRGB = true;
                texture.filterMode = FilterMode.Bilinear;
                importer.textureSettings = texture;
                changed = true;
            }

            TextureImporterPlatformSettings android = importer.GetPlatformSettings("Android");
            if (!android.overridden || android.format != TextureImporterFormat.RGBA32 || android.maxTextureSize != 2048)
            {
                android.overridden = true;
                android.format = TextureImporterFormat.RGBA32;
                android.maxTextureSize = 2048;
                importer.SetPlatformSettings(android);
                changed = true;
            }

            if (!importer.includeInBuild)
            {
                importer.includeInBuild = true;
                changed = true;
            }

            if (changed) importer.SaveAndReimport();
            SpriteAtlasUtility.PackAtlases(new[] { AssetDatabase.LoadAssetAtPath<SpriteAtlas>(UiAtlasPath) }, EditorUserBuildSettings.activeBuildTarget);
        }

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupProject.BootstrapScenePath);

            // Load assets only now: opening a scene in Single mode unloads unreferenced assets.
            var performance = AssetDatabase.LoadAssetAtPath<PerformanceConfig>(ConfigFolder + "/PerformanceConfig.asset");
            var strike = AssetDatabase.LoadAssetAtPath<StrikeConfig>(ConfigFolder + "/StrikeConfig.asset");

            VoicePool voices = SetupUtils.EnsureRootObject(scene, "Audio").GetComponent<VoicePool>();
            if (voices == null) throw new InvalidOperationException("[Setup] Run SetupInstrument first: no VoicePool.");

            GameObject tools = SetupUtils.EnsureRootObject(scene, "DevTools");
            FrameTimeLogger logger = SetupUtils.EnsureComponent<FrameTimeLogger>(tools);
            SetupUtils.Wire(logger, "_config", performance);

            LatencyProbe probe = SetupUtils.EnsureComponent<LatencyProbe>(tools);
            SetupUtils.Wire(probe, "_config", performance);
            SetupUtils.Wire(probe, "_voices", voices);

            DevExperiments experiments = SetupUtils.EnsureComponent<DevExperiments>(tools);
            SetupUtils.Wire(experiments, "_strike", strike);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
