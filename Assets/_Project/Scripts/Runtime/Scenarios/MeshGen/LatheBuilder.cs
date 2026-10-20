using System.Collections.Generic;
using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// Revolves a profile of (radius, y) points, listed bottom to top, around +Y (the Abyss whale's body, GM-21). A
    /// point with radius 0 becomes a single pole vertex; an end with a radius gets a flat cap, so the result is always
    /// closed. The seam shares its vertices.
    /// </summary>
    public static class LatheBuilder
    {
        const float PoleEpsilon = 1e-5f;

        public static void Build(MeshData into, IList<Vector2> profile, int segments)
        {
            int count = profile.Count;
            var levelStart = new int[count];
            var isPole = new bool[count];

            for (int k = 0; k < count; k++)
            {
                float radius = profile[k].x;
                float y = profile[k].y;
                Vector2 tangent = profile[Mathf.Min(k + 1, count - 1)] - profile[Mathf.Max(k - 1, 0)];
                var outward = new Vector2(tangent.y, -tangent.x).normalized; // (radial, up) components of the normal
                levelStart[k] = into.VertexCount;
                isPole[k] = radius < PoleEpsilon;

                if (isPole[k])
                {
                    into.AddVertex(new Vector3(0f, y, 0f), k == 0 ? Vector3.down : Vector3.up, new Vector2(0.5f, k / (float)(count - 1)));
                    continue;
                }

                for (int s = 0; s < segments; s++)
                {
                    float angle = 2f * Mathf.PI * s / segments;
                    var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Vector3 normal = (radial * outward.x + Vector3.up * outward.y).normalized;
                    into.AddVertex(radial * radius + Vector3.up * y, normal, new Vector2(s / (float)segments, k / (float)(count - 1)));
                }
            }

            for (int k = 0; k < count - 1; k++)
            {
                int a = levelStart[k];
                int b = levelStart[k + 1];
                for (int s = 0; s < segments; s++)
                {
                    int s1 = (s + 1) % segments;
                    if (isPole[k] && isPole[k + 1]) break;

                    if (isPole[k])
                    {
                        AddFacing(into, a, b + s, b + s1);
                    }
                    else if (isPole[k + 1])
                    {
                        AddFacing(into, a + s, a + s1, b);
                    }
                    else
                    {
                        AddFacing(into, a + s, a + s1, b + s1);
                        AddFacing(into, a + s, b + s1, b + s);
                    }
                }
            }

            if (!isPole[0]) AddCap(into, levelStart[0], segments, profile[0].y, Vector3.down);
            if (!isPole[count - 1]) AddCap(into, levelStart[count - 1], segments, profile[count - 1].y, Vector3.up);
        }

        /// <summary>Winds the triangle to face away from the Y axis at its centroid height (or along Y at a pole).</summary>
        static void AddFacing(MeshData into, int a, int b, int c)
        {
            Vector3 centroid = (into.Vertices[a] + into.Vertices[b] + into.Vertices[c]) / 3f;
            Vector3 facing = into.Normals[a] + into.Normals[b] + into.Normals[c];
            if (facing.sqrMagnitude < 1e-6f) facing = new Vector3(centroid.x, 0f, centroid.z);
            into.AddTriangleFacing(a, b, c, facing);
        }

        static void AddCap(MeshData into, int ringStart, int segments, float y, Vector3 normal)
        {
            int center = into.AddVertex(new Vector3(0f, y, 0f), normal, new Vector2(0.5f, normal.y > 0f ? 1f : 0f));
            for (int s = 0; s < segments; s++)
            {
                into.AddTriangleFacing(center, ringStart + s, ringStart + (s + 1) % segments, normal);
            }
        }
    }
}
