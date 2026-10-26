using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Layout = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Writes SelvaLacandonaLayout to ArtSource/selva_layout.json (GM-20) so the Blender kit (kit/Selva/_selva.py) builds
    /// around the same world: the terrain's roots under the hero ceibas, the deck's bollards, each ceiba's band. The
    /// layout stays the single source; a test keeps the file current. Positions are Unity world space (x right, y up,
    /// z toward the temple); the Blender side converts. Numbers are rounded to 4 decimals (0.1 mm) and printed
    /// culture-invariant, one point per line, so the text is stable across machines and diffs stay readable.
    /// </summary>
    public static class SelvaLayoutExport
    {
        public const string Path = "ArtSource/selva_layout.json";

        public static string Json()
        {
            var json = new StringBuilder("{\n");
            Number(json, "seed", Layout.Seed);
            Number(json, "deckHexRadius", Layout.DeckHexRadius);
            Number(json, "deckSkirtRadius", Layout.DeckSkirtRadius);
            Number(json, "deckSkirtDepth", Layout.DeckSkirtDepth);
            Number(json, "deckCell", Layout.DeckCell);
            Number(json, "terrainRadius", Layout.TerrainRadius);
            Number(json, "skyRadius", Layout.SkyRadius);
            Number(json, "templeBase", Layout.TempleBase);
            Number(json, "templeHeight", Layout.TempleHeight);
            json.Append("  \"temple\": ").Append(Point(Layout.TemplePosition, 0f, 1f, 0)).Append(",\n");
            json.Append("  \"crown\": ").Append(Point(Layout.CrownPosition, 180f, Layout.CrownRadius, 0)).Append(",\n");

            List(json, "bollards", Layout.BollardAzimuths.Length, i => At(Layout.Bollard(i)));
            List(json, "heliconias", 24, i => At(Layout.Heliconia(i / 12, i % 12), kind: i % 12));
            List(json, "noteBeacons", Layout.NoteBeaconCount, i => At(Layout.NoteBeacon(i), Layout.NoteBeaconTop(i)));
            List(json, "speakers", Layout.SpeakerAzimuths.Length, i => At(Layout.Speaker(i)));
            List(json, "lamps", Layout.LampAzimuths.Length, i => At(Layout.Lamp(i)));
            List(json, "stelae", Layout.StelaAzimuths.Length, i => At(Layout.Stela(i)));
            List(json, "ceibas", Layout.CeibaCount, i => At(Layout.Ceiba(i), kind: Layout.CeibaBands[i]));
            List(json, "signs", Layout.Signs.Length, i => At(Layout.Signs[i]));
            List(json, "understory", Layout.Understory.Length, i => At(Layout.Understory[i]));
            List(json, "machines", Layout.Machines.Length, i => At(Layout.Machines[i]));
            List(json, "pipeRack", 7, i => Point(Layout.PipeRack.Position + Layout.OnCircle(5f * i, Layout.PipeRackAzimuth), Layout.PipeRackAzimuth, 1f, 0));
            List(json, "river", Layout.RiverPath.Length, i => Point(new Vector3(Layout.RiverPath[i].x, 0f, Layout.RiverPath[i].y), 0f, Layout.RiverPath[i].z, 0));
            json.Append("  \"sluice\": ").Append(Point(Layout.SluicePosition, Layout.SluiceYaw, 1f, 0)).Append(",\n");
            List(json, "farCeibas", Layout.FarCeibas.Length, i => At(Layout.FarCeibas[i]));
            List(json, "props", Layout.Props.Length, i => At(Layout.Props[i]));
            List(json, "drones", Layout.Drones.Length, i => At(Layout.Drones[i]), last: true);
            return json.Append("}\n").ToString();
        }

        /// <summary>Writes the file if it changed; true when it did.</summary>
        public static bool Write()
        {
            string json = Json();
            if (File.Exists(Path) && File.ReadAllText(Path).Replace("\r\n", "\n") == json) return false;
            // Truncating it in place fails on Windows while another process maps it (Blender, an indexer): swap in a new file.
            File.WriteAllText(Path + ".tmp", json);
            if (File.Exists(Path)) File.Replace(Path + ".tmp", Path, null);
            else File.Move(Path + ".tmp", Path);
            Debug.Log($"[Setup] Wrote {Path}.");
            return true;
        }

        static void Number(StringBuilder json, string key, float value) =>
            json.Append("  \"").Append(key).Append("\": ").Append(Format(value)).Append(",\n");

        static void List(StringBuilder json, string key, int count, System.Func<int, string> item, bool last = false)
        {
            json.Append("  \"").Append(key).Append("\": [");
            for (int i = 0; i < count; i++) json.Append(i == 0 ? "\n    " : ",\n    ").Append(item(i));
            json.Append(count > 0 ? "\n  ]" : "]").Append(last ? "\n" : ",\n");
        }

        static string At(Layout.Placement p, float scale = 1f, int kind = 0) => Point(p.Position, p.Azimuth + 180f, scale, kind);

        static string At(Layout.Scatter s) => Point(s.Position, s.Yaw, s.Scale, s.Kind);

        static string Point(Vector3 position, float yaw, float scale, int kind) =>
            $"{{\"x\": {Format(position.x)}, \"y\": {Format(position.y)}, \"z\": {Format(position.z)}, " +
            $"\"yaw\": {Format(yaw)}, \"scale\": {Format(scale)}, \"kind\": {kind}}}";

        // Four decimals: 0.1 mm, and stable text across machines ("-0" prints as "0").
        static string Format(float value)
        {
            double rounded = System.Math.Round(value, 4, System.MidpointRounding.AwayFromZero);
            return (rounded == 0.0 ? 0.0 : rounded).ToString("0.####", CultureInfo.InvariantCulture);
        }
    }
}
