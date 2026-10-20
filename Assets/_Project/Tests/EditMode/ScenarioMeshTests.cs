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
