using System;
using NUnit.Framework;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class ModalMarimbaSynthTests
    {
        const int Rate = ModalMarimbaSynth.SampleRate;

        static float[] _buffer;
        ModalMarimbaSynth _synth;

        [SetUp]
        public void SetUp()
        {
            _buffer ??= new float[ModalMarimbaSynth.MaxLengthSamples];
            _synth = new ModalMarimbaSynth(440f, 0.09f);
        }

        int Render(int midi, SampleLayer layer) => _synth.Render(midi, layer, _buffer);

        /// <summary>Goertzel power at <paramref name="hz"/> over the first <paramref name="count"/> samples.</summary>
        static double Power(float[] samples, int count, double hz)
        {
            double coefficient = 2.0 * Math.Cos(2.0 * Math.PI * hz / Rate);
            double s1 = 0.0;
            double s2 = 0.0;
            for (int n = 0; n < count; n++)
            {
                double s0 = samples[n] + coefficient * s1 - s2;
                s2 = s1;
                s1 = s0;
            }

            return s1 * s1 + s2 * s2 - coefficient * s1 * s2;
        }

        static double RmsDb(float[] samples, int start, int count)
        {
            double sum = 0.0;
            for (int n = start; n < start + count; n++) sum += samples[n] * samples[n];
            return 10.0 * Math.Log10(sum / count);
        }

        [Test]
        public void Fundamental_A4_PeakAt440()
        {
            int length = Render(69, SampleLayer.Medium);
            int window = Math.Min(length, Rate / 2);

            Assert.Greater(Power(_buffer, window, 440.0), 20.0 * Power(_buffer, window, 466.0));
        }

        /// <summary>
        /// GM-10: the charleo adds energy around 6 f (its band-pass passes the waveshaper's 5th and 7th harmonics) and
        /// leaves the fundamental the strongest component.
        /// </summary>
        [Test]
        public void Charleo_BandEnergyAround6f()
        {
            const int midi = 60;
            double f = NoteMath.MidiToHz(midi, 440f);
            int window = Rate / 4;

            // The waveshaper's odd harmonics either side of the band-pass center: 5 f and 7 f.
            double BandToFundamental(float[] samples) =>
                (Power(samples, window, 5.0 * f) + Power(samples, window, 7.0 * f)) / Power(samples, window, f);

            var plain = new ModalMarimbaSynth(440f, 0f);
            plain.Render(midi, SampleLayer.Medium, _buffer);
            double without = BandToFundamental(_buffer);

            Render(midi, SampleLayer.Medium);
            double with = BandToFundamental(_buffer);

            Assert.Greater(with, 3.0 * without, $"band/fundamental power: {with:E2} with the charleo, {without:E2} without");
            Assert.Less(with, 0.1, "the fundamental stays dominant");
            Assert.AreEqual(0.55f - 0.25f * 0.5f, ModalMarimbaSynth.CharleoT60(60), 1e-6f);
            Assert.AreEqual(0.30f, ModalMarimbaSynth.CharleoT60(96), 1e-6f, "k clamps at 1, so the 0.15 s floor is never reached");
        }

        [Test]
        public void Partial2_At4x()
        {
            Render(60, SampleLayer.Hard);
            double f = NoteMath.MidiToHz(60, 440f);
            int window = Rate / 4;

            double at4 = Power(_buffer, window, 4.0 * f);
            Assert.Greater(at4, 10.0 * Power(_buffer, window, 3.0 * f));
            Assert.Greater(at4, 10.0 * Power(_buffer, window, 5.0 * f));
        }

        [Test]
        public void T60_WithinFifteenPercent()
        {
            const int midi = 48;
            Render(midi, SampleLayer.Medium);
            const float t1 = 0.4f;
            const float t2 = 1.2f;
            int window = Rate / 100; // 10 ms

            double drop = RmsDb(_buffer, (int)(t1 * Rate), window) - RmsDb(_buffer, (int)(t2 * Rate), window);
            double measuredT60 = 60.0 * (t2 - t1) / drop;

            Assert.AreEqual(NoteMath.T60Fundamental(midi), measuredT60, NoteMath.T60Fundamental(midi) * 0.15);
        }

        [Test]
        public void PeakNormalized_Minus1dBFS()
        {
            float expected = Mathf.Pow(10f, -1f / 20f);
            foreach (int midi in new[] { 36, 60, 96 })
            {
                foreach (SampleLayer layer in new[] { SampleLayer.Soft, SampleLayer.Hard })
                {
                    int length = Render(midi, layer);
                    float peak = 0f;
                    for (int n = 0; n < length; n++) peak = Mathf.Max(peak, Mathf.Abs(_buffer[n]));
                    Assert.AreEqual(expected, peak, 0.001f, $"midi {midi} {layer}");
                }
            }
        }

        [Test]
        public void EndsWithFade_LastSampleZero()
        {
            int length = Render(60, SampleLayer.Medium);

            Assert.AreEqual(ModalMarimbaSynth.LengthSamples(60), length);
            Assert.AreEqual(0f, _buffer[length - 1]);
            Assert.Less(Mathf.Abs(_buffer[length - 2]), 0.001f);
        }
    }

    public class WavWriterTests
    {
        [Test]
        public void Header_RiffWaveFmtData_48k()
        {
            byte[] bytes = WavWriter.EncodePcm16Mono(new float[10], 10, 48000);

            Assert.AreEqual("RIFF", Ascii(bytes, 0));
            Assert.AreEqual("WAVE", Ascii(bytes, 8));
            Assert.AreEqual("fmt ", Ascii(bytes, 12));
            Assert.AreEqual(1, BitConverter.ToInt16(bytes, 20), "PCM");
            Assert.AreEqual(1, BitConverter.ToInt16(bytes, 22), "mono");
            Assert.AreEqual(48000, BitConverter.ToInt32(bytes, 24));
            Assert.AreEqual(96000, BitConverter.ToInt32(bytes, 28), "byte rate");
            Assert.AreEqual(16, BitConverter.ToInt16(bytes, 34), "bits per sample");
            Assert.AreEqual("data", Ascii(bytes, 36));
        }

        [Test]
        public void DataLength_SamplesTimes2()
        {
            var samples = new float[100];
            samples[0] = 1f;
            samples[1] = -1f;
            byte[] bytes = WavWriter.EncodePcm16Mono(samples, 100, 48000);

            Assert.AreEqual(200, BitConverter.ToInt32(bytes, 40));
            Assert.AreEqual(244, bytes.Length);
            Assert.AreEqual(236, BitConverter.ToInt32(bytes, 4), "RIFF chunk size");
            Assert.AreEqual(short.MaxValue, BitConverter.ToInt16(bytes, 44));
            Assert.AreEqual(-short.MaxValue, BitConverter.ToInt16(bytes, 46));
        }

        static string Ascii(byte[] bytes, int offset) => System.Text.Encoding.ASCII.GetString(bytes, offset, 4);
    }
}
