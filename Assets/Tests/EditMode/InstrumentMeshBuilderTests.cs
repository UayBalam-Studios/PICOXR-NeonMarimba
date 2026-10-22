using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Tests
{
    public class InstrumentMeshBuilderTests
    {
        const float Epsilon = 1e-5f;

        InstrumentConfig _config;
        InstrumentLayout _layout;
        InstrumentMeshBuilder _builder;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<InstrumentConfig>();
            _layout = InstrumentLayout.Build(_config, RangePreset.Standard);
            _builder = new InstrumentMeshBuilder(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void Uv2BarIndex_MatchesBar()
        {
            var data = new MeshData();
            _builder.BuildBars(_layout, data);

            var seen = new HashSet<int>();
            for (int v = 0; v < data.Vertices.Count; v++)
            {
                int index = Mathf.RoundToInt(data.Uv2[v].x);
                Assert.That(index, Is.InRange(0, _layout.BarCount - 1));
                seen.Add(index);

                BarSpec bar = _layout[index];
                Vector3 p = data.Vertices[v];
                Assert.LessOrEqual(Mathf.Abs(p.x - bar.X), bar.Width * 0.5f + Epsilon, $"vertex {v} x");
                Assert.That(p.z, Is.InRange(bar.FrontZ - Epsilon, bar.BackZ + Epsilon), $"vertex {v} z");
                Assert.That(p.y, Is.InRange(bar.TopY - _config.BarThickness - Epsilon, bar.TopY + Epsilon), $"vertex {v} y");
            }

            Assert.AreEqual(_layout.BarCount, seen.Count);
        }

        [Test]
        public void TriangleCount_Standard_Below6000()
        {
            var bars = new MeshData();
            var resonatorsFrame = new MeshData();
            _builder.BuildBars(_layout, bars);
            _builder.BuildResonatorsAndFrame(_layout, -0.95f, resonatorsFrame);

            Assert.Greater(bars.TriangleCount, 0);
            Assert.Greater(resonatorsFrame.TriangleCount, 0);
            Assert.Less(bars.TriangleCount + resonatorsFrame.TriangleCount, 6000);
        }

        [Test]
        public void Resonators_AboveFloorClearance()
        {
            const float floorY = -0.55f; // PlacementConfig.HeightMin: the lowest PlayHeight
            var data = new MeshData();
            _builder.BuildResonatorsAndFrame(_layout, floorY, data);

            float minResonatorY = float.MaxValue;
            for (int v = 0; v < data.Vertices.Count; v++)
            {
                if (data.Uv2[v].x < 0f) continue; // frame

                minResonatorY = Mathf.Min(minResonatorY, data.Vertices[v].y);
            }

            Assert.Less(minResonatorY, float.MaxValue, "no resonators built");
            Assert.GreaterOrEqual(minResonatorY, floorY + _config.ResonatorFloorClearance - Epsilon);
            Assert.AreEqual(floorY + _config.ResonatorFloorClearance, minResonatorY, 1e-4f, "the longest resonators are clipped");
        }
    }
}
