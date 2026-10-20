using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// An open cylinder band around the origin (the Synth Horizon band, GM-20), centered at <c>centerY</c>. With
    /// <c>inward</c> it faces the origin, so it reads from inside. UV0: u around, v up.
    /// </summary>
    public static class CylinderBandBuilder
    {
        public static void Build(MeshData into, float radius, float height, int segments, float centerY, bool inward)
        {
            int start = into.VertexCount;
            float bottom = centerY - height * 0.5f;
            for (int s = 0; s <= segments; s++)
            {
                float u = s / (float)segments;
                float angle = 2f * Mathf.PI * u;
                var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 normal = inward ? -radial : radial;
                into.AddVertex(radial * radius + Vector3.up * bottom, normal, new Vector2(u, 0f));
                into.AddVertex(radial * radius + Vector3.up * (bottom + height), normal, new Vector2(u, 1f));
            }

            for (int s = 0; s < segments; s++)
            {
                int a = start + s * 2;
                Vector3 facing = into.Normals[a] + into.Normals[a + 2];
                into.AddTriangleFacing(a, a + 2, a + 3, facing);
                into.AddTriangleFacing(a, a + 3, a + 1, facing);
            }
        }
    }
}
