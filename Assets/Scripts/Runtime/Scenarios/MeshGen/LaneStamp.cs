using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// Writes UV2 = (lane, height fraction) on a range of vertices (GM-18): the lane drives which _NM_LaneEnergy /
    /// _NM_LaneColor entry a shader reads, and the height fraction (0 at the lowest vertex, 1 at the highest) drives
    /// height fills. With <c>invert</c> the highest vertex gets 0 (stalactites fill from their tip, GM-22).
    /// </summary>
    public static class LaneStamp
    {
        public static void Stamp(MeshData data, int lane, int startVertex = 0, int count = -1, bool invert = false)
        {
            int end = count < 0 ? data.VertexCount : startVertex + count;
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            for (int i = startVertex; i < end; i++)
            {
                minY = Mathf.Min(minY, data.Vertices[i].y);
                maxY = Mathf.Max(maxY, data.Vertices[i].y);
            }

            float range = Mathf.Max(1e-5f, maxY - minY);
            for (int i = startVertex; i < end; i++)
            {
                float height = (data.Vertices[i].y - minY) / range;
                data.Uv2[i] = new Vector2(lane, invert ? 1f - height : height);
            }
        }
    }
}
