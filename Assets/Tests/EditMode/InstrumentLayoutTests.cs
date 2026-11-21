using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class InstrumentLayoutTests
    {
        const float Tolerance = 1e-5f;

        InstrumentConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<InstrumentConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        InstrumentLayout Build(RangePreset preset = RangePreset.Standard) => InstrumentLayout.Build(_config, preset);

        [Test]
        public void Standard_52Bars_31Naturals_TotalWidth1_727()
        {
            InstrumentLayout layout = Build(RangePreset.Standard);

            Assert.AreEqual(52, layout.BarCount);
            Assert.AreEqual(31, layout.NaturalCount);
            Assert.AreEqual(1.727f, layout.TotalWidth, 0.001f);
            Assert.AreEqual(45, layout.LowMidi);
            Assert.AreEqual(96, layout.HighMidi);
        }

        [Test]
        public void Compact_37Bars_22Naturals_TotalWidth1_224()
        {
            InstrumentLayout layout = Build(RangePreset.Compact);

            Assert.AreEqual(37, layout.BarCount);
            Assert.AreEqual(22, layout.NaturalCount);
            Assert.AreEqual(1.224f, layout.TotalWidth, 0.001f);
        }

        [Test]
        public void Concert_61Bars_36Naturals_TotalWidth2_008()
        {
            InstrumentLayout layout = Build(RangePreset.Concert);

            Assert.AreEqual(61, layout.BarCount);
            Assert.AreEqual(36, layout.NaturalCount);
            Assert.AreEqual(2.008f, layout.TotalWidth, 0.001f);
        }

        [Test]
        public void OctaveWidth_0_392()
        {
            Assert.AreEqual(0.392f, Build().OctaveWidth, Tolerance);
        }

        [Test]
        public void NaturalsCentered_SymmetricX()
        {
            InstrumentLayout layout = Build();
            BarSpec first = layout[0];
            BarSpec last = layout[layout.BarCount - 1];

            Assert.AreEqual(BarRow.Natural, first.Row);
            Assert.AreEqual(BarRow.Natural, last.Row);
            Assert.AreEqual(-first.X, last.X, Tolerance);

            float sum = 0f;
            for (int i = 0; i < layout.BarCount; i++)
            {
                if (layout[i].Row == BarRow.Natural) sum += layout[i].X;
            }

            Assert.AreEqual(0f, sum, 1e-4f);
        }

        [Test]
        public void Accidental_XBetweenNeighbors()
        {
            InstrumentLayout layout = Build();
            int checkedCount = 0;
            for (int i = 0; i < layout.BarCount; i++)
            {
                BarSpec bar = layout[i];
                if (bar.Row != BarRow.Accidental) continue;

                BarSpec lower = layout[i - 1];
                BarSpec upper = layout[i + 1];
                Assert.AreEqual(BarRow.Natural, lower.Row);
                Assert.AreEqual(BarRow.Natural, upper.Row);
                Assert.AreEqual((lower.X + upper.X) * 0.5f, bar.X, Tolerance, $"midi {bar.Midi}");
                checkedCount++;
            }

            Assert.AreEqual(21, checkedCount);
        }

        [Test]
        public void Accidental_Overlap0_04()
        {
            InstrumentLayout layout = Build();
            for (int i = 0; i < layout.BarCount; i++)
            {
                BarSpec bar = layout[i];
                if (bar.Row != BarRow.Accidental) continue;

                float naturalLength = InstrumentLayout.NaturalLength(_config, bar.Midi);
                Assert.AreEqual(0.04f, naturalLength - bar.FrontZ, Tolerance, $"midi {bar.Midi}");
                Assert.AreEqual(naturalLength * 0.95f, bar.Length, Tolerance);

                // The front edge sits over both natural neighbors' back ends.
                Assert.Less(bar.FrontZ, layout[i - 1].BackZ);
                Assert.Less(bar.FrontZ, layout[i + 1].BackZ);
            }
        }

        [Test]
        public void Accidental_Raised0_030()
        {
            InstrumentLayout layout = Build();
            for (int i = 0; i < layout.BarCount; i++)
            {
                float expected = layout[i].Row == BarRow.Accidental ? 0.030f : 0f;
                Assert.AreEqual(expected, layout[i].TopY, Tolerance, $"midi {layout[i].Midi}");
            }
        }

        [Test]
        public void Accidentals_ClearTheNaturals_ByASmallGap()
        {
            // The Swan test (2026-11-21): the rows felt "a bit too close"; "just a tiny bit of space" between them. 2 mm → 1 cm.
            float gap = Build().AccidentalTopY - _config.BarThickness; // the naturals' tops are at y = 0
            Assert.AreEqual(0.010f, gap, Tolerance, "the accidentals' undersides 1 cm over the naturals' tops");
        }

        [Test]
        public void ShippedConfig_HasTheRowGap()
        {
            var shipped = UnityEditor.AssetDatabase.LoadAssetAtPath<InstrumentConfig>("Assets/Config/InstrumentConfig.asset");
            Assert.IsNotNull(shipped);
            Assert.AreEqual(_config.AccidentalRaise, shipped.AccidentalRaise, Tolerance, "SetupSteadyMallets moved it off 0.022");
        }

        [Test]
        public void NoAccidentalBetween_E_F_And_B_C()
        {
            InstrumentLayout layout = Build();
            int pairs = 0;
            for (int i = 0; i < layout.BarCount - 1; i++)
            {
                int pc = NoteMath.PitchClass(layout[i].Midi);
                if (pc != 4 && pc != 11) continue;

                BarSpec lower = layout[i];
                BarSpec upper = layout[i + 1];
                Assert.AreEqual(BarRow.Natural, upper.Row, $"after midi {lower.Midi}");

                for (int j = 0; j < layout.BarCount; j++)
                {
                    if (layout[j].Row != BarRow.Accidental) continue;
                    Assert.IsFalse(layout[j].X > lower.X && layout[j].X < upper.X, $"midi {layout[j].Midi} between {lower.Midi} and {upper.Midi}");
                }

                pairs++;
            }

            Assert.Greater(pairs, 0);
        }

        [Test]
        public void LengthAndWidth_TaperLowToHigh()
        {
            InstrumentLayout layout = Build();
            BarSpec previous = default;
            bool hasPrevious = false;
            for (int i = 0; i < layout.BarCount; i++)
            {
                BarSpec bar = layout[i];
                if (bar.Row != BarRow.Natural) continue;

                if (hasPrevious)
                {
                    Assert.Less(bar.Length, previous.Length, $"midi {bar.Midi} length");
                    Assert.Less(bar.Width, previous.Width, $"midi {bar.Midi} width");
                }

                previous = bar;
                hasPrevious = true;
            }
        }
    
        // GM-05b: gaps between neighbouring bars no wider than the head belong to the nearer bar.
        const float Bridge = 0.032f;

        [Test]
        public void Bridged_GapBetweenTwoNaturals_TheNearerBar()
        {
            InstrumentLayout layout = Build();
            BarSpec c4 = layout[layout.IndexOfMidi(60)];
            BarSpec d4 = layout[layout.IndexOfMidi(62)];
            float leftEdge = c4.X + c4.Width * 0.5f;
            float rightEdge = d4.X - d4.Width * 0.5f;
            Assert.Greater(rightEdge - leftEdge, 0.004f, "precondition: a real gap");
            const float z = 0.05f;

            Assert.AreEqual(-1, layout.FindBar(BarRow.Natural, leftEdge + 0.003f, z, 0f), "FindBar: no bar in the gap");
            Assert.AreEqual(c4.Index, layout.FindBarBridged(BarRow.Natural, leftEdge + 0.001f, z, 0f, Bridge));
            Assert.AreEqual(d4.Index, layout.FindBarBridged(BarRow.Natural, rightEdge - 0.001f, z, 0f, Bridge));
            Assert.AreEqual(c4.Index, layout.FindBarBridged(BarRow.Natural, c4.X, z, 0f, Bridge), "on a bar: that bar");
            Assert.AreEqual(-1, layout.FindBarBridged(BarRow.Natural, leftEdge + 0.001f, z, 0f, 0f), "no bridge: no bar");
        }

        [Test]
        public void Bridged_OnlyWhereBothBarsAre()
        {
            InstrumentLayout layout = Build();
            BarSpec c4 = layout[layout.IndexOfMidi(60)];
            BarSpec d4 = layout[layout.IndexOfMidi(62)];
            float gap = (c4.X + c4.Width * 0.5f + d4.X - d4.Width * 0.5f) * 0.5f;
            Assert.Less(d4.BackZ, c4.BackZ, "precondition: D4 is shorter");

            Assert.AreEqual(-1, layout.FindBarBridged(BarRow.Natural, gap, (d4.BackZ + c4.BackZ) * 0.5f, 0f, Bridge), "past D4's end");
            Assert.AreEqual(-1, layout.FindBarBridged(BarRow.Natural, gap, -0.01f, 0f, Bridge), "in front of the bars");
        }

        [Test]
        public void Bridged_TheSpaceWithNoAccidental_NotBridged()
        {
            InstrumentLayout layout = Build();
            BarSpec dSharp4 = layout[layout.IndexOfMidi(63)];
            BarSpec fSharp4 = layout[layout.IndexOfMidi(66)];
            float x = (dSharp4.X + fSharp4.X) * 0.5f; // over E4–F4, where no accidental is
            float z = (dSharp4.FrontZ + dSharp4.BackZ) * 0.5f;

            Assert.AreEqual(-1, layout.FindBarBridged(BarRow.Accidental, x, z, 0f, Bridge));
            BarSpec cSharp4 = layout[layout.IndexOfMidi(61)];
            float inGroup = (cSharp4.X + cSharp4.Width * 0.5f + dSharp4.X - dSharp4.Width * 0.5f) * 0.5f;
            Assert.GreaterOrEqual(layout.FindBarBridged(BarRow.Accidental, inGroup, z, 0f, Bridge), 0, "C#4–D#4: bridged");
        }
}
}
