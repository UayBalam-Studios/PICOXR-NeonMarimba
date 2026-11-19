using NUnit.Framework;
using UayBalam.NeonMarimba.Scenarios.MeshGen;
using UnityEngine;
using MeshData = UayBalam.NeonMarimba.Scenarios.MeshGen.MeshData;

namespace UayBalam.NeonMarimba.Tests
{
    public class MeshGenTests
    {
        [Test]
        public void Icosphere_Subdiv3_1280Tris()
        {
            var data = new MeshData();
            IcosphereBuilder.Build(data, 3, 450f, true);

            Assert.AreEqual(1280, data.TriangleCount);
            foreach (Vector3 v in data.Vertices) Assert.AreEqual(450f, v.magnitude, 0.01f);

            // Inverted: every triangle faces the center.
            for (int t = 0; t < data.Triangles.Count; t += 3)
            {
                Vector3 a = data.Vertices[data.Triangles[t]];
                Vector3 b = data.Vertices[data.Triangles[t + 1]];
                Vector3 c = data.Vertices[data.Triangles[t + 2]];
                Assert.Less(Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c), 0f);
            }
        }

        [Test]
        public void StepPyramid_7Tiers()
        {
            var data = new MeshData(512);
            StepPyramidBuilder.Build(data, 7, 34f, 8f, 24f);
            Assert.AreEqual(7 * 12, data.TriangleCount, "7 boxes");

            // Eight distinct heights: the ground and the top of each tier.
            var heights = new System.Collections.Generic.HashSet<int>();
            foreach (Vector3 v in data.Vertices) heights.Add(Mathf.RoundToInt(v.y * 1000f));
            Assert.AreEqual(8, heights.Count);

            float tier = 24f / 7f;
            foreach (Vector3 v in data.Vertices)
            {
                Assert.LessOrEqual(Mathf.Abs(v.x), 17f + 1e-4f, "the base is 34 × 34");
                Assert.LessOrEqual(Mathf.Abs(v.z), 17f + 1e-4f);
                Assert.LessOrEqual(v.y, 24f + 1e-4f);
                if (v.y > 24f - tier + 1e-3f) Assert.LessOrEqual(Mathf.Abs(v.x), 4f + 1e-4f, "the top tier is 8 × 8");
            }
        }

        [Test]
        public void Annulus_48Segments()
        {
            var data = new MeshData();
            AnnulusBuilder.Build(data, 1.4f, 1.6f, 48, false);
            Assert.AreEqual(96, data.TriangleCount);
            Assert.AreEqual(2 * 49, data.VertexCount);
            foreach (Vector3 v in data.Vertices)
            {
                Assert.AreEqual(0f, v.y);
                Assert.That(new Vector2(v.x, v.z).magnitude, Is.InRange(1.4f - 1e-4f, 1.6f + 1e-4f));
            }

            data.Clear();
            AnnulusBuilder.Build(data, 1.4f, 1.6f, 48, true);
            Assert.AreEqual(192, data.TriangleCount, "double-sided doubles the triangles");
        }

        [Test]
        public void LaneStamp_WritesUv2()
        {
            var data = new MeshData(512);
            StepPyramidBuilder.Build(data, 7, 34f, 8f, 24f);
            LaneStamp.Stamp(data, 5);

            float min = float.MaxValue;
            float max = float.MinValue;
            foreach (Vector2 uv in data.Uv2)
            {
                Assert.AreEqual(5f, uv.x);
                min = Mathf.Min(min, uv.y);
                max = Mathf.Max(max, uv.y);
            }

            Assert.AreEqual(0f, min, 1e-5f, "the base");
            Assert.AreEqual(1f, max, 1e-5f, "the top");
        }
    }
}
