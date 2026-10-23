using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Import settings for the baked maps under Assets/Art/Textures (PRD 5.5, 5.7), by file suffix: _Albedo is sRGB
    /// colour; _Normal a normal map; _ORM (occlusion, roughness, metallic) and _Emissive (a mask) are linear data. All
    /// mipmapped, repeat-wrapped, at their exported size, ASTC on Android: 4×4 for normals and emissive masks (thin bright
    /// shapes show 6×6 blocks), 6×6 for albedo and ORM.
    /// </summary>
    public sealed class ArtTextureImporter : AssetPostprocessor
    {
        public const string TexturesFolder = "Assets/Art/Textures/";
        const int MaxSize = 2048;

        public enum MapKind
        {
            Albedo,
            Normal,
            Orm,
            Emissive,
            Unknown,
        }

        public static MapKind KindOf(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (name.EndsWith("_Albedo", StringComparison.Ordinal)) return MapKind.Albedo;
            if (name.EndsWith("_Normal", StringComparison.Ordinal)) return MapKind.Normal;
            if (name.EndsWith("_ORM", StringComparison.Ordinal)) return MapKind.Orm;
            return name.EndsWith("_Emissive", StringComparison.Ordinal) ? MapKind.Emissive : MapKind.Unknown;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(TexturesFolder, StringComparison.Ordinal)) return;

            MapKind kind = KindOf(assetPath);
            if (kind == MapKind.Unknown)
            {
                Debug.LogWarning($"[Art] {assetPath}: unknown map suffix (expected _Albedo, _Normal, _ORM or _Emissive).");
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = kind == MapKind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = kind == MapKind.Albedo;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 2;
            importer.maxTextureSize = MaxSize;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = MaxSize,
                format = kind == MapKind.Normal || kind == MapKind.Emissive ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6,
                compressionQuality = 50,
            });
        }
    }
}
