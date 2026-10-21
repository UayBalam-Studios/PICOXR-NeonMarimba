using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// The upper half of a UV sphere, open at the bottom (the Abyss jellyfish bell, GM-21). Double-sided bells also
    /// render their inside, which the player sees from below.
    /// </summary>
    public static class HemisphereBuilder
    {
        public static void Build(MeshData into, float radius, int segments, int rings, bool doubleSided)
        {
            int start = into.VertexCount;
            for (int r = 0; r <= rings; r++)
            {
                float polar = 0.5f * Mathf.PI * r / rings; // 0 at the top, π/2 at the rim
                for (int s = 0; s <= segments; s++)
                {
                    float azimuth = 2f * Mathf.PI * s / segments;
                    var normal = new Vector3(Mathf.Sin(polar) * Mathf.Cos(azimuth), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(azimuth));
                    into.AddVertex(normal * radius, normal, new Vector2(s / (float)segments, 1f - r / (float)rings));
                }
            }

            int stride = segments + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = start + r * stride + s;
                    int b = a + 1;
                    int c = a + stride + 1;
                    int d = a + stride;
                    Vector3 outward = into.Normals[a] + into.Normals[c];
                    into.AddTriangleFacing(a, b, c, outward);
                    into.AddTriangleFacing(a, c, d, outward);
                    if (!doubleSided) continue;

                    into.AddTriangleFacing(a, b, c, -outward);
                    into.AddTriangleFacing(a, c, d, -outward);
                }
            }
        }
    }
}
