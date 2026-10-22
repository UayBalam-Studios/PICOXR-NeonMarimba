using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// A flat, double-sided manta silhouette in the XZ plane (the Abyss Surge, GM-21): a swept diamond spanning
    /// <c>span</c> along X with its nose toward +Z, plus a thin tail.
    /// </summary>
    public static class WingBuilder
    {
        public static void Build(MeshData into, float span, float length)
        {
            float halfSpan = span * 0.5f;
            Vector3[] outline =
            {
                new Vector3(0f, 0f, length * 0.45f),             // nose
                new Vector3(halfSpan, 0f, -length * 0.05f),      // right wingtip
                new Vector3(length * 0.12f, 0f, -length * 0.30f),
                new Vector3(0f, 0f, -length * 0.25f),
                new Vector3(-length * 0.12f, 0f, -length * 0.30f),
                new Vector3(-halfSpan, 0f, -length * 0.05f),     // left wingtip
            };

            for (int side = 0; side < 2; side++)
            {
                Vector3 normal = side == 0 ? Vector3.up : Vector3.down;
                int center = into.AddVertex(Vector3.zero, normal, new Vector2(0.5f, 0.5f));
                int ring = into.VertexCount;
                foreach (Vector3 p in outline) into.AddVertex(p, normal, new Vector2(p.x / span + 0.5f, p.z / length + 0.5f));

                for (int i = 0; i < outline.Length; i++)
                {
                    into.AddTriangleFacing(center, ring + i, ring + (i + 1) % outline.Length, normal);
                }

                // Tail: a thin triangle behind the body.
                int t0 = into.AddVertex(new Vector3(-length * 0.02f, 0f, -length * 0.25f), normal, new Vector2(0.48f, 0.25f));
                int t1 = into.AddVertex(new Vector3(length * 0.02f, 0f, -length * 0.25f), normal, new Vector2(0.52f, 0.25f));
                int t2 = into.AddVertex(new Vector3(0f, 0f, -length * 0.75f), normal, new Vector2(0.5f, 0f));
                into.AddTriangleFacing(t0, t1, t2, normal);
            }
        }
    }
}
