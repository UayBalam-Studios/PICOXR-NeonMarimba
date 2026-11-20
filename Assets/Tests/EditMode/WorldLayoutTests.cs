using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;
using Selva = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;

namespace UayBalam.NeonMarimba.Tests
{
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

    public class AmbienceGeneratorTests
    {
        static readonly ScenarioId[] Beds = { ScenarioId.Selva, ScenarioId.Pakal, ScenarioId.Kiosco };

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
