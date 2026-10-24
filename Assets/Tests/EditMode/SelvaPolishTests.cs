using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Scenarios.Selva;
using UnityEngine;
using Selva = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>The fireflies (GM-20): within their shell, their sets' channels, and nothing allocated per frame.</summary>
    public class FireflyFieldTests
    {
        static FireflyField Field()
        {
            Selva.Scatter[] flies = Selva.Fireflies;
            var homes = new Vector3[flies.Length];
            var sets = new int[flies.Length];
            var phases = new float[flies.Length];
            for (int i = 0; i < flies.Length; i++)
            {
                homes[i] = flies[i].Position;
                sets[i] = flies[i].Kind;
                phases[i] = flies[i].Scale;
            }

            return new FireflyField(homes, sets, phases, 0.25f, 0.6f, 0.05f);
        }

        [Test]
        public void Drift_StaysNearHome_WiderInIdle()
        {
            FireflyField field = Field();
            Selva.Scatter[] flies = Selva.Fireflies;
            float calm = 0f, idle = 0f;
            for (int i = 0; i < field.Count; i++)
            {
                for (float t = 0f; t < 40f; t += 0.7f)
                {
                    calm = Mathf.Max(calm, Vector3.Distance(field.Position(i, t, 0f), flies[i].Position));
                    idle = Mathf.Max(idle, Vector3.Distance(field.Position(i, t, 1f), flies[i].Position));
                }
            }

            Assert.LessOrEqual(calm, 0.25f * Mathf.Sqrt(2.25f) + 1e-4f);
            Assert.Greater(idle, calm * 2f, "Idle widens the drift");
        }

        [Test]
        public void Brightness_FollowsItsSetsChannel()
        {
            FireflyField field = Field();
            var channels = new float[24];
            for (int set = 0; set < 3; set++)
            {
                int i = System.Array.FindIndex(Selva.Fireflies, f => f.Kind == set);
                float rest = field.Brightness(i, channels, 2f, 12f, 0f);
                channels[FireflyField.SetChannels[set]] = 1f;
                float lit = field.Brightness(i, channels, 2f, 12f, 0f);
                channels[FireflyField.SetChannels[set]] = 0f;
                Assert.Greater(lit, rest * 2f, $"set {set}");
            }
        }

        [Test]
        public void Evaluating_AllocatesNothing()
        {
            FireflyField field = Field();
            var channels = new float[24];
            float sink = 0f;
            sink += field.Position(0, 0f, 0f).x + field.Brightness(0, channels, 2f, 12f, 0f);   // warm up
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int frame = 0; frame < 120; frame++)
            {
                for (int i = 0; i < field.Count; i++)
                    sink += field.Position(i, frame / 72f, 0.5f).y + field.Brightness(i, channels, 2f, 12f, frame / 72f);
            }

            Assert.AreEqual(before, System.GC.GetAllocatedBytesForCurrentThread(), $"allocated (sink {sink})");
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
