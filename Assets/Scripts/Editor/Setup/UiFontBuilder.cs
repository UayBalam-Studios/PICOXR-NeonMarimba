using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Builds the UI-11 TextMeshPro font assets from the OFL fonts in Assets/Art/UI/Fonts, once (delete one to rebuild
    /// it): Chakra Petch Bold and Medium and IBM Plex Mono Medium as static SDF assets with the glyphs the UI uses (Basic
    /// Latin, Latin-1 with the Spanish accents, and · – — ’ … › × ° ± ← ↑ → ↓). UI_Symbols SDF, from the project's
    /// Liberation Sans (OFL), holds the symbols those fonts may lack (♯ ↕ µ and the arrows) and is every font's fallback.
    /// Each atlas and material is saved inside its font asset.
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

        [MenuItem("Tools/NeonMarimba/Setup/Phase 8 - Build UI Fonts")]
        public static void BuildIfMissing()
        {
            TMP_FontAsset symbols = Build(SymbolsSource, SymbolsPath, Symbols, null, SymbolsAtlasSize);
            Build(Folder + "/ChakraPetch-Bold.ttf", TitlePath, Characters(), symbols, AtlasSize);
            Build(Folder + "/ChakraPetch-Medium.ttf", BodyPath, Characters(), symbols, AtlasSize);
            Build(Folder + "/IBMPlexMono-Medium.ttf", MonoPath, Characters(), symbols, AtlasSize);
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
