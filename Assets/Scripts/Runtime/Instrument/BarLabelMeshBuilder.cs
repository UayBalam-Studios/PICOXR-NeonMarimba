using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Note labels on the bars (GM-28), plain C#: one quad per bar lying flat on its top, LabelFrontInset from its front
    /// edge, sized so the baked glyphs have a LabelCapHeight cap height, reading from the player's side (text up = +Z).
    /// UV0.xy points into the label atlas cell for the bar's pitch class in the chosen mode; UV2 is (bar index, 0), so
    /// NM_BarLabels can dim labels outside the highlighted scale. Off builds nothing. One draw call for every label.
    /// </summary>
    public static class BarLabelMeshBuilder
    {
        /// <param name="si">B's solfège label reads "Si" (Spanish and Chinese, UI-18).</param>
        public static void Build(InstrumentLayout layout, NoteLabelMode mode, InstrumentConfig config, MeshData into, bool si = false)
        {
            into.Clear();
            if (layout == null || mode == NoteLabelMode.Off) return;

            float half = config.LabelCapHeight / LabelAtlasLayout.CapHeightFraction * 0.5f;
            for (int i = 0; i < layout.BarCount; i++)
            {
                BarSpec bar = layout[i];
                Rect uv = LabelAtlasLayout.CellUv(LabelAtlasLayout.CellIndex(mode, NoteMath.PitchClass(bar.Midi), si));
                var center = new Vector3(bar.X, bar.TopY + config.LabelLift, bar.FrontZ + config.LabelFrontInset);

                int start = into.Vertices.Count;
                AddVertex(into, center + new Vector3(-half, 0f, -half), new Vector2(uv.xMin, uv.yMin), bar.Index);
                AddVertex(into, center + new Vector3(half, 0f, -half), new Vector2(uv.xMax, uv.yMin), bar.Index);
                AddVertex(into, center + new Vector3(half, 0f, half), new Vector2(uv.xMax, uv.yMax), bar.Index);
                AddVertex(into, center + new Vector3(-half, 0f, half), new Vector2(uv.xMin, uv.yMax), bar.Index);

                // Wound to face up (+Y).
                into.Triangles.Add(start);
                into.Triangles.Add(start + 2);
                into.Triangles.Add(start + 1);
                into.Triangles.Add(start);
                into.Triangles.Add(start + 3);
                into.Triangles.Add(start + 2);
            }
        }

        static void AddVertex(MeshData into, Vector3 position, Vector2 uv, int barIndex)
        {
            into.Vertices.Add(position);
            into.Normals.Add(Vector3.up);
            into.Uv0.Add(new Vector4(uv.x, uv.y, 0f, 0f));
            into.Uv2.Add(new Vector2(barIndex, 0f));
        }
    }
}
