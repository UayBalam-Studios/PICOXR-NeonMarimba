using UayBalam.NeonMarimba.Instrument;
using UnityEngine;
using MeshData = UayBalam.NeonMarimba.Scenarios.MeshGen.MeshData;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The height setup's ghost bars (UI-03), plain C#: a dashed outline of every bar's top face in instrument space,
    /// as flat quads facing up. Each edge is split into whole dashes stretched to fit, so every corner has a dash.
    /// </summary>
    public static class HeightGhostBuilder
    {
        /// <summary>Lift above the bar tops so the outline never fights another surface.</summary>
        const float Lift = 0.002f;

        public static void Build(InstrumentLayout layout, float dash, float gap, float width, MeshData into)
        {
            into.Clear();
            for (int i = 0; i < layout.BarCount; i++)
            {
                BarSpec bar = layout[i];
                float y = bar.TopY + Lift;
                float left = bar.X - bar.Width * 0.5f;
                float right = bar.X + bar.Width * 0.5f;
                var a = new Vector3(left, y, bar.FrontZ);
                var b = new Vector3(right, y, bar.FrontZ);
                var c = new Vector3(right, y, bar.BackZ);
                var d = new Vector3(left, y, bar.BackZ);
                Edge(a, b, dash, gap, width, into);
                Edge(b, c, dash, gap, width, into);
                Edge(c, d, dash, gap, width, into);
                Edge(d, a, dash, gap, width, into);
            }
        }

        static void Edge(Vector3 from, Vector3 to, float dash, float gap, float width, MeshData into)
        {
            Vector3 along = to - from;
            float length = along.magnitude;
            if (length <= 0f) return;

            along /= length;
            int count = Mathf.Max(1, Mathf.RoundToInt((length + gap) / (dash + gap)));
            float scale = length / (count * dash + (count - 1) * gap);
            Vector3 side = Vector3.Cross(Vector3.up, along) * (width * 0.5f);
            for (int k = 0; k < count; k++)
            {
                Vector3 start = from + along * (k * (dash + gap) * scale);
                Vector3 end = start + along * (dash * scale);
                int v0 = into.AddVertex(start - side, Vector3.up, Vector2.zero);
                int v1 = into.AddVertex(start + side, Vector3.up, Vector2.zero);
                int v2 = into.AddVertex(end + side, Vector3.up, Vector2.zero);
                int v3 = into.AddVertex(end - side, Vector3.up, Vector2.zero);
                into.AddTriangleFacing(v0, v1, v2, Vector3.up);
                into.AddTriangleFacing(v0, v2, v3, Vector3.up);
            }
        }
    }
}
