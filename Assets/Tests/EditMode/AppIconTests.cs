using System.IO;
using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Setup;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>The app icon (store art rendered from the game by AppIconRenderer): its exports, import settings and Player Settings.</summary>
    public class AppIconTests
    {
        const string StoreFolder = "Assets/Art/Store";

        [Test]
        public void DefaultIcon_IsThe1024Master_Opaque()
        {
            Texture2D[] icons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            Assert.AreEqual(1, icons.Length);
            Assert.AreEqual(AppIconSetup.MasterPath, AssetDatabase.GetAssetPath(icons[0]));
            Assert.AreEqual(1024, icons[0].width);
            Assert.AreEqual(1024, icons[0].height);
            AssertOpaque(AppIconSetup.MasterPath);
        }

        [Test]
        public void AndroidAdaptive_EverySlotHasTheExportDrawnAtItsSize()
        {
            PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            Assert.IsNotEmpty(slots);
            string[] layers = AppIconSetup.AdaptiveLayers;
            foreach (PlatformIcon slot in slots)
            {
                Assert.AreEqual(layers.Length, slot.maxLayerCount, "adaptive layers");
                for (int layer = 0; layer < layers.Length; layer++)
                {
                    Texture2D texture = slot.GetTexture(layer);
                    string where = $"adaptive {slot.width} px, layer {layer}";
                    Assert.IsNotNull(texture, where);
                    Assert.AreEqual(AppIconSetup.ExportPath(layers[layer], slot.width), AssetDatabase.GetAssetPath(texture), where);
                    Assert.AreEqual(slot.width, texture.width, where);
                    Assert.AreEqual(slot.height, texture.height, where);
                }
            }
        }

        [Test]
        public void Exports_ImportUncompressed_AtTheirExportedSize()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { StoreFolder });
            Assert.AreEqual(1 + 2 * AppIconRenderer.AdaptiveSizes.Length, guids.Length, "the master and both adaptive layers at every size");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(TextureImporterNPOTScale.None, importer.npotScale, path);
                Assert.IsFalse(importer.mipmapEnabled, path);
                Assert.IsTrue(importer.sRGBTexture, path);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, path);
                TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                Assert.IsTrue(android.overridden, path);
                Assert.AreEqual(TextureImporterFormat.RGBA32, android.format, path);
            }
        }

        [Test]
        public void AdaptiveBackground_Opaque()
        {
            foreach (PlatformIcon slot in PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive))
                AssertOpaque(AppIconSetup.ExportPath(AppIconSetup.AdaptiveLayers[0], slot.width));
        }

        /// <summary>The icon is one rendered scene, so it is all background: the foreground layer is clear, and launchers
        /// mask and move the scene as one picture.</summary>
        [Test]
        public void AdaptiveForeground_Clear()
        {
            foreach (PlatformIcon slot in PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive))
            {
                Texture2D fore = Load(AppIconSetup.ExportPath(AppIconSetup.AdaptiveLayers[1], slot.width));
                try
                {
                    byte most = 0;
                    foreach (Color32 pixel in fore.GetPixels32()) most = pixel.a > most ? pixel.a : most;
                    Assert.AreEqual(0, most, $"{fore.width} px foreground");
                }
                finally
                {
                    Object.DestroyImmediate(fore);
                }
            }
        }

        /// <summary>The adaptive background widens the master's view so the master's frame fills the shown middle 72 of
        /// the layer's 108 dp: launchers show what the store shows.</summary>
        [Test]
        public void AdaptiveFov_PutsTheMastersFrameInTheShownMiddle()
        {
            float fov = AppIconRenderer.Icon.Fov;
            float wide = AppIconRenderer.AdaptiveFov(fov);
            float ratio = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(wide * 0.5f * Mathf.Deg2Rad);
            Assert.AreEqual(72f / 108f, ratio, 1e-4f);
        }

        static Texture2D Load(string path)
        {
            var texture = new Texture2D(2, 2);
            Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(Path.GetFullPath(path))), path);
            return texture;
        }

        static void AssertOpaque(string path)
        {
            Texture2D texture = Load(path);
            try
            {
                int clear = 0;
                foreach (Color32 pixel in texture.GetPixels32()) clear += pixel.a < 255 ? 1 : 0;
                Assert.AreEqual(0, clear, $"{path}: pixels not opaque");
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
