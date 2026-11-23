using System;

namespace UayBalam.NeonMarimba.Localization
{
    /// <summary>
    /// Marks a string (const or static) or a static string array whose texts the UI shows through
    /// <see cref="LocalizationService.Text"/> (UI-18): each must be a row of the string table, which the localization tests
    /// check. Null and empty entries are skipped.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class LocalizedAttribute : Attribute
    {
    }

    /// <summary>
    /// Marks a serialized TMP_Text (or array) that its view writes at runtime (UI-18): setup leaves its text to the view
    /// instead of localizing it, but <see cref="LocalizedPanel"/> still sets its font for the language, unless
    /// <see cref="KeepFont"/> (a world's name, always in its UI-11 face), and lets it shrink to fit outside English.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class RuntimeTextAttribute : Attribute
    {
        public bool KeepFont { get; set; }

        /// <summary>It shrinks to fit in English too (a line some of whose texts are longer than its box).</summary>
        public bool FitInEnglish { get; set; }

        /// <summary>How far it may shrink (a fraction of its size); 0 keeps the panel's MinFitScale.</summary>
        public float MinFitScale { get; set; }
    }
}
