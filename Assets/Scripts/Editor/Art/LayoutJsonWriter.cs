using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Writes a world layout for its Blender kit (ArtSource/&lt;world&gt;_layout.json): one entry per line, points one per
    /// line, numbers rounded to 4 decimals (0.1 mm) and printed culture-invariant, so the text is stable across machines
    /// and diffs stay readable. Positions are Unity world space; the Blender side converts.
    /// </summary>
    public sealed class LayoutJsonWriter
    {
        readonly StringBuilder _json = new StringBuilder("{\n");

        public LayoutJsonWriter Number(string key, float value) => Entry(key, Format(value));

        public LayoutJsonWriter Text(string key, string value) => Entry(key, Quote(value));

        public LayoutJsonWriter Entry(string key, string value)
        {
            _json.Append("  \"").Append(key).Append("\": ").Append(value).Append(",\n");
            return this;
        }

        /// <summary>A list, one item per line; the last entry of the file closes without a comma.</summary>
        public LayoutJsonWriter List(string key, int count, Func<int, string> item, bool last = false)
        {
            _json.Append("  \"").Append(key).Append("\": [");
            for (int i = 0; i < count; i++) _json.Append(i == 0 ? "\n    " : ",\n    ").Append(item(i));
            _json.Append(count > 0 ? "\n  ]" : "]").Append(last ? "\n" : ",\n");
            return this;
        }

        /// <summary>The finished text (call once, after the last entry).</summary>
        public string Finish() => _json.Append("}\n").ToString();

        public static string Point(Vector3 position, float yaw, float scale, int kind) =>
            $"{{\"x\": {Format(position.x)}, \"y\": {Format(position.y)}, \"z\": {Format(position.z)}, " +
            $"\"yaw\": {Format(yaw)}, \"scale\": {Format(scale)}, \"kind\": {kind}}}";

        /// <summary>A flat object of named numbers.</summary>
        public static string Fields(params (string Key, float Value)[] fields)
        {
            var text = new StringBuilder("{");
            for (int i = 0; i < fields.Length; i++) text.Append(i == 0 ? "\"" : ", \"").Append(fields[i].Key).Append("\": ").Append(Format(fields[i].Value));
            return text.Append('}').ToString();
        }

        public static string Quote(string value) => "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        // Four decimals: 0.1 mm, and stable text across machines ("-0" prints as "0").
        public static string Format(float value)
        {
            double rounded = Math.Round(value, 4, MidpointRounding.AwayFromZero);
            return (rounded == 0.0 ? 0.0 : rounded).ToString("0.####", CultureInfo.InvariantCulture);
        }

        /// <summary>Writes the file if it changed; true when it did.</summary>
        public static bool WriteFile(string path, string json)
        {
            if (File.Exists(path) && File.ReadAllText(path).Replace("\r\n", "\n") == json) return false;
            // Truncating it in place fails on Windows while another process maps it (Blender, an indexer): swap in a new file.
            File.WriteAllText(path + ".tmp", json);
            if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
            else File.Move(path + ".tmp", path);
            Debug.Log($"[Setup] Wrote {path}.");
            return true;
        }
    }
}
