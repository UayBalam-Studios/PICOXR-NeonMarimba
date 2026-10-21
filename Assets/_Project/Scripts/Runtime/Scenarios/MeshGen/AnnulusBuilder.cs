using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// A flat ring in the XZ plane at y = 0 facing up (Celestial orb rings, GM-24): <c>segments</c> quads between
    /// <c>innerRadius</c> and <c>outerRadius</c>. Double-sided rings repeat every triangle facing down. UV0: u around,
    /// v from inner (0) to outer (1).
    /// </summary>
    public static class AnnulusBuilder
    {
        public static void Build(MeshData into, float innerRadius, float outerRadius, int segments, bool doubleSided)
        {
            int start = into.VertexCount;
            for (int s = 0; s <= segments; s++)
            {
                float u = s / (float)segments;
                float angle = 2f * Mathf.PI * u;
                var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                into.AddVertex(radial * innerRadius, Vector3.up, new Vector2(u, 0f));
                into.AddVertex(radial * outerRadius, Vector3.up, new Vector2(u, 1f));
            }

            for (int s = 0; s < segments; s++)
            {
                int a = start + s * 2;
                into.AddTriangleFacing(a, a + 1, a + 3, Vector3.up);
                into.AddTriangleFacing(a, a + 3, a + 2, Vector3.up);
                if (!doubleSided) continue;

                into.AddTriangleFacing(a, a + 1, a + 3, Vector3.down);
                into.AddTriangleFacing(a, a + 3, a + 2, Vector3.down);
            }
        }
    }
}
