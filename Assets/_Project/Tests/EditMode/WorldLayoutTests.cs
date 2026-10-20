using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Scenarios.Abyss;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.CrystalCavern;
using UnityEngine;
using MeshData = UayBalam.NeonMarimba.Scenarios.MeshGen.MeshData;

namespace UayBalam.NeonMarimba.Tests
{
    public class AbyssLayoutTests
    {
        static AbyssLayout Layout() => new AbyssLayout(ScenarioDefinition.DefaultSeed(ScenarioId.Abyss));

        [Test]
        public void TwelveJellies_FifthsOrder_Radius11()
        {
            AbyssLayout layout = Layout();
            Assert.AreEqual(12, layout.Jellies.Length);
            for (int pc = 0; pc < 12; pc++)
            {
                AbyssLayout.Jelly jelly = layout.Jellies[pc];
                Assert.AreEqual(11f, new Vector2(jelly.Position.x, jelly.Position.z).magnitude, 1e-3f);
                float azimuth = Mathf.Repeat(Mathf.Atan2(jelly.Position.x, jelly.Position.z) * Mathf.Rad2Deg, 360f);
                Assert.AreEqual(0f, Mathf.DeltaAngle(NoteMath.FifthsIndex(pc) * 30f, azimuth), 1e-3f, $"pitch class {pc}");
                Assert.AreEqual(3.5f + 1.5f * (NoteMath.FifthsIndex(pc) % 3), jelly.Position.y, 1e-4f);
            }
        }

        [Test]
        public void Kelp48_MinSpacing3_OutsideRadius5()
        {
            AbyssLayout.Kelp[] kelps = Layout().Kelps;
            Assert.AreEqual(48, kelps.Length);
            for (int i = 0; i < kelps.Length; i++)
            {
                float r = new Vector2(kelps[i].Base.x, kelps[i].Base.z).magnitude;
                Assert.That(r, Is.InRange(5f, 30f), $"kelp {i}");
                Assert.That(kelps[i].Height, Is.InRange(6f, 14f));
                for (int j = i + 1; j < kelps.Length; j++)
                {
                    Assert.GreaterOrEqual(Vector3.Distance(kelps[i].Base, kelps[j].Base), 3f, $"kelp {i} and {j}");
                }
            }
        }

        [Test]
        public void WhaleOrbit_1_2DegPerSecond()
        {
            Assert.AreEqual(1.2f, AbyssLayout.WhaleDegreesPerSecond);
            float start = Layout().WhaleStartDegrees;
            Assert.AreEqual(start + 12f, Orbit.AngleAt(start, AbyssLayout.WhaleDegreesPerSecond, 10f), 1e-4f);

            Vector3 p = Orbit.PositionAt(AbyssLayout.WhaleOrbitRadius, AbyssLayout.WhaleHeight, 0f);
            Assert.AreEqual(new Vector3(0f, 18f, 70f), p);
            Assert.LessOrEqual(AbyssLayout.WhaleDegreesPerSecond, 2f, "XR-06: nothing circles faster than 2°/s");
        }
    }

    public class CrystalCavernLayoutTests
    {
        static CrystalCavernLayout Layout() => new CrystalCavernLayout(ScenarioDefinition.DefaultSeed(ScenarioId.CrystalCavern));

        [Test]
        public void Clusters12_EvenOnFloor_OddOnWall()
        {
            CrystalCavernLayout layout = Layout();
            Assert.AreEqual(12, layout.Clusters.Length);
            foreach (CrystalCavernLayout.Cluster cluster in layout.Clusters)
            {
                Vector3 p = cluster.Position;
                float azimuth = Mathf.Repeat(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, 360f);
                Assert.AreEqual(0f, Mathf.DeltaAngle(cluster.RingIndex * 30f, azimuth), 1e-3f);
                Assert.AreEqual(7, cluster.Prisms.Length);

                Vector3 axis = cluster.Rotation * Vector3.up;
                if (cluster.RingIndex % 2 == 0)
                {
                    Assert.AreEqual(0f, p.y, 1e-5f, $"cluster {cluster.RingIndex} on the floor");
                    Assert.AreEqual(9f, new Vector2(p.x, p.z).magnitude, 1e-3f);
                    Assert.AreEqual(1f, axis.y, 1e-4f, "upright");
                }
                else
                {
                    Assert.That(p.y, Is.InRange(3f, 5f), $"cluster {cluster.RingIndex} up the wall");
                    Assert.AreEqual(11f, new Vector2(p.x, p.z).magnitude, 1e-3f);
                    Assert.AreEqual(30f, Vector3.Angle(axis, Vector3.up), 1e-2f, "tilted 30°");
                    Vector3 toCenter = -new Vector3(p.x, 0f, p.z).normalized;
                    Assert.Greater(Vector3.Dot(axis, toCenter), 0f, "toward the center");
                }
            }
        }

