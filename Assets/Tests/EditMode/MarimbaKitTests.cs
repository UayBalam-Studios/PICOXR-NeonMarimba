using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Instrument;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>The marimba kit assembled on every size (GM-11b, PRD 5.7, Phase 9).</summary>
    public class MarimbaKitTests
    {
        const string KitPath = "Assets/Config/MarimbaKit.asset";
        const float Epsilon = 1e-4f;
        const float Floor = -0.95f;
        const int TriangleBudget = 60000;
        const int DrawBudget = 12;

        InstrumentConfig _config;
        MarimbaVisualConfig _visual;
        MarimbaKit _kit;
        MarimbaKitModules _modules;
        InstrumentMeshBuilder _builder;

        [OneTimeSetUp]
        public void Load()
        {
            _config = ScriptableObject.CreateInstance<InstrumentConfig>();
            _visual = ScriptableObject.CreateInstance<MarimbaVisualConfig>();
            _kit = AssetDatabase.LoadAssetAtPath<MarimbaKit>(KitPath);
            Assert.IsNotNull(_kit, "The kit is built by the setup (Phase 9).");
            _modules = new MarimbaKitModules(_kit);
            _builder = new InstrumentMeshBuilder(_config, _visual, _modules);
        }

        [OneTimeTearDown]
        public void Unload()
        {
            Object.DestroyImmediate(_config);
            Object.DestroyImmediate(_visual);
        }

        [TestCase(RangePreset.Compact)]
        [TestCase(RangePreset.Standard)]
        [TestCase(RangePreset.Concert)]
        public void EverySize_Budget(RangePreset range)
        {
            InstrumentLayout layout = InstrumentLayout.Build(_config, range);
            var data = new MeshData(32768);
            int triangles = 0;
            _builder.BuildBars(layout, data);
            triangles += data.TriangleCount;
            _builder.BuildHardware(layout, Floor, data);
            triangles += data.TriangleCount;
            _builder.BuildLights(layout, data);
            triangles += data.TriangleCount;
            BarLabelMeshBuilder.Build(layout, NoteLabelMode.Letters, _config, data);
            triangles += data.TriangleCount;

            // Both mallets, the looper stand and the two contact rings (a quad each).
            triangles += 2 * (Triangles("MalletShaft") + Triangles("MalletHead")) + Triangles("LooperStand") + 2 * 2;
            TestContext.WriteLine($"{range}: {layout.BarCount} bars, {triangles} triangles");
            if (range == RangePreset.Standard) Assert.LessOrEqual(triangles, TriangleBudget, "Standard ≤ 60k triangles (PERF-02)");
            Assert.LessOrEqual(triangles, TriangleBudget * 1.25f, "Concert stays near the budget");
        }

        [Test]
        public void Bootstrap_MarimbaDrawCalls()
        {
            Scene scene = EditorSceneManager.OpenScene(SetupPhase0.BootstrapScenePath, OpenSceneMode.Additive);
            try
            {
                int draws = 0;
                var names = new List<string>();
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (!IsMarimba(renderer.transform)) continue;

                        draws += renderer.sharedMaterials.Length;
                        names.Add(renderer.name);
                    }
                }

                TestContext.WriteLine(string.Join(", ", names));
                Assert.Greater(draws, 0);
                Assert.LessOrEqual(draws, DrawBudget, "≤ 12 draw calls (GM-11b)");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void BarsCarryBarIndex()
        {
            InstrumentLayout layout = InstrumentLayout.Build(_config, RangePreset.Standard);
            var data = new MeshData(32768);
            _builder.BuildBars(layout, data);

            var seen = new HashSet<int>();
            var lit = new HashSet<int>();
            for (int v = 0; v < data.Vertices.Count; v++)
            {
                int index = Mathf.RoundToInt(data.Uv2[v].x);
                Assert.That(index, Is.InRange(0, layout.BarCount - 1));
                BarSpec bar = layout[index];
                Vector3 p = data.Vertices[v];
                Assert.That(p.x, Is.InRange(bar.X - bar.Width * 0.5f - Epsilon, bar.X + bar.Width * 0.5f + Epsilon), "inside its bar (x)");
                Assert.That(p.z, Is.InRange(bar.FrontZ - Epsilon, bar.BackZ + Epsilon), "inside its bar (z)");
                Assert.That(p.y, Is.InRange(bar.TopY - _config.BarThickness - Epsilon, bar.TopY + Epsilon), "inside its bar (y)");
                seen.Add(index);
                if (data.Colors[v].a > 0.5f) lit.Add(index);
            }

            Assert.AreEqual(layout.BarCount, seen.Count, "every bar");
            Assert.AreEqual(layout.BarCount, lit.Count, "every bar has its inlay");
        }

        [Test]
        public void ModulesStretchAlongLengthOnly()
        {
            int checkedModules = 0;
            foreach (MarimbaKit.Module spec in _kit.Modules)
            {
                if (spec.Axis == KitAxis.None) continue;

                var module = new KitModule(spec);
                int axis = (int)spec.Axis - 1;
                var authored = new MeshData(4096);
                module.AppendTo(authored, KitPlacement.At(Matrix4x4.identity));
                foreach (float length in new[] { spec.Length * 1.7f, Mathf.Max(spec.Start + spec.End + 0.01f, spec.Length * 0.6f) })
                {
                    var stretched = new MeshData(4096);
                    KitPlacement placement = KitPlacement.At(Matrix4x4.identity);
                    placement.Length = length;
                    module.AppendTo(stretched, placement);
                    for (int v = 0; v < authored.Vertices.Count; v++)
                    {
                        Vector3 a = authored.Vertices[v];
                        Vector3 b = stretched.Vertices[v];
                        for (int k = 0; k < 3; k++)
                        {
                            if (k != axis) Assert.AreEqual(a[k], b[k], 1e-5f, $"{spec.Name}: the cross-section never changes");
                        }

                        float along = a[axis] * spec.Sign;
                        if (along <= spec.Start) Assert.AreEqual(a[axis], b[axis], 1e-5f, $"{spec.Name}: the start zone is rigid");
                        if (along >= spec.Length - spec.End)
                        {
                            Assert.AreEqual(along + length - spec.Length, b[axis] * spec.Sign, 1e-4f, $"{spec.Name}: the end zone moves with the end");
                        }
                    }
                }

                checkedModules++;
            }

            Assert.GreaterOrEqual(checkedModules, 8, "the stretched modules");
        }

        [TestCase(-0.70f)]
        [TestCase(-0.95f)]
        [TestCase(-1.20f)]
        public void Hardware_StandsOnTheFloor_ResonatorsAboveIt(float floorY)
        {
            InstrumentLayout layout = InstrumentLayout.Build(_config, RangePreset.Standard);
            var data = new MeshData(32768);
            _builder.BuildHardware(layout, floorY, data);

            float resonatorBottom = float.MaxValue;
            float lowest = float.MaxValue;
            for (int v = 0; v < data.Vertices.Count; v++)
            {
                float y = data.Vertices[v].y;
                lowest = Mathf.Min(lowest, y);
                if (data.Uv2[v].x >= 0f) resonatorBottom = Mathf.Min(resonatorBottom, y);
            }

            Assert.GreaterOrEqual(resonatorBottom, floorY + _config.ResonatorFloorClearance - Epsilon, "resonators above the floor");
            Assert.AreEqual(floorY, lowest, 0.002f, "the legs stand on the floor");
        }

        [Test]
        public void EndFrames_HazardSidesFaceOutward()
        {
            InstrumentLayout layout = InstrumentLayout.Build(_config, RangePreset.Standard);
            var data = new MeshData(32768);
            _builder.BuildHardware(layout, Floor, data);

            int left = 0;
            int right = 0;
            for (int t = 0; t < data.Triangles.Count; t += 3)
            {
                int a = data.Triangles[t];
                int b = data.Triangles[t + 1];
                int c = data.Triangles[t + 2];
                if (!IsHazard(data, a) || !IsHazard(data, b) || !IsHazard(data, c)) continue;

                Vector3 normal = Vector3.Cross(data.Vertices[b] - data.Vertices[a], data.Vertices[c] - data.Vertices[a]);
                float centerX = (data.Vertices[a].x + data.Vertices[b].x + data.Vertices[c].x) / 3f;
                if (centerX < 0f)
                {
                    Assert.Less(normal.x, 0f, "the low end's stripes face out (−x)");
                    left++;
                }
                else
                {
                    Assert.Greater(normal.x, 0f, "the high end's stripes face out (+x)");
                    right++;
                }
            }

            Assert.Greater(left, 0);
            Assert.Greater(right, 0);
        }

        [Test]
        public void Bar_MatchesTheLayoutThickness()
        {
            Mesh bar = _kit.Find("Bar").Mesh;
            Assert.AreEqual(_config.BarThickness, bar.bounds.size.y, 1e-4f, "the bar module's thickness is InstrumentConfig.BarThickness");
        }

        int Triangles(string module)
        {
            Mesh mesh = _kit.Find(module).Mesh;
            return (int)(mesh.GetIndexCount(0) / 3);
        }

        // The hardware sheet's hazard band (MarimbaHardware.HAZARD), on frame parts (no bar index).
        static bool IsHazard(MeshData data, int v) => data.Uv2[v].x < 0f && data.Uv0[v].y > 0.7195f && data.Uv0[v].y < 0.8405f;

        static bool IsMarimba(Transform t)
        {
            for (Transform p = t; p != null; p = p.parent)
            {
                if (p.name == "InstrumentAnchor" || p.name == "Mallet") return true;
            }

            return false;
        }
    }
}
