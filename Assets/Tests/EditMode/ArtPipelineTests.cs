using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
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
            Assert.IsFalse(model.isReadable);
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
            Assert.AreEqual(86, table.Entries.Length, "seeded from the demo's 81 reactive groups and the marimba kit's 5 frame lights");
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

                Assert.AreEqual(entry.Note >= 0, entry.Channel < 0, $"{entry.Name}: a channel or a note");
                Assert.That(entry.Channel, Is.InRange(-1, 19), entry.Name);
            }

            Assert.Greater(large, 0);

            // Every NM_Lit material follows its row; a large-area one reads only its safe channel. The marimba kit's
            // materials (_NM_INLAY) take their reactivity per vertex, from the frame-light rows (GM-11b).
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art/Materials" }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material.shader.name != "NeonMarimba/NM_Lit") continue;
                if (material.IsKeywordEnabled("_NM_INLAY"))
                {
                    Assert.AreEqual(-1f, material.GetFloat("_Channel"), $"{material.name}: per-vertex reactivity only");
                    continue;
                }


                Assert.IsTrue(table.TryGet(material.name, out ReactiveMaterialTable.Entry row), $"{material.name} has a table row");
                Assert.AreEqual(row.Channel, material.GetFloat("_Channel"), material.name);
                Assert.AreEqual(row.LargeArea ? row.SafeChannel : -1, material.GetFloat("_SafeChannel"), material.name);
            }
        }
    }
}
