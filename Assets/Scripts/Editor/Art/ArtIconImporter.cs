using System;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Import settings for the UI line icons under Assets/Art/UI/Icons (UI-11, rendered by kit/UI/LineIcons.py): white
    /// sprites with alpha, mipmapped (they're drawn at a quarter of their 96 px), clamped, ASTC 4×4 on Android.
    /// </summary>
    public sealed class ArtIconImporter : AssetPostprocessor
    {
        public const string IconsFolder = "Assets/Art/UI/Icons/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(IconsFolder, StringComparison.Ordinal)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = 128,
                format = TextureImporterFormat.ASTC_4x4,
                compressionQuality = 50,
            });
        }
    }
}
