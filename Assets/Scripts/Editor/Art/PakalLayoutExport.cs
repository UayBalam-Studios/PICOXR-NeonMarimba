using UnityEngine;
using Layout = UayBalam.NeonMarimba.Scenarios.Pakal.PakalLayout;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Writes PakalLayout to ArtSource/pakal_layout.json (GM-30) so the Blender kit (kit/Pakal/, Phase 15) builds the
    /// crypt around the same numbers: the vault's courses, the sarcophagus and its lid, the lords' niches, the stairway and
    /// the psychoduct's path. The layout stays the single source; a test keeps the file current. Positions are Unity world
    /// space (x right, y up, z toward the lid).
    /// </summary>
    public static class PakalLayoutExport
    {
        public const string Path = "ArtSource/pakal_layout.json";

        public static string Json()
        {
            var json = new LayoutJsonWriter();
            json.Number("seed", Layout.Seed);
            json.Entry("palette", "{" + string.Join(", ", new[]
            {
                Pair("jade", Layout.Palette.Jade), Pair("cinnabar", Layout.Palette.Cinnabar), Pair("gold", Layout.Palette.Gold),
                Pair("violet", Layout.Palette.Violet), Pair("bone", Layout.Palette.Bone), Pair("sky", Layout.Palette.Sky),
                Pair("orange", Layout.Palette.Orange), Pair("yellow", Layout.Palette.Yellow), Pair("rose", Layout.Palette.Rose),
            }) + "}");

            json.Number("halfWidth", Layout.HalfWidth);
            json.Number("backZ", Layout.BackZ);
            json.Number("frontZ", Layout.FrontZ);
            json.Number("floor", Layout.Floor);
            json.Number("wallHeight", Layout.WallHeight);
            json.Number("courseCount", Layout.CourseCount);
            json.Number("courseIn", Layout.CourseIn);
            json.Number("courseUp", Layout.CourseUp);
            json.Number("doorHalfWidth", Layout.DoorHalfWidth);
            json.Number("doorHeight", Layout.DoorHeight);

            json.Entry("dais", LayoutJsonWriter.Fields(("halfX", Layout.DaisHalfX), ("z0", Layout.DaisZ0), ("z1", Layout.DaisZ1), ("top", Layout.DaisTop)));
            json.Number("sarcophagusZ", Layout.SarcophagusZ);
            json.List("tiers", Layout.Tiers.Length, i => Box(Layout.Tiers[i]));
            json.Entry("box", Box(Layout.Box));
            json.Number("boxWall", Layout.BoxWall);
            json.Entry("lid", LayoutJsonWriter.Fields(("width", Layout.LidWidth), ("length", Layout.LidLength), ("thickness", Layout.LidThickness),
                ("tilt", Layout.LidTiltDegrees)));
            json.Entry("lidPivot", LayoutJsonWriter.Point(Layout.LidPivot, 0f, 1f, 0));
            json.Entry("mask", LayoutJsonWriter.Point(Layout.MaskPosition, 0f, Layout.MaskHeight, 0));

            json.List("lords", Layout.LordCount, k => LayoutJsonWriter.Point(Layout.Lord(k), Layout.LordYaw(k), 1f, k));
            json.List("lordChannels", Layout.LordCount, k => LayoutJsonWriter.Quote(Layout.LordChannels[k]));
            json.List("lordColors", Layout.LordCount, k => LayoutJsonWriter.Quote(Layout.LordColors[k]));
            json.Number("beamHeight", Layout.BeamHeight);
            json.List("beamZ", Layout.BeamZ.Length, i => LayoutJsonWriter.Format(Layout.BeamZ[i]));

            json.Entry("stair", LayoutJsonWriter.Fields(("width", Layout.StairWidth), ("z0", Layout.StairZ0), ("z1", Layout.StairZ1),
                ("steps", Layout.StairSteps), ("landing", Layout.StairLanding), ("headroom", Layout.StairHeadroom), ("top", Layout.StairTop)));
            json.Entry("ring", LayoutJsonWriter.Fields(("inner", Layout.RingInner), ("outer", Layout.RingOuter)));
            json.Entry("scaffold", LayoutJsonWriter.Fields(("x0", Layout.ScaffoldX.x), ("x1", Layout.ScaffoldX.y), ("z0", Layout.ScaffoldZ.x),
                ("z1", Layout.ScaffoldZ.y), ("levels", Layout.ScaffoldLevels), ("levelHeight", Layout.ScaffoldLevelHeight)));
            json.Entry("console", LayoutJsonWriter.Point(Layout.ConsolePosition, Layout.ConsoleYawDegrees, 1f, 0));
            json.Entry("bust", LayoutJsonWriter.Point(Layout.BustPosition, Layout.BustYawDegrees, Layout.BustScale, 0));
            json.Number("bustPlinth", Layout.BustPlinth);
            json.Entry("panels", LayoutJsonWriter.Fields(("z", Layout.PanelZ), ("y0", Layout.PanelY.x), ("y1", Layout.PanelY.y)));
            json.List("panelColumns", Layout.PanelX.Length, i => LayoutJsonWriter.Fields(("x0", Layout.PanelX[i].x), ("x1", Layout.PanelX[i].y)));
            json.List("vitrines", Layout.Vitrines.Length, i => LayoutJsonWriter.Point(Layout.Vitrines[i], Layout.Vitrines[i].x < 0f ? 90f : -90f, 1f, i));
            json.List("incensarios", Layout.Incensarios.Length, i => LayoutJsonWriter.Point(Layout.Incensarios[i], 0f, 1f, i));
            json.Entry("door", LayoutJsonWriter.Point(Layout.DoorPosition, 0f, 1f, 0));
            json.List("flightCases", Layout.FlightCases.Length, i =>
            {
                Layout.FlightCase c = Layout.FlightCases[i];
                return LayoutJsonWriter.Fields(("x", c.Base.x), ("y", c.Base.y), ("z", c.Base.z), ("yaw", c.YawDegrees), ("width", c.Width),
                    ("height", c.Height), ("depth", c.Depth));
            });
            json.List("psychoduct", Layout.Psychoduct.Length, i => LayoutJsonWriter.Point(Layout.Psychoduct[i], 0f, 1f, 0), last: true);
            return json.Finish();
        }

        /// <summary>Writes the file if it changed; true when it did.</summary>
        public static bool Write() => LayoutJsonWriter.WriteFile(Path, Json());

        static string Pair(string key, string value) => $"\"{key}\": {LayoutJsonWriter.Quote(value)}";

        static string Box(Vector4 box) =>
            LayoutJsonWriter.Fields(("halfX", box.x), ("halfZ", box.y), ("y0", box.z), ("y1", box.w));
    }
}
