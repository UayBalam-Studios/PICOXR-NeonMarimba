using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>A flat disc at y = 0 facing up, as a triangle fan. UV0 maps the disc to 0..1.</summary>
    public static class DiscBuilder
    {
        public static void Build(MeshData into, float radius, int segments)
        {
            int center = into.AddVertex(Vector3.zero, Vector3.up, new Vector2(0.5f, 0.5f));
            for (int s = 0; s <= segments; s++)
            {
                float angle = 2f * Mathf.PI * s / segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                into.AddVertex(direction * radius, Vector3.up, new Vector2(direction.x * 0.5f + 0.5f, direction.z * 0.5f + 0.5f));
            }

            for (int s = 0; s < segments; s++)
            {
                into.AddTriangleFacing(center, center + 1 + s, center + 2 + s, Vector3.up);
            }
        }
    }
}
