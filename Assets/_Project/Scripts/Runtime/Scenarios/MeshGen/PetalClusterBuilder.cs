using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// A flower (Selva Neón, GM-23): <c>petals</c> double-sided petal strips radiating from a small center disc at
    /// <c>centerHeight</c>, each tilted <c>tiltDegrees</c> up from horizontal, on a thin stem down to y = 0. The pivot
    /// is at the stem's foot, so scaling the object opens the flower upward.
    /// </summary>
    public static class PetalClusterBuilder
    {
        const int PetalSegments = 3;
        const float StemWidth = 0.02f;
        const float CenterRadiusFraction = 0.25f; // of the petal length

        public static void Build(MeshData into, int petals, float petalLength, float petalWidth, float tiltDegrees, float centerHeight)
        {
            var center = new Vector3(0f, centerHeight, 0f);
            var path = new Vector3[PetalSegments + 1];
            for (int p = 0; p < petals; p++)
            {
                float angle = 360f * p / petals;
                Quaternion yaw = Quaternion.Euler(0f, angle, 0f);
                Vector3 outward = yaw * Quaternion.Euler(-tiltDegrees, 0f, 0f) * Vector3.forward;
                Vector3 across = yaw * Vector3.right;

                // A pointed petal: the strip narrows toward its tip by pinching the last pair of vertices.
                for (int i = 0; i <= PetalSegments; i++) path[i] = center + outward * (petalLength * i / PetalSegments);
                int start = into.VertexCount;
                RibbonBuilder.Build(into, path, across, petalWidth, true);
                Vector3 tip = path[PetalSegments];
                into.Vertices[start + PetalSegments * 2] = tip;
                into.Vertices[start + PetalSegments * 2 + 1] = tip;
            }

            int disc = into.VertexCount;
            DiscBuilder.Build(into, petalLength * CenterRadiusFraction, petals * 2);
            for (int i = disc; i < into.VertexCount; i++) into.Vertices[i] += center + Vector3.up * 0.005f;

            if (centerHeight > 0f)
            {
                RibbonBuilder.BuildVertical(into, Vector3.zero, centerHeight, Vector3.right, StemWidth, 1, true);
            }
        }
    }
}
