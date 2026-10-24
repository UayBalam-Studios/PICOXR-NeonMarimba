using NUnit.Framework;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Tests.Fakes;
using UnityEngine;
using MeshData = UayBalam.NeonMarimba.Instrument.MeshData;

namespace UayBalam.NeonMarimba.Tests
{
    public class ScaleMathTests
    {
        [Test]
        public void CMajorPentatonic_InScaleSet()
        {
            bool[] expected = { true, false, true, false, true, false, false, true, false, true, false, false };
            for (int pc = 0; pc < 12; pc++)
            {
                Assert.AreEqual(expected[pc], ScaleMath.InScale(60 + pc, 0, ScaleType.MajorPentatonic), NoteMath.LetterName(pc));
                Assert.AreEqual(expected[pc], ScaleMath.InScale(36 + pc, 0, ScaleType.MajorPentatonic), "every octave");
            }

            using var configs = new TestConfigs();
            InstrumentLayout layout = InstrumentLayout.Build(configs.Instrument, RangePreset.Standard);
            var highlight = new float[64];
            ScaleMath.FillHighlight(layout, true, 0, ScaleType.MajorPentatonic, highlight);
            Assert.AreEqual(1f, highlight[layout.IndexOfMidi(60)], "C4 in scale");
            Assert.AreEqual(0f, highlight[layout.IndexOfMidi(65)], "F4 out of scale");
            Assert.AreEqual(1f, highlight[63], "unused slots stay lit");
        }

        [Test]
        public void ARootBlues()
        {
            // A blues: A C D D# E G.
            bool[] expected = { true, false, true, true, true, false, false, true, false, true, false, false };
            for (int pc = 0; pc < 12; pc++)
            {
                Assert.AreEqual(expected[pc], ScaleMath.InScale(60 + pc, 9, ScaleType.Blues), NoteMath.LetterName(pc));
            }
        }

        [Test]
        public void HighlightOff_AllOnes()
        {
            using var configs = new TestConfigs();
            InstrumentLayout layout = InstrumentLayout.Build(configs.Instrument, RangePreset.Concert);
            var highlight = new float[64];
            ScaleMath.FillHighlight(layout, false, 3, ScaleType.Minor, highlight);
            foreach (float value in highlight) Assert.AreEqual(1f, value);
        }
    }

    public class BarLabelMeshBuilderTests
    {
        TestConfigs _configs;
        InstrumentLayout _layout;
        MeshData _data;

        [SetUp]
        public void SetUp()
        {
            _configs = new TestConfigs();
            _layout = InstrumentLayout.Build(_configs.Instrument, RangePreset.Standard);
            _data = new MeshData();
        }

        [TearDown]
        public void TearDown() => _configs.Dispose();

        [Test]
        public void QuadPerBar()
        {
            BarLabelMeshBuilder.Build(_layout, NoteLabelMode.Letters, _configs.Instrument, _data);
            Assert.AreEqual(4 * _layout.BarCount, _data.Vertices.Count);
            Assert.AreEqual(2 * _layout.BarCount, _data.TriangleCount);

            float half = _configs.Instrument.LabelCapHeight / LabelAtlasLayout.CapHeightFraction * 0.5f;
            for (int i = 0; i < _layout.BarCount; i++)
            {
                BarSpec bar = _layout[i];
                Vector3 center = Vector3.zero;
                for (int v = 0; v < 4; v++)
                {
                    center += _data.Vertices[i * 4 + v] / 4f;
                    Assert.AreEqual(i, (int)_data.Uv2[i * 4 + v].x, "UV2.x is the bar index");
                    Assert.AreEqual(Vector3.up, _data.Normals[i * 4 + v]);
                }

                Assert.AreEqual(bar.X, center.x, 1e-5f);
                Assert.AreEqual(bar.TopY + _configs.Instrument.LabelLift, center.y, 1e-5f, "flat on the bar top");
                Assert.AreEqual(bar.FrontZ + _configs.Instrument.LabelFrontInset, center.z, 1e-5f, "LabelFrontInset from the front edge");
                Assert.That(center.z - half, Is.GreaterThan(bar.FrontZ + 0.036f), "clear of the front cross strip (GM-11b)");
                Assert.AreEqual(2f * half, _data.Vertices[i * 4 + 1].x - _data.Vertices[i * 4].x, 1e-5f);
            }
        }

        [Test]
        public void Letters_C4UsesCellC()
        {
            BarLabelMeshBuilder.Build(_layout, NoteLabelMode.Letters, _configs.Instrument, _data);
            AssertQuadUsesCell(_layout.IndexOfMidi(60), 0);
            Assert.AreEqual("C", LabelAtlasLayout.Text(0));
        }

        [Test]
        public void Solfege_FSharpUsesFaSharp()
        {
            BarLabelMeshBuilder.Build(_layout, NoteLabelMode.Solfege, _configs.Instrument, _data);
            int cell = LabelAtlasLayout.CellIndex(NoteLabelMode.Solfege, 6);
            AssertQuadUsesCell(_layout.IndexOfMidi(66), cell);
            Assert.AreEqual("Fa#", LabelAtlasLayout.Text(cell));
        }

        [Test]
        public void OffMode_NoQuads()
        {
            BarLabelMeshBuilder.Build(_layout, NoteLabelMode.Letters, _configs.Instrument, _data);
            BarLabelMeshBuilder.Build(_layout, NoteLabelMode.Off, _configs.Instrument, _data);
            Assert.AreEqual(0, _data.Vertices.Count);
            Assert.AreEqual(0, _data.TriangleCount);
        }

        void AssertQuadUsesCell(int barIndex, int cell)
        {
            Rect uv = LabelAtlasLayout.CellUv(cell);
            Vector4 bottomLeft = _data.Uv0[barIndex * 4];
            Vector4 topRight = _data.Uv0[barIndex * 4 + 2];
            Assert.AreEqual(uv.xMin, bottomLeft.x, 1e-6f);
            Assert.AreEqual(uv.yMin, bottomLeft.y, 1e-6f);
            Assert.AreEqual(uv.xMax, topRight.x, 1e-6f);
            Assert.AreEqual(uv.yMax, topRight.y, 1e-6f);
        }
    }

    public class RangeChangeTests
    {
        [Test]
        public void Compact_RebuildsAndClampsSlide()
        {
            using var configs = new TestConfigs();
            var placement = new InstrumentPlacement(configs.Placement);
            InstrumentLayout standard = InstrumentLayout.Build(configs.Instrument, RangePreset.Standard);
            float slide = placement.MaxSlide(standard.TotalWidth); // slid all the way toward the high end

            InstrumentLayout compact = InstrumentLayout.Build(configs.Instrument, RangePreset.Compact);
            float clamped = placement.ClampSlide(slide, compact.TotalWidth);

            Assert.AreEqual(37, compact.BarCount);
            Assert.AreEqual(48, compact.LowMidi);
            Assert.AreEqual(84, compact.HighMidi);
            Assert.Less(compact.TotalWidth, standard.TotalWidth);
            Assert.AreEqual(placement.MaxSlide(compact.TotalWidth), clamped, 1e-5f, "the slide is clamped to the narrower range");
            Assert.Less(clamped, slide);
        }
    }
}
