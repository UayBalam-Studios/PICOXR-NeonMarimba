using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// A torus around +Y in the XZ plane at height <c>y</c> (Celestial platform rim and railing, GM-24):
    /// <c>majorSegments</c> around the ring, <c>tubeSegments</c> around the tube. Smooth; seams share vertices.
    /// </summary>
    public static class TorusBuilder
    {
        public static void Build(MeshData into, float majorRadius, float tubeRadius, int majorSegments, int tubeSegments, float y)
        {
            int start = into.VertexCount;
            for (int i = 0; i < majorSegments; i++)
            {
                float u = 2f * Mathf.PI * i / majorSegments;
                var radial = new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u));
                Vector3 ringCenter = radial * majorRadius + Vector3.up * y;
                for (int j = 0; j < tubeSegments; j++)
                {
                    float v = 2f * Mathf.PI * j / tubeSegments;
                    Vector3 normal = radial * Mathf.Cos(v) + Vector3.up * Mathf.Sin(v);
                    into.AddVertex(ringCenter + normal * tubeRadius, normal, new Vector2(i / (float)majorSegments, j / (float)tubeSegments));
                }
            }

            for (int i = 0; i < majorSegments; i++)
            {
                int ni = (i + 1) % majorSegments;
                for (int j = 0; j < tubeSegments; j++)
                {
                    int nj = (j + 1) % tubeSegments;
                    int a = start + i * tubeSegments + j;
                    int b = start + ni * tubeSegments + j;
                    int c = start + ni * tubeSegments + nj;
                    int d = start + i * tubeSegments + nj;
                    Vector3 facing = into.Normals[a] + into.Normals[c];
                    into.AddTriangleFacing(a, b, c, facing);
                    into.AddTriangleFacing(a, c, d, facing);
                }
            }
        }
    }
}
