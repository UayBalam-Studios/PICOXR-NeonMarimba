using UayBalam.NeonMarimba.Instrument;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The Options › Practice preview's text and lighting (UI-06, GM-28), plain C#. The preview shows the whole marimba at
    /// the chosen size (<see cref="MarimbaPreviewLayout"/>): in-scale bars are lit and out-of-scale bars dimmed while the
    /// scale highlight is on, every bar while it's off, as on the instrument. Display names use ♯; the titles ("C major
    /// pentatonic") and size lines are built once, so showing one allocates nothing.
    /// </summary>
    public static class ScalePreview
    {
        static readonly string[] Letters = { "C", "C♯", "D", "D♯", "E", "F", "F♯", "G", "G♯", "A", "A♯", "B" };
        static readonly string[] Solfege = { "Do", "Do♯", "Re", "Re♯", "Mi", "Fa", "Fa♯", "Sol", "Sol♯", "La", "La♯", "Ti" };
        static readonly string[] ScaleNames = { "major", "minor", "major pentatonic", "minor pentatonic", "blues" };
        static readonly string[] Titles = BuildTitles();
        static readonly string[] SizeLines = { "Preview · Compact · 37 bars", "Preview · Standard · 52 bars", "Preview · Concert · 61 bars" };

        /// <summary>The key names on the Options key chips (C … B).</summary>
        public static string KeyName(int pitchClass) => Letters[NoteMath.PitchClass(pitchClass)];

        /// <summary>A bar's label; empty when labels are off.</summary>
        public static string Label(NoteLabelMode mode, int pitchClass)
        {
            if (mode == NoteLabelMode.Off) return string.Empty;
            return mode == NoteLabelMode.Solfege ? Solfege[NoteMath.PitchClass(pitchClass)] : Letters[NoteMath.PitchClass(pitchClass)];
        }

        /// <summary>"C major pentatonic" (the view shows it uppercase).</summary>
        public static string Title(int root, ScaleType type) => Titles[NoteMath.PitchClass(root) * ScaleNames.Length + (int)type];

        /// <summary>"Preview · Standard · 52 bars".</summary>
        public static string SizeLine(RangePreset range) => SizeLines[(int)range];

        /// <summary>A bar is lit when it's in the scale, or always while highlighting is off.</summary>
        public static bool Lit(int midi, bool highlight, int root, ScaleType type) => !highlight || ScaleMath.InScale(midi, root, type);

        static string[] BuildTitles()
        {
            var titles = new string[Letters.Length * ScaleNames.Length];
            for (int root = 0; root < Letters.Length; root++)
            {
                for (int type = 0; type < ScaleNames.Length; type++) titles[root * ScaleNames.Length + type] = $"{Letters[root]} {ScaleNames[type]}";
            }

            return titles;
        }
    }
}
