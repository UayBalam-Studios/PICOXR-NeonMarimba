using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// A crystal (GM-22): a six-sided prism along +Y from y = 0 to <c>length</c>, closed at the base and ending in a
    /// pointed tip of <c>tipLength</c> on the axis. Flat-shaded (unshared faces).
    /// </summary>
    public static class HexPrismBuilder
    {
        const int Sides = 6;

        public static void Build(MeshData into, float radius, float length, float tipLength)
        {
            var bottom = new Vector3[Sides];
            var top = new Vector3[Sides];
            for (int s = 0; s < Sides; s++)
            {
                float angle = 2f * Mathf.PI * s / Sides;
                var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                bottom[s] = radial;
                top[s] = radial + Vector3.up * length;
            }

            var apex = new Vector3(0f, length + tipLength, 0f);
            for (int s = 0; s < Sides; s++)
            {
                int n = (s + 1) % Sides;
                Vector3 outward = (bottom[s] + bottom[n]) * 0.5f;

                // Side quad.
                int a = into.AddVertex(bottom[s], outward.normalized, new Vector2(s / (float)Sides, 0f));
                int b = into.AddVertex(bottom[n], outward.normalized, new Vector2((s + 1) / (float)Sides, 0f));
                int c = into.AddVertex(top[n], outward.normalized, new Vector2((s + 1) / (float)Sides, 1f));
                int d = into.AddVertex(top[s], outward.normalized, new Vector2(s / (float)Sides, 1f));
                into.AddTriangleFacing(a, b, c, outward);
                into.AddTriangleFacing(a, c, d, outward);

                // Tip facet.
                Vector3 facetNormal = Vector3.Cross(top[n] - top[s], apex - top[s]).normalized;
                if (Vector3.Dot(facetNormal, outward) < 0f) facetNormal = -facetNormal;
                int t0 = into.AddVertex(top[s], facetNormal, new Vector2(0f, 1f));
                int t1 = into.AddVertex(top[n], facetNormal, new Vector2(1f, 1f));
                int t2 = into.AddVertex(apex, facetNormal, new Vector2(0.5f, 1f));
                into.AddTriangleFacing(t0, t1, t2, facetNormal);

                // Base cap wedge.
                int c0 = into.AddVertex(Vector3.zero, Vector3.down, new Vector2(0.5f, 0f));
                int c1 = into.AddVertex(bottom[s], Vector3.down, new Vector2(0f, 0f));
                int c2 = into.AddVertex(bottom[n], Vector3.down, new Vector2(1f, 0f));
                into.AddTriangleFacing(c0, c1, c2, Vector3.down);
            }
        }
    }
}
