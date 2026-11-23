using System;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Persistence;
using UnityEngine;

namespace UayBalam.NeonMarimba.Localization
{
    /// <summary>
    /// The UI language (UI-18), plain C#: the saved choice (<see cref="SettingsModel.Language"/>, the headset's language
    /// while it's System) resolved to one of <see cref="Languages"/>, the string table's text in it, and its fonts. Raises
    /// <see cref="Changed"/> when the shown language changes; panels (<see cref="LocalizedPanel"/>) and the views that write
    /// their own texts listen. Registered by GameBootstrap.
    /// </summary>
    public sealed class LocalizationService
    {
        readonly StringTable _table;
        readonly SettingsModel _settings;
        readonly SystemLanguage _system;
        readonly TMP_FontAsset[] _fonts = new TMP_FontAsset[Languages.Count * 3];
        GameLanguage _setting;

        /// <param name="settings">Where the choice is saved; null keeps it here (tests).</param>
        /// <param name="fonts">Each language's own fonts (LocalizationConfig.Fonts); null for none.</param>
        public LocalizationService(StringTable table, SystemLanguage system, SettingsModel settings = null,
            LocalizationConfig.FontSet[] fonts = null)
        {
            _table = table ?? StringTable.Empty;
            _system = system;
            _settings = settings;
            if (fonts != null)
            {
                foreach (LocalizationConfig.FontSet set in fonts)
                {
                    int at = Languages.Index(set.Language) * 3;
                    _fonts[at + (int)UiFontRole.Title] = set.Title;
                    _fonts[at + (int)UiFontRole.Body] = set.Body;
                    _fonts[at + (int)UiFontRole.Mono] = set.Mono;
                }
            }

            _setting = settings != null ? settings.Language : GameLanguage.System;
            Current = Languages.Resolve(_setting, _system);
            if (_settings != null) _settings.Changed += OnSettingChanged;
        }

        /// <summary>The language shown now (never System).</summary>
        public GameLanguage Current { get; private set; }

        /// <summary>The saved choice: a language, or System.</summary>
        public GameLanguage Setting => _settings != null ? _settings.Language : _setting;

        public StringTable Table => _table;

        /// <summary>Raised with the new language when the shown language changes.</summary>
        public event Action<GameLanguage> Changed;

        /// <summary>Picks a language (the picker); saved through SettingsModel.</summary>
        public void Choose(GameLanguage language)
        {
            if (_settings != null)
            {
                _settings.Language = language; // OnSettingChanged resolves it
                return;
            }

            _setting = language;
            Resolve();
        }

        /// <summary>The text of <paramref name="id"/> (see <see cref="StringTable"/>) in the current language.</summary>
        public string Text(string id) => _table.Get(id, Current);

        /// <summary>The current language's font for <paramref name="role"/>; null keeps the UI-11 one.</summary>
        public TMP_FontAsset Font(UiFontRole role) => Font(Current, role);

        public TMP_FontAsset Font(GameLanguage language, UiFontRole role) => _fonts[Languages.Index(language) * 3 + (int)role];

        void OnSettingChanged(SettingField field)
        {
            if (field == SettingField.Language) Resolve();
        }

        void Resolve()
        {
            GameLanguage next = Languages.Resolve(Setting, _system);
            if (next == Current) return;

            Current = next;
            Changed?.Invoke(next);
        }
    }

    /// <summary>Lookups that read English when there's no service (edit-mode tests, setup).</summary>
    public static class LocalizationServiceExtensions
    {
        /// <summary>The text of <paramref name="id"/> in the current language, or its English text with no service.</summary>
        public static string T(this LocalizationService localization, string id) =>
            localization != null ? localization.Text(id) : StringTable.EnglishOf(id);

        /// <summary>The current language, English with no service.</summary>
        public static GameLanguage LanguageOrEnglish(this LocalizationService localization) =>
            localization != null ? localization.Current : GameLanguage.English;
    }
}
