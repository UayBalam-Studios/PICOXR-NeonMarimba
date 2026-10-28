using UnityEngine;
using Layout = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Writes SelvaLacandonaLayout to ArtSource/selva_layout.json (GM-20) so the Blender kit (kit/Selva/_selva.py) builds
    /// around the same world: the terrain's roots under the hero ceibas, the deck's bollards, each ceiba's band. The
    /// layout stays the single source; a test keeps the file current. Positions are Unity world space (x right, y up,
    /// z toward the temple); the Blender side converts. LayoutJsonWriter keeps the text stable.
    /// </summary>
    public static class SelvaLayoutExport
    {
        public const string Path = "ArtSource/selva_layout.json";

        public static string Json()
        {
            var json = new LayoutJsonWriter();
            json.Number("seed", Layout.Seed);
            json.Number("deckHexRadius", Layout.DeckHexRadius);
            json.Number("deckSkirtRadius", Layout.DeckSkirtRadius);
            json.Number("deckSkirtDepth", Layout.DeckSkirtDepth);
            json.Number("deckCell", Layout.DeckCell);
            json.Number("terrainRadius", Layout.TerrainRadius);
            json.Number("skyRadius", Layout.SkyRadius);
            json.Number("templeBase", Layout.TempleBase);
            json.Number("templeHeight", Layout.TempleHeight);
            json.Entry("temple", Point(Layout.TemplePosition, 0f, 1f, 0));
            json.Entry("crown", Point(Layout.CrownPosition, 180f, Layout.CrownRadius, 0));

            json.List("bollards", Layout.BollardAzimuths.Length, i => At(Layout.Bollard(i)));
            json.List("heliconias", 24, i => At(Layout.Heliconia(i / 12, i % 12), kind: i % 12));
            json.List("noteBeacons", Layout.NoteBeaconCount, i => At(Layout.NoteBeacon(i), Layout.NoteBeaconTop(i)));
            json.List("speakers", Layout.SpeakerAzimuths.Length, i => At(Layout.Speaker(i)));
            json.List("lamps", Layout.LampAzimuths.Length, i => At(Layout.Lamp(i)));
            json.List("stelae", Layout.StelaAzimuths.Length, i => At(Layout.Stela(i)));
            json.List("ceibas", Layout.CeibaCount, i => At(Layout.Ceiba(i), kind: Layout.CeibaBands[i]));
            json.List("signs", Layout.Signs.Length, i => At(Layout.Signs[i]));
            json.List("understory", Layout.Understory.Length, i => At(Layout.Understory[i]));
            json.List("machines", Layout.Machines.Length, i => At(Layout.Machines[i]));
            json.List("pipeRack", 7, i => Point(Layout.PipeRack.Position + Layout.OnCircle(5f * i, Layout.PipeRackAzimuth), Layout.PipeRackAzimuth, 1f, 0));
            json.List("river", Layout.RiverPath.Length, i => Point(new Vector3(Layout.RiverPath[i].x, 0f, Layout.RiverPath[i].y), 0f, Layout.RiverPath[i].z, 0));
            json.Entry("sluice", Point(Layout.SluicePosition, Layout.SluiceYaw, 1f, 0));
            json.List("farCeibas", Layout.FarCeibas.Length, i => At(Layout.FarCeibas[i]));
            json.List("props", Layout.Props.Length, i => At(Layout.Props[i]));
            json.List("drones", Layout.Drones.Length, i => At(Layout.Drones[i]), last: true);
            return json.Finish();
        }

        /// <summary>Writes the file if it changed; true when it did.</summary>
        public static bool Write() => LayoutJsonWriter.WriteFile(Path, Json());

        static string At(Layout.Placement p, float scale = 1f, int kind = 0) => Point(p.Position, p.Azimuth + 180f, scale, kind);

        static string At(Layout.Scatter s) => Point(s.Position, s.Yaw, s.Scale, s.Kind);

        static string Point(Vector3 position, float yaw, float scale, int kind) => LayoutJsonWriter.Point(position, yaw, scale, kind);
    }
}
