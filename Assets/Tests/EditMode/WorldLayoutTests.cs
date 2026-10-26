using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Scenarios.Abyss;
using UayBalam.NeonMarimba.Scenarios.Celestial;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.CrystalCavern;
using UnityEngine;
using MeshData = UayBalam.NeonMarimba.Scenarios.MeshGen.MeshData;
using Selva = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;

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

    public class SelvaLacandonaLayoutTests
    {
        static float Azimuth(Vector3 p) => Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;

        static float Radius(Vector3 p) => new Vector2(p.x, p.z).magnitude;

        /// <summary>Half a sign board's width (6 m, SelvaHardware) as seen from the deck, in degrees.</summary>
        static readonly float SignHalfAngle = Mathf.Atan2(3f, Selva.SignRadius) * Mathf.Rad2Deg;

        static void AssertFacesDeck(Selva.Placement placement, string label)
        {
            Vector3 forward = placement.FacingDeck * Vector3.forward;
            Vector3 toDeck = -new Vector3(placement.Position.x, 0f, placement.Position.z).normalized;
            Assert.AreEqual(1f, Vector3.Dot(forward, toDeck), 1e-4f, label);
        }

        [Test]
        public void HeliconiasChromaticArc()
        {
            float step = 140f / 11f;
            for (int pc = 0; pc < 12; pc++)
            {
                Selva.Placement front = Selva.Heliconia(0, pc);
                Assert.AreEqual(4.7f, Radius(front.Position), 1e-4f);
                Assert.AreEqual(-70f + pc * step, Azimuth(front.Position), 1e-3f, $"ring A, pitch class {pc}");

                Selva.Placement back = Selva.Heliconia(1, pc);
                Assert.AreEqual(5.5f, Radius(back.Position), 1e-4f);
                Assert.AreEqual(0f, Mathf.DeltaAngle(-110f - pc * step, Azimuth(back.Position)), 1e-3f, $"ring B, pitch class {pc}");
                Assert.GreaterOrEqual(Mathf.Abs(Azimuth(back.Position)), 110f - 1e-3f, "ring B stays behind the player");
                AssertFacesDeck(front, $"ring A {pc}");
            }

            // C on the player's left, B on the right, in both rings.
            Assert.Less(Selva.Heliconia(0, 0).Position.x, 0f);
            Assert.Greater(Selva.Heliconia(0, 11).Position.x, 0f);
            Assert.Less(Selva.Heliconia(1, 0).Position.x, 0f);
            Assert.Greater(Selva.Heliconia(1, 11).Position.x, 0f);
            Assert.AreEqual(70f, Azimuth(Selva.Heliconia(0, 11).Position), 1e-3f);
            Assert.AreEqual(110f, Azimuth(Selva.Heliconia(1, 11).Position), 1e-3f);
        }

        [Test]
        public void StelaeAndSpeakersAtDemoAzimuths()
        {
            float[] stelae = { -125f, -28f, 28f, 125f };
            float[] speakers = { -142f, -38f, 38f, 142f };
            for (int i = 0; i < 4; i++)
            {
                Selva.Placement stela = Selva.Stela(i);
                Assert.AreEqual(8.6f, Radius(stela.Position), 1e-4f);
                Assert.AreEqual(stelae[i], Azimuth(stela.Position), 1e-3f);
                AssertFacesDeck(stela, $"stela {i}");

                Selva.Placement speaker = Selva.Speaker(i);
                Assert.AreEqual(5.6f, Radius(speaker.Position), 1e-4f);
                Assert.AreEqual(speakers[i], Azimuth(speaker.Position), 1e-3f);
            }

            CollectionAssert.AreEquivalent(new[] { -125f, -100f, 72f, 125f }, Selva.LampAzimuths);
            Assert.AreEqual(7.4f, Radius(Selva.Lamp(0).Position), 1e-4f);
            foreach (float lamp in Selva.LampAzimuths)
            {
                Assert.Greater(Mathf.Abs(lamp), Selva.TallPlantHalfAngle, $"lamp at {lamp}° clear of the temple's corridor");
                foreach (Selva.Placement sign in Selva.Signs)
                    Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(lamp, sign.Azimuth)), SignHalfAngle, $"lamp at {lamp}° clear of a sign");
            }

            Assert.AreEqual(-76f, Selva.Signs[0].Azimuth);
            Assert.AreEqual(4.6f, Selva.Signs[0].Position.y);
            Assert.AreEqual(99f, Selva.Signs[1].Azimuth);
            Assert.AreEqual(4.6f, Selva.Signs[1].Position.y);
            Assert.AreEqual(new Vector3(0f, 0f, 60f), Selva.TemplePosition);
            Assert.AreEqual(new Vector3(0f, 52f, 62f), Selva.CrownPosition);
        }

        [Test]
        public void NothingWithin2_5mButDeckAndHeliconias()
        {
            void AssertOutside(Vector3 p, string label) =>
                Assert.GreaterOrEqual(Radius(p), Selva.PlayerClearance, label);

            for (int i = 0; i < Selva.SpeakerAzimuths.Length; i++) AssertOutside(Selva.Speaker(i).Position, $"speaker {i}");
            for (int i = 0; i < Selva.LampAzimuths.Length; i++) AssertOutside(Selva.Lamp(i).Position, $"lamp {i}");
            for (int i = 0; i < Selva.StelaAzimuths.Length; i++) AssertOutside(Selva.Stela(i).Position, $"stela {i}");
            for (int i = 0; i < Selva.CeibaCount; i++) AssertOutside(Selva.Ceiba(i).Position, $"ceiba {i}");
            for (int i = 0; i < Selva.NoteBeaconCount; i++) AssertOutside(Selva.NoteBeacon(i).Position, $"note lantern {i}");
            foreach (Selva.Placement sign in Selva.Signs) AssertOutside(sign.Position, "sign");
            foreach (Selva.Scatter plant in Selva.Understory) AssertOutside(plant.Position, "understory");
            foreach (Selva.Scatter tree in Selva.FarCeibas) AssertOutside(tree.Position, "far ceiba");
            foreach (Selva.Scatter drone in Selva.Drones) AssertOutside(drone.Position, "drone");
            foreach (Selva.Scatter prop in Selva.Props) AssertOutside(prop.Position, "prop");
            // The deck's bollards stand on the deck's own skirt.
            for (int i = 0; i < 6; i++) Assert.LessOrEqual(Radius(Selva.Bollard(i).Position), Selva.DeckSkirtRadius);
        }

        [Test]
        public void Understory_SeededSpacedOutsideCorridor()
        {
            Selva.Scatter[] plants = Selva.Understory;
            Assert.AreEqual(124, plants.Length);
            int[] counts = new int[4];
            foreach (Selva.Scatter plant in plants)
            {
                counts[plant.Kind]++;
                Assert.IsFalse(Selva.InCorridor(plant.Radius, plant.Azimuth), $"a plant at {plant.Position} blocks the temple");
                Assert.That(plant.Radius, Is.InRange(5f, 26f));
            }

            CollectionAssert.AreEqual(Selva.UnderstoryCounts, counts);
            for (int i = 0; i < plants.Length; i++)
                for (int j = i + 1; j < plants.Length; j++)
                    Assert.GreaterOrEqual((plants[i].Position - plants[j].Position).magnitude, 1.0f, $"plants {i} and {j}");

            foreach (Vector3 c in Selva.FixedClearances())
                foreach (Selva.Scatter plant in plants)
                    Assert.GreaterOrEqual(new Vector2(plant.Position.x - c.x, plant.Position.z - c.y).magnitude, c.z - 1e-4f);
        }

        [Test]
        public void NoteBeacons_C3ToC5_LowLeftHighRight()
        {
            Assert.AreEqual(25, Selva.NoteBeaconCount);
            Assert.AreEqual(48, Selva.NoteBeaconMidi(0), "C3");
            Assert.AreEqual(72, Selva.NoteBeaconMidi(Selva.NoteBeaconCount - 1), "C5");
            float previous = -180f;
            for (int i = 0; i < Selva.NoteBeaconCount; i++)
            {
                Selva.Placement beacon = Selva.NoteBeacon(i);
                Assert.Greater(Radius(beacon.Position), Selva.HeliconiaRingA, $"lantern {i} behind the front heliconias");
                Assert.Greater(Azimuth(beacon.Position), previous, $"lantern {i} right of the one before");
                previous = Azimuth(beacon.Position);
                for (int s = 0; s < Selva.SpeakerAzimuths.Length; s++)
                    Assert.GreaterOrEqual((beacon.Position - Selva.Speaker(s).Position).magnitude, 1.4f, $"lantern {i} clear of speaker {s}");
            }

            Assert.Less(Selva.NoteBeacon(0).Position.x, 0f, "C3 on the left");
            foreach (Selva.Placement sign in Selva.Signs)
                for (int i = 0; i < Selva.NoteBeaconCount; i++)
                    Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(Azimuth(Selva.NoteBeacon(i).Position), sign.Azimuth)), SignHalfAngle + 1f,
                        $"lantern {i} clear of the sign at {sign.Azimuth}° (seen from the deck)");
            Assert.Greater(Selva.NoteBeaconTop(0), Selva.NoteBeaconTop(Selva.NoteBeaconCount - 1), "lanterns ride lower to the right");
            // Every range preset contains C3–C5, so every lantern always has a bar.
            foreach (RangePreset preset in System.Enum.GetValues(typeof(RangePreset)))
            {
                Assert.LessOrEqual(preset.LowMidi(), Selva.NoteBeaconMidi(0), preset.ToString());
                Assert.GreaterOrEqual(preset.HighMidi(), Selva.NoteBeaconMidi(Selva.NoteBeaconCount - 1), preset.ToString());
            }
        }

        [Test]
        public void FarCeibasAndDrones_InTheirShells()
        {
            Assert.AreEqual(22, Selva.FarCeibas.Length);
            foreach (Selva.Scatter tree in Selva.FarCeibas)
            {
                Assert.That(tree.Radius, Is.InRange(30f, 73f));
                Assert.GreaterOrEqual(Mathf.Abs(tree.Azimuth), Selva.FarCeibaCorridor, "clear of the temple");
            }

            Assert.AreEqual(96, Selva.Drones.Length);
            foreach (Selva.Scatter drone in Selva.Drones)
            {
                Assert.That(drone.Radius, Is.InRange(4.6f, 12.5f));
                Assert.That(drone.Position.y, Is.InRange(1.8f, 7f));
            }
        }

        [Test]
        public void Drones_ClearOfWhatTheyCouldHit()
        {
            // Every drone keeps its reach clear of the lamps and the signs' gantries; the low ones also of the speakers,
            // lanterns and machines (the props and low plants stand under the drones' floor).
            var tall = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < Selva.LampAzimuths.Length; i++) tall.Add(Flat(Selva.Lamp(i).Position, 0.9f));
            foreach (Selva.Placement sign in Selva.Signs) tall.Add(Flat(sign.Position, 3.6f));
            var low = new System.Collections.Generic.List<Vector3>(tall);
            for (int i = 0; i < Selva.SpeakerAzimuths.Length; i++) low.Add(Flat(Selva.Speaker(i).Position, 1.5f));
            for (int i = 0; i < Selva.NoteBeaconCount; i++) low.Add(Flat(Selva.NoteBeacon(i).Position, 0.5f));
            foreach (Selva.Scatter machine in Selva.Machines) low.Add(Flat(machine.Position, 2.2f));
            foreach (Selva.Scatter drone in Selva.Drones)
            {
                Vector3[] around = drone.Position.y < Selva.DroneLowCeiling ? low.ToArray() : tall.ToArray();
                Assert.IsTrue(Selva.IsClear(drone.Position, around, Selva.DroneReach), $"drone at {drone.Position}");
            }
        }

        [Test]
        public void Props_ClearOfDeckCatwalkAndCorridor()
        {
            Assert.GreaterOrEqual(Selva.Props.Length, Selva.PropClusterCount * 2);
            foreach (Selva.Scatter prop in Selva.Props)
            {
                Assert.IsTrue(Selva.IsClear(prop.Position, Selva.FixedClearances(), 0.5f), $"prop at {prop.Position}");
                Assert.IsFalse(Selva.InCorridor(prop.Radius, prop.Azimuth), $"prop at {prop.Position} in the temple's corridor");
                Assert.That(prop.Kind, Is.InRange(0, System.Enum.GetValues(typeof(Selva.PropKind)).Length - 1));
            }
        }

        static Vector3 Flat(Vector3 p, float radius) => new Vector3(p.x, p.z, radius);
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
