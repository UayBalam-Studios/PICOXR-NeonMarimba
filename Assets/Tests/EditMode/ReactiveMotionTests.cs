using System;
using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Reactive;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// The more reactive world (GM-13b energy, GM-18 strike notes, motion and pulses, GM-15, XR-06): ChannelState's energy,
    /// RippleBuffer's strike notes, and the shaders' bounce, pulses and Intensity lift through ReactiveEmissionModel.
    /// </summary>
    public class ReactiveMotionTests
    {
        ReactiveConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<ReactiveConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static void Tick(ChannelState state, float seconds) => ReactiveTestUtil.Run(state.Tick, seconds);

        [Test]
        public void Energy_AddsPerStrike_Saturates_FallsOverItsDecay()
        {
            var state = new ChannelState(_config, 0.6f, 440f);
            state.Strike(60, 1f, false); // C4: the fundamental in low-mid
            float[] e = state.Energy;
            float gain = _config.EnergyGain;
            Assert.AreEqual(gain, e[ChannelState.BandLowMid], 1e-5f, "gain × weight 1 × v 1");
            Assert.AreEqual(gain, e[ChannelState.EnergyOverall], 1e-5f);
            Assert.AreEqual(gain, e[ChannelState.EnergyOnset], 1e-5f);
            Assert.AreEqual(0f, e[ChannelState.BandLow]);

            state.Strike(60, 1f, false);
            state.Strike(60, 1f, false);
            Assert.AreEqual(1f, e[ChannelState.BandLowMid], 1e-5f, "three strikes saturate at 1 (gain ≥ 1/3)");

            Tick(state, 1.5f);
            Assert.AreEqual(Mathf.Exp(-1f), e[ChannelState.BandLowMid], 2e-3f, "bands fall with τ 1.5 s");
            Assert.AreEqual(Mathf.Exp(-3f), e[ChannelState.EnergyOnset], 2e-3f, "onsets with τ 0.5 s");

            state.Clear();
            for (int c = 0; c < ChannelState.EnergyCount; c++) Assert.AreEqual(0f, e[c], $"energy {c} cleared");
        }

        [Test]
        public void Energy_BuildsWhileYouPlay_WhereTheChannelOnlyHolds()
        {
            var state = new ChannelState(_config, 0.6f, 440f);
            for (int i = 0; i < 5; i++)
            {
                if (i > 0) Tick(state, 0.2f);
                state.Strike(60, 0.4f, false);
            }

            Assert.AreEqual(0.4f, state.Channels[ChannelState.BandLowMid], 1e-5f, "a channel holds each strike's max");
            Assert.Greater(state.Energy[ChannelState.BandLowMid], 0.5f, "energy keeps building: 5 × gain × 0.4, less the fall between");
        }

        [Test]
        public void Energy_LoopStrikesScaled()
        {
            var state = new ChannelState(_config, 0.6f, 440f);
            state.Strike(60, 1f, true);
            Assert.AreEqual(_config.EnergyGain * 0.6f, state.Energy[ChannelState.BandLowMid], 1e-5f);
            Assert.AreEqual(_config.EnergyGain * 0.6f, state.Energy[ChannelState.EnergyOnset], 1e-5f);
        }

        [Test]
        public void FundamentalBand_IsTheBandOfTheNotesFundamental()
        {
            var state = new ChannelState(_config, 0.6f, 440f);
            Assert.AreEqual(ChannelState.BandLow, state.FundamentalBand(48), "C3 130.8 Hz");
            Assert.AreEqual(ChannelState.BandLowMid, state.FundamentalBand(60), "C4 261.6 Hz");
            Assert.AreEqual(ChannelState.BandPresence, state.FundamentalBand(81), "A5 880 Hz");
        }

        [Test]
        public void RippleBuffer_RecordsNoteBandStrengthAndLoop_NoAllocations()
        {
            var ripples = new RippleBuffer(0.6f);
            Assert.AreEqual(new Vector4(-1f, -1f, 0f, 0f), ripples.Notes[0], "empty slots answer no match");

            ripples.Push(new Vector3(1f, 0.9f, 2f), Color.red, 0.8f, 1f, false, 60, ChannelState.BandLowMid);
            ripples.Push(new Vector3(-1f, 0.9f, 2f), Color.blue, 1f, 1.5f, true, 72, ChannelState.BandMid);
            Assert.AreEqual(new Vector4(60f, ChannelState.BandLowMid, 0.8f, 0f), ripples.Notes[0]);
            Assert.AreEqual(72f, ripples.Notes[1].x);
            Assert.AreEqual(0.6f, ripples.Notes[1].z, 1e-6f, "a loop strike is scaled like its ripple");
            Assert.AreEqual(1f, ripples.Notes[1].w, "and flagged");

            ripples.Clear();
            foreach (Vector4 note in ripples.Notes) Assert.AreEqual(new Vector4(-1f, -1f, 0f, 0f), note);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) ripples.Push(Vector3.zero, Color.white, 0.5f, i * 0.1f, (i & 1) == 0, 48 + i % 37, i % 6);
            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        [Test]
        public void StrikeMatches_EveryKind()
        {
            var note = new Vector4(60f, ChannelState.BandLowMid, 0.8f, 0f);
            Assert.IsTrue(ReactiveEmissionModel.StrikeMatches(note, ReactiveEmissionModel.MatchAny, 0f));
            Assert.IsTrue(ReactiveEmissionModel.StrikeMatches(note, ReactiveEmissionModel.MatchBand, ChannelState.BandLowMid));
            Assert.IsFalse(ReactiveEmissionModel.StrikeMatches(note, ReactiveEmissionModel.MatchBand, ChannelState.BandMid));
            Assert.IsTrue(ReactiveEmissionModel.StrikeMatches(note, ReactiveEmissionModel.MatchPitchClass, 0f), "C");
            Assert.IsFalse(ReactiveEmissionModel.StrikeMatches(note, ReactiveEmissionModel.MatchPitchClass, 1f));
            Assert.IsTrue(ReactiveEmissionModel.StrikeMatches(note, ReactiveEmissionModel.MatchNote, 60f));
            Assert.IsFalse(ReactiveEmissionModel.StrikeMatches(note, ReactiveEmissionModel.MatchNote, 72f));
            Assert.IsTrue(ReactiveEmissionModel.StrikeMatches(note, ReactiveEmissionModel.MatchBandsUpTo, ChannelState.BandLowMid));
            Assert.IsFalse(ReactiveEmissionModel.StrikeMatches(note, ReactiveEmissionModel.MatchBandsUpTo, ChannelState.BandLow));
            Assert.IsFalse(ReactiveEmissionModel.StrikeMatches(note, ReactiveEmissionModel.MatchNone, 0f));
            Assert.IsFalse(ReactiveEmissionModel.StrikeMatches(new Vector4(-1f, -1f, 0f, 0f), ReactiveEmissionModel.MatchAny, 0f),
                "an empty slot");
        }

        static (Vector4[] origins, Vector4[] notes) OneStrike(float time, Vector3 at, int midi = 60, float strength = 1f)
        {
            var origins = new Vector4[8];
            var notes = new Vector4[8];
            for (int i = 0; i < 8; i++)
            {
                origins[i] = new Vector4(0f, 0f, 0f, -1000f);
                notes[i] = new Vector4(-1f, -1f, 0f, 0f);
            }

            origins[0] = new Vector4(at.x, 0f, at.z, time);
            notes[0] = new Vector4(midi, ChannelState.BandLowMid, strength, 0f);
            return (origins, notes);
        }

        [Test]
        public void StrikeBounce_StartsAtRest_RingsDown_WaitsForLagAndRipple()
        {
            (Vector4[] origins, Vector4[] notes) = OneStrike(1f, Vector3.zero);
            const float hz = 2.5f, tau = 0.5f;
            float At(float time, float lag = 0f, bool wave = false, Vector3 position = default) =>
                ReactiveEmissionModel.StrikeBounce(origins, notes, time, ReactiveEmissionModel.MatchAny, 0f, hz, tau, lag, wave, position, 3f);

            Assert.AreEqual(0f, At(1f), 1e-6f, "from rest: no snap");
            Assert.AreEqual(Mathf.Exp(-0.1f / tau), At(1.1f), 1e-4f, "the first crest, a quarter period in");
            Assert.Less(At(1.3f), 0f, "it swings back");
            Assert.Less(Mathf.Abs(At(1f + 3f)), 0.01f, "and rings down");
            Assert.AreEqual(0f, At(1.1f, lag: 0.2f), "the lag holds it");
            Assert.AreEqual(0f, At(1.5f, wave: true, position: new Vector3(3f, 0f, 0f)), "until the ripple (3 m/s) arrives 1 s later");
            Assert.AreEqual(Mathf.Exp(-0.1f / tau), At(2.1f, wave: true, position: new Vector3(3f, 0f, 0f)), 1e-4f);
            Assert.AreEqual(0f, ReactiveEmissionModel.StrikeBounce(origins, notes, 1.1f, ReactiveEmissionModel.MatchNote, 72f, hz, tau, 0f,
                false, Vector3.zero, 3f), "another note's strike doesn't move it");
        }

        /// <summary>XR-06: however many strikes land at once, the bounce stays within ±1, so a material's amplitude is its reach.</summary>
        [Test]
        public void StrikeBounce_ManyStrikes_WithinUnit()
        {
            var origins = new Vector4[8];
            var notes = new Vector4[8];
            for (int i = 0; i < 8; i++)
            {
                origins[i] = new Vector4(0f, 0f, 0f, 1f + i * 0.4f); // eight strikes 0.4 s apart: a period of 2.5 Hz, in phase
                notes[i] = new Vector4(60f, ChannelState.BandLowMid, 1f, 0f);
            }

            float largest = 0f;
            for (float t = 1f; t < 8f; t += 1f / 90f)
            {
                float bounce = ReactiveEmissionModel.StrikeBounce(origins, notes, t, ReactiveEmissionModel.MatchAny, 0f, 2.5f, 0.5f, 0f,
                    false, Vector3.zero, 3f);
                largest = Mathf.Max(largest, Mathf.Abs(bounce));
            }

            Assert.LessOrEqual(largest, 1f);
            Assert.Greater(largest, 0.99f, "in-phase strikes build up to the clamp");
        }

        [Test]
        public void Pulse_TravelsAtItsSpeed_FadesOverItsLifetime()
        {
            (Vector4[] origins, Vector4[] notes) = OneStrike(0f, Vector3.zero, strength: 0.5f);
            const float speed = 7f, length = 1.4f, life = 5f;
            float At(float time, float coord, int kind = ReactiveEmissionModel.MatchAny, float value = 0f) =>
                ReactiveEmissionModel.Pulse(origins, notes, time, coord, kind, value, speed, length, life);

            Assert.AreEqual(0.5f * 0.8f, At(1f, 7f), 1e-5f, "1 s in, its crest is 7 m along, 20 % faded");
            Assert.AreEqual(0.5f * 0.8f * Mathf.Exp(-1f), At(1f, 7f + length), 1e-5f, "a pulse length ahead: e^-1");
            Assert.Less(At(1f, 0f), 1e-6f, "it has left where it started");
            Assert.AreEqual(0f, At(5.1f, 35.7f), "gone after its lifetime");
            Assert.AreEqual(0f, At(1f, 7f, ReactiveEmissionModel.MatchBand, ChannelState.BandLow), "a low-band material ignores it");
        }

        [Test]
        public void Pulse_AChordSharesOnePulsesBrightness()
        {
            var origins = new Vector4[8];
            var notes = new Vector4[8];
            for (int i = 0; i < 8; i++)
            {
                origins[i] = new Vector4(0f, 0f, 0f, 0f);
                notes[i] = new Vector4(60f + i, ChannelState.BandLowMid, 1f, 0f);
            }

            float crest = ReactiveEmissionModel.Pulse(origins, notes, 0.5f, 3.5f, ReactiveEmissionModel.MatchAny, 0f, 7f, 1.4f, 5f);
            Assert.AreEqual(1f, crest, 1e-6f, "eight notes at once glow like one, not eight times as bright");
        }

        /// <summary>
        /// GM-15 for the slow Intensity lift on large areas' idle glow: under the v1.1 trains (5 Hz and 10 Hz, v = 1, one
        /// note) the lift swings by at most 0.10 once the density meter has settled (6 s in, the last second).
        /// </summary>
        [Test]
        public void IntensityLift_Trains5Hz10Hz_SwingLe0_10()
        {
            foreach (float rateHz in new[] { 5f, 10f })
            {
                var density = new DensityMeter(_config);
                float min = float.MaxValue, max = float.MinValue, nextStrike = 0f;
                const int frames = 540; // 6 s at 90 Hz
                for (int frame = 0; frame < frames; frame++)
                {
                    float t = frame * ReactiveTestUtil.Dt;
                    if (t >= nextStrike - 1e-4f)
                    {
                        density.AddStrike(t);
                        nextStrike += 1f / rateHz;
                    }

                    density.Tick(t, ReactiveTestUtil.Dt);
                    if (t < 5f) continue;
                    float lift = ReactiveEmissionModel.IdleLift(_config.IntensityLift, density.Intensity);
                    min = Mathf.Min(min, lift);
                    max = Mathf.Max(max, lift);
                }

                Assert.LessOrEqual(max - min, 0.10f, $"{rateHz} Hz: the lift swings {max - min:F4}");
                Assert.Greater(max, 1.3f, $"{rateHz} Hz: playing lifts the world's glow");
            }
        }

        [Test]
        public void SlotValue_SmallSlotsHeldUpByEnergy_SafeSlotsNever()
        {
            var channels = new float[24];
            var safe = new float[8];
            var energy = new float[8];
            channels[ChannelState.BandLow] = 0.1f;
            energy[ChannelState.BandLow] = 0.6f;
            safe[ChannelState.BandLow] = 0.2f;
            Assert.AreEqual(0.6f, ReactiveEmissionModel.SlotValue(channels, safe, 0.35f, ChannelState.BandLow, -1, energy), 1e-6f,
                "a small slot glows on with the energy after the strike's flash fades");
            Assert.AreEqual(0.2f * 0.35f, ReactiveEmissionModel.SlotValue(channels, safe, 0.35f, -1, ChannelState.BandLow, energy), 1e-6f,
                "a large area reads only its safe channel × SafeMaxBoost");
            channels[ChannelState.PitchClassStart] = 0.3f;
            Assert.AreEqual(0.3f, ReactiveEmissionModel.SlotValue(channels, safe, 0.35f, ChannelState.PitchClassStart, -1, energy), 1e-6f,
                "pitch classes have no energy");
        }
    }

    /// <summary>
    /// The note tint (GM-18, follow-up 3): large areas lean toward the hue of the notes just played and lift with the swell;
    /// a melody shows each note's colour, fast playing blends them, so the trains stay within GM-15.
    /// </summary>
    public class NoteTintTests
    {
        ReactiveConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<ReactiveConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static float Distance(Vector4 a, Vector3 b) => Vector3.Distance(new Vector3(a.x, a.y, a.z), b);

        [Test]
        public void OneNote_TakesItsHue_SwellsThenFades()
        {
            var channels = new ChannelState(_config, 0.6f, 440f);
            var tint = new NoteTint(_config);
            Color f4 = PitchColorMap.NoteColor(65).linear;
            channels.Strike(65, 1f, false);
            tint.Strike(f4, 1f);
            void Run(float seconds) => ReactiveTestUtil.Run(dt =>
            {
                channels.Tick(dt);
                tint.Tick(dt, channels.Energy[ChannelState.EnergyOverall]);
            }, seconds);

            Run(0.3f);
            Assert.Less(Distance(tint.Value, NoteTint.Hue(f4)), 1e-3f, "the note's own hue");
            Assert.AreEqual(1f, Mathf.Max(tint.Value.x, Mathf.Max(tint.Value.y, tint.Value.z)), 1e-4f, "at full brightness");
            Assert.Greater(tint.Swell, 0.5f, "swelling within 0.3 s");
            Run(6f);
            Assert.Less(tint.Swell, 0.05f, "and fading in silence");
        }

        [Test]
        public void Melody_ShowsEachNotesColour()
        {
            var tint = new NoteTint(_config);
            for (int i = 0; i < 6; i++)
            {
                tint.Strike(i % 2 == 0 ? Color.red : Color.blue, 1f);
                ReactiveTestUtil.Run(dt => tint.Tick(dt, 0.6f), 0.7f);
            }

            Assert.Less(Distance(tint.Value, new Vector3(0f, 0f, 1f)), 0.45f, "0.7 s after the last (blue) note, mostly blue");
        }

        /// <summary>
        /// GM-15 for the tint on large areas: alternating red and blue strikes (hues far apart) at 5 and 10 Hz, v = 1, every
        /// reactivity level: the hue's channels and the swell each swing by at most 0.10 over the last second of 6 s.
        /// </summary>
        [Test]
        public void AlternatingTrains5Hz10Hz_SwingLe0_10()
        {
            foreach (float rateHz in new[] { 5f, 10f })
            foreach (ReactivityLevel level in new[] { ReactivityLevel.Calm, ReactivityLevel.Standard, ReactivityLevel.Vivid })
            {
                var channels = new ChannelState(_config, 0.6f, 440f);
                channels.SetLevel(level);
                var tint = new NoteTint(_config);
                var min = new Vector4(float.MaxValue, float.MaxValue, float.MaxValue, float.MaxValue);
                var max = new Vector4(float.MinValue, float.MinValue, float.MinValue, float.MinValue);
                float nextStrike = 0f;
                int k = 0;
                for (int frame = 0; frame < 540; frame++)
                {
                    float t = frame * ReactiveTestUtil.Dt;
                    if (t >= nextStrike - 1e-4f)
                    {
                        channels.Strike(k % 2 == 0 ? 65 : 71, 1f, false);
                        tint.Strike(k % 2 == 0 ? Color.red : Color.blue, 1f);
                        k++;
                        nextStrike += 1f / rateHz;
                    }

                    channels.Tick(ReactiveTestUtil.Dt);
                    tint.Tick(ReactiveTestUtil.Dt, channels.Energy[ChannelState.EnergyOverall]);
                    if (t < 5f) continue;
                    min = Vector4.Min(min, tint.Value);
                    max = Vector4.Max(max, tint.Value);
                }

                Vector4 swing = max - min;
                for (int c = 0; c < 4; c++)
                    Assert.LessOrEqual(swing[c], 0.10f, $"{level} at {rateHz} Hz, component {c}: {swing[c]:F4}");
            }
        }

        [Test]
        public void Tinted_KeepsBrightness_FollowsAmountAndSwell()
        {
            var magenta = new Color(1f, 0.03f, 0.31f);
            var blue = new Vector4(0.2f, 0.4f, 1f, 1f);
            Assert.AreEqual(magenta, ReactiveEmissionModel.Tinted(magenta, blue, 0f), "no amount: its own colour");
            Color full = ReactiveEmissionModel.Tinted(magenta, blue, 1f);
            Assert.AreEqual(0.2f, full.r, 1e-5f);
            Assert.AreEqual(1f, full.b, 1e-5f, "the tint's hue at the colour's peak");
            Assert.AreEqual(magenta, ReactiveEmissionModel.Tinted(magenta, new Vector4(0.2f, 0.4f, 1f, 0f), 1f), "no swell: untinted");
            Assert.AreEqual(1f, ReactiveEmissionModel.FillLevel(0.8f, 1f, 1.5f, 0.3f), "full at a brisk pace");
            Assert.AreEqual(0.3f, ReactiveEmissionModel.FillLevel(0f, 1f, 1.5f, 0.3f), 1e-6f, "a note alone lights the base");
            Assert.AreEqual(1.6f, ReactiveEmissionModel.SwellLift(1f, 0.6f, 1f), 1e-6f);
        }

        [Test]
        public void NoAllocations()
        {
            var tint = new NoteTint(_config);
            tint.Strike(Color.red, 1f);
            tint.Tick(ReactiveTestUtil.Dt, 0.5f);
            float sink = 0f;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                tint.Strike(i % 2 == 0 ? Color.red : Color.cyan, 0.8f);
                tint.Tick(ReactiveTestUtil.Dt, 0.5f);
                sink += tint.Value.w;
            }

            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before, $"allocated (sink {sink})");
        }
    }

    /// <summary>The world's reactive materials and meshes as Setup builds them (GM-18, GM-15, XR-06).</summary>
    public class ReactiveWorldTests
    {
        const string TablePath = "Assets/Config/ReactiveMaterialTable.asset";

        [Test]
        public void Materials_MotionWithinXr06_LargeAreaPulsesOnTheirLines_TintedLargeAreas()
        {
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            var moving = new List<string>();
            var pulsing = new List<string>();
            var spectra = new List<string>();
            var tinted = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { SelvaMaterials.Folder }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material.shader.name != "NeonMarimba/NM_Lit") continue;
                if (material.IsKeywordEnabled("_NM_REACT"))
                {
                    moving.Add(material.name);
                    Assert.LessOrEqual(Mathf.Abs(material.GetFloat("_ReactAmplitude")), SelvaMaterials.MaxReactAmplitude,
                        $"{material.name}: XR-06 caps audio motion");
                }

                if (material.IsKeywordEnabled("_NM_EQ")) spectra.Add(material.name);
                if (material.GetFloat("_TintAmount") > 0f) tinted.Add(material.name);
                if (material.GetFloat("_FillHeight") > 0f)
                    Assert.AreEqual("AR_Megastructure", material.name, "only the temple fills from its base");
                if (!material.IsKeywordEnabled("_NM_PULSE")) continue;
                pulsing.Add(material.name);

                // GM-15: on a large area a pulse lights only the emissive map's lines (a thin moving line, like a ripple).
                string[] rows = SelvaMaterials.RowsOf(material);
                Vector4 slots = material.GetVector("_PulseSlots");
                bool slotted = material.IsKeywordEnabled("_NM_EMISSIVE_SLOTS");
                for (int slot = 0; slot < rows.Length; slot++)
                {
                    Assert.IsTrue(table.TryGet(rows[slot], out ReactiveMaterialTable.Entry row), $"{material.name}: a '{rows[slot]}' row");
                    if (!row.LargeArea || (slotted && slots[slot] <= 0f)) continue;
                    Assert.AreEqual(1f, material.GetFloat("_PulseUseMap"), $"{material.name}: a large area's pulse stays on its lines");
                }
            }

            moving.Sort();
            pulsing.Sort();
            spectra.Sort();
            CollectionAssert.AreEqual(new[] { "AR_CanopyA", "AR_CanopyB", "AR_Hardware", "AR_Heliconia", "AR_NoteBeacon", "AR_Understory" },
                moving);
            CollectionAssert.AreEqual(new[] { "AR_Fibres", "AR_IndustrialProbe", "AR_LianaFiber", "AR_Megastructure", "AR_Terrain_Mycelium" },
                pulsing);
            CollectionAssert.AreEqual(new[] { "AR_Industrial", "AR_IndustrialProbe", "AR_Megastructure" }, spectra);
            tinted.Sort();
            CollectionAssert.AreEqual(new[]
            {
                "AR_Calendar", "AR_CanopyA", "AR_CanopyB", "AR_Deck", "AR_Megastructure", "AR_River", "AR_Skyline", "AR_TempleRig",
                "AR_Terrain_Mycelium",
            }, tinted, "the large areas take the notes' colour; the speakers (AR_Hardware) keep theirs");
        }

        /// <summary>The merged meshes that move carry UV2 motion weights: some parts fully, some still (TECH-10).</summary>
        [Test]
        public void MovingMeshes_CarryMotionWeights()
        {
            var uv2 = new List<Vector2>();
            foreach (string name in new[]
                     {
                         "Speakers", "CanopiesA", "CanopiesB", "HeliconiasFront", "HeliconiasBack", "NoteLanterns", "UnderstoryNearFront",
                         "UnderstoryFarBack",
                     })
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Art/Meshes/Selva/Merged/Selva_{name}.asset");
                Assert.IsNotNull(mesh, name);
                Assert.IsTrue(mesh.HasVertexAttribute(VertexAttribute.TexCoord2), $"{name}: UV2 motion");
                mesh.GetUVs(2, uv2);
                float largest = 0f;
                int still = 0;
                foreach (Vector2 uv in uv2)
                {
                    Assert.LessOrEqual(Mathf.Abs(uv.x), 1.0001f, $"{name}: weights within ±1");
                    Assert.That(uv.y, Is.InRange(0f, 1f), $"{name}: phases 0..1");
                    largest = Mathf.Max(largest, Mathf.Abs(uv.x));
                    if (Mathf.Abs(uv.x) < 1e-3f) still++;
                }

                Assert.Greater(largest, 0.9f, $"{name}: something moves fully");
                Assert.Greater(still, 0, $"{name}: something stays put (a cabinet, a panel's centre, a plant's foot)");
            }

            foreach (string name in new[] { "Towers", "MachineryFront", "Ruins" })
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Art/Meshes/Selva/Merged/Selva_{name}.asset");
                Assert.IsNotNull(mesh, name);
                Assert.IsFalse(mesh.HasVertexAttribute(VertexAttribute.TexCoord2), $"{name} stays still: no UV2");
            }
        }
    }
}
