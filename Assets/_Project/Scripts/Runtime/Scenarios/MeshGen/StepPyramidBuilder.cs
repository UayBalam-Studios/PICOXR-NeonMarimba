using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// A stepped pyramid (Selva Neón, GM-23): <c>tiers</c> stacked square boxes of equal height whose side shrinks
    /// linearly from <c>baseSize</c> at the bottom to <c>topSize</c> at the top, <c>height</c> meters in all, standing
    /// on y = 0 around the origin. <see cref="BuildEdges"/> builds the matching tier-edge glow lines as a separate mesh.
    /// </summary>
    public static class StepPyramidBuilder
    {
        public static void Build(MeshData into, int tiers, float baseSize, float topSize, float height)
        {
            for (int i = 0; i < tiers; i++)
            {
                TierBounds(i, tiers, baseSize, topSize, height, out float size, out float bottom, out float tierHeight);
                SlabBuilder.Build(into, new Vector3(0f, bottom, 0f), size, tierHeight, size);
            }
        }

        public static void BuildEdges(MeshData into, int tiers, float baseSize, float topSize, float height, float thickness)
        {
            for (int i = 0; i < tiers; i++)
            {
                TierBounds(i, tiers, baseSize, topSize, height, out float size, out float bottom, out float tierHeight);
                SlabBuilder.BuildEdges(into, new Vector3(0f, bottom, 0f), size, tierHeight, size, thickness);
            }
        }

        /// <summary>Tier <paramref name="tier"/>'s side length, bottom height and height (tier 0 is the base).</summary>
        public static void TierBounds(int tier, int tiers, float baseSize, float topSize, float height,
            out float size, out float bottom, out float tierHeight)
        {
            tierHeight = height / tiers;
            bottom = tier * tierHeight;
            size = tiers > 1 ? Mathf.Lerp(baseSize, topSize, tier / (float)(tiers - 1)) : baseSize;
        }
    }
}
