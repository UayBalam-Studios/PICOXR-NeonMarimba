using System;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Import settings for the store art under Assets/Art/Store (the app icon, exported by kit/Store/AppIcon.py at every
    /// size Android asks for): sRGB colour with the file's alpha, at exactly its exported size (no power-of-two
    /// rescale: 81, 162 and 324 px are slot sizes), no mipmaps, clamped, uncompressed everywhere, so the icons Unity
    /// writes into the APK are the exported pixels.
    /// </summary>
    public sealed class ArtStoreImporter : AssetPostprocessor
    {
        public const string StoreFolder = "Assets/Art/Store/";
        const int MaxSize = 2048;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(StoreFolder, StringComparison.Ordinal)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = MaxSize;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = MaxSize,
                format = TextureImporterFormat.RGBA32,
            });
        }
    }
}
