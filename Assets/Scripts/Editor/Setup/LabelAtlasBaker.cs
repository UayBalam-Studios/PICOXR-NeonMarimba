using System.IO;
using TMPro;
using UayBalam.NeonMarimba.Instrument;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Bakes the note-label atlas (GM-28, restyled in Phase 9): the 25 label strings (LabelAtlasLayout: 12 letter names,
    /// 12 solfège names, then "Si" for Spanish and Chinese, UI-18) in Chakra Petch Bold, one per 128 px cell of a 1024 × 512 image, cap height
    /// LabelAtlasLayout.CapHeightFraction of the cell (wider labels shrink to fit), each with a rounded underline below
    /// it (the mockup). Red holds the glyphs, green the underline (NM_BarLabels draws it in the bar's note colour), alpha
    /// both. Glyphs come from a temporary dynamic TMP font asset and are composed on the CPU, so it works in batch mode
    /// without a graphics device and writes the same file every time. Saved as Art/UI/LabelAtlas.png (moved from the
    /// Phase 6 placeholder, keeping its GUID), linear and uncompressed without mipmaps; the importer's userData records
    /// the bake's Version.
    /// </summary>
    public static class LabelAtlasBaker
    {
        public const string AtlasPath = "Assets/Art/UI/LabelAtlas.png";
        const string PlaceholderPath = "Assets/Art/UI/PH_LabelAtlas.png";
        const string FontPath = "Assets/Art/UI/Fonts/ChakraPetch-Bold.ttf";
        const string Version = "chakra-petch-underline-si-2";
        const int SamplingPointSize = 96;
        const int Padding = 4;

        // The underline, in cell fractions: its width, thickness, and center below the baseline.
        const float UnderlineWidth = 0.46f;
        const float UnderlineThickness = 0.05f;
        const float UnderlineDrop = 0.12f;

        [MenuItem("Tools/NeonMarimba/Setup/Phase 9 - Bake Label Atlas")]
        public static void Bake()
        {
            MigratePlaceholder();
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null)
            {
                Debug.LogError($"[Setup] Label atlas: no font at {FontPath}.");
                return;
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font, SamplingPointSize, Padding, GlyphRenderMode.SMOOTH, 1024, 1024);
            if (fontAsset == null)
            {
                Debug.LogError("[Setup] Label atlas: couldn't create a dynamic font asset.");
                return;
            }

            try
            {
                string characters = AllCharacters();
                if (!fontAsset.TryAddCharacters(characters, out string missing)) Debug.LogWarning($"[Setup] Label atlas: missing glyphs '{missing}'.");

                Texture2D source = fontAsset.atlasTexture;
                Color32[] sourcePixels = source.GetPixels32();
                var glyphs = new float[LabelAtlasLayout.Width * LabelAtlasLayout.Height];
                var underlines = new float[glyphs.Length];
                for (int cell = 0; cell < LabelAtlasLayout.LabelCount; cell++)
                {
                    float baseline = DrawLabel(fontAsset, sourcePixels, source.width, source.height, LabelAtlasLayout.Text(cell),
                        LabelAtlasLayout.CellPixelRect(cell), glyphs);
                    DrawUnderline(LabelAtlasLayout.CellPixelRect(cell), baseline, underlines);
                }

                Write(glyphs, underlines);
            }
            finally
            {
                Object.DestroyImmediate(fontAsset.atlasTexture);
                if (fontAsset.material != null) Object.DestroyImmediate(fontAsset.material);
                Object.DestroyImmediate(fontAsset);
            }

            Import();
            Debug.Log($"[Setup] Baked {AtlasPath}.");
        }

        public static void BakeIfMissing()
        {
            MigratePlaceholder();
            if (!File.Exists(AtlasPath)) Bake();
        }

        /// <summary>Bakes when the atlas is missing or was baked by an older version (Phase 9 restyle).</summary>
        public static void EnsureCurrent()
        {
            MigratePlaceholder();
            var importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
            if (importer == null || importer.userData != Version) Bake();
        }

        /// <summary>Moves the Phase 6 placeholder atlas to its final path once, so materials keep their reference.</summary>
        static void MigratePlaceholder()
        {
            if (File.Exists(AtlasPath) || !File.Exists(PlaceholderPath)) return;

            string error = AssetDatabase.MoveAsset(PlaceholderPath, AtlasPath);
            if (!string.IsNullOrEmpty(error)) Debug.LogError($"[Setup] Label atlas: {error}");
        }

        static string AllCharacters()
        {
            var unique = new System.Text.StringBuilder();
            for (int cell = 0; cell < LabelAtlasLayout.LabelCount; cell++)
            {
                foreach (char c in LabelAtlasLayout.Text(cell))
                {
                    if (unique.ToString().IndexOf(c) < 0) unique.Append(c);
                }
            }

            return unique.ToString();
        }

        /// <summary>
        /// Lays <paramref name="text"/> out on one baseline, centered in <paramref name="cell"/>, scaled to the cap height;
        /// the glyphs and their underline are centered together. Returns the baseline's y.
        /// </summary>
        static float DrawLabel(TMP_FontAsset font, Color32[] source, int sourceWidth, int sourceHeight, string text, RectInt cell, float[] alpha)
        {
            float capLine = font.faceInfo.capLine;
            float scale = LabelAtlasLayout.CapHeightFraction * LabelAtlasLayout.CellPixels / capLine;

            // Ink extent of the string at scale 1, from the first glyph's left bearing to the last glyph's right edge.
            float advance = 0f;
            float inkLeft = float.MaxValue;
            float inkRight = float.MinValue;
            foreach (char c in text)
            {
                GlyphMetrics m = font.characterLookupTable[c].glyph.metrics;
                inkLeft = Mathf.Min(inkLeft, advance + m.horizontalBearingX);
                inkRight = Mathf.Max(inkRight, advance + m.horizontalBearingX + m.width);
                advance += m.horizontalAdvance;
            }

            float maxWidth = LabelAtlasLayout.MaxWidthFraction * LabelAtlasLayout.CellPixels;
            if ((inkRight - inkLeft) * scale > maxWidth) scale = maxWidth / (inkRight - inkLeft);

            float block = LabelAtlasLayout.CapHeightFraction * LabelAtlasLayout.CellPixels;
            float drop = (UnderlineDrop + UnderlineThickness * 0.5f) * LabelAtlasLayout.CellPixels;
            float originX = cell.x + (cell.width - (inkRight - inkLeft) * scale) * 0.5f - inkLeft * scale;
            float baselineY = cell.y + (cell.height - block - drop) * 0.5f + drop;
            float pen = 0f;
            foreach (char c in text)
            {
                Glyph glyph = font.characterLookupTable[c].glyph;
                GlyphMetrics m = glyph.metrics;
                GlyphRect rect = glyph.glyphRect;
                float left = originX + (pen + m.horizontalBearingX) * scale;
                float bottom = baselineY + (m.horizontalBearingY - m.height) * scale;
                BlitScaled(source, sourceWidth, sourceHeight, rect, left, bottom, scale, cell, alpha);
                pen += m.horizontalAdvance;
            }

            return baselineY;
        }

        /// <summary>A rounded bar under the label (antialiased coverage).</summary>
        static void DrawUnderline(RectInt cell, float baseline, float[] alpha)
        {
            float size = LabelAtlasLayout.CellPixels;
            float halfWidth = UnderlineWidth * size * 0.5f;
            float radius = UnderlineThickness * size * 0.5f;
            float cx = cell.x + cell.width * 0.5f;
            float cy = baseline - UnderlineDrop * size;
            for (int y = cell.yMin; y < cell.yMax; y++)
            {
                for (int x = cell.xMin; x < cell.xMax; x++)
                {
                    // Distance to the capsule's center segment, minus its radius.
                    float dx = Mathf.Max(Mathf.Abs(x + 0.5f - cx) - (halfWidth - radius), 0f);
                    float dy = y + 0.5f - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    float a = Mathf.Clamp01(0.5f - d);
                    int index = y * LabelAtlasLayout.Width + x;
                    if (a > alpha[index]) alpha[index] = a;
                }
            }
        }

        /// <summary>Draws one glyph bitmap scaled by <paramref name="scale"/> (bilinear), keeping the brighter alpha.</summary>
        static void BlitScaled(Color32[] source, int sourceWidth, int sourceHeight, GlyphRect rect, float left, float bottom, float scale,
            RectInt cell, float[] alpha)
        {
            int x0 = Mathf.Max(cell.xMin, Mathf.FloorToInt(left));
            int x1 = Mathf.Min(cell.xMax, Mathf.CeilToInt(left + rect.width * scale));
            int y0 = Mathf.Max(cell.yMin, Mathf.FloorToInt(bottom));
            int y1 = Mathf.Min(cell.yMax, Mathf.CeilToInt(bottom + rect.height * scale));
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    float u = (x + 0.5f - left) / scale - 0.5f;
                    float v = (y + 0.5f - bottom) / scale - 0.5f;
                    float a = Sample(source, sourceWidth, sourceHeight, rect, u, v);
                    int index = y * LabelAtlasLayout.Width + x;
                    if (a > alpha[index]) alpha[index] = a;
                }
            }
        }

        static float Sample(Color32[] source, int width, int height, GlyphRect rect, float u, float v)
        {
            int ix = Mathf.FloorToInt(u);
            int iy = Mathf.FloorToInt(v);
            float fx = u - ix;
            float fy = v - iy;
            float a00 = Texel(source, width, height, rect, ix, iy);
            float a10 = Texel(source, width, height, rect, ix + 1, iy);
            float a01 = Texel(source, width, height, rect, ix, iy + 1);
            float a11 = Texel(source, width, height, rect, ix + 1, iy + 1);
            return Mathf.Lerp(Mathf.Lerp(a00, a10, fx), Mathf.Lerp(a01, a11, fx), fy);
        }

        /// <summary>A glyph texel's alpha; outside the glyph's rectangle it's transparent.</summary>
        static float Texel(Color32[] source, int width, int height, GlyphRect rect, int x, int y)
        {
            if (x < 0 || y < 0 || x >= rect.width || y >= rect.height) return 0f;

            int sx = rect.x + x;
            int sy = rect.y + y;
            if (sx >= width || sy >= height) return 0f;

            return source[sy * width + sx].a / 255f;
        }

        static void Write(float[] glyphs, float[] underlines)
        {
            var texture = new Texture2D(LabelAtlasLayout.Width, LabelAtlasLayout.Height, TextureFormat.RGBA32, false, true);
            var pixels = new Color32[glyphs.Length];
            for (int i = 0; i < glyphs.Length; i++)
            {
                byte glyph = (byte)Mathf.RoundToInt(Mathf.Clamp01(glyphs[i]) * 255f);
                byte underline = (byte)Mathf.RoundToInt(Mathf.Clamp01(underlines[i]) * 255f);
                pixels[i] = new Color32(glyph, underline, 0, (byte)Mathf.Max(glyph, underline));
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(AtlasPath));
            File.WriteAllBytes(AtlasPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);
        }

        static void Import()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.userData = Version;
            importer.SaveAndReimport();
        }
    }
}
