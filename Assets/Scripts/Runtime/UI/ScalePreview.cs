using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The Options › Practice preview's text and lighting (UI-06, GM-28), plain C#. The preview shows the whole marimba at
    /// the chosen size (<see cref="MarimbaPreviewLayout"/>): in-scale bars are lit and out-of-scale bars dimmed while the
    /// scale highlight is on, every bar while it's off, as on the instrument. Display names use ♯. The English names here
    /// are the string table's ids; <see cref="ScaleTexts"/> holds them in the UI language (UI-18).
    /// </summary>
    public static class ScalePreview
    {
        /// <summary>The key chips' context in the string table: Spanish names keys in solfège (Do, Re…), the others in letters.</summary>
        public const string KeyContext = "key";

        static readonly string[] Letters = { "C", "C♯", "D", "D♯", "E", "F", "F♯", "G", "G♯", "A", "A♯", "B" };
        static readonly string[] Solfege = { "Do", "Do♯", "Re", "Re♯", "Mi", "Fa", "Fa♯", "Sol", "Sol♯", "La", "La♯", "Ti" };

        /// <summary>The key names' ids ("key" + C … B).</summary>
        [Localized] public static readonly string[] KeyIds = BuildKeyIds();

        /// <summary>Lowercase scale names for the preview title ("C major pentatonic").</summary>
        [Localized] public static readonly string[] ScaleNames = { "major", "minor", "major pentatonic", "minor pentatonic", "blues" };

        [Localized] public static readonly string[] SizeLines = { "Preview · Compact · 37 bars", "Preview · Standard · 52 bars", "Preview · Concert · 61 bars" };

        /// <summary>The English key names on the Options key chips (C … B).</summary>
        public static string KeyName(int pitchClass) => Letters[NoteMath.PitchClass(pitchClass)];

        /// <summary>A bar's label; empty when labels are off. <paramref name="si"/>: B's solfège name is "Si".</summary>
        public static string Label(NoteLabelMode mode, int pitchClass, bool si = false)
        {
            if (mode == NoteLabelMode.Off) return string.Empty;

            int pc = NoteMath.PitchClass(pitchClass);
            if (mode != NoteLabelMode.Solfege) return Letters[pc];

            return si && pc == 11 ? "Si" : Solfege[pc];
        }

        /// <summary>"Preview · Standard · 52 bars" in English.</summary>
        public static string SizeLine(RangePreset range) => SizeLines[(int)range];

        /// <summary>A bar is lit when it's in the scale, or always while highlighting is off.</summary>
        public static bool Lit(int midi, bool highlight, int root, ScaleType type) => !highlight || ScaleMath.InScale(midi, root, type);

        static string[] BuildKeyIds()
        {
            var ids = new string[Letters.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = StringTable.Id(KeyContext, Letters[i]);
            return ids;
        }
    }

    /// <summary>
    /// The preview's titles ("C major pentatonic"; Spanish "Do pentatónica mayor", Chinese "C 大调五声音阶"), size lines and
    /// key names in the UI language (UI-18), built once per language, so showing one allocates nothing.
    /// </summary>
    public sealed class ScaleTexts
    {
        const int ScaleCount = 5;

        readonly string[] _keys = new string[12];
        readonly string[] _titles = new string[12 * ScaleCount];
        readonly string[] _sizeLines = new string[3];

        public ScaleTexts(LocalizationService localization = null) => Localize(localization);

        /// <summary>The language the texts are in.</summary>
        public GameLanguage Language { get; private set; }

        /// <summary>B's solfège name is "Si" in this language.</summary>
        public bool SolfegeSi => Languages.SolfegeSi(Language);

        public void Localize(LocalizationService localization)
        {
            Language = localization.LanguageOrEnglish();
            for (int root = 0; root < _keys.Length; root++) _keys[root] = localization.T(ScalePreview.KeyIds[root]);
            for (int root = 0; root < _keys.Length; root++)
            {
                for (int type = 0; type < ScaleCount; type++)
                {
                    _titles[root * ScaleCount + type] = _keys[root] + " " + localization.T(ScalePreview.ScaleNames[type]);
                }
            }

            for (int i = 0; i < _sizeLines.Length; i++) _sizeLines[i] = localization.T(ScalePreview.SizeLines[i]);
        }

        public string KeyName(int pitchClass) => _keys[NoteMath.PitchClass(pitchClass)];

        /// <summary>The preview title (the view shows it uppercase).</summary>
        public string Title(int root, ScaleType type) => _titles[NoteMath.PitchClass(root) * ScaleCount + (int)type];

        public string SizeLine(RangePreset range) => _sizeLines[(int)range];
    }
}
