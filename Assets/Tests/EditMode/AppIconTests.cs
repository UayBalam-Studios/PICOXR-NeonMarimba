using System.IO;
using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Setup;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>The app icon (store art, kit/Store/AppIcon.py): its exports, import settings and Player Settings.</summary>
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
        public void Android_EverySlotHasTheExportDrawnAtItsSize()
        {
            foreach ((PlatformIconKind kind, string[] layers) in AppIconSetup.AndroidKinds)
            {
                PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                Assert.IsNotEmpty(slots, kind.ToString());
                foreach (PlatformIcon slot in slots)
                {
                    Assert.AreEqual(layers.Length, slot.maxLayerCount, $"{kind} layers");
                    for (int layer = 0; layer < layers.Length; layer++)
                    {
                        Texture2D texture = slot.GetTexture(layer);
                        string where = $"{kind} {slot.width} px, layer {layer}";
                        Assert.IsNotNull(texture, where);
                        Assert.AreEqual(AppIconSetup.ExportPath(layers[layer], slot.width), AssetDatabase.GetAssetPath(texture), where);
                        Assert.AreEqual(slot.width, texture.width, where);
                        Assert.AreEqual(slot.height, texture.height, where);
                    }
                }
            }
        }

        [Test]
        public void Exports_ImportUncompressed_AtTheirExportedSize()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { StoreFolder });
            Assert.AreEqual(25, guids.Length, "the master and 24 Android exports");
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
        public void LegacyAndBackground_Opaque_RoundClearOutsideItsCircle()
        {
            foreach ((PlatformIconKind kind, string[] layers) in AppIconSetup.AndroidKinds)
            {
                foreach (PlatformIcon slot in PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind))
                {
                    if (layers[0] != "Round")
                    {
                        AssertOpaque(AppIconSetup.ExportPath(layers[0], slot.width));
                        continue;
                    }

                    Texture2D round = Load(AppIconSetup.ExportPath("Round", slot.width));
                    try
                    {
                        int n = round.width;
                        Assert.AreEqual(0, round.GetPixel(0, 0).a, 0.01f, "corner");
                        Assert.AreEqual(0, round.GetPixel(n - 1, n - 1).a, 0.01f, "corner");
                        Assert.AreEqual(1, round.GetPixel(n / 2, n / 2).a, 0.01f, "centre");
                        Assert.AreEqual(1, round.GetPixel(n / 2, 1).a, 0.01f, "the circle reaches the edge");
                    }
                    finally
                    {
                        Object.DestroyImmediate(round);
                    }
                }
            }
        }

        /// <summary>Android masks adaptive icons to any shape within the layer's middle 72 of 108 dp and guarantees only
        /// the middle 66 dp circle: the emblem's solid parts stay inside it, only its glow's faint tail outside.</summary>
        [Test]
        public void AdaptiveForeground_SolidOnlyInsideTheSafeZone()
        {
            foreach (PlatformIcon slot in PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive))
            {
                Texture2D fore = Load(AppIconSetup.ExportPath("AdaptiveFore", slot.width));
                try
                {
                    int n = fore.width;
                    float safe = n * 66f / 108f * 0.5f;
                    float shown = n * 72f / 108f * 0.5f;
                    Color32[] pixels = fore.GetPixels32();
                    float solidReach = 0f;
                    int solid = 0;
                    byte outside = 0;
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        float r = Vector2.Distance(new Vector2(i % n + 0.5f, i / n + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                        if (pixels[i].a >= 128)
                        {
                            solid++;
                            solidReach = Mathf.Max(solidReach, r);
                        }

                        if (r > shown && pixels[i].a > outside) outside = pixels[i].a;
                    }

                    Assert.Greater(solid, n * n / 10, $"{n} px: the emblem is there");
                    Assert.LessOrEqual(solidReach, safe + 1f, $"{n} px: the emblem's reach");
                    Assert.Greater(solidReach, safe * 0.9f, $"{n} px: the emblem fills the safe zone");
                    Assert.LessOrEqual(outside, 8, $"{n} px: the glow past the shown area");
                }
                finally
                {
                    Object.DestroyImmediate(fore);
                }
            }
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
