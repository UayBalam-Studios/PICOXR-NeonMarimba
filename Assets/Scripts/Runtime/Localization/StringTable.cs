using System;
using System.Collections.Generic;
using System.Text;

namespace UayBalam.NeonMarimba.Localization
{
    /// <summary>
    /// The UI's strings in every language (UI-18), plain C#, parsed once from Config/Localization/Strings.txt. A row is
    /// identified by its English text, as gettext does, plus an optional context where one English text needs two
    /// translations ("Soft" mallets, "Soft" strikes): its id is <see cref="Id"/>(context, english). Columns are found by
    /// their header names (context, en, es, zh, note); cells unescape \n, \t and \\. An empty translation falls back to the
    /// English text, so a missing row or cell shows English rather than nothing. Lookups return the stored strings and
    /// allocate nothing.
    /// </summary>
    public sealed class StringTable
    {
        /// <summary>Joins a context to its English text in an id (gettext's EOT).</summary>
        public const char ContextSeparator = '\u0004';

        /// <summary>The header name of the context column; a "note" column (for translators) and any other is ignored.</summary>
        public const string ContextColumn = "context";

        readonly Dictionary<string, string[]> _rows = new Dictionary<string, string[]>(StringComparer.Ordinal);
        readonly List<string> _ids = new List<string>();

        public static readonly StringTable Empty = new StringTable();

        /// <summary>Every row's id, in file order.</summary>
        public IReadOnlyList<string> Ids => _ids;

        public int Count => _ids.Count;

        /// <summary>The id of <paramref name="english"/> in <paramref name="context"/> (just the English text without one).</summary>
        public static string Id(string context, string english) =>
            string.IsNullOrEmpty(context) ? english : context + ContextSeparator + english;

        /// <summary>The English text of an id (allocates for a context id: for setup and tests).</summary>
        public static string EnglishOf(string id)
        {
            if (id == null) return string.Empty;

            int at = id.IndexOf(ContextSeparator);
            return at < 0 ? id : id.Substring(at + 1);
        }

        public bool Contains(string id) => id != null && _rows.ContainsKey(id);

        /// <summary>The row's text in <paramref name="language"/>, false when the row or that cell is missing.</summary>
        public bool TryGet(string id, GameLanguage language, out string text)
        {
            if (id != null && _rows.TryGetValue(id, out string[] row))
            {
                text = row[Languages.Index(language)];
                return !string.IsNullOrEmpty(text);
            }

            text = null;
            return false;
        }

        /// <summary>The row's text in <paramref name="language"/>, else its English text, else the id's English part.</summary>
        public string Get(string id, GameLanguage language)
        {
            if (id == null) return string.Empty;
            if (!_rows.TryGetValue(id, out string[] row)) return EnglishOf(id);

            string text = row[Languages.Index(language)];
            return string.IsNullOrEmpty(text) ? row[0] : text;
        }

        /// <summary>
        /// Parses tab-separated text: a header row naming the columns, then one row per string. Blank lines and lines
        /// starting with # are skipped. <paramref name="errors"/> lists rows without English, rows with too few cells and
        /// repeated ids (the first is kept).
        /// </summary>
        public static StringTable Parse(string tsv, List<string> errors = null)
        {
            var table = new StringTable();
            if (string.IsNullOrEmpty(tsv)) return table;

            string[] lines = tsv.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int context = -1;
            var languageColumns = new int[Languages.Count];
            bool header = false;
            for (int n = 0; n < lines.Length; n++)
            {
                string line = lines[n];
                if (line.Length == 0 || line[0] == '#' || line.Trim().Length == 0) continue;

                string[] cells = line.Split('\t');
                if (!header)
                {
                    header = true;
                    for (int i = 0; i < languageColumns.Length; i++) languageColumns[i] = -1;
                    for (int c = 0; c < cells.Length; c++)
                    {
                        string name = cells[c].Trim();
                        if (name == ContextColumn) context = c;
                        for (int i = 0; i < Languages.Count; i++)
                        {
                            if (name == Languages.Code(Languages.FromIndex(i))) languageColumns[i] = c;
                        }
                    }

                    if (languageColumns[0] < 0) errors?.Add("The header has no \"en\" column.");
                    continue;
                }

                if (languageColumns[0] < 0 || cells.Length <= languageColumns[0])
                {
                    errors?.Add($"Line {n + 1}: no English text.");
                    continue;
                }

                var row = new string[Languages.Count];
                for (int i = 0; i < Languages.Count; i++)
                {
                    int c = languageColumns[i];
                    row[i] = c >= 0 && c < cells.Length ? Unescape(cells[c]) : string.Empty;
                }

                if (string.IsNullOrEmpty(row[0]))
                {
                    errors?.Add($"Line {n + 1}: no English text.");
                    continue;
                }

                string ctx = context >= 0 && context < cells.Length ? cells[context].Trim() : string.Empty;
                string id = Id(ctx, row[0]);
                if (table._rows.ContainsKey(id))
                {
                    errors?.Add($"Line {n + 1}: \"{id.Replace(ContextSeparator, '|')}\" is repeated.");
                    continue;
                }

                table._rows.Add(id, row);
                table._ids.Add(id);
            }

            return table;
        }

        /// <summary>Every character the table's <paramref name="language"/> column uses (for the font atlases).</summary>
        public string Characters(GameLanguage language)
        {
            var seen = new HashSet<char>();
            var text = new StringBuilder();
            int column = Languages.Index(language);
            foreach (string id in _ids)
            {
                foreach (char c in _rows[id][column])
                {
                    if (c >= ' ' && seen.Add(c)) text.Append(c);
                }
            }

            return text.ToString();
        }

        static string Unescape(string cell)
        {
            if (cell.IndexOf('\\') < 0) return cell;

            var text = new StringBuilder(cell.Length);
            for (int i = 0; i < cell.Length; i++)
            {
                char c = cell[i];
                if (c != '\\' || i == cell.Length - 1)
                {
                    text.Append(c);
                    continue;
                }

                char next = cell[++i];
                text.Append(next == 'n' ? '\n' : next == 't' ? '\t' : next);
            }

            return text.ToString();
        }
    }
}
