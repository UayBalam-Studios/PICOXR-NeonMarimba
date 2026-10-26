using System;
using System.IO;
using UayBalam.NeonMarimba.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Generates the UI's shape sprites (UI-11), white with antialiased alpha, deterministic:
    /// - UI_Chamfer4 / UI_Chamfer2: 128 px 9-slices with 32 px chamfers on all four corners, or on the top-left and
    ///   bottom-right only (buttons); UI_Chamfer4Line / UI_Chamfer2Line: their 8 px outlines (a quarter of the chamfer).
    ///   Image.pixelsPerUnitMultiplier = 32 / chamfer units sets any chamfer.
    /// - UI_Glow / UI_Glow2: hollow 9-slices whose 48 px band fades out around a Chamfer4 / Chamfer2 shape (6- and
    ///   12-unit corners at the theme's 20-unit glow), clear inside it; drawn with fillCenter off, the rect grown by the
    ///   glow size. Their borders reach past the corner cuts, so the glow hugs the chamfers.
    /// - UI_Rounded: a 256 px rounded rectangle with a 128 px radius (knobs, tracks); UI_Ring: a ring; UI_White: a
    ///   plain 4 px square for filled images (meters).
    /// - UI_RoundLine: a 256 px circle outline 8 px wide (3 units on the looper's 96-unit REC, UI-08); UI_GlowRound: the
    ///   REC's hollow glow, drawn at 96 + 2 × GlowSize units: clear inside the circle, fading out over the band.
    /// The Phase 6 PH_UI_Rounded and PH_UI_Ring are renamed in place (same GUIDs).
    /// </summary>
    public static class UiSpriteGenerator
    {
        public const string Folder = "Assets/Art/UI";
        public const string Chamfer4Path = Folder + "/UI_Chamfer4.png";
        public const string Chamfer4LinePath = Folder + "/UI_Chamfer4Line.png";
        public const string Chamfer2Path = Folder + "/UI_Chamfer2.png";
        public const string Chamfer2LinePath = Folder + "/UI_Chamfer2Line.png";
        public const string GlowPath = Folder + "/UI_Glow.png";
        public const string Glow2Path = Folder + "/UI_Glow2.png";
        public const string RoundedPath = Folder + "/UI_Rounded.png";
        public const string RingPath = Folder + "/UI_Ring.png";
        public const string WhitePath = Folder + "/UI_White.png";
        public const string RoundLinePath = Folder + "/UI_RoundLine.png";
        public const string GlowRoundPath = Folder + "/UI_GlowRound.png";

        /// <summary>The REC diameter UI_GlowRound and UI_RoundLine are drawn for (canvas units, UI-08).</summary>
        public const float RoundButtonUnits = 96f;

        const string LegacyRoundedPath = Folder + "/PH_UI_Rounded.png";
        const string LegacyRingPath = Folder + "/PH_UI_Ring.png";
        const int ChamferSize = 128;
        const int GlowSize4 = 160;
        const int GlowBorder4 = 64;
        const int GlowSize2 = 192;
        const int GlowBorder2 = 80;
        const int RoundSize = 256;
        const float RingThickness = 22f;
        const float RoundLineThickness = 8f;

        static readonly string[] AllPaths =
        {
            Chamfer4Path, Chamfer4LinePath, Chamfer2Path, Chamfer2LinePath, GlowPath, Glow2Path, RoundedPath, RingPath, WhitePath, RoundLinePath,
            GlowRoundPath,
        };

        [MenuItem("Tools/NeonMarimba/Setup/Phase 8 - Generate UI Sprites")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            float c = UITheme.SpriteChamferPixels;
            float line = c * 0.25f;
            Write(Chamfer4Path, ChamferSize, (x, y) => Coverage(Chamfer4(x, y, c)));
            Write(Chamfer4LinePath, ChamferSize, (x, y) => Outline(Chamfer4(x, y, c), line));
            Write(Chamfer2Path, ChamferSize, (x, y) => Coverage(Chamfer2(x, y, c)));
            Write(Chamfer2LinePath, ChamferSize, (x, y) => Outline(Chamfer2(x, y, c), line));
            // Glow corners: the theme's 6- and 12-unit chamfers at its 20-unit glow, in glow pixels (48 px = 20 units).
            float glow = UITheme.SpriteGlowPixels;
            Write(GlowPath, GlowSize4, (x, y) => Glow(x, y, GlowSize4, glow * 6f / 20f, true));
            Write(Glow2Path, GlowSize2, (x, y) => Glow(x, y, GlowSize2, glow * 12f / 20f, false));
            Import(Chamfer4Path, Vector4.one * c);
            Import(Chamfer4LinePath, Vector4.one * c);
            Import(Chamfer2Path, Vector4.one * c);
            Import(Chamfer2LinePath, Vector4.one * c);
            Import(GlowPath, Vector4.one * GlowBorder4);
            Import(Glow2Path, Vector4.one * GlowBorder2);

            float radius = UITheme.SpriteRadiusPixels;
            float center = RoundSize * 0.5f;
            Write(RoundedPath, RoundSize, (x, y) => Mathf.Clamp01(radius - Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) + 0.5f));
            Write(RingPath, RoundSize, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                return Mathf.Clamp01(Mathf.Min(radius - d, d - (radius - RingThickness)) + 0.5f);
            });
            Import(RoundedPath, Vector4.one * radius);
            Import(RingPath, Vector4.zero);
            Write(WhitePath, 4, (x, y) => 1f);
            Import(WhitePath, Vector4.zero);

            Write(RoundLinePath, RoundSize, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                return Mathf.Clamp01(Mathf.Min(radius - d, d - (radius - RoundLineThickness)) + 0.5f);
            });
            Import(RoundLinePath, Vector4.zero);

            // The circle fills RoundButtonUnits of the sprite's RoundButtonUnits + 2 × 20 (the theme's glow) units.
            float inner = radius * RoundButtonUnits / (RoundButtonUnits + 40f);
            Write(GlowRoundPath, RoundSize, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) - inner;
                if (d <= 0f) return 0f;

                float t = Mathf.Clamp01(d / (radius - inner));
                return Mathf.Clamp01(d + 0.5f) * (1f - t) * (1f - t) * Mathf.Exp(-2f * t * t);
            });
            Import(GlowRoundPath, Vector4.zero);
            Debug.Log($"[Setup] Generated the UI sprites in {Folder}.");
        }

        /// <summary>Renames the Phase 6 sprites (keeping their GUIDs); if any sprite is missing, generates them all (the output is deterministic).</summary>
        public static void GenerateIfMissing()
        {
            Rename(LegacyRoundedPath, RoundedPath);
            Rename(LegacyRingPath, RingPath);
            foreach (string path in AllPaths)
            {
                if (File.Exists(path)) continue;

                Run();
                return;
            }
        }

        static void Rename(string from, string to)
        {
            if (!File.Exists(from) || File.Exists(to)) return;

            string error = AssetDatabase.MoveAsset(from, to);
            if (!string.IsNullOrEmpty(error)) Debug.LogError($"[Setup] Couldn't rename {from}: {error}");
        }

        /// <summary>Signed distance (px, negative inside) to the square with all four corners cut by <paramref name="c"/>.</summary>
        static float Chamfer4(float x, float y, float c)
        {
            float s = ChamferSize;
            float d = Box(x, y, s);
            d = Mathf.Max(d, (-x + y - (s - c)) * Inv2); // top-left
            d = Mathf.Max(d, (x + y - (2f * s - c)) * Inv2); // top-right
            d = Mathf.Max(d, (x - y - (s - c)) * Inv2); // bottom-right
            return Mathf.Max(d, (-x - y + c) * Inv2); // bottom-left
        }

        /// <summary>Signed distance to the square with only the top-left and bottom-right corners cut.</summary>
        static float Chamfer2(float x, float y, float c)
        {
            float s = ChamferSize;
            float d = Box(x, y, s);
            d = Mathf.Max(d, (-x + y - (s - c)) * Inv2);
            return Mathf.Max(d, (x - y - (s - c)) * Inv2);
        }

        static readonly float Inv2 = 1f / Mathf.Sqrt(2f);

        static float Box(float x, float y, float s) => Mathf.Max(Mathf.Max(-x, x - s), Mathf.Max(-y, y - s));

        static float Coverage(float distance) => Mathf.Clamp01(0.5f - distance);

        /// <summary>The band between the edge and <paramref name="width"/> inside it.</summary>
        static float Outline(float distance, float width) => Coverage(distance) - Coverage(distance + width);

        /// <summary>
        /// Clear inside the shape (a square inset by the falloff band, its corners cut by <paramref name="cut"/>: all four,
        /// or the top-left and bottom-right), fading over the band with the Euclidean distance from it.
        /// </summary>
        static float Glow(float x, float y, int size, float cut, bool allCorners)
        {
            float band = UITheme.SpriteGlowPixels;
            float lo = band;
            float hi = size - band;
            Vector2[] shape = allCorners
                ? new[] { V(lo + cut, lo), V(hi - cut, lo), V(hi, lo + cut), V(hi, hi - cut), V(hi - cut, hi), V(lo + cut, hi), V(lo, hi - cut), V(lo, lo + cut) }
                : new[] { V(lo, lo), V(hi - cut, lo), V(hi, lo + cut), V(hi, hi), V(lo + cut, hi), V(lo, hi - cut) };
            float d = OutsideDistance(new Vector2(x, y), shape);
            if (d <= 0f) return 0f;

            float t = Mathf.Clamp01(d / band);
            return Mathf.Clamp01(d + 0.5f) * (1f - t) * (1f - t) * Mathf.Exp(-2f * t * t);
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        /// <summary>The distance from <paramref name="p"/> to a convex counter-clockwise polygon; 0 inside it.</summary>
        static float OutsideDistance(Vector2 p, Vector2[] polygon)
        {
            bool inside = true;
            float best = float.MaxValue;
            for (int i = 0; i < polygon.Length; i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[(i + 1) % polygon.Length];
                Vector2 edge = b - a;
                if (edge.x * (p.y - a.y) - edge.y * (p.x - a.x) < 0f) inside = false;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, edge) / edge.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + edge * t));
            }

            return inside ? 0f : best;
        }

        /// <summary>White pixels whose alpha is <paramref name="alphaAt"/>(pixel center x, y).</summary>
        static void Write(string path, int size, Func<float, float, float> alphaAt)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = alphaAt(x + 0.5f, y + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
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
