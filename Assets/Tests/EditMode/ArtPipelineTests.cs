using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Reactive;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Selva = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>The Blender art contract (PRD 5.7): baked meshes, their import settings, materials and placement.</summary>
    public class ArtMeshBakerTests
    {
        const string StelaMaterialPath = "Assets/Art/Materials/Selva/AR_Stela_Glyphs.mat";

        [Test]
        public void Stela_BudgetAndChannels()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Selva", "MayaStela"));
            CollectionAssert.IsEmpty(ArtMeshBaker.CheckContract(mesh, 2000, true));

            // Pivot at the base center (the base chunk sinks 9 cm), its footprint 1.62 × 0.78 m, 3.07 m to the crown.
            Bounds bounds = mesh.bounds;
            Assert.AreEqual(-0.09f, bounds.min.y, 0.02f, "the base sinks into the ground");
            Assert.AreEqual(3.07f, bounds.max.y, 0.03f);
            Assert.AreEqual(1.62f, bounds.size.x, 0.04f);
            Assert.AreEqual(0.78f, bounds.size.z, 0.04f);
            Assert.AreEqual(0f, bounds.center.x, 0.02f);
            Assert.AreEqual(0f, bounds.center.z, 0.02f);

            // The recessed glyph panel is on +Z, the side the scene turns toward the deck (Blender +Y, ART_PIPELINE.md).
            foreach (Vector3 v in mesh.vertices)
            {
                if (v.y > 0.3f && v.y < 2.8f && Mathf.Abs(v.x) < 0.46f) Assert.Greater(v.z, 0f, $"panel vertex {v}");
            }

            // The panel has its own UV0 region, at least 0.3 × 0.9 of the atlas, so the numerals stay crisp.
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Vector2[] uvs = mesh.uv;
            int[] triangles = mesh.triangles;
            var uvMin = new Vector2(1f, 1f);
            var uvMax = new Vector2(0f, 0f);
            int panelTriangles = 0;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                Vector3 center = (vertices[triangles[t]] + vertices[triangles[t + 1]] + vertices[triangles[t + 2]]) / 3f;
                if (normals[triangles[t]].z < 0.99f || Mathf.Abs(center.x) > 0.42f || center.y < 0.4f || center.y > 2.7f) continue;

                panelTriangles++;
                for (int k = 0; k < 3; k++)
                {
                    uvMin = Vector2.Min(uvMin, uvs[triangles[t + k]]);
                    uvMax = Vector2.Max(uvMax, uvs[triangles[t + k]]);
                }
            }

            Assert.Greater(panelTriangles, 0, "the panel's triangles");
            Assert.GreaterOrEqual(uvMax.x - uvMin.x, 0.3f, "panel UV0 width");
            Assert.GreaterOrEqual(uvMax.y - uvMin.y, 0.9f, "panel UV0 height");

            var material = AssetDatabase.LoadAssetAtPath<Material>(StelaMaterialPath);
            Assert.AreEqual("NeonMarimba/NM_Lit", material.shader.name);
            Assert.AreEqual(7f, material.GetFloat("_Channel"), "glyphs follow onset (GM-20)");
            Assert.AreEqual(-1f, material.GetFloat("_SafeChannel"), "a stela is not a large-area element");
            foreach (string map in new[] { "_BaseMap", "_NormalMap", "_ORMMap", "_EmissionMap" })
            {
                Assert.IsNotNull(material.GetTexture(map), map);
            }
        }

        [Test]
        public void StelaTextures_ImportSettings()
        {
            foreach ((string suffix, bool srgb, TextureImporterType type) in new[]
                     {
                         ("Albedo", true, TextureImporterType.Default), ("Normal", false, TextureImporterType.NormalMap),
                         ("ORM", false, TextureImporterType.Default), ("Emissive", false, TextureImporterType.Default),
                     })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath($"Assets/Art/Textures/Selva/MayaStela_{suffix}.png");
                Assert.IsNotNull(importer, suffix);
                Assert.AreEqual(srgb, importer.sRGBTexture, suffix);
                Assert.AreEqual(type, importer.textureType, suffix);
                TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                Assert.IsTrue(android.overridden, suffix);
                Assert.AreEqual(suffix == "Normal" || suffix == "Emissive" ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6,
                    android.format, suffix);
                importer.GetSourceTextureWidthAndHeight(out int width, out int _);
                Assert.AreEqual(1024, width, $"{suffix} is baked at 1024");
            }

            var model = (ModelImporter)AssetImporter.GetAtPath(ArtMeshBaker.ModelPath("Selva", "MayaStela"));
            Assert.AreEqual(ModelImporterMaterialImportMode.None, model.materialImportMode);
            Assert.IsTrue(model.isReadable, "the setup reads the Selva kit's meshes to merge them");
            Assert.IsTrue(model.bakeAxisConversion);
        }

        [Test]
        public void Stelae_FourAtTheDemoPositions_FacingTheDeck()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Scenario_Selva.unity", OpenSceneMode.Additive);
            try
            {
                Transform stelae = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    stelae ??= root.transform.Find("Generated/Stelae");
                }

                Assert.IsNotNull(stelae);
                Assert.AreEqual(4, stelae.childCount);
                for (int i = 0; i < 4; i++)
                {
                    Transform stela = stelae.GetChild(i);
                    Selva.Placement placement = Selva.Stela(i);
                    Assert.Less(Vector3.Distance(placement.Position, stela.position), 1e-3f, stela.name);
                    Vector3 toDeck = -new Vector3(stela.position.x, 0f, stela.position.z).normalized;
                    Assert.AreEqual(1f, Vector3.Dot(stela.forward, toDeck), 1e-3f, $"{stela.name} faces the deck");
                    Assert.AreEqual(StelaMaterialPath,
                        AssetDatabase.GetAssetPath(stela.GetComponent<MeshRenderer>().sharedMaterial), stela.name);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    public class ReactiveMaterialTableTests
    {
        const string TablePath = "Assets/Config/ReactiveMaterialTable.asset";

        [Test]
        public void LargeAreaMaterials_UseSafeChannels()
        {
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            Assert.AreEqual(92 + SetupPhase15.NewRows.Length + SetupKiosco.NewRows.Length, table.Entries.Length,
                "the demo's 81 reactive groups, the marimba kit's 5 frame lights, Phase 10's 6 (heliconia, liana fibre, banner, " +
                "temple frieze, note beacon, ruins), the crypt's (Phase 15) and the plaza's (the Kiosco feature, part 2)");
            int large = 0;
            foreach (ReactiveMaterialTable.Entry entry in table.Entries)
            {
                if (entry.LargeArea)
                {
                    large++;
                    Assert.That(entry.SafeChannel, Is.InRange(0, 7), $"{entry.Name}: large areas read a safe channel (GM-15)");
                }
                else
                {
                    Assert.AreEqual(-1, entry.SafeChannel, entry.Name);
                }

                // A channel, a note, or neither: a steady glow (the crypt's lamps, sky and plain stone), never a large area.
                Assert.IsFalse(entry.Note >= 0 && entry.Channel >= 0, $"{entry.Name}: a channel or a note");
                if (entry.Note < 0 && entry.Channel < 0) Assert.IsFalse(entry.LargeArea, $"{entry.Name}: a steady row");
                Assert.That(entry.Channel == ChannelState.Harmony || (entry.Channel >= -1 && entry.Channel <= 19), entry.Name);
            }

            Assert.Greater(large, 0);

            // Every NM_Lit material follows its rows: its own name's, or the list in its NMRows tag (one per emission
            // slot, Phase 10); a large-area slot reads only its safe channel. The marimba kit's materials (_NM_INLAY)
            // take their reactivity per vertex, from the frame-light rows (GM-11b); a per-vertex channel material's
            // row gives only its response, and must not be a large area.
            string[] suffixes = { string.Empty, "2", "3", "4" };
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art/Materials" }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material.shader.name != "NeonMarimba/NM_Lit") continue;
                if (material.IsKeywordEnabled("_NM_INLAY"))
                {
                    Assert.AreEqual(-1f, material.GetFloat("_Channel"), $"{material.name}: per-vertex reactivity only");
                    continue;
                }

                string[] rows = SelvaMaterials.RowsOf(material);
                Assert.LessOrEqual(rows.Length, material.IsKeywordEnabled("_NM_ZONES") ? 4 : 3, material.name);
                bool perVertex = material.IsKeywordEnabled("_NM_VCHANNEL");
                for (int slot = 0; slot < rows.Length; slot++)
                {
                    Assert.IsTrue(table.TryGet(rows[slot], out ReactiveMaterialTable.Entry row), $"{material.name}: a '{rows[slot]}' row");
                    if (perVertex)
                    {
                        Assert.IsFalse(row.LargeArea, $"{material.name}: per-vertex channels are for small areas");
                        Assert.AreEqual(-1f, material.GetFloat("_Channel"), material.name);
                        continue;
                    }

                    string slotName = $"{material.name} slot {slot + 1}";
                    Assert.AreEqual(row.Channel, material.GetFloat("_Channel" + suffixes[slot]), slotName);
                    Assert.AreEqual(row.LargeArea ? row.SafeChannel : -1, material.GetFloat("_SafeChannel" + suffixes[slot]), slotName);
                }
            }
        }

        [Test]
        public void PitchClassRows_FollowPitchColorMap()
        {
            // Sonochromatic (GM-12): pitch-class rows light in their lane colour, note rows in their note colour.
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            int pitchClasses = 0, notes = 0;
            foreach (ReactiveMaterialTable.Entry entry in table.Entries)
            {
                Color expected;
                float idleTint;
                if (entry.Note >= 0)
                {
                    expected = PitchColorMap.NoteColor(entry.Note).linear;
                    idleTint = 0.08f;
                    notes++;
                }
                else if (entry.Channel >= 8 && entry.Channel < 20 && entry.Name.StartsWith("AR_PitchClass_"))
                {
                    expected = PitchColorMap.LaneColor(entry.Channel - 8).linear;
                    idleTint = 0.1f;
                    pitchClasses++;
                }
                else
                {
                    continue;
                }

                for (int c = 0; c < 3; c++)
                {
                    Assert.AreEqual(expected[c], entry.EmissionColor[c], 1e-4f, entry.Name);
                    Assert.AreEqual(expected[c] * idleTint, entry.AlbedoIdle[c], 1e-4f, $"{entry.Name}: the idle tint");
                    Assert.AreEqual(expected[c] * 0.5f, entry.AlbedoPeak[c], 1e-4f, $"{entry.Name}: the peak tint");
                }
            }

            Assert.AreEqual(12, pitchClasses);
            Assert.Greater(notes, 0);
        }

        [Test]
        public void NoInlayWithLightmap()
        {
            // _NM_INLAY's TEXCOORD1 is _NM_LIGHTMAP's lightmap UV (TECH-10); and one emission mode per material.
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material == null || material.shader.name != "NeonMarimba/NM_Lit") continue;
                Assert.IsFalse(material.IsKeywordEnabled("_NM_INLAY") && material.IsKeywordEnabled("_NM_LIGHTMAP"), material.name);
                int modes = (material.IsKeywordEnabled("_NM_INLAY") ? 1 : 0) + (material.IsKeywordEnabled("_NM_EMISSIVE_SLOTS") ? 1 : 0)
                    + (material.IsKeywordEnabled("_NM_VCHANNEL") ? 1 : 0);
                Assert.LessOrEqual(modes, 1, $"{material.name}: one emission mode");
            }
        }
    }

    /// <summary>NM_Lit's emission (GM-18, GM-15, GM-28) through its C# mirror.</summary>
    public class ReactiveEmissionModelTests
    {
        [Test]
        public void Drive_IdleToPeakShare()
        {
            Assert.AreEqual(0f, ReactiveEmissionModel.Drive(0f));
            Assert.AreEqual(1f, ReactiveEmissionModel.Drive(2f), 1e-6f);
            Assert.AreEqual(Mathf.Pow(0.5f, 1.4f), ReactiveEmissionModel.Drive(0.5f), 1e-6f);
            // The idle at rest, 45 % of the stored peak at full drive.
            Assert.AreEqual(0.8f, ReactiveEmissionModel.SlotStrength(0.8f, 10f, 0f, 3, -1, 0xFFF), 1e-6f);
            Assert.AreEqual(4.5f, ReactiveEmissionModel.SlotStrength(0.8f, 10f, 1f, 3, -1, 0xFFF), 1e-5f);
        }

        [Test]
        public void NoteMode_LightsOnlyItsBar()
        {
            // The Standard range (A2–C7) starts at MIDI 45: C4 (60) is bar 15.
            var glow = new float[UayBalam.NeonMarimba.Instrument.BarGlowState.Capacity];
            var highlight = new float[UayBalam.NeonMarimba.Instrument.BarGlowState.Capacity];
            for (int i = 0; i < highlight.Length; i++) highlight[i] = 1f;
            glow[15] = 1f;
            Assert.AreEqual(9f, ReactiveEmissionModel.NoteStrength(60, 45, 52, glow, highlight, 0.6f, 9f, out int bar), 1e-6f);
            Assert.AreEqual(15, bar);
            Assert.AreEqual(0.6f, ReactiveEmissionModel.NoteStrength(61, 45, 52, glow, highlight, 0.6f, 9f, out _), 1e-6f,
                "C♯4's lantern stays at its idle");
            highlight[15] = 0f;
            Assert.AreEqual(9f * 0.45f, ReactiveEmissionModel.NoteStrength(60, 45, 52, glow, highlight, 0.6f, 9f, out _), 1e-5f,
                "out of the highlighted scale: 45 %");
            Assert.AreEqual(0f, ReactiveEmissionModel.NoteStrength(40, 45, 52, glow, highlight, 0.6f, 9f, out bar), "below the range: dark");
            Assert.AreEqual(-1, bar);
        }

        [Test]
        public void PitchClass_DimsOutOfScale_IdleToo()
        {
            const int cMajor = 0b101010110101; // C D E F G A B
            Assert.AreEqual(1f, ReactiveEmissionModel.PitchClassDim(8, cMajor), "C is in C major");
            Assert.AreEqual(0.45f, ReactiveEmissionModel.PitchClassDim(9, cMajor), 1e-6f, "C♯ isn't");
            Assert.AreEqual(1f, ReactiveEmissionModel.PitchClassDim(3, cMajor), "a band never dims");
            Assert.AreEqual(0.8f * 0.45f, ReactiveEmissionModel.SlotStrength(0.8f, 10f, 0f, 9, -1, cMajor), 1e-6f);
            Assert.AreEqual(0.8f, ReactiveEmissionModel.SlotStrength(0.8f, 10f, 0f, 9, 3, cMajor), 1e-6f, "a safe slot never dims");
        }

        [Test]
        public void SafeSlot_ReadsTheLimitedChannel()
        {
            var channels = new float[ChannelState.ChannelCount];
            var safe = new float[8];
            channels[0] = 1f;
            safe[0] = 0.25f;
            Assert.AreEqual(1f, ReactiveEmissionModel.SlotValue(channels, safe, 0.6f, 0, -1));
            Assert.AreEqual(0.15f, ReactiveEmissionModel.SlotValue(channels, safe, 0.6f, 0, 0), 1e-6f);
        }
    }

    /// <summary>Merged static scenery (PERF-03): lightmap cells, channels and mirrored copies.</summary>
    public class StaticCombinerTests
    {
        static Mesh Quad()
        {
            var mesh = new Mesh();
            mesh.SetVertices(new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0), new Vector3(0, 1, 0) });
            mesh.SetNormals(new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            var tangent = new Vector4(1, 0, 0, 1);
            mesh.SetTangents(new[] { tangent, tangent, tangent, tangent });
            var uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, uv);
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            return mesh;
        }

        [Test]
        public void LightmapCells_NeverOverlap()
        {
            for (int count = 1; count <= 30; count++)
            {
                int side = LightmapGrid.Side(count);
                for (int i = 0; i < count; i++)
                {
                    Rect a = LightmapGrid.Cell(i, side);
                    Assert.GreaterOrEqual(a.xMin, 0f);
                    Assert.LessOrEqual(a.yMax, 1f);
                    for (int j = i + 1; j < count; j++) Assert.IsFalse(a.Overlaps(LightmapGrid.Cell(j, side)), $"{count}: cells {i} and {j}");
                }
            }
        }

        [Test]
        public void Combine_PlacesCopies_ChannelsAndCells()
        {
            Mesh quad = Quad();
            var instances = new[]
            {
                new StaticCombiner.Instance(quad, Matrix4x4.Translate(new Vector3(10, 0, 0)), 8),
                new StaticCombiner.Instance(quad, Matrix4x4.TRS(new Vector3(20, 0, 0), Quaternion.identity, new Vector3(-1, 1, 1)), 19),
            };
            Mesh combined = StaticCombiner.Combine("Test", instances, new Vector3(10, 0, 0));
            try
            {
                Vector3[] v = combined.vertices;
                Assert.AreEqual(8, v.Length);
                Assert.AreEqual(Vector3.zero, v[0], "relative to the pivot");
                var uvs = new System.Collections.Generic.List<Vector2>();
                combined.GetUVs(3, uvs);
                Assert.AreEqual(8f, uvs[0].x);
                Assert.AreEqual(19f, uvs[4].x);
                combined.GetUVs(1, uvs);
                Assert.IsTrue(LightmapGrid.Cell(0, 2).Contains(uvs[0]));
                Assert.IsTrue(LightmapGrid.Cell(1, 2).Contains(uvs[4]));

                // The mirrored copy still faces the same way: its winding flips with its scale.
                int[] t = combined.triangles;
                Vector3 n0 = Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]).normalized;
                Vector3 n1 = Vector3.Cross(v[t[7]] - v[t[6]], v[t[8]] - v[t[6]]).normalized;
                Assert.Greater(Vector3.Dot(n0, n1), 0.99f);
                Assert.Greater(Vector3.Dot(n0, combined.normals[0]), 0.99f, "the normal agrees with the winding");
                Assert.Greater(Vector3.Dot(n1, combined.normals[4]), 0.99f, "the mirrored normal too");
            }
            finally
            {
                Object.DestroyImmediate(combined);
                Object.DestroyImmediate(quad);
            }
        }
    }

    public class SelvaLayoutExportTests
    {
        [Test]
        public void LayoutJson_UpToDate()
        {
            Assert.IsTrue(System.IO.File.Exists(SelvaLayoutExport.Path), "run Phase 10's setup");
            Assert.AreEqual(SelvaLayoutExport.Json(), System.IO.File.ReadAllText(SelvaLayoutExport.Path).Replace("\r\n", "\n"),
                "ArtSource/selva_layout.json is stale: run Tools/NeonMarimba/Setup/Phase 10");
        }
    }
}