        [Test]
        public void Stalactites_AboveY8()
        {
            CrystalCavernLayout.Stalactite[] stalactites = Layout().Stalactites;
            Assert.AreEqual(36, stalactites.Length);
            foreach (CrystalCavernLayout.Stalactite stalactite in stalactites)
            {
                Assert.Greater(stalactite.Base.y, 8f);
                Assert.That(stalactite.Length, Is.InRange(1f, 3f));
            }
        }

        [Test]
        public void DomeVertices_OutsideRadius15Horizontal()
        {
            var dome = new MeshData(8192);
            Layout().BuildDome(dome);
            Assert.AreEqual(20 * 256, dome.TriangleCount, "icosphere subdivision 4");

            int checkedCount = 0;
            foreach (Vector3 v in dome.Vertices)
            {
                if (v.y <= 0f || v.y >= 6f) continue; // the walls around the player

                Assert.GreaterOrEqual(new Vector2(v.x, v.z).magnitude, 15f);
                checkedCount++;
            }

            Assert.Greater(checkedCount, 0);
        }
    }

    public class JellyRiseTests
    {
        static JellyRiseState Create() => new JellyRiseState(0.4f, 0.6f, 1.5f, 1.0f, 0.1f);

        [Test]
        public void EnergyCrossing0_4_RaisesTarget_CapsAt1_5()
        {
            JellyRiseState jelly = Create();
            jelly.Update(0.5f, 0.01f);
            Assert.AreEqual(0.6f, jelly.Target, 1e-4f);

            jelly.Update(0.6f, 0.01f);
            Assert.AreEqual(0.6f, jelly.Target, 0.01f, "staying above doesn't count again");

            for (int i = 0; i < 5; i++)
            {
                jelly.Update(0.1f, 0.01f);
                jelly.Update(0.9f, 0.01f);
            }

            Assert.LessOrEqual(jelly.Target, 1.5f);
            Assert.AreEqual(1.5f, jelly.Target, 0.05f);

            // Rising at 1 m/s: 1.5 m takes about 1.5 s.
            for (int i = 0; i < 150; i++) jelly.Update(0.9f, 0.01f);
            Assert.AreEqual(jelly.Target, jelly.Offset, 0.02f);
        }

        [Test]
        public void SinksAt0_1()
        {
            JellyRiseState jelly = Create();
            jelly.Update(1f, 0.01f);
            for (int i = 0; i < 100; i++) jelly.Update(0f, 0.01f); // reach 0.6 m
            float start = jelly.Offset;

            for (int i = 0; i < 200; i++) jelly.Update(0f, 0.01f); // 2 s
            Assert.AreEqual(start - 0.2f, jelly.Offset, 0.02f);
        }
    }

    public class AmbienceGeneratorTests
    {
        static readonly ScenarioId[] Beds = { ScenarioId.SynthHorizon, ScenarioId.Abyss, ScenarioId.CrystalCavern, ScenarioId.Selva, ScenarioId.Celestial };

        [Test]
        public void LoopSeam_Continuous()
        {
            foreach (ScenarioId id in Beds)
            {
                float[] loop = AmbienceGenerator.Render(id);
                Assert.Less(Mathf.Abs(loop[loop.Length - 1] - loop[0]), 0.01f, id.ToString());
                Assert.AreEqual(AmbienceGenerator.LoopSeconds(id), loop.Length / (float)AmbienceGenerator.SampleRate, 0.01f);
            }
        }

        [Test]
        public void Peak_Minus12dBFS()
        {
            float expected = Mathf.Pow(10f, -12f / 20f);
            foreach (ScenarioId id in Beds)
            {
                float peak = 0f;
                foreach (float s in AmbienceGenerator.Render(id)) peak = Mathf.Max(peak, Mathf.Abs(s));
                Assert.AreEqual(expected, peak, 0.001f, id.ToString());
            }
        }
    }
}
