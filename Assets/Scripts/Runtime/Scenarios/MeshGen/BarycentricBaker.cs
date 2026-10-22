using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// Unshares every vertex (3 per triangle, flat face normals) and writes barycentric coordinates to UV3, so
    /// NM_NeonUnlit's _NM_WIRE mode can draw the triangle edges (GM-20).
    /// </summary>
    public static class BarycentricBaker
    {
        static readonly Vector3[] Corners = { new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f), new Vector3(0f, 0f, 1f) };

        public static void Bake(MeshData source, MeshData into)
        {
            for (int t = 0; t < source.Triangles.Count; t += 3)
            {
                int i0 = source.Triangles[t];
                int i1 = source.Triangles[t + 1];
                int i2 = source.Triangles[t + 2];
                Vector3 p0 = source.Vertices[i0];
                Vector3 normal = Vector3.Cross(source.Vertices[i1] - p0, source.Vertices[i2] - p0).normalized;

                int baseIndex = into.VertexCount;
                for (int k = 0; k < 3; k++)
                {
                    int index = source.Triangles[t + k];
                    into.Vertices.Add(source.Vertices[index]);
                    into.Normals.Add(normal);
                    into.Uv0.Add(source.Uv0[index]);
                    into.Uv2.Add(source.Uv2[index]);
                    into.Uv3.Add(Corners[k]);
                    into.Triangles.Add(baseIndex + k);
                }
            }
        }
    }
}
