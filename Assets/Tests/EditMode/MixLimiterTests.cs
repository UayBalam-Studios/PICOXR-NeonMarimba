using System.Linq;
using NUnit.Framework;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>AUD-08: the mix's zero-latency peak limiter.</summary>
    public class MixLimiterTests
    {
        const int Rate = 48000;

        [Test]
        public void BelowTheCeiling_PassesUntouched()
        {
            var limiter = new MixLimiter(-1f, 0.1f, Rate);
            float[] data = Stereo(4800, (n, c) => 0.85f * Mathf.Sin(2f * Mathf.PI * 440f * n / Rate + c));
            float[] input = (float[])data.Clone();

            limiter.Process(data, 2);

            CollectionAssert.AreEqual(input, data, "every sample bit for bit");
            Assert.AreEqual(1f, limiter.Gain);
        }

        [Test]
        public void ManyNotesTogether_NeverAboveTheCeiling()
        {
            // Eight loud partials at once, peaking near 4: after the limiter nothing is above −1 dBFS, and the loud
            // passages reach it (turned down to the ceiling, not below it).
            var limiter = new MixLimiter(-1f, 0.1f, Rate);
            float[] data = Stereo(9600, (n, c) =>
            {
                float sum = 0f;
                for (int k = 0; k < 8; k++) sum += 0.5f * Mathf.Sin(2f * Mathf.PI * (196f * (k + 1) * 1.01f) * n / Rate + k + c);
                return sum;
            });

            limiter.Process(data, 2);

            float peak = data.Max(Mathf.Abs);
            Assert.LessOrEqual(peak, limiter.Ceiling + 1e-6f);
            Assert.Greater(peak, 0.95f * limiter.Ceiling);
            Assert.Less(limiter.Gain, 1f);
        }

        [Test]
        public void TurnsBothChannelsDownTogether()
        {
            // A loud left and a quiet right keep their balance: the same gain on both.
            var limiter = new MixLimiter(-1f, 0.1f, Rate);
            float[] data = Stereo(4800, (n, c) => (c == 0 ? 2f : 0.5f) * Mathf.Sin(2f * Mathf.PI * 220f * n / Rate));

            limiter.Process(data, 2);

            for (int i = 0; i < data.Length; i += 2)
            {
                if (Mathf.Abs(data[i]) > 1e-4f) Assert.AreEqual(0.25f, data[i + 1] / data[i], 1e-4f, $"frame {i / 2}");
            }
        }

        [Test]
        public void LetsGo_OnceTheMixFalls()
        {
            var limiter = new MixLimiter(-1f, 0.1f, Rate);
            float[] loud = Stereo(4800, (n, c) => 2f * Mathf.Sin(2f * Mathf.PI * 220f * n / Rate));
            limiter.Process(loud, 2);
            Assert.Less(limiter.Gain, 0.5f);

            // A second of a quiet mix in 256-frame blocks (the DSP buffer): the gain is back to 1, and the last block passes untouched.
            float[] block = new float[512];
            for (int b = 0; b < Rate / 256; b++)
            {
                for (int i = 0; i < block.Length; i++) block[i] = 0.3f * Mathf.Sin(2f * Mathf.PI * 220f * (b * 256 + i / 2) / Rate);
                limiter.Process(block, 2);
            }

            Assert.AreEqual(1f, limiter.Gain);
            float[] last = Stereo(256, (n, c) => 0.3f * Mathf.Sin(2f * Mathf.PI * 330f * n / Rate));
            float[] input = (float[])last.Clone();
            limiter.Process(last, 2);
            CollectionAssert.AreEqual(input, last);
        }

        [Test]
        public void HoldsItsEnvelopeAcrossBlocks()
        {
            // One long block and the same samples in 256-frame blocks come out the same.
            float[] whole = Stereo(4096, (n, c) => 1.6f * Mathf.Sin(2f * Mathf.PI * 150f * n / Rate) * Mathf.Exp(-n / 2000f));
            float[] split = (float[])whole.Clone();

            new MixLimiter(-1f, 0.1f, Rate).Process(whole, 2);
            var limiter = new MixLimiter(-1f, 0.1f, Rate);
            var block = new float[512];
            for (int offset = 0; offset < split.Length; offset += block.Length)
            {
                System.Array.Copy(split, offset, block, 0, block.Length);
                limiter.Process(block, 2);
                System.Array.Copy(block, 0, split, offset, block.Length);
            }

            for (int i = 0; i < whole.Length; i++) Assert.AreEqual(whole[i], split[i], 1e-6f, $"sample {i}");
        }

        static float[] Stereo(int frames, System.Func<int, int, float> sample)
        {
            var data = new float[frames * 2];
            for (int n = 0; n < frames; n++)
            {
                data[2 * n] = sample(n, 0);
                data[2 * n + 1] = sample(n, 1);
            }

            return data;
        }
    }

    /// <summary>GM-09c, AUD-06, AUD-08: the voices' config, Unity's voice limits and the limiter in Bootstrap.</summary>
    public class VoiceSetupTests
    {
        const string AudioConfigPath = "Assets/Config/AudioConfig.asset";

        // AmbiencePlayer creates its two beds at boot, like VoicePool its voices.
        const int AmbienceSources = 2;

        // PlayOneShot's UI clicks each take a voice while they sound.
        const int OneShotHeadroom = 4;

        [Test]
        public void AudioConfig_LeavesSpareVoicesForTheFades()
        {
            var audio = AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath);
            Assert.AreEqual(64, audio.VoiceCount);
            Assert.AreEqual(48, audio.Polyphony);
            Assert.GreaterOrEqual(audio.VoiceCount - audio.Polyphony, 8, "spare voices for the voices fading out");
            Assert.That(audio.StealFadeSeconds, Is.InRange(0.02f, 0.1f));
            Assert.IsTrue(audio.LimiterEnabled);
            Assert.AreEqual(-1f, audio.LimiterCeilingDb);
        }

        [Test]
        public void RealVoices_CoverEverySource()
        {
            // Past Real Voices Unity virtualizes the quietest voices, which cuts them: everything Bootstrap plays fits.
            var audio = AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath);
            Scene scene = EditorSceneManager.OpenScene(Editor.Setup.SetupProject.BootstrapScenePath, OpenSceneMode.Additive);
            try
            {
                int sources = scene.GetRootGameObjects().Sum(r => r.GetComponentsInChildren<AudioSource>(true).Length);
                int needed = sources + audio.VoiceCount + AmbienceSources + OneShotHeadroom;

                var manager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
                int real = manager.FindProperty("m_RealVoiceCount").intValue;
                int virtualVoices = manager.FindProperty("m_VirtualVoiceCount").intValue;
                Assert.AreEqual(Editor.Setup.SetupProject.RealVoices, real);
                Assert.GreaterOrEqual(real, needed, $"{sources} scene sources + {audio.VoiceCount} voices + {AmbienceSources} beds + {OneShotHeadroom} one-shots");
                Assert.Greater(virtualVoices, real);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Bootstrap_ListenerHasTheMixLimiter()
        {
            var audio = AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath);
            Scene scene = EditorSceneManager.OpenScene(Editor.Setup.SetupProject.BootstrapScenePath, OpenSceneMode.Additive);
            try
            {
                AudioListener[] listeners = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<AudioListener>(true)).ToArray();
                Assert.AreEqual(1, listeners.Length);

                var filter = listeners[0].GetComponent<MixLimiterFilter>();
                Assert.IsNotNull(filter, "the limiter sits on the listener, so it hears the whole mix");
                Assert.AreEqual(audio, new SerializedObject(filter).FindProperty("_audio").objectReferenceValue);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
