using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UayBalam.NeonMarimba.Localization;
using UnityEditor;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// UI-18: stores a setup-built panel's languages in its <see cref="LocalizedPanel"/>. SetupInterface.BuildPrefab builds
    /// the panel once per language (Spanish, Chinese, then English last, which is what the prefab keeps); before each pass
    /// <see cref="Restore"/> shows what the panel stored for that language, so the parts another setup built keep theirs,
    /// and <see cref="Snapshot"/> records every rect. <see cref="Bake"/> then keeps: each static text's id (the views'
    /// <see cref="RuntimeTextAttribute"/> texts are theirs), each text's UI-11 font role (except KeepFont ones and faces
    /// that aren't UI-11's, like 中文 on the picker), the rects that differ between languages, and every worded text with
    /// its size, which shrinks to fit outside English (down to LocalizationConfig.MinFitScale). Static texts with words
    /// that aren't a table row are logged.
    /// </summary>
    public static class LocalizedPanelBaker
    {
        const float LayoutEpsilon = 0.01f;

        /// <summary>The build pass order: English last, so the prefab is saved in it.</summary>
        public static readonly GameLanguage[] PassOrder = { GameLanguage.Spanish, GameLanguage.ChineseSimplified, GameLanguage.English };

        /// <summary>Shows what <paramref name="root"/>'s panel stored for <paramref name="language"/> (none on a first build).</summary>
        public static void Restore(GameObject root, UiFactory f, GameLanguage language)
        {
            var panel = root.GetComponent<LocalizedPanel>();
            if (panel == null || !f.Localizes) return;

            panel.Apply(Service(f, language));
        }

        /// <summary>A service in <paramref name="language"/> over the factory's table and fonts (setup and tests).</summary>
        public static LocalizationService Service(UiFactory f, GameLanguage language)
        {
            var service = new LocalizationService(f.Strings, SystemLanguage.English, null, f.Localization != null ? f.Localization.Fonts : null);
            service.Choose(language);
            return service;
        }

        /// <summary>Every rect's anchored position and size (x, y, w, h) by its path under <paramref name="root"/>.</summary>
        public static Dictionary<string, Vector4> Snapshot(GameObject root)
        {
            var rects = new Dictionary<string, Vector4>();
            foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
            {
                string path = PathOf(rect.transform, root.transform);
                if (rects.ContainsKey(path)) continue; // same-named siblings: the first

                rects.Add(path, new Vector4(rect.anchoredPosition.x, rect.anchoredPosition.y, rect.sizeDelta.x, rect.sizeDelta.y));
            }

            return rects;
        }

        /// <summary>Stores the languages in <paramref name="root"/>'s LocalizedPanel (added when missing).</summary>
        /// <param name="snapshots">Per language (Languages.Index), from the passes; null when only English was built.</param>
        public static void Bake(GameObject root, UiFactory f, Dictionary<string, Vector4>[] snapshots, string prefabName)
        {
            var panel = SetupUtils.EnsureComponent<LocalizedPanel>(root);
            var previous = new Dictionary<TMP_Text, string>();
            for (int i = 0; i < panel.Texts.Count && i < panel.Ids.Count; i++)
            {
                if (panel.Texts[i] != null) previous[panel.Texts[i]] = panel.Ids[i];
            }

            HashSet<TMP_Text> runtime = RuntimeTexts(root, out HashSet<TMP_Text> keepFont, out Dictionary<TMP_Text, RuntimeTextAttribute> attributes);
            TMP_Text[] all = root.GetComponentsInChildren<TMP_Text>(true);
            float minScale = f.Localization != null ? f.Localization.MinFitScale : 1f;

            var texts = new List<TMP_Text>();
            var ids = new List<string>();
            var fontTexts = new List<TMP_Text>();
            var roles = new List<UiFontRole>();
            var baseFonts = new List<TMP_FontAsset>();
            var fitTexts = new List<TMP_Text>();
            var fitSizes = new List<float>();
            var fitMins = new List<float>();
            var fitAlways = new List<bool>();
            var untranslated = new List<string>();
            foreach (TMP_Text text in all)
            {
                bool dynamic = runtime.Contains(text);
                string id = null;
                if (!dynamic)
                {
                    if (!f.Built.TryGetValue(text, out id)) previous.TryGetValue(text, out id);
                    if (id != null && !f.Strings.Contains(id)) id = null;
                    if (id != null)
                    {
                        texts.Add(text);
                        ids.Add(id);
                    }
                    else if (HasWords(text.text))
                    {
                        untranslated.Add($"{PathOf(text.transform, root.transform)} \"{text.text}\"");
                    }
                }

                if (!keepFont.Contains(text) && TryRole(f, text.font, out UiFontRole role))
                {
                    fontTexts.Add(text);
                    roles.Add(role);
                    baseFonts.Add(text.font);
                }

                // Worded texts shrink to fit their box in a longer language (TMP auto-size; the fit tests bound it). The prefab
                // keeps English: auto-size off, at the built size.
                if (id != null || dynamic && HasWords(text.text))
                {
                    float size = text.enableAutoSizing ? text.fontSizeMax : text.fontSize;
                    text.enableAutoSizing = false;
                    text.fontSize = size;
                    fitTexts.Add(text);
                    fitSizes.Add(size);
                    attributes.TryGetValue(text, out RuntimeTextAttribute attribute);
                    fitMins.Add(attribute != null ? attribute.MinFitScale : 0f);
                    fitAlways.Add(attribute != null && attribute.FitInEnglish);
                }
            }

            var rects = new List<RectTransform>();
            var layout = new List<Vector4>();
            if (snapshots != null)
            {
                Dictionary<string, Vector4> english = snapshots[Languages.Index(GameLanguage.English)];
                foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
                {
                    string path = PathOf(rect.transform, root.transform);
                    if (!english.TryGetValue(path, out Vector4 en)) continue;

                    var values = new Vector4[Languages.Count];
                    bool complete = true, differs = false;
                    for (int lang = 0; lang < Languages.Count; lang++)
                    {
                        if (snapshots[lang] == null || !snapshots[lang].TryGetValue(path, out values[lang]))
                        {
                            complete = false;
                            break;
                        }

                        if ((values[lang] - en).sqrMagnitude > LayoutEpsilon * LayoutEpsilon) differs = true;
                    }

                    if (!complete || !differs || rects.Contains(rect)) continue;

                    rects.Add(rect);
                    layout.AddRange(values);
                }
            }

            panel.Configure(texts.ToArray(), ids.ToArray(), fontTexts.ToArray(), roles.ToArray(), baseFonts.ToArray(), fitTexts.ToArray(), fitSizes.ToArray(),
                fitMins.ToArray(), fitAlways.ToArray(), minScale, rects.ToArray(), layout.ToArray());
            EditorUtility.SetDirty(panel);
            if (untranslated.Count > 0)
            {
                Debug.LogWarning($"[Setup] {prefabName}: {untranslated.Count} text(s) aren't rows of {SetupLanguages.TablePath}:\n" + string.Join("\n", untranslated));
            }
        }

        /// <summary>The texts the views write (<see cref="RuntimeTextAttribute"/> fields) and those that keep their face.</summary>
        public static HashSet<TMP_Text> RuntimeTexts(GameObject root, out HashSet<TMP_Text> keepFont) => RuntimeTexts(root, out keepFont, out _);

        static HashSet<TMP_Text> RuntimeTexts(GameObject root, out HashSet<TMP_Text> keepFont, out Dictionary<TMP_Text, RuntimeTextAttribute> attributes)
        {
            var runtime = new HashSet<TMP_Text>();
            keepFont = new HashSet<TMP_Text>();
            attributes = new Dictionary<TMP_Text, RuntimeTextAttribute>();
            foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null) continue;

                for (Type type = behaviour.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
                {
                    foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        var attribute = field.GetCustomAttribute<RuntimeTextAttribute>();
                        if (attribute == null) continue;

                        foreach (TMP_Text text in TextsIn(field.GetValue(behaviour)))
                        {
                            runtime.Add(text);
                            attributes[text] = attribute;
                            if (attribute.KeepFont) keepFont.Add(text);
                        }
                    }
                }
            }

            return runtime;
        }

        /// <summary>True when <paramref name="text"/> has a letter (any script).</summary>
        public static bool HasWords(string text) => !string.IsNullOrEmpty(text) && text.Any(char.IsLetter);

        public static string PathOf(Transform t, Transform root)
        {
            var parts = new List<string>();
            for (Transform at = t; at != null && at != root; at = at.parent) parts.Add(at.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        static IEnumerable<TMP_Text> TextsIn(object value)
        {
            if (value is TMP_Text single)
            {
                if (single != null) yield return single;
            }
            else if (value is IEnumerable list)
            {
                foreach (object item in list)
                {
                    if (item is TMP_Text text && text != null) yield return text;
                }
            }
        }

        static bool TryRole(UiFactory f, TMP_FontAsset font, out UiFontRole role)
        {
            role = UiFontRole.Body;
            if (font == null) return false;
            if (font == f.Theme.TitleFont) role = UiFontRole.Title;
            else if (font == f.Theme.BodyFont) role = UiFontRole.Body;
            else if (font == f.Theme.MonoFont) role = UiFontRole.Mono;
            else return false;
            return true;
        }
    }
}
