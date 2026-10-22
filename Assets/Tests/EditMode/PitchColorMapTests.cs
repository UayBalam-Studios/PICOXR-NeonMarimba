using NUnit.Framework;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class PitchColorMapTests
    {
        [Test]
        public void C_Hue0_G_Hue30_F_Hue330()
        {
            Assert.AreEqual(0f, PitchColorMap.Hue(0, 0f), 1e-4f);
            Assert.AreEqual(30f, PitchColorMap.Hue(7, 0f), 1e-4f);
            Assert.AreEqual(330f, PitchColorMap.Hue(5, 0f), 1e-4f);
            Assert.AreEqual(10f, PitchColorMap.Hue(5, 40f), 1e-4f, "the offset wraps");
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
