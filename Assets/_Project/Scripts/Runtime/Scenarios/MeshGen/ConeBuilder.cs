using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// A low-poly mountain (GM-20): a <c>sides</c>-sided cone with <c>rings</c> rings from the base up, each radially
    /// displaced by seeded noise, closed by an apex fan. No base cap (it sits on the ground). Vertices are shared;
    /// <see cref="BarycentricBaker"/> unshares them for wire edges. Triangles: sides × (2 × (rings − 1) + 1).
    /// </summary>
    public static class ConeBuilder
    {
        public static void Build(MeshData into, int sides, int rings, float baseRadius, float height, float noiseAmplitude, int seed)
        {
            var random = new System.Random(seed);
            int start = into.VertexCount;

            for (int k = 0; k < rings; k++)
            {
                float t = k / (float)rings;
                float y = height * t;
                float ringRadius = baseRadius * (1f - t);
                for (int s = 0; s < sides; s++)
                {
                    float angle = 2f * Mathf.PI * s / sides;
                    float noise = 1f + noiseAmplitude * (float)(random.NextDouble() * 2.0 - 1.0);
                    var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Vector3 normal = (radial * height + Vector3.up * baseRadius).normalized;
                    into.AddVertex(radial * (ringRadius * noise) + Vector3.up * y, normal, new Vector2(s / (float)sides, t));
                }
            }

            int apex = into.AddVertex(Vector3.up * height, Vector3.up, new Vector2(0.5f, 1f));

            for (int k = 0; k < rings - 1; k++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = start + k * sides + s;
                    int b = start + k * sides + (s + 1) % sides;
                    int c = b + sides;
                    int d = a + sides;
                    Vector3 outward = OutwardOf(into, a, c);
                    into.AddTriangleFacing(a, b, c, outward);
                    into.AddTriangleFacing(a, c, d, outward);
                }
            }

            int top = start + (rings - 1) * sides;
            for (int s = 0; s < sides; s++)
            {
                int a = top + s;
                int b = top + (s + 1) % sides;
                into.AddTriangleFacing(a, b, apex, OutwardOf(into, a, b) + Vector3.up * 0.5f);
            }
        }

        static Vector3 OutwardOf(MeshData data, int a, int b)
        {
            Vector3 mid = (data.Vertices[a] + data.Vertices[b]) * 0.5f;
            mid.y = 0f;
            return mid;
        }
    }
}
