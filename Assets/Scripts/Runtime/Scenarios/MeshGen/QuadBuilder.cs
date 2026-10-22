using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.MeshGen
{
    /// <summary>
    /// A quad in the XY plane facing −Z, so a quad placed on +Z with identity rotation faces the origin. The pivot is
    /// given in quad units: (0.5, 0.5) is the center, (0.5, 0) the bottom edge. UV0 is 0..1.
    /// </summary>
    public static class QuadBuilder
    {
        public static void Build(MeshData into, float width, float height, Vector2 pivot01)
        {
            var offset = new Vector3(-pivot01.x * width, -pivot01.y * height, 0f);
            int a = into.AddVertex(offset, Vector3.back, new Vector2(0f, 0f));
            int b = into.AddVertex(offset + new Vector3(width, 0f, 0f), Vector3.back, new Vector2(1f, 0f));
            int c = into.AddVertex(offset + new Vector3(width, height, 0f), Vector3.back, new Vector2(1f, 1f));
            int d = into.AddVertex(offset + new Vector3(0f, height, 0f), Vector3.back, new Vector2(0f, 1f));
            into.AddTriangleFacing(a, b, c, Vector3.back);
            into.AddTriangleFacing(a, c, d, Vector3.back);
        }
    }
}
