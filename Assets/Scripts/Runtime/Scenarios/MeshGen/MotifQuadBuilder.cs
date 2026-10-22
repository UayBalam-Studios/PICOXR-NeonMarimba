using System.Collections.Generic;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// Stele motifs (Selva Neón, GM-23): one quad per grid rectangle (x, y, w, h in cells), laid on a face that looks
    /// down −Z. Cell (0, 0) is the face's bottom-left corner as seen from the front, so +x runs toward +X and +y up;
    /// the face is centered on X = 0, starts at y = <c>bottom</c> and sits at z = <c>z</c>.
    /// </summary>
    public static class MotifQuadBuilder
    {
        public static void Build(MeshData into, IList<RectInt> cells, int gridWidth, float cellSize, float bottom, float z)
        {
            float left = -gridWidth * cellSize * 0.5f;
            foreach (RectInt cell in cells)
            {
                float x0 = left + cell.x * cellSize;
                float y0 = bottom + cell.y * cellSize;
                float x1 = x0 + cell.width * cellSize;
                float y1 = y0 + cell.height * cellSize;

                int a = into.AddVertex(new Vector3(x0, y0, z), Vector3.back, new Vector2(0f, 0f));
                int b = into.AddVertex(new Vector3(x1, y0, z), Vector3.back, new Vector2(1f, 0f));
                int c = into.AddVertex(new Vector3(x1, y1, z), Vector3.back, new Vector2(1f, 1f));
                int d = into.AddVertex(new Vector3(x0, y1, z), Vector3.back, new Vector2(0f, 1f));
                into.AddTriangleFacing(a, b, c, Vector3.back);
                into.AddTriangleFacing(a, c, d, Vector3.back);
            }
        }
    }
}
