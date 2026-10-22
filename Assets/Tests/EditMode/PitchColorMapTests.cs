using NUnit.Framework;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class PitchColorMapTests
    {
        [Test]
        public void Chromatic_C_Red_B_Rose()
        {
            Assert.AreEqual(0f, PitchColorMap.Hue(0), 1e-4f);
            Assert.AreEqual(30f, PitchColorMap.Hue(1), 1e-4f);
            Assert.AreEqual(210f, PitchColorMap.Hue(7), 1e-4f);
            Assert.AreEqual(330f, PitchColorMap.Hue(11), 1e-4f);

            // The reference demo's bar emissives: C #FF1414, G #148AFF, B #FF148A, the same in every octave.
            AssertColor(new Color32(0xFF, 0x14, 0x14, 0xFF), PitchColorMap.NoteColor(60));
            AssertColor(new Color32(0x14, 0x8A, 0xFF, 0xFF), PitchColorMap.NoteColor(67));
            AssertColor(new Color32(0xFF, 0x14, 0x8A, 0xFF), PitchColorMap.NoteColor(71));
            AssertColor(PitchColorMap.NoteColor(48), PitchColorMap.NoteColor(84));
            AssertColor(PitchColorMap.LaneColor(4), PitchColorMap.NoteColor(64));
        }

        static void AssertColor(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, 1.5f / 255f);
            Assert.AreEqual(expected.g, actual.g, 1.5f / 255f);
            Assert.AreEqual(expected.b, actual.b, 1.5f / 255f);
        }

        [Test]
        public void HueLerp_ShortestArc()
        {
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, PitchColorMap.LerpHue(350f, 10f, 0.5f)), 1e-3f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, PitchColorMap.LerpHue(10f, 350f, 0.5f)), 1e-3f);
            Assert.AreEqual(30f, PitchColorMap.LerpHue(10f, 50f, 0.5f), 1e-3f);
            Assert.AreEqual(355f, PitchColorMap.LerpHue(350f, 10f, 0.25f), 1e-3f);
        }
    }

    public class BarGlowStateTests
    {
        static BarGlowState Create() => new BarGlowState(0.35f, 0.65f, 0.40f, 0.08f);

        static void Tick(BarGlowState state, float seconds)
        {
            const float step = 0.01f;
            for (float t = 0f; t < seconds - step * 0.5f; t += step) state.Tick(step);
        }

        [Test]
        public void Strike_SetsGlow()
        {
            BarGlowState state = Create();
            state.Strike(3, 1f);
            state.Strike(4, 0f);
            state.Strike(3, 0f); // keeps the larger glow

            Assert.AreEqual(1.00f, state.Values[3], 1e-5f);
            Assert.AreEqual(0.35f, state.Values[4], 1e-5f);
            Assert.AreEqual(0f, state.Values[5]);
        }

        [Test]
        public void Decay_Tau0_4()
        {
            BarGlowState state = Create();
            state.Strike(0, 1f);
            Tick(state, 0.40f);

            Assert.AreEqual(Mathf.Exp(-1f), state.Values[0], 1e-3f);
        }

        [Test]
        public void Damped_FastDecay()
        {
            BarGlowState state = Create();
            state.Strike(0, 1f);
            state.Damp(0);
            Tick(state, 0.08f);
            Assert.AreEqual(Mathf.Exp(-1f), state.Values[0], 1e-3f);

            state.Strike(0, 1f); // sounding again clears the damped decay
            Tick(state, 0.08f);
            Assert.AreEqual(Mathf.Exp(-0.2f), state.Values[0], 1e-3f);
        }
    }
}
