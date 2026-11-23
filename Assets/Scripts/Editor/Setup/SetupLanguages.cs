using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Localization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Feature — Languages (UI-18): English, Spanish and Simplified Chinese. Makes Config/LocalizationConfig.asset from
    /// the string table Config/Localization/Strings.txt (the source of every UI string; edit it, then run "Languages -
    /// Rebuild Localized UI") and the Chinese faces (Noto Sans SC, UiFontBuilder.EnsureChinese), wires GameBootstrap, and
    /// rebakes the note-label atlas with "Si". UiFactory calls <see cref="EnsureAssets"/>, so every panel setup builds its
    /// prefab in all three languages (SetupPhase8.BuildPrefab, LocalizedPanelBaker). Idempotent.
    /// </summary>
    public static class SetupLanguages
    {
        public const string ConfigPath = "Assets/Config/LocalizationConfig.asset";
        public const string TableFolder = "Assets/Config/Localization";
        public const string TablePath = TableFolder + "/Strings.txt";

        [MenuItem("Tools/NeonMarimba/Setup/Languages - Strings, Fonts and Bootstrap")]
        public static void Run()
        {
            LocalizationConfig config = EnsureAssets();
            if (config == null) throw new InvalidOperationException($"[Setup] Languages: no string table at {TablePath}.");

            LabelAtlasBaker.EnsureCurrent();
            WireBootstrap();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Languages complete.");
        }

        /// <summary>Every setup that builds a localized panel, in Run All's order, then the Bootstrap wiring.</summary>
        [MenuItem("Tools/NeonMarimba/Setup/Languages - Rebuild Localized UI")]
        public static void RebuildUi()
        {
            SetupPhase8.Run();
            SetupPhase11.Run();
            SetupSongs.Run();
            SetupTour.Run();
            SetupMenuRay.Run();
            Run();
        }

        /// <summary>
        /// The config with the table and the Chinese faces (rebuilt when the table needs a character they lack); null
        /// when there's no table yet. Cheap when nothing changed: UiFactory calls it every time it's made.
        /// </summary>
        public static LocalizationConfig EnsureAssets()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextAsset>(TablePath);
            if (table == null) return null;

            StringTable strings = Parse(table);
            UiFontBuilder.EnsureChinese(strings.Characters(GameLanguage.ChineseSimplified), out TMP_FontAsset title, out TMP_FontAsset body);

            bool created = AssetDatabase.LoadAssetAtPath<LocalizationConfig>(ConfigPath) == null;
            var config = SetupUtils.EnsureAsset<LocalizationConfig>(ConfigPath);
            var fonts = new[]
            {
                new LocalizationConfig.FontSet { Language = GameLanguage.ChineseSimplified, Title = title, Body = body, Mono = body },
            };

            bool changed = created || config.Table != table || !SameFonts(config.Fonts, fonts);
            if (!changed) return config;

            config.Table = table;
            config.Fonts = fonts;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            return config;
        }

        /// <summary>The config's table, parsed; errors go to the Console.</summary>
        public static StringTable LoadTable(LocalizationConfig config)
        {
            if (config == null || config.Table == null) return StringTable.Empty;

            return Parse(config.Table);
        }

        static StringTable Parse(TextAsset table)
        {
            var errors = new List<string>();
            StringTable strings = StringTable.Parse(table.text, errors);
            foreach (string error in errors) Debug.LogError($"[Setup] {TablePath}: {error}");
            return strings;
        }

        static bool SameFonts(LocalizationConfig.FontSet[] a, LocalizationConfig.FontSet[] b) =>
            a != null && a.Length == b.Length && a.Zip(b, (x, y) => x.Language == y.Language && x.Title == y.Title && x.Body == y.Body && x.Mono == y.Mono).All(same => same);

        static void WireBootstrap()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);
            var config = AssetDatabase.LoadAssetAtPath<LocalizationConfig>(ConfigPath); // after the scene opened
            GameBootstrap bootstrap = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<GameBootstrap>(true)).FirstOrDefault(b => b != null);
            if (bootstrap == null) throw new InvalidOperationException("[Setup] Languages: no GameBootstrap in Bootstrap; run Run All.");

            SetupUtils.Wire(bootstrap, "_localization", config);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
