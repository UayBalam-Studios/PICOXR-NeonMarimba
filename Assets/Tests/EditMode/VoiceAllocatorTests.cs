using NUnit.Framework;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class VoiceAllocatorTests
    {
        [Test]
        public void FreeVoiceFirst()
        {
            var allocator = new VoiceAllocator(4, 2);

            int first = allocator.Allocate(60, 1f, 0.0f);
            int second = allocator.Allocate(62, 1f, 0.1f);
            Assert.AreNotEqual(first, second);
            Assert.AreEqual(VoiceState.Playing, allocator[first].State);
            Assert.AreEqual(VoiceState.Playing, allocator[second].State);

            allocator.Release(first);
            Assert.AreEqual(first, allocator.Allocate(64, 1f, 0.2f), "the freed voice is reused");
        }

        [Test]
        public void ThirdSameNote_StealsOldestOfNote()
        {
            var allocator = new VoiceAllocator(8, 2);

            int oldest = allocator.Allocate(60, 1f, 0.0f);
            allocator.Allocate(60, 1f, 0.1f);
            int third = allocator.Allocate(60, 1f, 0.2f);

            Assert.AreEqual(oldest, third);
            Assert.AreEqual(0.2f, allocator[third].StartTime);
        }

        [Test]
        public void PoolFull_StealsLowestEstimatedLevel()
        {
            var allocator = new VoiceAllocator(4, 2);

            // At t = 1.0 the estimated levels are about: C7 0.0019, C2 0.040, C3 0.039, C4 0.64.
            int c7 = allocator.Allocate(96, 1.00f, 0.50f);  // short T60: neither the oldest nor the quietest gain
            allocator.Allocate(36, 0.05f, 0.90f);            // the lowest gain
            allocator.Allocate(48, 1.00f, 0.00f);            // the oldest
            allocator.Allocate(60, 0.80f, 0.95f);

            Assert.AreEqual(c7, allocator.Allocate(72, 1f, 1.0f));
        }

        [Test]
        public void Damp_OnlyThatMidi()
        {
            var allocator = new VoiceAllocator(8, 2);
            int a = allocator.Allocate(60, 1f, 0.0f);
            int b = allocator.Allocate(62, 1f, 0.1f);
            int c = allocator.Allocate(60, 1f, 0.2f);

            Assert.AreEqual(2, allocator.BeginFade(60));
            Assert.AreEqual(VoiceState.Fading, allocator[a].State);
            Assert.AreEqual(VoiceState.Fading, allocator[c].State);
            Assert.AreEqual(VoiceState.Playing, allocator[b].State);
        }

        [Test]
        public void Scheduled_CountsTowardPerNoteLimit()
        {
            var allocator = new VoiceAllocator(8, 2);
            int sounding = allocator.Allocate(60, 1f, 0.0f);
            int scheduled = allocator.AllocateScheduled(60, 1f, 0.5f);
            Assert.AreEqual(VoiceState.Scheduled, allocator[scheduled].State);

            // A third C4 steals the oldest of the note (the sounding one), never the voice still waiting to start.
            Assert.AreEqual(sounding, allocator.Allocate(60, 1f, 0.1f));

            // Dead strokes and StopAll don't touch a scheduled voice; it plays once started.
            Assert.AreEqual(1, allocator.BeginFade(60));
            allocator.BeginFadeAll();
            Assert.AreEqual(VoiceState.Scheduled, allocator[scheduled].State);
            allocator.MarkStarted(scheduled);
            Assert.AreEqual(VoiceState.Playing, allocator[scheduled].State);
        }
    }

    public class LayerSelectionTests
    {
        StrikeConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<StrikeConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void SoftBias_Velocity0_4_Soft()
        {
            Assert.AreEqual(SampleLayer.Soft, VoiceAllocator.SelectLayer(0.4f, MalletHardness.Soft, _config));
        }

        [Test]
        public void HardBias_Velocity0_5_Hard()
        {
            Assert.AreEqual(SampleLayer.Hard, VoiceAllocator.SelectLayer(0.5f, MalletHardness.Hard, _config));
        }
    }

    public class AudioGainTests
    {
        AudioConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<AudioConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void Step0_Silent() => Assert.AreEqual(0f, AudioGain.StepGain(0));

        [Test]
        public void Step10_One() => Assert.AreEqual(1f, AudioGain.StepGain(10), 1e-6f);

        [Test]
        public void Step5_0_25() => Assert.AreEqual(0.25f, AudioGain.StepGain(5), 1e-6f);

        [Test]
        public void Velocity1_0dB()
        {
            Assert.AreEqual(0f, AudioGain.VelocityDb(1f, _config), 0.1f);
            Assert.AreEqual(1f, AudioGain.VelocityGain(1f, _config), 0.01f);
        }

        [Test]
        public void Velocity0_Minus24dB()
        {
            Assert.AreEqual(-24f, AudioGain.VelocityDb(0f, _config), 0.1f);
        }

        [Test]
        public void HardestHit_StopsAtMaxNoteDb()
        {
            Assert.AreEqual(-3f, _config.MaxNoteDb);
            Assert.AreEqual(AudioGain.DbToLinear(-3f), AudioGain.NoteGain(1f, _config), 1e-5f);
            Assert.AreEqual(AudioGain.DbToLinear(-3f), AudioGain.InstrumentVolume(1f, 10, 10, _config), 1e-5f);
        }

        [Test]
        public void SofterHits_KeepTheirVelocityGain()
        {
            foreach (float v in new[] { 0f, 0.1f, 0.3f, 0.5f })
            {
                Assert.AreEqual(AudioGain.VelocityGain(v, _config), AudioGain.NoteGain(v, _config), 1e-6f, $"velocity {v}");
            }
        }

        [Test]
        public void HarderIsLouder_UpToTheCeiling()
        {
            float cap = AudioGain.DbToLinear(_config.MaxNoteDb);
            float previous = 0f;
            for (int i = 0; i <= 20; i++)
            {
                float gain = AudioGain.NoteGain(i / 20f, _config);
                Assert.LessOrEqual(gain, cap + 1e-6f);
                if (previous < cap - 1e-6f) Assert.Greater(gain, previous, $"velocity {i / 20f}: louder than the softer one");
                else Assert.AreEqual(cap, gain, 1e-6f);
                previous = gain;
            }
        }
    }
}
