using System.Collections.Generic;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// A flat strip along a path (Abyss kelp, Celestial aurora): each path point gets a pair of vertices offset by
    /// ±width/2 along <c>widthAxis</c>; <c>segments</c> quads between them. Double-sided strips repeat every triangle
    /// with the opposite winding. UV0: u across (0..1), v along (0..1).
    /// </summary>
    public static class RibbonBuilder
    {
        /// <summary>A straight vertical strip from <paramref name="start"/> up <paramref name="height"/> meters.</summary>
        public static void BuildVertical(MeshData into, Vector3 start, float height, Vector3 widthAxis, float width, int segments, bool doubleSided)
        {
            var path = new Vector3[segments + 1];
            for (int i = 0; i <= segments; i++) path[i] = start + Vector3.up * (height * i / segments);
            Build(into, path, widthAxis, width, doubleSided);
        }

        public static void Build(MeshData into, IList<Vector3> path, Vector3 widthAxis, float width, bool doubleSided)
        {
            Vector3 half = widthAxis.normalized * (width * 0.5f);
            Vector3 along = path[path.Count - 1] - path[0];
            Vector3 normal = Vector3.Cross(along, half).normalized;
            int start = into.VertexCount;

            for (int i = 0; i < path.Count; i++)
            {
                float v = i / (float)(path.Count - 1);
                into.AddVertex(path[i] - half, normal, new Vector2(0f, v));
                into.AddVertex(path[i] + half, normal, new Vector2(1f, v));
            }

            for (int i = 0; i < path.Count - 1; i++)
            {
                int a = start + i * 2;
                into.AddTriangleFacing(a, a + 1, a + 3, normal);
                into.AddTriangleFacing(a, a + 3, a + 2, normal);
                if (!doubleSided) continue;

                into.AddTriangleFacing(a, a + 1, a + 3, -normal);
                into.AddTriangleFacing(a, a + 3, a + 2, -normal);
            }
        }
    }
}
