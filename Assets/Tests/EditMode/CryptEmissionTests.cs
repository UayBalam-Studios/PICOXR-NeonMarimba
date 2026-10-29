using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// The crypt's shader additions in their C# mirror (TECH-10, GM-30; Phase 15): the harmony, the light pools and NM_Glow's
    /// pitch-class lean, and the pools' globals.
    /// </summary>
    public class CryptEmissionTests
    {
        static float[] Channels() => new float[ChannelState.ChannelCount];

        [Test]
        public void Harmony_IsTheStrongestPitchClass()
        {
            float[] channels = Channels();
            channels[ChannelState.PitchClassStart + 4] = 0.3f;
            channels[ChannelState.PitchClassStart + 9] = 0.8f;
            channels[ChannelState.BandLow] = 1f;
            Assert.AreEqual(0.8f, ReactiveEmissionModel.Harmony(channels), 1e-6f);
            Assert.AreEqual(0.8f, ReactiveEmissionModel.SlotValue(channels, new float[ChannelState.SafeCount], 1f, ChannelState.Harmony, -1),
                1e-6f, "a harmony slot reads the strongest pitch class");
            Assert.AreEqual(0f, ReactiveEmissionModel.Harmony(Channels()));
        }

        [Test]
        public void Pool_LightsOnlyWithItsChannel_FallingOffToItsRange()
        {
            Vector3 pool = new Vector3(0f, 3f, 8f), up = Vector3.up;
            Assert.AreEqual(0f, ReactiveEmissionModel.PoolLight(pool, 12f, 0f, new Vector3(0f, 0f, 8f), up), "silent: nothing");
            float near = ReactiveEmissionModel.PoolLight(pool, 12f, 1f, new Vector3(0f, 0f, 8f), up);
            float far = ReactiveEmissionModel.PoolLight(pool, 12f, 1f, new Vector3(6f, 0f, 8f), up);
            Assert.Greater(near, far);
            Assert.AreEqual(1f / (1f + 9f) * Mathf.Pow(1f - 9f / 144f, 2f), near, 1e-5f, "N·L / (1 + d²), windowed");
            Assert.AreEqual(0f, ReactiveEmissionModel.PoolLight(pool, 12f, 1f, new Vector3(0f, -10f, 8f), up), "past its range");
            Assert.AreEqual(0f, ReactiveEmissionModel.PoolLight(pool, 12f, 1f, new Vector3(0f, 0f, 8f), Vector3.down), "facing away");
        }

        [Test]
        public void PitchLean_JadeAtRest_TheNotesColourAtTwoThirds_DimOutOfScale()
        {
            Color jade = new Color(0.1f, 0.9f, 0.6f), lane = new Color(1f, 0.2f, 0.1f);
            int c = ChannelState.PitchClassStart;
            Assert.AreEqual(jade, ReactiveEmissionModel.PitchLean(jade, lane, 0f, c, ~0));
            Color full = ReactiveEmissionModel.PitchLean(jade, lane, 1f, c, ~0);
            Assert.AreEqual(lane.r, full.r, 1e-5f);
            Color outOfScale = ReactiveEmissionModel.PitchLean(jade, lane, 0f, c, 0);
            Assert.AreEqual(jade.g * ReactiveEmissionModel.OutOfScale, outOfScale.g, 1e-5f);
        }

        [Test]
        public void LightPools_FillUpToFour_RestOff()
        {
            var pools = new[]
            {
                new LightPool { Position = new Vector3(1f, 2f, 3f), Color = Color.white, Gain = 2f, Range = 9f, SafeChannel = 6 },
            };
            var positions = new Vector4[LightPools.Capacity];
            var colors = new Vector4[LightPools.Capacity];
            LightPools.Fill(pools, positions, colors);
            Assert.AreEqual(new Vector4(1f, 2f, 3f, 9f), positions[0]);
            Assert.AreEqual(new Vector4(2f, 2f, 2f, 6f), colors[0]);
            for (int i = 1; i < LightPools.Capacity; i++) Assert.AreEqual(-1f, colors[i].w, $"slot {i} off");
            LightPools.Clear(positions, colors);
            Assert.AreEqual(-1f, colors[0].w);
        }

        /// <summary>
        /// The bake renders with EditorGlobals.PushIdle's globals (the Meta pass, and the reflection probe, which captures every
        /// static surface): it must set every global array NM_Common declares. Phase 16's first probe bake read an unset
        /// _NM_Scope on the console's screen, and its non-finite values filled the whole cubemap.
        /// </summary>
        [Test]
        public void PushIdle_SetsEveryGlobalArray_NothingNonFinite()
        {
            string common = System.IO.File.ReadAllText("Assets/Shaders/NM_Common.hlsl");
            var sizes = new System.Collections.Generic.Dictionary<string, int>();
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(common, @"#define (NM_\w+) (\d+)"))
                sizes[m.Groups[1].Value] = int.Parse(m.Groups[2].Value);
            var arrays = System.Text.RegularExpressions.Regex.Matches(common, @"^(float4?) (_NM_\w+)\[(NM_\w+)\];",
                System.Text.RegularExpressions.RegexOptions.Multiline);
            Assert.Greater(arrays.Count, 10);
            foreach (System.Text.RegularExpressions.Match m in arrays)
            {
                int length = sizes[m.Groups[3].Value];
                if (m.Groups[1].Value == "float4")
                {
                    var poison = new Vector4[length];
                    for (int i = 0; i < length; i++) poison[i] = new Vector4(float.NaN, float.NaN, float.NaN, float.NaN);
                    Shader.SetGlobalVectorArray(m.Groups[2].Value, poison);
                }
                else
                {
                    var poison = new float[length];
                    for (int i = 0; i < length; i++) poison[i] = float.NaN;
                    Shader.SetGlobalFloatArray(m.Groups[2].Value, poison);
                }
            }

            var reactive = UnityEditor.AssetDatabase.LoadAssetAtPath<ReactiveConfig>("Assets/Config/ReactiveConfig.asset");
            var pakal = UnityEditor.AssetDatabase.LoadAssetAtPath<PakalConfig>("Assets/Config/PakalConfig.asset");
            var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<Scenarios.Common.ScenarioDefinition>("Assets/Config/Scenarios/Pakal.asset");
            Editor.Art.EditorGlobals.PushIdle(reactive, pakal, definition);
            foreach (System.Text.RegularExpressions.Match m in arrays)
            {
                string name = m.Groups[2].Value;
                if (m.Groups[1].Value == "float4")
                {
                    foreach (Vector4 v in Shader.GetGlobalVectorArray(name))
                        Assert.IsTrue(float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z) && float.IsFinite(v.w), $"{name} left unset");
                }
                else
                {
                    foreach (float v in Shader.GetGlobalFloatArray(name)) Assert.IsTrue(float.IsFinite(v), $"{name} left unset");
                }
            }
        }
    }
}
