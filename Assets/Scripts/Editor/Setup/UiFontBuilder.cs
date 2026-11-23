using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Builds the UI-11 TextMeshPro font assets from the OFL fonts in Assets/Art/UI/Fonts, once (delete one to rebuild
    /// it): Chakra Petch Bold and Medium and IBM Plex Mono Medium as static SDF assets with the glyphs the UI uses (Basic
    /// Latin, Latin-1 with the Spanish accents, and · – — ’ … › × ° ± ← ↑ → ↓). UI_Symbols SDF, from the project's
    /// Liberation Sans (OFL), holds the symbols those fonts may lack (♯ ↕ µ and the arrows) and is every font's fallback.
    /// Each atlas and material is saved inside its font asset.
    /// UI-18: Chinese replaces those faces with Noto Sans SC Bold and Medium (OFL), as static SDF assets holding the
    /// Latin set above plus every character of the string table's Chinese column, sampled at 40 px (VR text is 13–50
    /// units); <see cref="EnsureChinese"/> rebuilds one in place (same GUID) whenever the table uses a character it lacks
    /// or the sampling changed, in the smallest atlas that holds them all.
    /// </summary>
    public static class UiFontBuilder
    {
        public const string Folder = "Assets/Art/UI/Fonts";
        public const string TitlePath = Folder + "/UI_ChakraPetch-Bold SDF.asset";
        public const string BodyPath = Folder + "/UI_ChakraPetch-Medium SDF.asset";
        public const string MonoPath = Folder + "/UI_IBMPlexMono-Medium SDF.asset";
        public const string SymbolsPath = Folder + "/UI_Symbols SDF.asset";

        const string SymbolsSource = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        const int SamplingPointSize = 64;
        const int Padding = 6;
        const int AtlasSize = 1024;
        const int SymbolsAtlasSize = 256;
        const string Extras = "·–—‘’“”…‹›×÷°±←↑→↓";
        const string Symbols = "♯↕←↑→↓·×°µ";

        public const string ChineseTitlePath = Folder + "/UI_NotoSansSC-Bold SDF.asset";
        public const string ChineseBodyPath = Folder + "/UI_NotoSansSC-Medium SDF.asset";
        const string ChineseTitleSource = Folder + "/NotoSansSC-Bold.otf";
        const string ChineseBodySource = Folder + "/NotoSansSC-Medium.otf";
        const int ChineseSamplingPointSize = 40;
        const int ChinesePadding = 4;
        static readonly Vector2Int[] ChineseAtlasSizes = { new Vector2Int(1024, 1024), new Vector2Int(2048, 1024), new Vector2Int(2048, 2048) };

        [MenuItem("Tools/NeonMarimba/Setup/Phase 8 - Build UI Fonts")]
        public static void BuildIfMissing()
        {
            TMP_FontAsset symbols = Build(SymbolsSource, SymbolsPath, Symbols, null, SymbolsAtlasSize);
            Build(Folder + "/ChakraPetch-Bold.ttf", TitlePath, Characters(), symbols, AtlasSize);
            Build(Folder + "/ChakraPetch-Medium.ttf", BodyPath, Characters(), symbols, AtlasSize);
            Build(Folder + "/IBMPlexMono-Medium.ttf", MonoPath, Characters(), symbols, AtlasSize);
        }

        /// <summary>
        /// UI-18: the Chinese faces (title: Noto Sans SC Bold; body and mono: Medium) with the Latin set and
        /// <paramref name="tableCharacters"/>, each rebuilt only when it lacks one of them that its face has.
        /// </summary>
        public static void EnsureChinese(string tableCharacters, out TMP_FontAsset title, out TMP_FontAsset body)
        {
            TMP_FontAsset symbols = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SymbolsPath);
            string characters = Distinct(Characters() + tableCharacters);
            title = EnsureCovering(ChineseTitleSource, ChineseTitlePath, characters, symbols, AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitlePath));
            body = EnsureCovering(ChineseBodySource, ChineseBodyPath, characters, symbols, AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyPath));
        }

        static string Distinct(string text)
        {
            var seen = new System.Collections.Generic.HashSet<char>();
            var result = new System.Text.StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (c >= ' ' && seen.Add(c)) result.Append(c);
            }

            return result.ToString();
        }

        /// <summary>The asset at <paramref name="assetPath"/>, rebuilt over itself when it lacks a character its face has.</summary>
        /// <param name="metrics">The UI-11 face whose ascent, descent and line height (in ems) the asset takes, so a Chinese
        /// line fills the boxes built for Chakra Petch (Noto's own span 1.45 em).</param>
        static TMP_FontAsset EnsureCovering(string sourcePath, string assetPath, string characters, TMP_FontAsset fallback, TMP_FontAsset metrics)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            var font = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (font == null)
            {
                Debug.LogError($"[Setup] Font {sourcePath} is missing (UI-18: Noto Sans SC, docs/SETUP.md).");
                return existing;
            }

            string lacking = string.Empty;
            foreach (char c in characters)
            {
                if (existing == null || !existing.HasCharacter(c) && (fallback == null || !fallback.HasCharacter(c))) lacking += c;
            }

            if (existing != null && lacking.Length > 0) lacking = InFace(font, lacking);
            bool stale = existing != null && (Mathf.RoundToInt(existing.faceInfo.pointSize) != ChineseSamplingPointSize || existing.atlasPadding != ChinesePadding);
            if (existing != null && lacking.Length == 0 && !stale) return existing;

            string name = Path.GetFileNameWithoutExtension(assetPath);
            foreach (Vector2Int size in ChineseAtlasSizes)
            {
                TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, ChineseSamplingPointSize, ChinesePadding, GlyphRenderMode.SDFAA, size.x, size.y,
                    AtlasPopulationMode.Dynamic, false);
                asset.TryAddCharacters(characters, out string missing);
                string full = string.Empty;
                foreach (char c in missing ?? string.Empty)
                {
                    if (fallback == null || !fallback.HasCharacter(c)) full += c;
                }

                // Characters the face lacks stay missing in every size; anything else means this atlas is full.
                if (full.Length > 0 && InFace(font, full).Length > 0 && size != ChineseAtlasSizes[ChineseAtlasSizes.Length - 1])
                {
                    Object.DestroyImmediate(asset.atlasTextures[0]);
                    Object.DestroyImmediate(asset.material);
                    Object.DestroyImmediate(asset);
                    continue;
                }

                if (full.Length > 0) Debug.LogWarning($"[Setup] {name} lacks '{full}' (not in Noto Sans SC or the atlas is full).");
                if (metrics != null) MatchMetrics(asset, metrics);
                asset.name = name;
                asset.atlasPopulationMode = AtlasPopulationMode.Static;
                if (fallback != null) asset.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { fallback };
                Texture2D atlas = asset.atlasTextures[0];
                atlas.name = name + " Atlas";
                asset.material.name = name + " Material";
                AssetDatabase.CreateAsset(asset, assetPath); // over an existing asset, its GUID stays
                AssetDatabase.AddObjectToAsset(atlas, asset);
                AssetDatabase.AddObjectToAsset(asset.material, asset);
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                Debug.Log($"[Setup] Built {assetPath}: {characters.Length} characters in a {size.x} × {size.y} atlas.");
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            }

            return existing;
        }

        /// <summary>Gives <paramref name="asset"/> the ascent, descent and line height of <paramref name="reference"/>, in ems.</summary>
        static void MatchMetrics(TMP_FontAsset asset, TMP_FontAsset reference)
        {
            FaceInfo face = asset.faceInfo;
            FaceInfo other = reference.faceInfo;
            float scale = face.pointSize / other.pointSize;
            face.ascentLine = other.ascentLine * scale;
            face.descentLine = other.descentLine * scale;
            face.lineHeight = other.lineHeight * scale;
            asset.faceInfo = face;
        }

        /// <summary>The characters of <paramref name="characters"/> that <paramref name="font"/>'s face has.</summary>
        static string InFace(Font font, string characters)
        {
            TMP_FontAsset probe = TMP_FontAsset.CreateFontAsset(font, 16, 1, GlyphRenderMode.SMOOTH, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            try
            {
                probe.TryAddCharacters(characters, out string missing);
                string found = string.Empty;
                foreach (char c in characters)
                {
                    if (string.IsNullOrEmpty(missing) || missing.IndexOf(c) < 0) found += c;
                }

                return found;
            }
            finally
            {
                foreach (Texture2D texture in probe.atlasTextures) Object.DestroyImmediate(texture);
                if (probe.material != null) Object.DestroyImmediate(probe.material);
                Object.DestroyImmediate(probe);
            }
        }

        static string Characters()
        {
            var text = new System.Text.StringBuilder();
            for (char c = ' '; c <= '~'; c++) text.Append(c);
            for (char c = '¡'; c <= 'ÿ'; c++) text.Append(c);
            return text.Append(Extras).ToString();
        }

        static TMP_FontAsset Build(string sourcePath, string assetPath, string characters, TMP_FontAsset fallback, int atlasSize)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            var font = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (font == null)
            {
                Debug.LogError($"[Setup] Font {sourcePath} is missing.");
                return null;
            }

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, SamplingPointSize, Padding, GlyphRenderMode.SDFAA, atlasSize, atlasSize,
                AtlasPopulationMode.Dynamic, false);
            string name = Path.GetFileNameWithoutExtension(assetPath);
            asset.name = name;
            asset.TryAddCharacters(characters, out string missing);
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            if (fallback != null) asset.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { fallback };

            // Characters the face lacks come from the fallback; anything else missing means the atlas is full.
            string unexpected = string.Empty;
            foreach (char c in missing ?? string.Empty)
            {
                if (fallback == null || !fallback.HasCharacter(c)) unexpected += c;
            }

            if (unexpected.Length > 0) Debug.LogError($"[Setup] {name} is missing '{unexpected}' (atlas full or glyphs absent).");
            else if (!string.IsNullOrEmpty(missing)) Debug.Log($"[Setup] {name}: '{missing}' come from {fallback.name}.");

            Texture2D atlas = asset.atlasTextures[0];
            atlas.name = name + " Atlas";
            asset.material.name = name + " Material";
            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.AddObjectToAsset(atlas, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"[Setup] Built {assetPath}.");
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        }
    }
}
