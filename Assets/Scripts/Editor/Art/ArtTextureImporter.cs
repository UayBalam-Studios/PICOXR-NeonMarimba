using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Import settings for the baked maps under Assets/Art/Textures (PRD 5.5, 5.7), by file suffix: _Albedo is sRGB
    /// colour; _AlbedoA the same with coverage in alpha (alpha-tested leaves and impostor cards: mipmaps keep their
    /// coverage); _Normal a normal map; _ORM (occlusion, roughness, metallic) and _Emissive (a mask) are linear data;
    /// _Sky an equirectangular sky map (sRGB, no mipmaps: the sky samples mip 0, so the azimuth seam can't show); _Zones
    /// four emissive masks in r, g, b, a (linear data with alpha, NM_Lit _NM_ZONES, GM-30). All others mipmapped and
    /// repeat-wrapped, at their exported size, ASTC on Android: 4×4 for normals, emissive masks and zones (thin bright
    /// shapes show 6×6 blocks) and coverage, 6×6 for albedo, ORM and the sky.
    /// </summary>
    public sealed class ArtTextureImporter : AssetPostprocessor
    {
        public const string TexturesFolder = "Assets/Art/Textures/";
        const int MaxSize = 2048;
        const int SkyMaxSize = 4096;

        public enum MapKind
        {
            Albedo,
            AlbedoAlpha,
            Normal,
            Orm,
            Emissive,
            Sky,
            Zones,
            Unknown,
        }

        public static MapKind KindOf(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (name.EndsWith("_Albedo", StringComparison.Ordinal)) return MapKind.Albedo;
            if (name.EndsWith("_AlbedoA", StringComparison.Ordinal)) return MapKind.AlbedoAlpha;
            if (name.EndsWith("_Sky", StringComparison.Ordinal)) return MapKind.Sky;
            if (name.EndsWith("_Normal", StringComparison.Ordinal)) return MapKind.Normal;
            if (name.EndsWith("_ORM", StringComparison.Ordinal)) return MapKind.Orm;
            if (name.EndsWith("_Zones", StringComparison.Ordinal)) return MapKind.Zones;
            return name.EndsWith("_Emissive", StringComparison.Ordinal) ? MapKind.Emissive : MapKind.Unknown;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(TexturesFolder, StringComparison.Ordinal)) return;

            MapKind kind = KindOf(assetPath);
            if (kind == MapKind.Unknown)
            {
                Debug.LogWarning($"[Art] {assetPath}: unknown map suffix (expected _Albedo, _AlbedoA, _Normal, _ORM, _Emissive, _Zones or _Sky).");
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = kind == MapKind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = kind == MapKind.Albedo || kind == MapKind.AlbedoAlpha || kind == MapKind.Sky;
            // A sky map's alpha is where NM_Sky's layered stars show (the Kiosco realism feature).
            importer.alphaSource = kind == MapKind.AlbedoAlpha || kind == MapKind.Zones || kind == MapKind.Sky
                ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = kind == MapKind.AlbedoAlpha;
            importer.mipmapEnabled = kind != MapKind.Sky;
            importer.mipMapsPreserveCoverage = kind == MapKind.AlbedoAlpha;
            importer.alphaTestReferenceValue = 0.5f;
            importer.wrapMode = TextureWrapMode.Repeat;
            if (kind == MapKind.Sky) importer.wrapModeV = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 2;
            // A sky spans the whole sphere: up to 4096 wide (no mipmaps, ASTC 6×6: under 4 MB).
            int size = kind == MapKind.Sky ? SkyMaxSize : MaxSize;
            importer.maxTextureSize = size;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = size,
                format = kind == MapKind.Normal || kind == MapKind.Emissive || kind == MapKind.AlbedoAlpha || kind == MapKind.Zones
                    ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6,
                compressionQuality = 50,
            });
        }
    }
}
