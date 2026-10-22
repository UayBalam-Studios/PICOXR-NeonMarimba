using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// A stylized jungle tree (Selva Neón treeline, GM-23): a tapered six-sided trunk and three icosphere
    /// (subdivision 1) canopy blobs, <c>height</c> meters tall from y = 0, varied by <c>seed</c>. Built at setup time.
    /// </summary>
    public static class TreeBuilder
    {
        public const int TrunkSides = 6;
        public const int Blobs = 3;
        const float TrunkFraction = 0.55f;
        const float TrunkRadiusFraction = 0.035f;
        const float TrunkTopTaper = 0.6f;
        const float TopBlobFraction = 0.24f;
        const float SideBlobMinFraction = 0.17f;
        const float SideBlobMaxFraction = 0.21f;
        const float SideBlobOffsetFraction = 0.16f;

        public static void Build(MeshData into, float height, int seed)
        {
            var random = new System.Random(seed);
            var part = new MeshData(64);

            float trunkHeight = height * TrunkFraction;
            float trunkRadius = height * TrunkRadiusFraction;
            LatheBuilder.Build(part, new[] { new Vector2(trunkRadius, 0f), new Vector2(trunkRadius * TrunkTopTaper, trunkHeight) }, TrunkSides);
            into.Append(part, Matrix4x4.identity);

            // The top blob caps the tree; two smaller ones sit lower, on opposite-ish sides.
            float topRadius = height * TopBlobFraction;
            AppendBlob(into, part, new Vector3(0f, height - topRadius, 0f), topRadius);

            float around = (float)random.NextDouble() * 360f;
            for (int i = 1; i < Blobs; i++)
            {
                float radius = height * Mathf.Lerp(SideBlobMinFraction, SideBlobMaxFraction, (float)random.NextDouble());
                float angle = around + i * 150f + (float)random.NextDouble() * 40f;
                Vector3 side = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * (height * SideBlobOffsetFraction);
                float y = trunkHeight + radius * Mathf.Lerp(0.2f, 0.6f, (float)random.NextDouble());
                AppendBlob(into, part, side + Vector3.up * y, radius);
            }
        }

        static void AppendBlob(MeshData into, MeshData part, Vector3 center, float radius)
        {
            part.Clear();
            IcosphereBuilder.Build(part, 1, radius, false);
            into.Append(part, Matrix4x4.Translate(center));
        }
    }
}
