using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Scenarios.Abyss;
using UayBalam.NeonMarimba.Scenarios.Celestial;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.CrystalCavern;
using UayBalam.NeonMarimba.Scenarios.Selva;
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

    public class SelvaLayoutTests
    {
        static SelvaLayout Layout() => new SelvaLayout(ScenarioDefinition.DefaultSeed(ScenarioId.Selva));

        static float Azimuth(Vector3 p) => Mathf.Repeat(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, 360f);

        [Test]
        public void Steles12_Radius8_5_FacingOrigin()
        {
            SelvaLayout layout = Layout();
            Assert.AreEqual(12, layout.Steles.Length);
            for (int pc = 0; pc < 12; pc++)
            {
                SelvaLayout.Stele stele = layout.Steles[pc];
                Assert.AreEqual(pc, stele.PitchClass);
                Assert.AreEqual(8.5f, new Vector2(stele.Position.x, stele.Position.z).magnitude, 1e-3f);
                Assert.AreEqual(0f, stele.Position.y);
                Assert.AreEqual(0f, Mathf.DeltaAngle(NoteMath.FifthsIndex(pc) * 30f, Azimuth(stele.Position)), 1e-3f, $"pitch class {pc}");
                Assert.AreEqual(1f, Vector3.Dot(stele.FaceNormal, -stele.Position.normalized), 1e-4f, "the motif face looks at the origin");
                Assert.AreEqual(NoteMath.FifthsIndex(pc) % 4, stele.Motif);
            }
        }

        [Test]
        public void Motifs_InsideFaceGrid8x20()
        {
            Assert.AreEqual(4, SelvaLayout.Motifs.Length);
            int[] counts = { 10, 10, 5, 9 };
            for (int m = 0; m < 4; m++)
            {
                Assert.AreEqual(counts[m], SelvaLayout.Motifs[m].Length, $"motif {(char)('A' + m)}");
                foreach (RectInt cell in SelvaLayout.Motifs[m])
                {
                    Assert.GreaterOrEqual(cell.x, 0);
                    Assert.GreaterOrEqual(cell.y, 0);
                    Assert.LessOrEqual(cell.xMax, 8, $"motif {(char)('A' + m)} {cell}");
                    Assert.LessOrEqual(cell.yMax, 20, $"motif {(char)('A' + m)} {cell}");
                }
            }

            Assert.AreEqual(1.2f, SelvaLayout.MotifGridWidth * SelvaLayout.MotifCell, 1e-5f, "the grid covers the face width");
            Assert.AreEqual(3.0f, SelvaLayout.MotifGridHeight * SelvaLayout.MotifCell, 1e-5f, "and its height");
        }

        [Test]
        public void Jaguar_14PointsInUnitBox()
        {
            Assert.AreEqual(14, SelvaLayout.JaguarPoints.Length);
            foreach (Vector2 p in SelvaLayout.JaguarPoints)
            {
                Assert.That(p.x, Is.InRange(0f, 1f));
                Assert.That(p.y, Is.InRange(0f, 1f));
            }

            Assert.AreEqual(SelvaLayout.JaguarPoints[1], SelvaLayout.JaguarPoints[13], "the outline closes onto the second point");

            // In the sky above the temple: 160 m out, straight ahead, within 45 m of the box center.
            Vector3 center = CelestialLayout.Direction(0f, 28f) * 160f;
            foreach (Vector3 point in SelvaLayout.ConstellationPoints())
            {
                Assert.AreEqual(160f, point.magnitude, 6f);
                Assert.LessOrEqual(Vector3.Distance(point, center), 45f * 0.7072f);
                Assert.Greater(point.y, 28f, "above the temple's top (28 m)");
            }
        }

        [Test]
        public void Flowers24_Radius2_6To5()
        {
            SelvaLayout.Flower[] flowers = Layout().Flowers;
            Assert.AreEqual(24, flowers.Length);
            for (int k = 0; k < flowers.Length; k++)
            {
                Assert.AreEqual(k, flowers[k].Index);
                Assert.AreEqual(k % 12, flowers[k].PitchClass);
                Assert.That(new Vector2(flowers[k].Position.x, flowers[k].Position.z).magnitude, Is.InRange(2.6f, 5f));
                Assert.AreEqual(0f, flowers[k].Position.y);
            }
        }

        [Test]
        public void Trees64_Radius25To60()
        {
            SelvaLayout.Tree[] trees = Layout().Trees;
            Assert.AreEqual(64, trees.Length);
            foreach (SelvaLayout.Tree tree in trees)
            {
                Assert.That(new Vector2(tree.Base.x, tree.Base.z).magnitude, Is.InRange(25f, 60f));
                Assert.That(tree.Height, Is.InRange(12f, 25f));
                Assert.GreaterOrEqual(Mathf.Abs(Mathf.DeltaAngle(Azimuth(tree.Base), 0f)), SelvaLayout.TreeSightlineDegrees,
                    "the temple sightline stays clear");
            }
        }
    }

    public class BloomTimelineTests
    {
        static BloomTimeline Create() => new BloomTimeline(0.15f, 1.5f, 1.5f);

        [Test]
        public void Open0_15_Hold1_5_Close1_5()
        {
            BloomTimeline bloom = Create();
            Assert.IsTrue(bloom.IsIdle);
            bloom.Trigger();

            Assert.AreEqual(0.5f, bloom.Update(0.075f), 1e-4f, "halfway open");
            Assert.AreEqual(1f, bloom.Update(0.075f), 1e-4f, "open after 0.15 s");
            Assert.AreEqual(1f, bloom.Update(1.49f), 1e-4f, "holding");
            Assert.AreEqual(1f, bloom.Update(0.01f), 1e-3f, "the hold ends at 1.5 s");
            Assert.AreEqual(0.5f, bloom.Update(0.75f), 1e-4f, "half closed");
            Assert.AreEqual(0f, bloom.Update(0.75f), 1e-4f, "closed after 1.5 s");
            Assert.IsTrue(bloom.IsIdle);

            // Frame-sized steps reach the same timings.
            bloom.Trigger();
            float t = 0f;
            const float dt = 1f / 90f;
            while (!bloom.IsIdle && t < 10f)
            {
                bloom.Update(dt);
                t += dt;
            }

            Assert.AreEqual(0.15f + 1.5f + 1.5f, t, 2f * dt);
        }

        [Test]
        public void Retrigger_WhileOpen_ExtendsHold()
        {
            BloomTimeline bloom = Create();
            bloom.Trigger();
            bloom.Update(0.15f + 1.0f); // 0.5 s of hold left

            bloom.Trigger();
            Assert.AreEqual(1f, bloom.Update(1.0f), 1e-4f, "still open after the original hold would have ended");
            Assert.AreEqual(1f, bloom.Update(0.49f), 1e-4f);
            Assert.AreEqual(0.5f, bloom.Update(0.01f + 0.75f), 1e-3f, "closing 1.5 s after the retrigger");

            // A retrigger while closing reopens from where it is.
            bloom.Trigger();
            Assert.AreEqual(1f, bloom.Update(0.075f), 1e-3f, "half the open time from half open");
        }
    }

    public class FlowerIndexTests
    {
        [Test]
        public void C5_0_B6_23_C7_0()
        {
            Assert.AreEqual(0, FlowerBloom.IndexFor(72, 72), "C5");
            Assert.AreEqual(23, FlowerBloom.IndexFor(95, 72), "B6");
            Assert.AreEqual(0, FlowerBloom.IndexFor(96, 72), "C7");
            Assert.AreEqual(13, FlowerBloom.IndexFor(85, 72), "C#6");
        }
    }

    public class CelestialLayoutTests
    {
        static CelestialLayout Layout() => new CelestialLayout(ScenarioDefinition.DefaultSeed(ScenarioId.Celestial));

        [Test]
        public void Orbs12_Radius18_HeightFormula()
        {
            CelestialLayout layout = Layout();
            Assert.AreEqual(12, layout.Orbs.Length);
            for (int pc = 0; pc < 12; pc++)
            {
                CelestialLayout.Orb orb = layout.Orbs[pc];
                int i = NoteMath.FifthsIndex(pc);
                Assert.AreEqual(i, orb.RingIndex);
                Assert.AreEqual(18f, new Vector2(orb.Position.x, orb.Position.z).magnitude, 1e-3f);
                float azimuth = Mathf.Repeat(Mathf.Atan2(orb.Position.x, orb.Position.z) * Mathf.Rad2Deg, 360f);
                Assert.AreEqual(0f, Mathf.DeltaAngle(i * 30f, azimuth), 1e-3f, $"pitch class {pc}");
                Assert.AreEqual(1.6f + 2.5f * Mathf.Sin(i * 60f * Mathf.Deg2Rad), orb.Position.y, 1e-4f);
                Assert.AreEqual(1.0f + 0.25f * (i % 4), orb.Radius, 1e-5f);
                Assert.AreEqual(20f, Vector3.Angle(orb.RingRotation * Vector3.up, Vector3.up), 1e-2f, "ring tilted 20°");
            }
        }

        [Test]
        public void StarsOnSphere300_Elevation15To75()
        {
            Vector3[] stars = Layout().Stars;
            Assert.AreEqual(48, stars.Length);
            foreach (Vector3 star in stars)
            {
                Assert.AreEqual(300f, star.magnitude, 1e-2f);
                float elevation = Mathf.Asin(star.y / star.magnitude) * Mathf.Rad2Deg;
                Assert.That(elevation, Is.InRange(15f - 1e-3f, 75f + 1e-3f));
            }
        }

        [Test]
        public void NoGeometryBelowPlatformWithin5m()
        {
            int elements = 0;
            foreach (CelestialLayout.Element element in Layout().Elements())
            {
                elements++;
                float horizontal = new Vector2(element.Center.x, element.Center.z).magnitude - element.Radius;
                if (horizontal >= 5f) continue;

                Assert.GreaterOrEqual(element.Center.y - element.Radius, -CelestialLayout.PlatformThickness, element.Name);
            }

            Assert.Greater(elements, 12);
            Assert.AreEqual(2.5f, CelestialLayout.PlatformRadius, "the platform is the only thing under the player");
        }
    }

    public class StarFlareSetTests
    {
        [Test]
        public void MidiMod48()
        {
            Assert.AreEqual(24, StarFlareSet.IndexFor(72));
            Assert.AreEqual(0, StarFlareSet.IndexFor(96));
            Assert.AreEqual(47, StarFlareSet.IndexFor(95));
            Assert.AreEqual(0, StarFlareSet.IndexFor(48));
        }

        [Test]
        public void DecayTau0_5()
        {
            var flares = new StarFlareState(48, 0.03f, 0.5f);
            flares.Trigger(5);
            flares.Tick(0.015f);
            Assert.AreEqual(0.5f, flares[5], 1e-4f, "halfway through the attack");
            flares.Tick(0.015f);
            Assert.AreEqual(1f, flares[5], 1e-4f, "peak after 0.03 s");

            for (int i = 0; i < 50; i++) flares.Tick(0.01f); // 0.5 s
            Assert.AreEqual(Mathf.Exp(-1f), flares[5], 1e-3f, "one time constant later");
            Assert.AreEqual(0f, flares[4], "other stars stay dark");

            for (int i = 0; i < 500; i++) flares.Tick(0.01f);
            Assert.AreEqual(0f, flares[5]);
            Assert.IsFalse(flares.Active, "settles completely");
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
