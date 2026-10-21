using NUnit.Framework;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Scenarios.MeshGen;
using UayBalam.NeonMarimba.Scenarios.SynthHorizon;
using UnityEngine;
using MeshData = UayBalam.NeonMarimba.Scenarios.MeshGen.MeshData;

namespace UayBalam.NeonMarimba.Tests
{
    public class SynthHorizonLayoutTests
    {
        [Test]
        public void TwelvePeaks_AtFifthsAzimuths_Radius140()
        {
            var layout = new SynthHorizonLayout(7);
            Assert.AreEqual(12, layout.Peaks.Length);

            for (int pc = 0; pc < 12; pc++)
            {
                Vector3 p = layout.Peaks[pc].Position;
                Assert.AreEqual(140f, new Vector2(p.x, p.z).magnitude, 1e-3f, $"pitch class {pc}");
                float azimuth = Mathf.Repeat(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, 360f);
                Assert.AreEqual(0f, Mathf.DeltaAngle(NoteMath.FifthsIndex(pc) * 30f, azimuth), 1e-3f, $"pitch class {pc}");
            }

            Vector3 c = layout.Peaks[0].Position;
            Vector3 g = layout.Peaks[7].Position;
            Assert.AreEqual(0f, c.x, 1e-3f, "C straight ahead along +Z");
            Assert.Greater(c.z, 0f);
            Assert.Greater(g.x, 0f, "G 30° clockwise from +Z (toward +X seen from above)");
        }

        [Test]
        public void NothingWithin2_5mExceptDeck()
        {
            foreach (SynthHorizonLayout.Clearance clearance in new SynthHorizonLayout(7).Clearances())
            {
                if (clearance.IsFloor) continue;
                Assert.GreaterOrEqual(clearance.MinHorizontalDistance, 2.5f, clearance.Name);
            }
        }
    }

    public class MeshGenTests
    {
        [Test]
        public void ConeTriangleCount()
        {
            var data = new MeshData();
            ConeBuilder.Build(data, 8, 3, 30f, 22f, 0.15f, 7);

            Assert.AreEqual(8 * (2 * (3 - 1) + 1), data.TriangleCount);
            Assert.AreEqual(8 * 3 + 1, data.VertexCount, "shared vertices: 3 rings and the apex");
        }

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
        public void BarycentricBaker_UnsharedVertsAndUv3()
        {
            var cone = new MeshData();
            ConeBuilder.Build(cone, 8, 3, 30f, 22f, 0.15f, 7);
            var baked = new MeshData();
            BarycentricBaker.Bake(cone, baked);

            Assert.AreEqual(cone.TriangleCount, baked.TriangleCount);
            Assert.AreEqual(3 * cone.TriangleCount, baked.VertexCount);
            for (int t = 0; t < baked.Triangles.Count; t += 3)
            {
                Vector3 sum = baked.Uv3[baked.Triangles[t]] + baked.Uv3[baked.Triangles[t + 1]] + baked.Uv3[baked.Triangles[t + 2]];
                Assert.AreEqual(Vector3.one, sum);
                Assert.AreEqual(t, baked.Triangles[t], "vertices are not shared");
            }
        }

        [Test]
        public void HexPrism_PointedTip()
        {
            var data = new MeshData();
            HexPrismBuilder.Build(data, 0.2f, 1.5f, 0.3f);

            float maxY = float.MinValue;
            foreach (Vector3 v in data.Vertices) maxY = Mathf.Max(maxY, v.y);
            Assert.AreEqual(1.8f, maxY, 1e-5f, "the tip is length + tip length up");
            foreach (Vector3 v in data.Vertices)
            {
                if (Mathf.Abs(v.y - maxY) > 1e-5f) continue;
                Assert.AreEqual(0f, v.x, 1e-5f, "the tip is on the axis");
                Assert.AreEqual(0f, v.z, 1e-5f);
            }

            Assert.AreEqual(6 * 4, data.TriangleCount, "6 side quads, 6 tip facets, 6 base wedges");
        }

        [Test]
        public void Lathe_ClosedEnds()
        {
            // Both ends have a radius, so both get caps: every edge must be shared by exactly two triangles.
            var data = new MeshData();
            LatheBuilder.Build(data, new[] { new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(0.4f, 2f) }, 12);
            AssertClosed(data);

            // Pointed ends (radius 0) close with poles.
            data.Clear();
            LatheBuilder.Build(data, new[] { new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 2f) }, 12);
            AssertClosed(data);
        }

        static void AssertClosed(MeshData data)
        {
            var edges = new System.Collections.Generic.Dictionary<long, int>();
            for (int t = 0; t < data.Triangles.Count; t += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    int a = data.Triangles[t + k];
                    int b = data.Triangles[t + (k + 1) % 3];
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    edges[key] = edges.TryGetValue(key, out int count) ? count + 1 : 1;
                }
            }

            foreach (int count in edges.Values) Assert.AreEqual(2, count, "an open edge");
        }

        [Test]
        public void Ribbon_SegmentCount()
        {
            var data = new MeshData();
            RibbonBuilder.BuildVertical(data, Vector3.zero, 10f, Vector3.right, 0.25f, 10, false);
            Assert.AreEqual(22, data.VertexCount);
            Assert.AreEqual(20, data.TriangleCount);

            data.Clear();
            RibbonBuilder.BuildVertical(data, Vector3.zero, 10f, Vector3.right, 0.25f, 10, true);
            Assert.AreEqual(40, data.TriangleCount, "double-sided doubles the triangles");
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
            var data = new MeshData();
            ConeBuilder.Build(data, 8, 3, 30f, 22f, 0.15f, 7);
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
            Assert.AreEqual(1f, max, 1e-5f, "the apex");
        }
    }
}
