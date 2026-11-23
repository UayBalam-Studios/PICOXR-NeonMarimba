using System;
using System.Collections.Generic;
using TMPro;
using UayBalam.NeonMarimba.Core;
using UnityEngine;

namespace UayBalam.NeonMarimba.Localization
{
    /// <summary>
    /// A setup-built panel in every language (UI-18), on its prefab root. Setup builds the panel once per language and
    /// stores what differs: the id of each static text (the table row it shows), the font role of every text (Chinese
    /// swaps the UI-11 faces for Noto Sans SC), and the rects whose position or size depend on the language (a chip as wide
    /// as its word, an icon centered with its label). Applying a language sets all three; texts the views write
    /// (<see cref="RuntimeTextAttribute"/>) keep their text and take only the font. Worded texts shrink to fit their box
    /// (TMP auto-size, down to <see cref="MinFitScale"/> of their size) in Spanish and Chinese; English shows them as
    /// built. Applied on enable and whenever the language changes, inactive pages included; nothing runs per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LocalizedPanel : MonoBehaviour
    {
        [Tooltip("The static texts, and the string table id each shows.")]
        [SerializeField] TMP_Text[] _texts = Array.Empty<TMP_Text>();
        [SerializeField] string[] _ids = Array.Empty<string>();

        [Tooltip("Every text whose face follows the language, its UI-11 role and its English font.")]
        [SerializeField] TMP_Text[] _fontTexts = Array.Empty<TMP_Text>();
        [SerializeField] UiFontRole[] _roles = Array.Empty<UiFontRole>();
        [SerializeField] TMP_FontAsset[] _baseFonts = Array.Empty<TMP_FontAsset>();

        [Tooltip("Worded texts that shrink to fit outside English, and their built size.")]
        [SerializeField] TMP_Text[] _fitTexts = Array.Empty<TMP_Text>();
        [SerializeField] float[] _fitSizes = Array.Empty<float>();
        [Tooltip("Per fit text: how far it may shrink (0: MinFitScale), and whether it shrinks in English too.")]
        [SerializeField] float[] _fitMins = Array.Empty<float>();
        [SerializeField] bool[] _fitAlways = Array.Empty<bool>();
        [SerializeField, Range(0.5f, 1f)] float _minFitScale = 0.8f;

        [Tooltip("Rects laid out per language: Languages.Count entries each (x, y = anchored position; z, w = size).")]
        [SerializeField] RectTransform[] _rects = Array.Empty<RectTransform>();
        [SerializeField] Vector4[] _layout = Array.Empty<Vector4>();

        LocalizationService _localization;
        GameLanguage _applied = GameLanguage.System;

        public IReadOnlyList<TMP_Text> Texts => _texts;
        public IReadOnlyList<string> Ids => _ids;
        public IReadOnlyList<TMP_Text> FontTexts => _fontTexts;
        public IReadOnlyList<UiFontRole> Roles => _roles;
        public IReadOnlyList<TMP_FontAsset> BaseFonts => _baseFonts;
        public IReadOnlyList<RectTransform> Rects => _rects;
        public IReadOnlyList<Vector4> Layout => _layout;
        public IReadOnlyList<TMP_Text> FitTexts => _fitTexts;
        public IReadOnlyList<float> FitSizes => _fitSizes;
        public float MinFitScale => _minFitScale;

        /// <summary>The smallest size fit text <paramref name="index"/> may take in <paramref name="language"/> (its size when it doesn't shrink there).</summary>
        public float MinFitSize(int index, GameLanguage language)
        {
            float size = _fitSizes[index];
            bool always = index < _fitAlways.Length && _fitAlways[index];
            if (language == GameLanguage.English && !always) return size;

            float scale = index < _fitMins.Length && _fitMins[index] > 0f ? _fitMins[index] : _minFitScale;
            return Mathf.Round(size * scale * 10f) / 10f;
        }

        /// <summary>The language applied last; System before the first.</summary>
        public GameLanguage Applied => _applied;

        void OnEnable()
        {
            if (_localization == null) GameServices.Registry.TryGet(out _localization);
            if (_localization == null) return;

            _localization.Changed += OnChanged;
            if (_applied != _localization.Current) Apply(_localization);
        }

        void OnDisable()
        {
            if (_localization != null) _localization.Changed -= OnChanged;
        }

        void OnChanged(GameLanguage language) => Apply(_localization);

        /// <summary>Shows the panel in <paramref name="localization"/>'s current language.</summary>
        public void Apply(LocalizationService localization)
        {
            if (localization == null) return;

            GameLanguage language = localization.Current;
            int lang = Languages.Index(language);
            int count = Mathf.Min(_texts.Length, _ids.Length);
            for (int i = 0; i < count; i++)
            {
                if (_texts[i] != null) _texts[i].text = localization.Table.Get(_ids[i], language);
            }

            count = Mathf.Min(_fontTexts.Length, Mathf.Min(_roles.Length, _baseFonts.Length));
            for (int i = 0; i < count; i++)
            {
                TMP_Text text = _fontTexts[i];
                if (text == null) continue;

                TMP_FontAsset font = localization.Font(language, _roles[i]);
                if (font == null) font = _baseFonts[i];
                if (font == null || text.font == font) continue;

                text.font = font;
                text.fontSharedMaterial = font.material;
            }

            count = Mathf.Min(_fitTexts.Length, _fitSizes.Length);
            for (int i = 0; i < count; i++)
            {
                TMP_Text text = _fitTexts[i];
                if (text == null) continue;

                float size = _fitSizes[i];
                float min = MinFitSize(i, language);
                text.enableAutoSizing = min < size;
                text.fontSizeMax = size;
                text.fontSizeMin = min;
                text.fontSize = size;
            }

            count = Mathf.Min(_rects.Length, _layout.Length / Languages.Count);
            for (int i = 0; i < count; i++)
            {
                RectTransform rect = _rects[i];
                if (rect == null) continue;

                Vector4 at = _layout[i * Languages.Count + lang];
                rect.anchoredPosition = new Vector2(at.x, at.y);
                rect.sizeDelta = new Vector2(at.z, at.w);
            }

            _applied = language;
        }

        /// <summary>Setup only: stores what <see cref="Apply"/> sets (LocalizedPanelBaker).</summary>
        public void Configure(TMP_Text[] texts, string[] ids, TMP_Text[] fontTexts, UiFontRole[] roles, TMP_FontAsset[] baseFonts,
            TMP_Text[] fitTexts, float[] fitSizes, float[] fitMins, bool[] fitAlways, float minFitScale, RectTransform[] rects, Vector4[] layout)
        {
            _fitTexts = fitTexts;
            _fitSizes = fitSizes;
            _fitMins = fitMins;
            _fitAlways = fitAlways;
            _minFitScale = minFitScale;
            _texts = texts;
            _ids = ids;
            _fontTexts = fontTexts;
            _roles = roles;
            _baseFonts = baseFonts;
            _rects = rects;
            _layout = layout;
            _applied = GameLanguage.System;
        }
    }
}
