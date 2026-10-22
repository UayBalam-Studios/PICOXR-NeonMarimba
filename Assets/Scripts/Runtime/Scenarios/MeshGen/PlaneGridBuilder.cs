using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>A flat plane at y = 0 facing up, centered on the origin, split into cellsX × cellsZ quads.</summary>
    public static class PlaneGridBuilder
    {
        public static void Build(MeshData into, float sizeX, float sizeZ, int cellsX, int cellsZ)
        {
            int start = into.VertexCount;
            for (int z = 0; z <= cellsZ; z++)
            {
                for (int x = 0; x <= cellsX; x++)
                {
                    float u = x / (float)cellsX;
                    float v = z / (float)cellsZ;
                    into.AddVertex(new Vector3((u - 0.5f) * sizeX, 0f, (v - 0.5f) * sizeZ), Vector3.up, new Vector2(u, v));
                }
            }

            int stride = cellsX + 1;
            for (int z = 0; z < cellsZ; z++)
            {
                for (int x = 0; x < cellsX; x++)
                {
                    int a = start + z * stride + x;
                    into.AddTriangleFacing(a, a + 1, a + stride + 1, Vector3.up);
                    into.AddTriangleFacing(a, a + stride + 1, a + stride, Vector3.up);
                }
            }
        }
    }
}
