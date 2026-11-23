using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Demo;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Tests.Fakes;
using UayBalam.NeonMarimba.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>UI-18: the string table, the language setting and the service, plain C#.</summary>
    public class StringTableTests
    {
        const string Tsv = "context\ten\tes\tzh\tnote\n" +
                           "# a comment\n" +
                           "\tDone\tListo\t完成\t\n" +
                           "mallet\tSoft\tSuaves\t软\tmallets\n" +
                           "dynamics\tSoft\tSuave\t轻\t\n" +
                           "\tTwo\\nlines\tDos\\nlíneas\t\t\n";

        [Test]
        public void Parse_ReadsRowsContextsAndEscapes()
        {
            var errors = new List<string>();
            StringTable table = StringTable.Parse(Tsv, errors);
            CollectionAssert.IsEmpty(errors);
            Assert.AreEqual(4, table.Count);
            Assert.AreEqual("Listo", table.Get("Done", GameLanguage.Spanish));
            Assert.AreEqual("完成", table.Get("Done", GameLanguage.ChineseSimplified));
            Assert.AreEqual("Suaves", table.Get(StringTable.Id("mallet", "Soft"), GameLanguage.Spanish));
            Assert.AreEqual("轻", table.Get(StringTable.Id("dynamics", "Soft"), GameLanguage.ChineseSimplified));
            Assert.AreEqual("Soft", table.Get(StringTable.Id("dynamics", "Soft"), GameLanguage.English));
            Assert.AreEqual("Dos\nlíneas", table.Get("Two\nlines", GameLanguage.Spanish));
        }

        [Test]
        public void Get_FallsBackToEnglish()
        {
            StringTable table = StringTable.Parse(Tsv);
            Assert.AreEqual("Two\nlines", table.Get("Two\nlines", GameLanguage.ChineseSimplified), "an empty cell shows English");
            Assert.AreEqual("Unknown", table.Get("Unknown", GameLanguage.Spanish), "a missing row shows its id");
            Assert.AreEqual("Soft", table.Get(StringTable.Id("other", "Soft"), GameLanguage.Spanish), "a missing context shows its English part");
            Assert.IsFalse(table.TryGet("Two\nlines", GameLanguage.ChineseSimplified, out _));
            Assert.AreSame(table.Get("Done", GameLanguage.Spanish), table.Get("Done", GameLanguage.Spanish), "lookups return the stored string");
        }

        [Test]
        public void Parse_ReportsRepeatsAndRowsWithoutEnglish()
        {
            var errors = new List<string>();
            StringTable table = StringTable.Parse("context\ten\tes\tzh\n\tDone\tListo\t完成\n\tDone\tHecho\t好\n\t\tNada\t无\n", errors);
            Assert.AreEqual(1, table.Count);
            Assert.AreEqual("Listo", table.Get("Done", GameLanguage.Spanish), "the first row wins");
            Assert.AreEqual(2, errors.Count, string.Join("\n", errors));
        }

        [Test]
        public void Languages_FollowTheHeadset()
        {
            Assert.AreEqual(GameLanguage.ChineseSimplified, Languages.FromSystem(SystemLanguage.ChineseSimplified));
            Assert.AreEqual(GameLanguage.ChineseSimplified, Languages.FromSystem(SystemLanguage.ChineseTraditional));
            Assert.AreEqual(GameLanguage.ChineseSimplified, Languages.FromSystem(SystemLanguage.Chinese));
            Assert.AreEqual(GameLanguage.Spanish, Languages.FromSystem(SystemLanguage.Spanish));
            Assert.AreEqual(GameLanguage.English, Languages.FromSystem(SystemLanguage.German));
            Assert.AreEqual(GameLanguage.Spanish, Languages.Resolve(GameLanguage.System, SystemLanguage.Spanish));
            Assert.AreEqual(GameLanguage.English, Languages.Resolve(GameLanguage.English, SystemLanguage.Spanish), "a choice beats the headset");
            Assert.AreEqual(GameLanguage.English, Languages.Resolve((GameLanguage)7, SystemLanguage.Spanish));
            Assert.AreEqual("中文", Languages.Endonym(GameLanguage.ChineseSimplified));
            Assert.IsTrue(Languages.SolfegeSi(GameLanguage.Spanish));
            Assert.IsFalse(Languages.SolfegeSi(GameLanguage.English));
        }

        [Test]
        public void Settings_LanguageDefaultsToSystem_SnapsUnknownValues()
        {
            using var configs = new TestConfigs();
            var settings = new SettingsModel(null, configs.Rules);
            Assert.AreEqual(GameLanguage.System, settings.Language);

            var changes = new List<SettingField>();
            settings.Changed += changes.Add;
            settings.Language = GameLanguage.Spanish;
            settings.Language = GameLanguage.Spanish;
            settings.Language = (GameLanguage)9;
            CollectionAssert.AreEqual(new[] { SettingField.Language, SettingField.Language }, changes);
            Assert.AreEqual(GameLanguage.System, settings.Language, "an unknown language reads as System");

            var data = new SettingsData { Language = (GameLanguage)(-4) };
            configs.Rules.Sanitize(data);
            Assert.AreEqual(GameLanguage.System, data.Language);
        }

        [Test]
        public void Settings_LanguageSurvivesTheSave_AnOldSaveReadsSystem()
        {
            using var configs = new TestConfigs();
            SaveData save = configs.Rules.CreateDefaultSave();
            save.Settings.Language = GameLanguage.ChineseSimplified;
            SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(save), configs.Rules.CreateDefaultSave(), out LoadStatus status);
            Assert.AreEqual(LoadStatus.Loaded, status);
            Assert.AreEqual(GameLanguage.ChineseSimplified, loaded.Settings.Language);

            string old = SaveSerializer.ToJson(configs.Rules.CreateDefaultSave()).Replace("\"Language\"", "\"Removed\"");
            loaded = SaveSerializer.FromJson(old, configs.Rules.CreateDefaultSave(), out _);
            Assert.AreEqual(GameLanguage.System, loaded.Settings.Language);
        }

        [Test]
        public void Service_ResolvesTheSetting_RaisesOncePerChange()
        {
            using var configs = new TestConfigs();
            var settings = new SettingsModel(null, configs.Rules);
            var service = new LocalizationService(StringTable.Parse(Tsv), SystemLanguage.Spanish, settings);
            Assert.AreEqual(GameLanguage.Spanish, service.Current, "System follows the headset");
            Assert.AreEqual("Listo", service.Text("Done"));

            var raised = new List<GameLanguage>();
            service.Changed += raised.Add;
            service.Choose(GameLanguage.ChineseSimplified);
            service.Choose(GameLanguage.ChineseSimplified);
            service.Choose(GameLanguage.System);
            CollectionAssert.AreEqual(new[] { GameLanguage.ChineseSimplified, GameLanguage.Spanish }, raised);
            Assert.AreEqual(GameLanguage.System, settings.Language, "the choice is saved");

            service.Choose(GameLanguage.Spanish);
            CollectionAssert.AreEqual(new[] { GameLanguage.ChineseSimplified, GameLanguage.Spanish }, raised, "the shown language didn't change");
            Assert.AreEqual(GameLanguage.Spanish, settings.Language);
            Assert.AreEqual("Done", ((LocalizationService)null).T("Done"), "no service reads English");
        }

        [Test]
        public void LooperFormat_BuildsItsTextsPerLanguage()
        {
            var service = new LocalizationService(StringTable.Parse("context\ten\tes\tzh\n\tPlaying · {0} of {1}\tSonando · {0} de {1}\t播放中 · {0}/{1}\n"),
                SystemLanguage.English);
            var format = new LooperFormat(4, service);
            Assert.AreEqual("Playing · 2 of 4", format.Status(Looper.LoopState.Playing, 2));
            service.Choose(GameLanguage.Spanish);
            format.Localize(service);
            Assert.AreEqual("Sonando · 2 de 4", format.Status(Looper.LoopState.Playing, 2));
            Assert.AreEqual("Ready", format.Status(Looper.LoopState.Empty, 0), "a missing row reads English");
        }

        [Test]
        public void ScaleTexts_NameKeysTheLanguagesWay()
        {
            var service = new LocalizationService(StringTable.Parse(
                "context\ten\tes\tzh\nkey\tC\tDo\tC\nkey\tB\tSi\tB\n\tmajor pentatonic\tpentatónica mayor\t大调五声音阶\n"), SystemLanguage.Spanish);
            var texts = new ScaleTexts(service);
            Assert.AreEqual("Do pentatónica mayor", texts.Title(0, Instrument.ScaleType.MajorPentatonic));
            Assert.AreEqual("Si", texts.KeyName(11));
            Assert.IsTrue(texts.SolfegeSi);
            service.Choose(GameLanguage.ChineseSimplified);
            texts.Localize(service);
            Assert.AreEqual("C 大调五声音阶", texts.Title(0, Instrument.ScaleType.MajorPentatonic));
        }

        [Test]
        public void BarLabels_SolfegeBIsSiInSpanishAndChinese()
        {
            Assert.AreEqual(23, Instrument.LabelAtlasLayout.CellIndex(Instrument.NoteLabelMode.Solfege, 11));
            Assert.AreEqual(Instrument.LabelAtlasLayout.SiCell, Instrument.LabelAtlasLayout.CellIndex(Instrument.NoteLabelMode.Solfege, 11, true));
            Assert.AreEqual(11, Instrument.LabelAtlasLayout.CellIndex(Instrument.NoteLabelMode.Letters, 11, true), "letters stay B");
            Assert.AreEqual("Si", Instrument.LabelAtlasLayout.Text(Instrument.LabelAtlasLayout.SiCell));
            Assert.AreEqual("Si", LessonCue.Name(71, Instrument.NoteLabelMode.Solfege, true));
            Assert.AreEqual("Ti", LessonCue.Name(71, Instrument.NoteLabelMode.Solfege));
        }
    }

    /// <summary>
    /// UI-18: the shipped string table and the setup-built panels — every UI string is a translated row, every glyph is in
    /// its language's faces, and every text fits its box in every language (shrinking no more than MinFitScale).
    /// </summary>
    public class LocalizationContentTests
    {
        const string Folder = "Assets/Prefabs/UI/";

        static readonly string[] Panels =
        {
            "SafetyPanel", "HeightSetupPanel", "ScenarioSelectPanel", "PauseMenu", "OptionsPanel", "Notice", "TitleCard", "ResonadorPanel",
            "LooperConsole", "SongsPanel", "LessonStand", "LessonCue", "TourCard", "MenuHint",
        };

        static readonly Regex Placeholder = new Regex(@"\{\d+(:[^}]*)?\}");

        static LocalizationConfig Config()
        {
            var config = AssetDatabase.LoadAssetAtPath<LocalizationConfig>(SetupLanguages.ConfigPath);
            Assert.IsNotNull(config, SetupLanguages.ConfigPath);
            Assert.IsNotNull(config.Table, "the string table");
            return config;
        }

        static StringTable Table() => StringTable.Parse(Config().Table.text);

        static LocalizationService Service(GameLanguage language)
        {
            LocalizationConfig config = Config();
            var service = new LocalizationService(StringTable.Parse(config.Table.text), SystemLanguage.English, null, config.Fonts);
            service.Choose(language);
            return service;
        }

        static IEnumerable<GameLanguage> All => Enumerable.Range(0, Languages.Count).Select(Languages.FromIndex);

        [Test]
        public void Table_ParsesCleanly_EveryRowTranslated_PlaceholdersKept()
        {
            var errors = new List<string>();
            StringTable table = StringTable.Parse(Config().Table.text, errors);
            CollectionAssert.IsEmpty(errors, string.Join("\n", errors));

            var problems = new List<string>();
            foreach (string id in table.Ids)
            {
                string en = table.Get(id, GameLanguage.English);
                string[] wanted = Placeholder.Matches(en).Cast<Match>().Select(m => m.Value).OrderBy(v => v).ToArray();
                foreach (GameLanguage language in new[] { GameLanguage.Spanish, GameLanguage.ChineseSimplified })
                {
                    if (!table.TryGet(id, language, out string text))
                    {
                        problems.Add($"{Languages.Code(language)} missing: {Show(id)}");
                        continue;
                    }

                    string[] found = Placeholder.Matches(text).Cast<Match>().Select(m => m.Value).OrderBy(v => v).ToArray();
                    if (!wanted.SequenceEqual(found)) problems.Add($"{Languages.Code(language)} placeholders differ: {Show(id)} → {text}");
                    if (text != text.Trim()) problems.Add($"{Languages.Code(language)} has edge spaces: {Show(id)}");
                }
            }

            CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void RuntimeStrings_AreRows()
        {
            StringTable table = Table();
            var missing = new List<string>();
            foreach (Type type in typeof(LocalizationService).Assembly.GetTypes())
            {
                foreach (FieldInfo field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (field.GetCustomAttribute<LocalizedAttribute>() == null) continue;

                    foreach (string id in Strings(field))
                    {
                        if (!string.IsNullOrEmpty(id) && !table.Contains(id)) missing.Add($"{type.Name}.{field.Name}: {Show(id)}");
                    }
                }
            }

            CollectionAssert.IsEmpty(missing, string.Join("\n", missing));
        }

        [Test]
        public void ConfigStrings_AreRows()
        {
            StringTable table = Table();
            var missing = new List<string>();
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>("Assets/Config/ScenarioCatalog.asset");
            Assert.IsNotNull(catalog);
            foreach (ScenarioDefinition world in catalog.Scenarios.Where(d => d != null && d.Shipping))
            {
                foreach (string id in new[] { world.Eyebrow, world.Description, world.DisplayName }.Concat(world.CardTags))
                {
                    if (!string.IsNullOrEmpty(id) && !table.Contains(id)) missing.Add($"{world.name}: {Show(id)}");
                }
            }

            var demo = AssetDatabase.LoadAssetAtPath<DemoConfig>(SetupSongs.DemoConfigPath);
            Assert.IsNotNull(demo);
            foreach (DemoSong song in demo.Songs)
            {
                foreach (string id in new[] { song.Title, song.Line })
                {
                    if (!table.Contains(id)) missing.Add($"{song.name}: {Show(id)}");
                }
            }

            CollectionAssert.IsEmpty(missing, string.Join("\n", missing));
        }

        [Test]
        public void Panels_EveryWordedTextIsARowOrTheViews([ValueSource(nameof(Panels))] string name)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".prefab");
            Assert.IsNotNull(prefab, name);
            var panel = prefab.GetComponent<LocalizedPanel>();
            Assert.IsNotNull(panel, $"{name} has its LocalizedPanel");

            StringTable table = Table();
            HashSet<TMP_Text> runtime = LocalizedPanelBaker.RuntimeTexts(prefab, out _);
            var ids = new Dictionary<TMP_Text, string>();
            for (int i = 0; i < panel.Texts.Count; i++) ids[panel.Texts[i]] = panel.Ids[i];

            var problems = new List<string>();
            foreach (TMP_Text text in prefab.GetComponentsInChildren<TMP_Text>(true))
            {
                string path = LocalizedPanelBaker.PathOf(text.transform, prefab.transform);
                if (ids.TryGetValue(text, out string id))
                {
                    if (!table.Contains(id)) problems.Add($"{path}: {Show(id)} isn't a row");
                    if (runtime.Contains(text)) problems.Add($"{path}: written by its view and localized");
                }
                else if (!runtime.Contains(text) && LocalizedPanelBaker.HasWords(text.text))
                {
                    problems.Add($"{path}: \"{text.text}\" isn't localized");
                }
            }

            CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Fonts_HoldEveryCharacterOfTheirLanguage()
        {
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>("Assets/Config/UITheme.asset");
            LocalizationConfig config = Config();
            StringTable table = Table();
            var problems = new List<string>();
            foreach (GameLanguage language in All)
            {
                // The picker shows 中文 in its Chinese face in every language.
                string characters = table.Characters(language);
                if (language != GameLanguage.ChineseSimplified)
                {
                    characters = new string(characters.Where(c => Languages.Endonym(GameLanguage.ChineseSimplified).IndexOf(c) < 0).ToArray());
                }
                LocalizationConfig.FontSet own = config.Fonts.FirstOrDefault(s => s.Language == language);
                TMP_FontAsset[] faces = own.Title != null
                    ? new[] { own.Title, own.Body, own.Mono }
                    : new[] { theme.TitleFont, theme.BodyFont, theme.MonoFont };
                foreach (TMP_FontAsset face in faces)
                {
                    string lacking = new string(characters.Where(c => !char.IsWhiteSpace(c) && !face.HasCharacter(c, true)).Distinct().ToArray());
                    if (lacking.Length > 0) problems.Add($"{Languages.Code(language)}: {face.name} lacks '{lacking}'");
                }
            }

            CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Panels_EveryStaticTextFitsInEveryLanguage([ValueSource(nameof(Panels))] string name)
        {
            var problems = new List<string>();
            var shrunk = new List<string>();
            WithPanel(name, (root, panel) =>
            {
                foreach (GameLanguage language in All)
                {
                    LocalizationService service = Service(language);
                    panel.Apply(service);
                    for (int i = 0; i < panel.Texts.Count; i++)
                    {
                        TMP_Text text = panel.Texts[i];
                        if (text == null || !text.gameObject.activeInHierarchy && !InPage(text)) continue;

                        Check(root, text, text.text, language, panel, problems, shrunk);
                    }
                }
            });

            if (shrunk.Count > 0) Debug.Log($"[UI-18] {name}: shrinks to fit\n" + string.Join("\n", shrunk));
            CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>The strings the views write, each in the box it's shown in (formats with sample numbers).</summary>
        static readonly (string Prefab, string Path, Type Type, string Field)[] RuntimeBoxes =
        {
            ("LessonStand", "Canvas/Eyebrow", typeof(WarmupService), "StepFormat"),
            ("LessonStand", "Canvas/Eyebrow", typeof(WarmupService), "DoneEyebrow"),
            ("LessonStand", "Canvas/Eyebrow", typeof(LessonService), "PhraseFormat"),
            ("LessonStand", "Canvas/Eyebrow", typeof(LessonService), "IntroEyebrow"),
            ("LessonStand", "Canvas/Eyebrow", typeof(LessonService), "LearntEyebrow"),
            ("LessonStand", "Canvas/Title", typeof(WarmupService), "Titles"),
            ("LessonStand", "Canvas/Title", typeof(WarmupService), "WelcomeTitle"),
            ("LessonStand", "Canvas/Title", typeof(WarmupService), "DoneTitle"),
            ("LessonStand", "Canvas/Status", typeof(WarmupService), "Lines"),
            ("LessonStand", "Canvas/Status", typeof(WarmupService), "WelcomeLine"),
            ("LessonStand", "Canvas/Status", typeof(WarmupService), "DoneLine"),
            ("LessonStand", "Canvas/Status", typeof(WarmupService), "PickWorldLine"),
            ("LessonStand", "Canvas/Status", typeof(LessonService), "StatusHearing"),
            ("LessonStand", "Canvas/Status", typeof(LessonService), "StatusPlaying"),
            ("LessonStand", "Canvas/Status", typeof(LessonService), "StatusDone"),
            ("LessonStand", "Canvas/Status", typeof(LessonService), "StatusIntro"),
            ("LessonStand", "Canvas/Status", typeof(LessonService), "StatusLearnt"),
            ("LessonStand", "Canvas/Warmup/Roll/Count", typeof(LessonStandView), "RollFormat"),
            ("TourCard", "Canvas/Face/Eyebrow", typeof(WarmupService), "StepFormat"),
            ("TourCard", "Canvas/Face/Title", typeof(WarmupService), "Titles"),
            ("TourCard", "Canvas/Face/Instruction", typeof(WarmupService), "MenuLines"),
            ("TourCard", "Canvas/Face/Instruction", typeof(WarmupService), "ResumeLine"),
            ("TourCard", "Canvas/Face/Instruction", typeof(WarmupService), "DoneCardLine"),
            ("Notice", "Canvas/Text", typeof(NoticeView), null),
            ("LooperConsole", "Canvas/Snap", typeof(LooperFormat), "SnapOn"),
            ("LooperConsole", "Canvas/Snap", typeof(LooperFormat), "SnapOff"),
            ("LooperConsole", "Canvas/Play/Body/Label", typeof(LooperConsoleView), "PlayLabel"),
            ("LooperConsole", "Canvas/Play/Body/Label", typeof(LooperConsoleView), "StopLabel"),
            ("OptionsPanel", "Canvas/PagePractice/Preview/PreviewLabel", typeof(ScalePreview), "SizeLines"),
        };

        [Test]
        public void RuntimeTexts_FitTheirBoxInEveryLanguage()
        {
            var problems = new List<string>();
            var shrunk = new List<string>();
            foreach (IGrouping<string, (string Prefab, string Path, Type Type, string Field)> group in RuntimeBoxes.GroupBy(b => b.Prefab))
            {
                WithPanel(group.Key, (root, panel) =>
                {
                    foreach (GameLanguage language in All)
                    {
                        LocalizationService service = Service(language);
                        panel.Apply(service);
                        foreach ((string _, string path, Type type, string field) in group)
                        {
                            Transform node = root.transform.Find(path);
                            Assert.IsNotNull(node, $"{group.Key}/{path}");
                            TMP_Text text = node.GetComponent<TMP_Text>();
                            IEnumerable<string> ids = field != null
                                ? Strings(type.GetField(field, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                                : type.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                                    .Where(f => f.GetCustomAttribute<LocalizedAttribute>() != null).SelectMany(Strings);
                            foreach (string id in ids.Where(s => !string.IsNullOrEmpty(s)))
                            {
                                Check(root, text, Sample(service.Text(id)), language, panel, problems, shrunk);
                            }
                        }
                    }
                });
            }

            if (shrunk.Count > 0) Debug.Log("[UI-18] runtime texts shrink to fit\n" + string.Join("\n", shrunk));
            CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Chinese_SwapsFaces_NoMoreMaterialsThanEnglish([ValueSource(nameof(Panels))] string name)
        {
            WithPanel(name, (root, panel) =>
            {
                panel.Apply(Service(GameLanguage.English));
                var english = root.GetComponentsInChildren<TMP_Text>(true).Select(t => t.font).Distinct().Count();
                panel.Apply(Service(GameLanguage.ChineseSimplified));
                var chinese = root.GetComponentsInChildren<TMP_Text>(true).Select(t => t.font).Distinct().Count();
                Assert.LessOrEqual(chinese, english, $"{name}: Chinese uses {chinese} faces, English {english} (PERF-02's UI draws)");

                LocalizationConfig.FontSet set = Config().Fonts.First(s => s.Language == GameLanguage.ChineseSimplified);
                for (int i = 0; i < panel.FontTexts.Count; i++)
                {
                    TMP_FontAsset expected = panel.Roles[i] == UiFontRole.Title ? set.Title : panel.Roles[i] == UiFontRole.Mono ? set.Mono : set.Body;
                    Assert.AreEqual(expected, panel.FontTexts[i].font, $"{name}/{panel.FontTexts[i].name}");
                }
            });
        }

        [Test]
        public void Apply_ThereAndBack_RestoresEnglish([ValueSource(nameof(Panels))] string name)
        {
            WithPanel(name, (root, panel) =>
            {
                var texts = root.GetComponentsInChildren<TMP_Text>(true);
                string[] before = texts.Select(t => t.text).ToArray();
                TMP_FontAsset[] fonts = texts.Select(t => t.font).ToArray();
                float[] sizes = texts.Select(t => t.fontSize).ToArray();
                Vector4[] rects = panel.Rects.Select(r => new Vector4(r.anchoredPosition.x, r.anchoredPosition.y, r.sizeDelta.x, r.sizeDelta.y)).ToArray();

                panel.Apply(Service(GameLanguage.ChineseSimplified));
                panel.Apply(Service(GameLanguage.Spanish));
                panel.Apply(Service(GameLanguage.English));
                for (int i = 0; i < texts.Length; i++)
                {
                    Assert.AreEqual(before[i], texts[i].text, $"{name}/{texts[i].name}");
                    Assert.AreEqual(fonts[i], texts[i].font, $"{name}/{texts[i].name}");
                    Assert.AreEqual(sizes[i], texts[i].fontSize, 0.001f, $"{name}/{texts[i].name}");
                    int fit = panel.FitTexts.ToList().IndexOf(texts[i]);
                    if (fit >= 0 && panel.MinFitSize(fit, GameLanguage.English) >= panel.FitSizes[fit])
                    {
                        Assert.IsFalse(texts[i].enableAutoSizing, $"{name}/{texts[i].name}: English as built");
                    }
                }

                for (int i = 0; i < rects.Length; i++)
                {
                    RectTransform r = panel.Rects[i];
                    Assert.AreEqual(rects[i], new Vector4(r.anchoredPosition.x, r.anchoredPosition.y, r.sizeDelta.x, r.sizeDelta.y), $"{name}/{r.name}");
                }
            });
        }

        // ---------------------------------------------------------------- helpers

        static void WithPanel(string name, Action<GameObject, LocalizedPanel> act)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(Folder + name + ".prefab");
            try
            {
                var panel = root.GetComponent<LocalizedPanel>();
                Assert.IsNotNull(panel, $"{name} has its LocalizedPanel");
                act(root, panel);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Options' pages are inactive but shown in turn.</summary>
        static bool InPage(TMP_Text text) => text.GetComponentsInParent<Transform>(true).Any(t => t.name.StartsWith("Page"));

        /// <summary>
        /// Measures <paramref name="content"/> in <paramref name="text"/>'s box at its size and, outside English, at the
        /// smallest size TMP's auto-size may take: English must fit as built; the others may shrink to MinFitScale.
        /// </summary>
        static void Check(GameObject root, TMP_Text text, string content, GameLanguage language, LocalizedPanel panel, List<string> problems,
            List<string> shrunk)
        {
            int fit = panel.FitTexts.ToList().IndexOf(text);
            float size = fit >= 0 ? panel.FitSizes[fit] : text.fontSize;
            float min = fit >= 0 ? panel.MinFitSize(fit, language) : size;
            bool auto = text.enableAutoSizing;
            float before = text.fontSize;
            text.enableAutoSizing = false;
            try
            {
                Vector2 box = text.rectTransform.rect.size;
                bool wrap = text.textWrappingMode != TextWrappingModes.NoWrap;
                string path = $"{root.name}/{LocalizedPanelBaker.PathOf(text.transform, root.transform)} [{Languages.Code(language)}]";
                float scale = 1f;
                for (float at = size; ; at = Mathf.Max(min, at - 0.25f))
                {
                    text.fontSize = at;
                    Vector2 preferred = text.GetPreferredValues(content, wrap ? box.x : 0f, 0f);
                    bool fits = preferred.x <= box.x + 0.5f && (!wrap || preferred.y <= box.y + 0.5f);
                    if (fits)
                    {
                        scale = at / size;
                        break;
                    }

                    if (at <= min)
                    {
                        problems.Add($"{path}: \"{content}\" needs {preferred.x:0} × {preferred.y:0} in {box.x:0} × {box.y:0} even at {min:0.#}");
                        return;
                    }
                }

                if (scale < 0.999f) shrunk.Add($"{path}: {scale:0.00} \"{content}\"");
            }
            finally
            {
                text.fontSize = before;
                text.enableAutoSizing = auto;
            }
        }

        /// <summary>A format's placeholders filled with long samples ("{0:0}" → 12, "{0}" → a song title).</summary>
        static string Sample(string format) => Placeholder.Replace(format, m => m.Value.Contains(":") ? "12" : "Jarabe Tapatío");

        static IEnumerable<string> Strings(FieldInfo field)
        {
            if (field == null) yield break;

            object value = field.IsLiteral ? field.GetRawConstantValue() : field.GetValue(null);
            if (value is string single) yield return single;
            else if (value is IEnumerable<string> list)
            {
                foreach (string item in list) yield return item;
            }
        }

        static string Show(string id) => id.Replace(StringTable.ContextSeparator, '|').Replace("\n", "\\n");
    }
}
