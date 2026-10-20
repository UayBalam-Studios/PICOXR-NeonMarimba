using System.Collections.Generic;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// An icosphere: an icosahedron with each triangle split in four <c>subdivisions</c> times (20 × 4^n triangles).
    /// <c>inverted</c> faces it inward (sky spheres, domes). Built at setup time; the edge cache allocates.
    /// </summary>
    public static class IcosphereBuilder
    {
        public static void Build(MeshData into, int subdivisions, float radius, bool inverted)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var positions = new List<Vector3>
            {
                new Vector3(-1f, t, 0f), new Vector3(1f, t, 0f), new Vector3(-1f, -t, 0f), new Vector3(1f, -t, 0f),
                new Vector3(0f, -1f, t), new Vector3(0f, 1f, t), new Vector3(0f, -1f, -t), new Vector3(0f, 1f, -t),
                new Vector3(t, 0f, -1f), new Vector3(t, 0f, 1f), new Vector3(-t, 0f, -1f), new Vector3(-t, 0f, 1f),
            };
            for (int i = 0; i < positions.Count; i++) positions[i] = positions[i].normalized;

            var faces = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };

            for (int level = 0; level < subdivisions; level++)
            {
                var midpoints = new Dictionary<long, int>();
                var next = new List<int>(faces.Count * 4);
                for (int f = 0; f < faces.Count; f += 3)
                {
                    int a = faces[f];
                    int b = faces[f + 1];
                    int c = faces[f + 2];
                    int ab = Midpoint(a, b, positions, midpoints);
                    int bc = Midpoint(b, c, positions, midpoints);
                    int ca = Midpoint(c, a, positions, midpoints);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }

                faces = next;
            }

            int start = into.VertexCount;
            foreach (Vector3 p in positions)
            {
                var uv = new Vector2(0.5f + Mathf.Atan2(p.z, p.x) / (2f * Mathf.PI), 0.5f + Mathf.Asin(Mathf.Clamp(p.y, -1f, 1f)) / Mathf.PI);
                into.AddVertex(p * radius, p, uv);
            }

            for (int f = 0; f < faces.Count; f += 3)
            {
                int a = start + faces[f];
                int b = start + faces[f + 1];
                int c = start + faces[f + 2];
                Vector3 outward = into.Vertices[a] + into.Vertices[b] + into.Vertices[c];
                into.AddTriangleFacing(a, b, c, inverted ? -outward : outward);
            }

            if (!inverted) return;

            for (int i = start; i < into.VertexCount; i++) into.Normals[i] = -into.Normals[i];
        }

        static int Midpoint(int a, int b, List<Vector3> positions, Dictionary<long, int> cache)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int index)) return index;

            positions.Add(((positions[a] + positions[b]) * 0.5f).normalized);
            index = positions.Count - 1;
            cache.Add(key, index);
            return index;
        }
    }
}
