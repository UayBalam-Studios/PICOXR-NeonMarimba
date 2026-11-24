using NUnit.Framework;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class VoiceAllocatorTests
    {
        // VoicePool's ramp ends on the first frame past StealFadeSeconds (0.05 s): a frame late at 72 Hz.
        const float FadeSeconds = 0.05f + 1f / 72f;

        [Test]
        public void FreeVoiceFirst()
        {
            var allocator = new VoiceAllocator(4, 2, 4);

            int first = allocator.Allocate(60, 1f, 0.0f);
            int second = allocator.Allocate(62, 1f, 0.1f);
            Assert.AreNotEqual(first, second);
            Assert.AreEqual(VoiceState.Playing, allocator[first].State);
            Assert.AreEqual(VoiceState.Playing, allocator[second].State);

            allocator.Release(first);
            Assert.AreEqual(first, allocator.Allocate(64, 1f, 0.2f), "the freed voice is reused");
        }

        [Test]
        public void ThirdSameNote_OldestFades_NewNoteOnItsOwnVoice()
        {
            var allocator = new VoiceAllocator(8, 2, 8);

            int oldest = allocator.Allocate(60, 1f, 0.0f);
            int second = allocator.Allocate(60, 1f, 0.1f);
            int third = allocator.Allocate(60, 1f, 0.2f);

            Assert.AreNotEqual(oldest, third, "the third C4 doesn't cut the first: it starts on a voice of its own");
            Assert.AreNotEqual(second, third);
            Assert.AreEqual(VoiceState.Fading, allocator[oldest].State, "the first C4 fades out");
            Assert.AreEqual(VoiceState.Playing, allocator[second].State);
            Assert.AreEqual(VoiceState.Playing, allocator[third].State);
            Assert.AreEqual(0.2f, allocator[third].StartTime);
            Assert.AreEqual(2, allocator.SoundingCount);
        }

        [Test]
        public void AtPolyphony_QuietestFades_NewNoteOnASpare()
        {
            var allocator = new VoiceAllocator(6, 2, 4);

            // At t = 1.0 the estimated levels are about: C7 0.0019, C2 0.040, C3 0.039, C4 0.64.
            int c7 = allocator.Allocate(96, 1.00f, 0.50f);  // short T60: neither the oldest nor the quietest gain
            allocator.Allocate(36, 0.05f, 0.90f);            // the lowest gain
            allocator.Allocate(48, 1.00f, 0.00f);            // the oldest
            allocator.Allocate(60, 0.80f, 0.95f);

            int c5 = allocator.Allocate(72, 1f, 1.0f);
            Assert.AreNotEqual(c7, c5, "the new note starts on a spare voice");
            Assert.AreEqual(VoiceState.Fading, allocator[c7].State, "the quietest fades out");
            Assert.AreEqual(VoiceState.Playing, allocator[c5].State);
            Assert.AreEqual(4, allocator.SoundingCount);
        }

        [Test]
        public void SparesAllFading_CutsTheQuietestFadingVoice_NeverASoundingOne()
        {
            var allocator = new VoiceAllocator(3, 2, 2);
            int c4 = allocator.Allocate(60, 1f, 0.0f);
            int d4 = allocator.Allocate(62, 1f, 0.1f);
            int e4 = allocator.Allocate(64, 1f, 0.2f); // C4, the quietest, fades; E4 takes the spare
            Assert.AreEqual(VoiceState.Fading, allocator[c4].State);

            // D4 fades for F4; with no voice free, the quietest fading one (C4, about 0.26 against D4's 0.38) is cut.
            int f4 = allocator.Allocate(65, 1f, 0.3f);
            Assert.AreEqual(c4, f4);
            Assert.AreEqual(VoiceState.Fading, allocator[d4].State);
            Assert.AreEqual(VoiceState.Playing, allocator[e4].State);
            Assert.AreEqual(VoiceState.Playing, allocator[f4].State);
        }

        [Test]
        public void Damp_OnlyThatMidi()
        {
            var allocator = new VoiceAllocator(8, 2, 8);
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
            var allocator = new VoiceAllocator(8, 2, 8);
            int sounding = allocator.Allocate(60, 1f, 0.0f);
            int scheduled = allocator.AllocateScheduled(60, 1f, 0.5f);
            Assert.AreEqual(VoiceState.Scheduled, allocator[scheduled].State);

            // A third C4 takes back the oldest of the note that has started (it fades), never the voice still waiting.
            int third = allocator.Allocate(60, 1f, 0.1f);
            Assert.AreNotEqual(sounding, third);
            Assert.AreNotEqual(scheduled, third);
            Assert.AreEqual(VoiceState.Fading, allocator[sounding].State);
            Assert.AreEqual(VoiceState.Scheduled, allocator[scheduled].State);

            // Dead strokes and StopAll don't touch a scheduled voice; it plays once started.
            Assert.AreEqual(1, allocator.BeginFade(60));
            allocator.BeginFadeAll();
            Assert.AreEqual(VoiceState.Scheduled, allocator[scheduled].State);
            allocator.MarkStarted(scheduled);
            Assert.AreEqual(VoiceState.Playing, allocator[scheduled].State);
        }

        [Test]
        public void ScheduledVoices_AreNeverTakenBack()
        {
            var allocator = new VoiceAllocator(8, 2, 8);
            int first = allocator.AllocateScheduled(60, 1f, 0.5f);
            int second = allocator.AllocateScheduled(60, 1f, 0.6f);

            // The note's limit is reached by notes still to come: the loop keeps them, and the live C4 sounds too.
            int live = allocator.Allocate(60, 1f, 0.1f);
            Assert.AreEqual(VoiceState.Scheduled, allocator[first].State);
            Assert.AreEqual(VoiceState.Scheduled, allocator[second].State);
            Assert.AreEqual(VoiceState.Playing, allocator[live].State);
        }

        /// <summary>
        /// GM-09c: two mallets at 20 strikes a second for 30 s over three octaves, every other second a tremolo on one
        /// bar, with a loop layered on top at 12 notes a second (scheduled 60 ms ahead). With voices freed as VoicePool
        /// frees them (one taken back once its fade has run from when the note that took it starts; one whose clip
        /// ended), every note starts on a free voice: none is ever cut, and at most Polyphony sound.
        /// </summary>
        [Test]
        public void FastPlayingWithALoop_NeverCutsAVoice()
        {
            const int voiceCount = 64;
            const float tick = 1f / 480f;
            var allocator = new VoiceAllocator(voiceCount, 2, 48);
            var fadeEnd = new float[voiceCount];
            var before = new VoiceState[voiceCount];
            int strikes = 0, loopNotes = 0, takenBack = 0;

            for (float time = 0f; time < 30f; time += tick)
            {
                for (int i = 0; i < voiceCount; i++)
                {
                    VoiceRecord voice = allocator[i];
                    if (voice.State == VoiceState.Fading && time >= fadeEnd[i]) allocator.Release(i);
                    else if (voice.State == VoiceState.Scheduled && time >= voice.StartTime + 0.05f) allocator.MarkStarted(i);
                    else if (voice.State == VoiceState.Playing && time - voice.StartTime >= ClipSeconds(voice.Midi)) allocator.Release(i);
                }

                if (time >= strikes / 20f)
                {
                    int second = strikes / 20;
                    int midi = second % 2 == 0 ? 48 + second % 12 : 36 + (strikes * 7) % 36;
                    takenBack += Allocate(allocator, before, fadeEnd, midi, time, false);
                    strikes++;
                }

                if (time >= loopNotes / 12f)
                {
                    int midi = 48 + (loopNotes * 5) % 24;
                    takenBack += Allocate(allocator, before, fadeEnd, midi, time + 0.06f, true);
                    loopNotes++;
                }
            }

            Assert.Greater(takenBack, 100, "the run takes voices back (tremolos, a full pool)");
        }

        static float ClipSeconds(int midi) =>
            Editor.Audio.ModalMarimbaSynth.LengthSamples(midi) / (float)Editor.Audio.ModalMarimbaSynth.SampleRate;

        /// <summary>Allocates a note, asserts it got a free voice, and times the fades it started. Returns how many.</summary>
        static int Allocate(VoiceAllocator allocator, VoiceState[] before, float[] fadeEnd, int midi, float start, bool scheduled)
        {
            for (int i = 0; i < before.Length; i++) before[i] = allocator[i].State;

            int voice = scheduled ? allocator.AllocateScheduled(midi, 0.8f, start) : allocator.Allocate(midi, 0.8f, start);
            Assert.AreEqual(VoiceState.Free, before[voice], $"MIDI {midi} at {start:0.000} s cut a voice that was {before[voice]}");
            Assert.LessOrEqual(allocator.SoundingCount, allocator.Polyphony);

            int started = 0;
            for (int i = 0; i < before.Length; i++)
            {
                if (before[i] == VoiceState.Fading || allocator[i].State != VoiceState.Fading) continue;

                fadeEnd[i] = start + FadeSeconds;
                started++;
            }

            return started;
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
