using Layout = UayBalam.NeonMarimba.Scenarios.Kiosco.KioscoLayout;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Writes KioscoLayout to ArtSource/kiosco_layout.json (GM-35) so the Blender kit (kit/Kiosco/) builds the plaza around
    /// the same numbers: the kiosk's octagon, the bandstand, the garland's flowers round the eave, the plaza's walks, the fiesta's
    /// strings, the cathedral, the castillo and the valley. The layout stays the single source; a test keeps the file
    /// current. Positions are Unity world space (x right, y up, z toward the cathedral).
    /// </summary>
    public static class KioscoLayoutExport
    {
        public const string Path = "ArtSource/kiosco_layout.json";

        public static string Json()
        {
            var json = new LayoutJsonWriter();
            json.Number("seed", Layout.Seed);
            json.Entry("palette", "{" + string.Join(", ", new[]
            {
                Pair("rosa", Layout.Palette.Rosa), Pair("cempasuchil", Layout.Palette.Cempasuchil), Pair("ambar", Layout.Palette.Ambar),
                Pair("hierro", Layout.Palette.Hierro), Pair("turquesa", Layout.Palette.Turquesa), Pair("dome", Layout.Palette.Dome),
                Pair("cal", Layout.Palette.Cal), Pair("anil", Layout.Palette.Anil), Pair("sodium", Layout.Palette.Sodium),
                Pair("violeta", Layout.Palette.Violeta),
            }) + "}");
            json.List("bandColors", Layout.BandColors.Length, i => LayoutJsonWriter.Quote(Layout.BandColors[i]));

            json.Entry("kiosk", LayoutJsonWriter.Fields(("deckR", Layout.DeckRadius), ("deckT", Layout.DeckThickness), ("deckTop", Layout.DeckTop),
                ("railR", Layout.RailRadius), ("railH", Layout.RailHeight), ("colR", Layout.ColumnRadius), ("colH", Layout.ColumnHeight),
                ("eaveY", Layout.EaveHeight), ("roofR", Layout.RoofRadius), ("roofCurve", Layout.RoofCurve), ("drumR", Layout.DrumRadius),
                ("drumY0", Layout.DrumHeight.x), ("drumY1", Layout.DrumHeight.y), ("domeTop", Layout.DomeTop), ("spireTop", Layout.SpireTop),
                ("vaneY", Layout.VaneHeight), ("valance", Layout.Valance), ("chandelierY", Layout.ChandelierHeight)));
            json.Entry("body", LayoutJsonWriter.Fields(("bodyR", Layout.BodyRadius), ("y0", Layout.BodyHeight.x), ("y1", Layout.BodyHeight.y),
                ("corniceR", Layout.CorniceRadius), ("plinthR", Layout.PlinthRadius), ("plinthH", Layout.PlinthHeight), ("steps", Layout.Steps),
                ("stepW", Layout.StepWidth)));
            json.Entry("plaza", LayoutJsonWriter.Fields(("floor", Layout.Floor), ("half", Layout.Half), ("street", Layout.Street), ("front", Layout.Front),
                ("ringWalk", Layout.RingWalk), ("orthWalk", Layout.OrthWalk), ("diagWalk", Layout.DiagWalk), ("bedH", Layout.BedHeight),
                ("perimeter", Layout.Perimeter)));

            json.Entry("garland", LayoutJsonWriter.Fields(("az0", Layout.GarlandAzimuth.x), ("az1", Layout.GarlandAzimuth.y), ("y", Layout.GarlandHeight),
                ("size", Layout.FlowerRadius), ("inset", Layout.GarlandInset)));
            json.List("flowers", Layout.FlowerCount, pc => LayoutJsonWriter.Point(Layout.Flower(pc), Layout.FlowerAzimuth(pc), 1f, pc));
            // The garland-ring feature: every flower round the eave (the front's twelve, then the repeats'), kind its pitch class.
            json.List("ringFlowers", Layout.RingFlowerCount, i => LayoutJsonWriter.Point(Layout.RingFlower(i), Layout.RingFlowerAzimuth(i), 1f,
                Layout.RingFlowerPitchClass(i)));
            json.List("columns", 8, k => LayoutJsonWriter.Point(Layout.Column(k), Layout.ColumnAzimuth(k), 1f, k));

            json.Entry("papel", LayoutJsonWriter.Fields(("poleR", Layout.PapelPoleRadius), ("poleH", Layout.PapelPoleHeight), ("flagW", Layout.PapelFlag.x),
                ("flagH", Layout.PapelFlag.y), ("spacing", Layout.PapelSpacing)));
            json.Entry("lights", LayoutJsonWriter.Fields(("strings", Layout.LightStrings), ("fromR", Layout.LightsFrom.x), ("fromY", Layout.LightsFrom.y),
                ("to", Layout.LightsTo), ("toY", Layout.LightsToHeight), ("spacing", Layout.LightSpacing)));

            json.Entry("cathedral", LayoutJsonWriter.Fields(("z", Layout.CathedralZ), ("width", Layout.CathedralWidth), ("body", Layout.CathedralBody),
                ("height", Layout.CathedralHeight), ("atrium", Layout.CathedralAtrium)));
            json.Entry("castillo", LayoutJsonWriter.Point(Layout.CastilloBase, Layout.CastilloYaw, Layout.CastilloHeight, 0));
            json.List("castilloWheels", Layout.CastilloWheels.Length, i => LayoutJsonWriter.Fields(("y", Layout.CastilloWheels[i].x), ("radius", Layout.CastilloWheels[i].y)));
            json.List("castilloOthers", Layout.CastilloOthers.Length, i => LayoutJsonWriter.Point(Layout.CastilloOthers[i],
                UnityEngine.Mathf.Atan2(-Layout.CastilloOthers[i].x, -Layout.CastilloOthers[i].z) * UnityEngine.Mathf.Rad2Deg, Layout.CastilloHeight, i + 1));
            json.Number("stallX", Layout.StallX);
            json.List("stallZ", Layout.StallZ.Length, i => LayoutJsonWriter.Format(Layout.StallZ[i]));
            json.Entry("balloons", LayoutJsonWriter.Point(Layout.Balloons, 0f, 1f, 0));
            json.Entry("ridges", LayoutJsonWriter.Fields(("near", Layout.RidgeNear), ("far", Layout.RidgeFar)));
            json.Entry("cerrito", LayoutJsonWriter.Fields(("x", Layout.Cerrito.x), ("z", Layout.Cerrito.y), ("height", Layout.Cerrito.z)));
            json.Entry("guadalupe", LayoutJsonWriter.Fields(("x", Layout.Guadalupe.x), ("z", Layout.Guadalupe.y), ("height", Layout.Guadalupe.z)));
            json.Number("stillRadius", Layout.StillRadius);
            json.Entry("player", LayoutJsonWriter.Fields(("x", Layout.PlayerSpot.x), ("y", Layout.PlayerSpot.y), ("z", Layout.PlayerSpot.z)));
            json.Entry("frame", LayoutJsonWriter.Quote("unity: x right, y up, z toward the cathedral; plaza.js negates z"));
            return Finish(json);
        }

        static string Finish(LayoutJsonWriter json)
        {
            // The writer closes the last entry's comma only for lists; end on a list so the file is valid JSON.
            json.List("faces", 8, k => LayoutJsonWriter.Format(Layout.FaceAzimuth(k)), last: true);
            return json.Finish();
        }

        /// <summary>Writes the file if it changed; true when it did.</summary>
        public static bool Write() => LayoutJsonWriter.WriteFile(Path, Json());

        static string Pair(string key, string value) => $"\"{key}\": {LayoutJsonWriter.Quote(value)}";
    }
}
