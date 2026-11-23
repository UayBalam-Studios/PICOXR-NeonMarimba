using UnityEngine;

namespace UayBalam.NeonMarimba.Localization
{
    /// <summary>
    /// The UI languages (UI-18): English, Spanish and Simplified Chinese, in their table columns' order. The saved setting
    /// can also be <see cref="System"/>: follow the headset's language (the default, until the player picks one).
    /// </summary>
    public enum GameLanguage
    {
        System = -1,
        English = 0,
        Spanish = 1,
        ChineseSimplified = 2,
    }

    /// <summary>The three typefaces' roles (UI-11), which a language may set to its own fonts (Chinese: Noto Sans SC).</summary>
    public enum UiFontRole
    {
        /// <summary>Chakra Petch 700; Noto Sans SC Bold in Chinese.</summary>
        Title,

        /// <summary>Chakra Petch 500; Noto Sans SC Medium in Chinese.</summary>
        Body,

        /// <summary>IBM Plex Mono 500; Noto Sans SC Medium in Chinese.</summary>
        Mono,
    }

    /// <summary>Facts about the languages (UI-18), plain C#.</summary>
    public static class Languages
    {
        public const int Count = 3;

        static readonly string[] Codes = { "en", "es", "zh" };

        /// <summary>Each language in its own words: the picker's chips, the same in every language.</summary>
        static readonly string[] Endonyms = { "English", "Español", "中文" };

        /// <summary>The table column of <paramref name="language"/>; <see cref="GameLanguage.System"/> and unknown values read as English.</summary>
        public static int Index(GameLanguage language) => language < GameLanguage.English || (int)language >= Count ? 0 : (int)language;

        public static GameLanguage FromIndex(int index) => index < 0 || index >= Count ? GameLanguage.English : (GameLanguage)index;

        /// <summary>The table header's column name ("en", "es", "zh").</summary>
        public static string Code(GameLanguage language) => Codes[Index(language)];

        public static string Endonym(GameLanguage language) => Endonyms[Index(language)];

        /// <summary>
        /// The headset's language as one of ours: any Chinese reads as Simplified Chinese (the China store's), Spanish as
        /// Spanish, everything else as English.
        /// </summary>
        public static GameLanguage FromSystem(SystemLanguage system)
        {
            switch (system)
            {
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.ChineseTraditional:
                    return GameLanguage.ChineseSimplified;
                case SystemLanguage.Spanish:
                    return GameLanguage.Spanish;
                default:
                    return GameLanguage.English;
            }
        }

        /// <summary>The language shown for a saved <paramref name="setting"/>: the headset's while it's System.</summary>
        public static GameLanguage Resolve(GameLanguage setting, SystemLanguage system) =>
            setting == GameLanguage.System ? FromSystem(system) : FromIndex((int)setting);

        /// <summary>Solfège names B "Si" in Spanish and Chinese, "Ti" in English (GM-28).</summary>
        public static bool SolfegeSi(GameLanguage language) => language == GameLanguage.Spanish || language == GameLanguage.ChineseSimplified;
    }
}
