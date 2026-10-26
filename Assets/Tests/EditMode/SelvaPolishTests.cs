using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Scenarios.Selva;
using UnityEngine;
using Selva = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// The drones (GM-20, follow-up F5): within their reach, nose along their travel, their sets' rows, hopping as each strike's
    /// ripple reaches them (GM-18), no allocations.
    /// </summary>
    public class DroneFieldTests
    {
        const float Drift = 0.25f, IdleDrift = 0.6f;

        static DroneField Field()
        {
            Selva.Scatter[] drones = Selva.Drones;
            var homes = new Vector3[drones.Length];
            var sets = new int[drones.Length];
            var phases = new float[drones.Length];
            for (int i = 0; i < drones.Length; i++)
            {
                homes[i] = drones[i].Position;
                sets[i] = drones[i].Kind;
                phases[i] = drones[i].Scale;
            }

            return new DroneField(homes, sets, phases, Drift, IdleDrift, 0.08f, 90f, 30f);
        }

        [Test]
        public void Drift_StaysWithinReach_WiderInIdle()
        {
            DroneField field = Field();
            Selva.Scatter[] drones = Selva.Drones;
            float calm = 0f, idle = 0f, sideways = 0f;
            for (int i = 0; i < field.Count; i++)
            {
                for (float t = 0f; t < 40f; t += 0.7f)
                {
                    calm = Mathf.Max(calm, Vector3.Distance(field.Position(i, t, 0f), drones[i].Position));
                    Vector3 wide = field.Position(i, t, 1f) - drones[i].Position;
                    idle = Mathf.Max(idle, wide.magnitude);
                    sideways = Mathf.Max(sideways, new Vector2(wide.x, wide.z).magnitude);
                }
            }

            Assert.LessOrEqual(calm, Drift * 1.5f + 0.03f);
            Assert.Greater(idle, calm * 2f, "Idle widens the drift");
            Assert.LessOrEqual(sideways, Selva.DroneReach, "the layout keeps DroneReach clear round every home");
        }

        [Test]
        public void Attitude_NoseAlongItsTravel_BankAndPitchLimited()
        {
            DroneField field = Field();
            for (int i = 0; i < field.Count; i += 7)
            {
                for (float t = 0f; t < 30f; t += 1.3f)
                {
                    Quaternion attitude = field.Attitude(i, t, 1f);
                    Vector3 velocity = field.Velocity(i, t, 1f);
                    var travel = new Vector2(velocity.x, velocity.z);
                    if (travel.magnitude < 0.05f) continue;
                    Vector3 nose = attitude * Vector3.forward;
                    Assert.Greater(Vector2.Dot(new Vector2(nose.x, nose.z).normalized, travel.normalized), 0.97f, $"drone {i} at {t}");
                    Vector3 euler = attitude.eulerAngles;
                    Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(0f, euler.z)), 25.01f, "bank");
                    Assert.That(Mathf.DeltaAngle(0f, euler.x), Is.InRange(-0.01f, 12.01f), "pitch: nose down with speed");
                }
            }
        }

        [Test]
        public void Velocity_IsThePathsDerivative()
        {
            DroneField field = Field();
            const float dt = 1e-3f;
            for (int i = 0; i < field.Count; i += 11)
            {
                // The hover's bob is vertical and left out of the velocity: compare across the ground.
                Vector3 numeric = (field.Position(i, 10f + dt, 0.5f) - field.Position(i, 10f - dt, 0.5f)) / (2f * dt);
                Vector3 analytic = field.Velocity(i, 10f, 0.5f);
                Assert.AreEqual(analytic.x, numeric.x, 2e-3f);
                Assert.AreEqual(analytic.z, numeric.z, 2e-3f);
            }
        }

        [Test]
        public void HaloBrightness_FollowsItsSetsChannel()
        {
            DroneField field = Field();
            var channels = new float[24];
            for (int set = 0; set < 3; set++)
            {
                int i = System.Array.FindIndex(Selva.Drones, d => d.Kind == set);
                float rest = field.Brightness(i, channels, 2f, 12f, 0f);
                channels[DroneField.SetChannels[set]] = 1f;
                float lit = field.Brightness(i, channels, 2f, 12f, 0f);
                channels[DroneField.SetChannels[set]] = 0f;
                Assert.Greater(lit, rest * 2f, $"set {set}");
            }
        }

        [Test]
        public void SetMaterials_FollowTheFireflyRows()
        {
            var table = UnityEditor.AssetDatabase.LoadAssetAtPath<UayBalam.NeonMarimba.Config.ReactiveMaterialTable>(
                "Assets/Config/ReactiveMaterialTable.asset");
            string[] rows = { "AR_Firefly_A", "AR_Firefly_B", "AR_Firefly_C" };
            for (int s = 0; s < rows.Length; s++)
            {
                Assert.IsTrue(table.TryGet(rows[s], out var row), rows[s]);
                Assert.AreEqual(DroneField.SetChannels[s], row.Channel, rows[s]);
                Assert.AreEqual(s, Selva.Drones[s].Kind, "the sets cycle A, B, C");
            }
        }

        [Test]
        public void Evaluating_AllocatesNothing()
        {
            DroneField field = Field();
            var channels = new float[24];
            (Vector4[] origins, Vector4[] notes) = Strike(0.2f);
            float sink = field.Position(0, 0f, 0f).x + field.Attitude(0, 0f, 0f).y + field.Brightness(0, channels, 2f, 12f, 0f)
                + field.Hop(0, origins, notes, 0f, 3f);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int frame = 0; frame < 120; frame++)
            {
                for (int i = 0; i < field.Count; i++)
                {
                    float t = frame / 72f;
                    sink += field.Position(i, t, 0.5f).y + field.Attitude(i, t, 0.5f).w + field.Brightness(i, channels, 2f, 12f, t)
                        + field.Hop(i, origins, notes, t, 3f);
                }
            }

            Assert.AreEqual(before, System.GC.GetAllocatedBytesForCurrentThread(), $"allocated (sink {sink})");
        }

        /// <summary>One strike at the deck's centre at <paramref name="time"/> (RippleBuffer's layout), the other slots empty.</summary>
        static (Vector4[] origins, Vector4[] notes) Strike(float time)
        {
            var origins = new Vector4[8];
            var notes = new Vector4[8];
            for (int i = 0; i < 8; i++)
            {
                origins[i] = new Vector4(0f, 0f, 0f, -1000f);
                notes[i] = new Vector4(-1f, -1f, 0f, 0f);
            }

            origins[0] = new Vector4(0f, 0f, 0f, time);
            notes[0] = new Vector4(60f, 1f, 1f, 0f);
            return (origins, notes);
        }

        [Test]
        public void Hop_WavesOutFromTheStrike_AndSettles()
        {
            DroneField field = Field();
            Selva.Scatter[] drones = Selva.Drones;
            (Vector4[] origins, Vector4[] notes) = Strike(1f);
            int near = 0, far = 0;
            for (int i = 1; i < field.Count; i++)
            {
                float d = new Vector2(drones[i].Position.x, drones[i].Position.z).magnitude;
                if (d < new Vector2(drones[near].Position.x, drones[near].Position.z).magnitude) near = i;
                if (d > new Vector2(drones[far].Position.x, drones[far].Position.z).magnitude) far = i;
            }

            float Arrival(int i) => 1f + new Vector2(drones[i].Position.x, drones[i].Position.z).magnitude / 3f;
            Assert.AreEqual(0f, field.Hop(near, origins, notes, Arrival(near) - 0.05f, 3f), "nothing before the ripple arrives");
            Assert.Greater(field.Hop(near, origins, notes, Arrival(near) + 0.2f, 3f), 0.5f, "then up");
            Assert.AreEqual(0f, field.Hop(far, origins, notes, Arrival(near) + 0.2f, 3f), "the far drones wait for it");
            Assert.Greater(field.Hop(far, origins, notes, Arrival(far) + 0.2f, 3f), 0.5f);
            for (int i = 0; i < field.Count; i++)
            {
                for (float t = 1f; t < 8f; t += 0.05f) Assert.LessOrEqual(Mathf.Abs(field.Hop(i, origins, notes, t, 3f)), 1f);
                Assert.Less(Mathf.Abs(field.Hop(i, origins, notes, Arrival(i) + 2.5f, 3f)), 0.01f, "settled");
            }
        }
    }

    /// <summary>AUD-03: the night bed is a 24 s loop at −12 dBFS with no tone a marimba note could clash with.</summary>
    public class SelvaBedTests
    {
        [Test]
        public void SelvaBed_Unpitched()
        {
            float[] loop = SelvaBedGenerator.Render();
            Assert.AreEqual(SelvaBedGenerator.LoopSeconds * SelvaBedGenerator.SampleRate, loop.Length, 0.01f * SelvaBedGenerator.SampleRate);
            float peak = 0f;
            foreach (float s in loop) peak = Mathf.Max(peak, Mathf.Abs(s));
            Assert.AreEqual(-12f, 20f * Mathf.Log10(peak), 0.1f);

            // In the marimba's range (C2–C7, 65–2100 Hz), no bin stands more than 12 dB over the median of its
            // neighbours: noise, not a pitch. Three windows of 4096 samples, Hann, by direct DFT.
            const int size = 4096;
            float binHz = (float)SelvaBedGenerator.SampleRate / size;
            for (int w = 0; w < 3; w++)
            {
                int start = (w + 1) * loop.Length / 4;
                var power = new float[size / 2];
                for (int k = 1; k < size / 2; k++)
                {
                    if (k * binHz < 40f || k * binHz > 2300f) continue;
                    double re = 0, im = 0;
                    for (int n = 0; n < size; n++)
                    {
                        double x = loop[start + n] * (0.5 - 0.5 * System.Math.Cos(2 * System.Math.PI * n / (size - 1)));
                        double a = -2 * System.Math.PI * k * n / size;
                        re += x * System.Math.Cos(a);
                        im += x * System.Math.Sin(a);
                    }

                    power[k] = (float)(re * re + im * im);
                }

                for (int k = 8; k < size / 2 - 8; k++)
                {
                    float hz = k * binHz;
                    if (hz < 65f || hz > 2100f) continue;
                    var neighbours = new float[16];
                    for (int j = 0; j < 8; j++)
                    {
                        neighbours[j] = power[k - 8 + j];
                        neighbours[8 + j] = power[k + 1 + j];
                    }

                    System.Array.Sort(neighbours);
                    float median = 0.5f * (neighbours[7] + neighbours[8]);
                    Assert.Less(10f * Mathf.Log10(power[k] / Mathf.Max(median, 1e-20f)), 12f, $"a tone at {hz:F0} Hz (window {w})");
                }
            }
        }
    }

    public class SelvaSignageTests
    {
        [Test]
        public void CeibaNetLine_ShowsTheRangeInHz()
        {
            string line = string.Format(SelvaSignage.CeibaNetFormat, 65.4f, 2093f);
            Assert.AreEqual("CEIBA·NET // YAXCHÉ · RESONANCIA ACTIVA · 65–2093 Hz", line);
        }
    }
}
