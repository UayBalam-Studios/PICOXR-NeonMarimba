using TMPro;
using UayBalam.NeonMarimba.Localization;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// The UI languages (UI-18): the string table and each language's fonts. Built by SetupLanguages; GameBootstrap makes
    /// the <see cref="LocalizationService"/> from it.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Localization Config", fileName = "LocalizationConfig")]
    public sealed class LocalizationConfig : ScriptableObject
    {
        /// <summary>A language's own typefaces; an empty one keeps the UI-11 font of that role.</summary>
        [System.Serializable]
        public struct FontSet
        {
            public GameLanguage Language;
            public TMP_FontAsset Title;
            public TMP_FontAsset Body;
            public TMP_FontAsset Mono;
        }

        [Tooltip("Config/Localization/Strings.txt: context, en, es, zh, note.")]
        public TextAsset Table;

        [Tooltip("Fonts that replace the UI-11 ones in a language whose script they lack (Chinese: Noto Sans SC Bold and Medium).")]
        public FontSet[] Fonts = new FontSet[0];

        [Tooltip("A localized text shrinks to fit its box down to this fraction of its size (TMP auto-size); the fit tests require every string to fit at it.")]
        [Range(0.5f, 1f)] public float MinFitScale = 0.8f;
    }
}
