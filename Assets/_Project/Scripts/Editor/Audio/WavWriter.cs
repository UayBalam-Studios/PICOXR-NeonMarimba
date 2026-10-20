using System;
using System.IO;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Audio
{
    /// <summary>Writes mono PCM16 RIFF/WAVE files.</summary>
    public static class WavWriter
    {
        const int HeaderBytes = 44;

        public static byte[] EncodePcm16Mono(float[] samples, int count, int sampleRate)
        {
            if (count > samples.Length) throw new ArgumentOutOfRangeException(nameof(count));

            int dataBytes = count * 2;
            var bytes = new byte[HeaderBytes + dataBytes];
            using (var stream = new MemoryStream(bytes))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(new[] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + dataBytes);
                writer.Write(new[] { 'W', 'A', 'V', 'E' });
                writer.Write(new[] { 'f', 'm', 't', ' ' });
                writer.Write(16);              // fmt chunk size
                writer.Write((short)1);        // PCM
                writer.Write((short)1);        // mono
                writer.Write(sampleRate);
                writer.Write(sampleRate * 2);  // byte rate
                writer.Write((short)2);        // block align
                writer.Write((short)16);       // bits per sample
                writer.Write(new[] { 'd', 'a', 't', 'a' });
                writer.Write(dataBytes);

                for (int i = 0; i < count; i++)
                {
                    float s = Mathf.Clamp(samples[i], -1f, 1f);
                    writer.Write((short)Mathf.RoundToInt(s * short.MaxValue));
                }
            }

            return bytes;
        }

        public static void Write(string path, float[] samples, int count, int sampleRate)
        {
            File.WriteAllBytes(path, EncodePcm16Mono(samples, count, sampleRate));
        }
    }
}
