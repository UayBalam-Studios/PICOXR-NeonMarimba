using System.Linq;
using ByteDance.PICO.XR;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// PERF-03 / PERF-04 as built (Phase 12): the Android render settings the setup enforces — MSAA 4x, HDR off, render
    /// scale 1, the SRP Batcher, no depth or opaque texture, no realtime shadows, Vulkan only, multiview, fixed foveated
    /// rendering at Med — and the camera's post-processing off (the bloom experiment stays a development switch).
    /// </summary>
    public class PerformanceSettingsTests
    {
        [Test]
        public void Urp_MobileAsset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            Assert.AreEqual(4, asset.msaaSampleCount);
            Assert.IsFalse(asset.supportsHDR);
            Assert.AreEqual(1f, asset.renderScale);
            Assert.IsTrue(asset.useSRPBatcher);
            Assert.IsFalse(asset.supportsCameraDepthTexture);
            Assert.IsFalse(asset.supportsCameraOpaqueTexture);
            Assert.IsFalse(asset.supportsMainLightShadows, "PERF-03: no realtime shadows");
            Assert.IsFalse(asset.supportsAdditionalLightShadows);
        }

        [Test]
        public void Android_VulkanOnly_Multiview_FoveationMed()
        {
            CollectionAssert.AreEqual(new[] { GraphicsDeviceType.Vulkan }, PlayerSettings.GetGraphicsAPIs(BuildTarget.Android));

            var pico = AssetDatabase.FindAssets("t:PXR_Settings").Select(g => AssetDatabase.LoadAssetAtPath<PXR_Settings>(AssetDatabase.GUIDToAssetPath(g))).First();
            Assert.AreEqual(PXR_Settings.StereoRenderingModeAndroid.Multiview, pico.stereoRenderingModeAndroid);

            PXR_ProjectSetting project = PXR_ProjectSetting.GetProjectConfig();
            Assert.AreEqual(FoveationLevel.Med, project.foveationLevel, "PERF-04: fixed foveated rendering");
            Assert.IsFalse(project.enableETFR);
        }

        [Test]
        public void BloomExperiment_ProfileReady_VolumeOffInBootstrap()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Editor.Setup.SetupPhase12.BloomProfilePath);
            Assert.IsTrue(profile.TryGet(out Bloom bloom));
            Assert.AreEqual(0.9f, bloom.threshold.value);
            Assert.AreEqual(0.6f, bloom.intensity.value);
            Assert.IsFalse(bloom.highQualityFiltering.value);
            Assert.AreEqual(BloomDownscaleMode.Half, bloom.downscale.value);

            UnityEngine.SceneManagement.Scene scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                Editor.Setup.SetupPhase0.BootstrapScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                Volume volume = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Volume>(true)).Single(v => v.sharedProfile == profile);
                Assert.IsFalse(volume.enabled, "never on in a release build");
                foreach (Camera camera in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)))
                {
                    Assert.IsFalse(camera.GetUniversalAdditionalCameraData().renderPostProcessing, $"{camera.name}: post-processing off (PERF-04)");
                }
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
