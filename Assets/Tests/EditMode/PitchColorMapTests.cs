using NUnit.Framework;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Reactive;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class PitchColorMapTests
    {
        [Test]
        public void Sonochromatic_F_Red_E_Rose()
        {
            Assert.AreEqual(0f, PitchColorMap.Hue(5), 1e-4f);       // F red
            Assert.AreEqual(30f, PitchColorMap.Hue(6), 1e-4f);      // F♯ orange
            Assert.AreEqual(60f, PitchColorMap.Hue(7), 1e-4f);      // G yellow
            Assert.AreEqual(210f, PitchColorMap.Hue(0), 1e-4f);     // C azure
            Assert.AreEqual(240f, PitchColorMap.Hue(1), 1e-4f);     // C♯ blue
            Assert.AreEqual(330f, PitchColorMap.Hue(4), 1e-4f);     // E rose

            // The middle octave (F4–E5) at full color: F4 #FF1414, C5 #148AFF, E5 #FF148A.
            AssertColor(new Color32(0xFF, 0x14, 0x14, 0xFF), PitchColorMap.NoteColor(65));
            AssertColor(new Color32(0x14, 0x8A, 0xFF, 0xFF), PitchColorMap.NoteColor(72));
            AssertColor(new Color32(0xFF, 0x14, 0x8A, 0xFF), PitchColorMap.NoteColor(76));
            AssertColor(PitchColorMap.LaneColor(5), PitchColorMap.NoteColor(65));
            AssertColor(PitchColorMap.LaneColor(4), PitchColorMap.NoteColor(76));
        }

        [Test]
        public void Octaves_DarkerBelow_PalerAbove()
        {
            Assert.AreEqual(0, PitchColorMap.Octave(65));
            Assert.AreEqual(0, PitchColorMap.Octave(76));
            Assert.AreEqual(-1, PitchColorMap.Octave(64));
            Assert.AreEqual(1, PitchColorMap.Octave(77));
            Assert.AreEqual(-3, PitchColorMap.Octave(12));
            Assert.AreEqual(3, PitchColorMap.Octave(127));

            Color f4 = PitchColorMap.NoteColor(65);
            Color f3 = PitchColorMap.NoteColor(53);
            Color f5 = PitchColorMap.NoteColor(77);
            Assert.Less(f3.maxColorComponent, f4.maxColorComponent);
            Assert.Greater(f5.g, f4.g);
            Assert.Greater(f5.b, f4.b);
            Assert.AreEqual(1f, f3.a, 1e-4f);

            // The same hue in every octave.
            Color.RGBToHSV(f3, out float h3, out _, out _);
            Color.RGBToHSV(f5, out float h5, out _, out _);
            Assert.AreEqual(0f, Mathf.DeltaAngle(h3 * 360f, 0f), 0.5f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(h5 * 360f, 0f), 0.5f);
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
