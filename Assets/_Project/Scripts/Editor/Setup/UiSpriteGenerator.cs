using System.IO;
using UayBalam.NeonMarimba.UI;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Generates the UI's shape sprites (UI-11): PH_UI_Rounded, a white 256 px 9-slice rounded rectangle with a 128 px
    /// radius and 128 px borders (PPU 100; Image.pixelsPerUnitMultiplier = 128 / radius mm sets any radius), and
    /// PH_UI_Ring, a white ring for radial fills. Edges are antialiased over one pixel. Deterministic.
    /// </summary>
    public static class UiSpriteGenerator
    {
        public const string Folder = "Assets/_Project/Art/UI";
        public const string RoundedPath = Folder + "/PH_UI_Rounded.png";
        public const string RingPath = Folder + "/PH_UI_Ring.png";

        const int Size = 256;
        const float RingThickness = 22f;

        [MenuItem("Tools/NeonMarimba/Setup/Phase 6 - Generate UI Sprites")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            float radius = UITheme.SpriteRadiusPixels;
            Write(RoundedPath, d => Mathf.Clamp01(radius - d + 0.5f));
            Write(RingPath, d => Mathf.Clamp01(Mathf.Min(radius - d, d - (radius - RingThickness)) + 0.5f));
            Import(RoundedPath, new Vector4(radius, radius, radius, radius));
            Import(RingPath, Vector4.zero);
            Debug.Log($"[Setup] Generated the UI sprites in {Folder}.");
        }

        public static void GenerateIfMissing()
        {
            if (!File.Exists(RoundedPath) || !File.Exists(RingPath)) Run();
        }

        /// <summary>White pixels whose alpha is <paramref name="alphaAt"/>(distance from the center).</summary>
        static void Write(string path, System.Func<float, float> alphaAt)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixels = new Color32[Size * Size];
            float center = Size * 0.5f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(center, center));
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alphaAt(d) * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        static void Import(string path, Vector4 border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
