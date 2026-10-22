using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// A box (Selva steles, temple and pyramid tiers, GM-23): <c>width</c> along X and <c>depth</c> along Z centered on
    /// <c>center</c>'s X/Z, from <c>center.y</c> up <c>height</c> meters. Flat-shaded: each face has its own four
    /// vertices. UV0 is 0..1 on every face.
    /// </summary>
    public static class SlabBuilder
    {
        static readonly Vector3[] FaceNormals =
        {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back,
        };

        public static void Build(MeshData into, Vector3 center, float width, float height, float depth)
        {
            var half = new Vector3(width * 0.5f, height * 0.5f, depth * 0.5f);
            Vector3 middle = center + Vector3.up * half.y;
            foreach (Vector3 normal in FaceNormals)
            {
                // Two axes spanning the face; the corners walk around it.
                Vector3 u = Mathf.Abs(normal.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(normal, u);
                Vector3 faceCenter = middle + Vector3.Scale(normal, half);
                Vector3 du = Vector3.Scale(u, half);
                Vector3 dv = Vector3.Scale(v, half);

                int a = into.AddVertex(faceCenter - du - dv, normal, new Vector2(0f, 0f));
                int b = into.AddVertex(faceCenter + du - dv, normal, new Vector2(1f, 0f));
                int c = into.AddVertex(faceCenter + du + dv, normal, new Vector2(1f, 1f));
                int d = into.AddVertex(faceCenter - du + dv, normal, new Vector2(0f, 1f));
                into.AddTriangleFacing(a, b, c, normal);
                into.AddTriangleFacing(a, c, d, normal);
            }
        }

        /// <summary>
        /// Glow lines along a box's four top edges and four vertical edges: thin square bars of <c>thickness</c>,
        /// centered on the edges so they stand proud of the faces (the Selva pyramid's tier edges).
        /// </summary>
        public static void BuildEdges(MeshData into, Vector3 center, float width, float height, float depth, float thickness)
        {
            float x = width * 0.5f;
            float z = depth * 0.5f;
            float top = center.y + height - thickness * 0.5f;

            Build(into, new Vector3(center.x, top, center.z - z), width + thickness, thickness, thickness);
            Build(into, new Vector3(center.x, top, center.z + z), width + thickness, thickness, thickness);
            Build(into, new Vector3(center.x - x, top, center.z), thickness, thickness, depth + thickness);
            Build(into, new Vector3(center.x + x, top, center.z), thickness, thickness, depth + thickness);

            for (int corner = 0; corner < 4; corner++)
            {
                float cx = (corner & 1) == 0 ? -x : x;
                float cz = (corner & 2) == 0 ? -z : z;
                Build(into, new Vector3(center.x + cx, center.y, center.z + cz), thickness, height, thickness);
            }
        }
    }
}
