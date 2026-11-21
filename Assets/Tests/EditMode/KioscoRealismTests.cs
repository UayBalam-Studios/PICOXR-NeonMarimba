using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Layout = UayBalam.NeonMarimba.Scenarios.Kiosco.KioscoLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// The Kiosco realism feature (GM-35 revised): the player stands 1.5 m from the kiosk's centre toward the cathedral (the
    /// World offset, the pools with it, the flowers and the castillo's wheels still within XR-06), the bandstand's iron lit
    /// by real fixtures (per-vertex falloff on warm rows, no outlines), the sky under NM_Sky with its layered stars, and the
    /// config's air migrated; part 2's canopy; part 3's plaza: the cathedral floodlit, the portales' arcades and balconies,
    /// the castillo in cane (its fire only in the Surge), no neon on the curbs or the stalls, the trees uplit.
    /// </summary>
    public class KioscoRealismTests
    {
        const string TablePath = "Assets/Config/ReactiveMaterialTable.asset";
        static readonly Vector3 Eye = Layout.PlayerSpot + Vector3.up * 1.6f;

        static Transform OpenWorld(out Scene scene)
        {
            scene = EditorSceneManager.OpenScene(SetupKiosco.KioscoScenePath, OpenSceneMode.Additive);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform world = root.transform.Find(SetupKiosco.WorldRoot);
                if (world != null) return world;
            }

            return null;
        }

        static Material Material(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>(SelvaMaterials.MaterialPath(KioscoWorldBuilder.Area, name));

        [Test]
        public void PlayerSpot_OffTheCentre_TheRailingAboutThreeMetresAhead()
        {
            Assert.AreEqual(0f, Layout.PlayerSpot.x);
            Assert.AreEqual(0f, Layout.PlayerSpot.y);
            Assert.AreEqual(1.5f, Layout.PlayerSpot.z, 1e-6f, "toward the cathedral");
            float railing = Layout.Apothem(Layout.RailRadius) - Layout.PlayerSpot.z;
            Assert.That(railing, Is.InRange(2.8f, 3.0f), "the front railing ahead");
            Assert.Greater(Layout.CathedralZ - Layout.PlayerSpot.z, 40f, "the cathedral still across the plaza");
        }

        [Test]
        public void World_StandsAtMinusTheSpot_PlayerAtTheOrigin()
        {
            Transform world = OpenWorld(out Scene scene);
            try
            {
                Assert.IsNotNull(world);
                Assert.AreEqual(-Layout.PlayerSpot, world.localPosition);
                Assert.AreEqual(Quaternion.identity, world.localRotation);
                Assert.AreEqual(Vector3.zero, world.parent.position, "ScenarioRoot at the origin");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void LightPools_FollowTheWorld()
        {
            var config = AssetDatabase.LoadAssetAtPath<KioscoConfig>(SetupKiosco.KioscoConfigPath);
            var source = (ILightPoolSource)config;
            Assert.AreEqual(-Layout.PlayerSpot, source.PoolOrigin);
            var positions = new Vector4[LightPools.Capacity];
            var colors = new Vector4[LightPools.Capacity];
            LightPools.Fill(source.Pools, source.PoolOrigin, positions, colors);
            for (int i = 0; i < config.Pools.Length; i++)
            {
                Vector3 expected = config.Pools[i].Position - Layout.PlayerSpot;
                Assert.AreEqual(expected.x, positions[i].x, 1e-5f, config.Pools[i].Name);
                Assert.AreEqual(expected.y, positions[i].y, 1e-5f, config.Pools[i].Name);
                Assert.AreEqual(expected.z, positions[i].z, 1e-5f, config.Pools[i].Name);
            }

            Assert.AreEqual(Vector3.zero, ((ILightPoolSource)ScriptableObject.CreateInstance<PakalConfig>()).PoolOrigin, "the crypt stays put");
        }

        [Test]
        public void Garland_BeyondTheStillRadius_FromTheSpot()
        {
            // XR-06: the flowers keep opening; from the new spot the nearest is still over 3 m from the eyes.
            for (int pc = 0; pc < Layout.FlowerCount; pc++)
                Assert.Greater(Vector3.Distance(Layout.Flower(pc), Eye), Layout.StillRadius + 0.5f, $"pitch class {pc}");
        }

        [Test]
        public void Iron_LitByItsFixtures_PerVertex_Warm()
        {
            Material iron = Material("AR_KioscoIron");
            Assert.IsTrue(iron.IsKeywordEnabled("_NM_EMISSIVE_SLOTS"), "slot weights per vertex");
            CollectionAssert.AreEqual(new[] { "AR_KioscoRailingGlow", "AR_KioscoColumnLeds", "AR_KioscoArches" }, SelvaMaterials.RowsOf(iron));
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            foreach (string row in SelvaMaterials.RowsOf(iron))
            {
                Assert.IsTrue(table.TryGet(row, out ReactiveMaterialTable.Entry entry), row);
                Assert.Greater(entry.EmissionColor.r, entry.EmissionColor.b, $"{row}: warm light, not neon");
                Assert.Greater(entry.EmissionIdle, 0f, $"{row}: the fixtures are on");
            }

            // The bandstand's iron (eight sectors since the visual-quality pass's third round, and the ring round them)
            // carries each fixture's falloff; the beam and the brackets of the globes carry none.
            var colors = new List<Color>();
            foreach (string module in new[] { "Iron1", "Iron2", "Iron3", "Iron4", "Iron5", "Iron6", "Iron7", "Iron8", "IronRing" })
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", "KioscoBandstand_" + module));
                Assert.IsNotNull(mesh, module);
                var some = new List<Color>();
                mesh.GetColors(some);
                Assert.AreEqual(mesh.vertexCount, some.Count, module);
                colors.AddRange(some);
            }

            int rail = 0, column = 0, bracket = 0, dark = 0, graded = 0;
            foreach (Color c in colors)
            {
                if (c.r > 0.01f) rail++;
                if (c.g > 0.01f) column++;
                if (c.b > 0.01f) bracket++;
                if (c.r + c.g + c.b < 0.01f) dark++;
                if ((c.r > 0.01f && c.r < 0.95f) || (c.g > 0.01f && c.g < 0.95f)) graded++;
            }

            Assert.Greater(rail, 1000, "the railing");
            Assert.Greater(column, 1000, "the columns");
            Assert.Greater(bracket, 500, "the spandrels");
            Assert.Greater(dark, 500, "unlit iron");
            Assert.Greater(graded, colors.Count / 10, "light that falls off, not a flat glow");
            Assert.Null(AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", "KioscoBandstand_Iron")), "the iron in sectors, not one mesh");
            Assert.Null(AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", "KioscoBandstand_Lattice")), "no railing cards");
            Assert.Null(AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", "KioscoBandstand_Leds")), "no column strips");
        }

        [Test]
        public void Sky_NMSky_LayeredStarsByItsMap()
        {
            Transform world = OpenWorld(out Scene scene);
            try
            {
                var renderer = world.Find("Sky/KioscoSky_Sky").GetComponent<MeshRenderer>();
                Material sky = renderer.sharedMaterial;
                Assert.AreEqual("NeonMarimba/NM_Sky", sky.shader.name);
                Assert.AreEqual(1f, sky.GetFloat("_StarLayers"), "three layers of stars");
                Assert.AreEqual(1f, sky.GetFloat("_SkyMapWeight"), "the night's own map");
                var map = (Texture2D)sky.GetTexture("_SkyMap");
                Assert.AreEqual(4096, map.width);
                Assert.AreEqual(2048, map.height);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map));
                Assert.AreEqual(TextureImporterAlphaSource.FromInput, importer.alphaSource, "its alpha says where the stars show");
                Assert.IsFalse(importer.mipmapEnabled, "mip 0 only: no seam");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Part2_PaperFlowers_Detailed_CentresInPaper()
        {
            // The realism feature, part 2: each dahlia is five rings of petals (64), each petal a 4 × 5 grid; a fringed
            // paper centre, not a gilt ball.
            var flowers = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", "KioscoGarland_Flowers"));
            Assert.GreaterOrEqual(flowers.GetIndexCount(0) / 3, Layout.FlowerCount * 64 * 40, "five rings of petals in each flower");
            Assert.AreEqual("AR_KioscoPaper", KioscoMaterialOf("KioscoGarland", "Cores"), "the fringed centres are paper");
        }

        [Test]
        public void Part2_Lights_SoftBulbs_NotConfetti()
        {
            // The small lights are round bulbs turned to the player (NM_Glow's Round shape), not tetrahedra.
            Material sparkles = Material("AR_KioscoSparkles");
            Assert.AreEqual(1f, sparkles.GetFloat("_Shape"), "Round");
            foreach ((string kit, string module) in new[] { ("KioscoPapel", "Fairy"), ("KioscoTrees", "Lights"), ("KioscoTrees", "Wraps"),
                                                            ("KioscoStreetLife", "Bulbs") })
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", $"{kit}_{module}"));
                Assert.AreEqual(0, mesh.GetIndexCount(0) % 6, $"{module}: whole cards");
                var uv = new List<Vector2>();
                mesh.GetUVs(0, uv);
                float span = 0f;
                foreach (Vector2 p in uv) span = Mathf.Max(span, p.x);
                Assert.AreEqual(1f, span, 1e-4f, $"{module}: each card spans its UV, for the round falloff");
            }
        }

        [Test]
        public void Part2_Roof_WarmCove_RoseAndLantern()
        {
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            foreach (string row in SelvaMaterials.RowsOf(Material("AR_KioscoRoof")))
            {
                Assert.IsTrue(table.TryGet(row, out ReactiveMaterialTable.Entry entry), row);
                Assert.Greater(entry.EmissionColor.r, entry.EmissionColor.b, $"{row}: a warm cove, not neon");
                Assert.IsTrue(entry.LargeArea, $"{row}: still a large area on its safe channel");
            }

            Assert.AreEqual("AR_KioscoPlaster", KioscoMaterialOf("KioscoRoof", "Rose"), "the plaster rose");
            // The lantern's panes are on the lamps (warm), no longer the red dome's glow.
            var dome = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", "KioscoRoof_Dome"));
            float lowest = float.MaxValue;
            foreach (Vector3 v in dome.vertices) lowest = Mathf.Min(lowest, v.y);
            Assert.Greater(lowest, Layout.DrumHeight.y - 0.01f, "the dome starts at the drum's top: no oculus disc under the lantern");
        }

        [Test]
        public void Part3_Cathedral_FloodlitStoreys_WarmWashes()
        {
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            Material cathedral = Material("AR_KioscoCathedral");
            foreach (string row in SelvaMaterials.RowsOf(cathedral))
            {
                Assert.IsTrue(table.TryGet(row, out ReactiveMaterialTable.Entry entry), row);
                Assert.Greater(entry.EmissionColor.r, entry.EmissionColor.b, $"{row}: floodlight, not neon");
                Assert.IsTrue(entry.LargeArea, $"{row}: a large area on its safe channel");
            }

            // Each storey's wash covers its storey (light lines covered a few percent of it): read the zones map's file.
            var zones = (Texture2D)cathedral.GetTexture("_EmissionMap");
            var copy = new Texture2D(2, 2);
            Assert.IsTrue(copy.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(zones))));
            Color32[] px = copy.GetPixels32();
            int w = copy.width, h = copy.height, lit = 0, all = 0;
            // Storey 1 (y 0.5–5.5 m of the façade's 24 m sheet: v = (19 − y) / 24, row r at v = r / h), x within ±10 m.
            for (int y = (int)(h * 13.5f / 24f); y < (int)(h * 18.5f / 24f); y++)
                for (int x = (int)(w * 2f / 24f); x < (int)(w * 22f / 24f); x++, all++)
                    if (px[y * w + x].r > 20) lit++;
            Object.DestroyImmediate(copy);
            Assert.Greater(lit, all / 2, "storey 1 is washed with light, not outlined");
        }

        [Test]
        public void Part3_Portales_Arcades_Balconies_NoNeonCards()
        {
            // (the fronts in eight sectors since the visual-quality pass's third round)
            long triangles = 0;
            var vertices = new List<Vector3>();
            for (int k = 1; k <= 8; k++)
            {
                var fronts = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", $"KioscoPortales_Fronts{k}"));
                Assert.IsNotNull(fronts, $"sector {k}");
                triangles += fronts.GetIndexCount(0) / 3;
                vertices.AddRange(fronts.vertices);
            }

            Assert.Greater(triangles, 6000, "arches, soffits, walks and windows set back, not painted cards");
            // The side rows' fronts stand 41 m out; their walks run back from the arches to the shops beyond.
            float depth = 0f, floor = float.MaxValue;
            foreach (Vector3 v in vertices) floor = Mathf.Min(floor, v.y);
            foreach (Vector3 v in vertices)
                if (v.y < floor + 6f && Mathf.Abs(v.z) < 30f) depth = Mathf.Max(depth, Mathf.Abs(v.x) - 41f);
            Assert.Greater(depth, 2.5f, "the walk runs back from the arches to the shops");
            CollectionAssert.Contains(KioscoWorldBuilder.Probe, ("KioscoPortales", "Balconies", "Portales", "AR_KioscoLattice"));
            Transform world = OpenWorld(out Scene scene);
            try
            {
                Assert.IsNotNull(world.Find("Portales/KioscoPortales_Balconies"), "the balconies' iron");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Part3_Castillo_Cane_FireOnlyInTheSurge()
        {
            var config = AssetDatabase.LoadAssetAtPath<KioscoConfig>(SetupKiosco.KioscoConfigPath);
            Assert.AreEqual(0f, UayBalam.NeonMarimba.Scenarios.Kiosco.CastilloModel.WheelGlow(config, 0, -1f), "the wheels dark at rest");
            Assert.AreEqual(0f, UayBalam.NeonMarimba.Scenarios.Kiosco.CastilloModel.CrownGlow(config, -1f), "the crown dark at rest");
            Transform world = OpenWorld(out Scene scene);
            try
            {
                for (int k = 0; k < Layout.CastilloWheels.Length; k++)
                {
                    Transform cane = world.Find($"Castillo/Wheel{k + 1}Pivot/KioscoCastillo_WheelCane{k + 1}");
                    Assert.IsNotNull(cane, $"wheel {k + 1}'s cane");
                    Assert.AreEqual("AR_KioscoTrim", cane.GetComponent<MeshRenderer>().sharedMaterial.name);
                }

                Assert.IsNotNull(world.Find("Castillo/CrownPivot/KioscoCastillo_CrownCane"), "the crown's cane");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            foreach (string row in new[] { "AR_KioscoCurbNeon", "AR_KioscoStallNeon" })
            {
                Assert.IsTrue(table.TryGet(row, out ReactiveMaterialTable.Entry entry), row);
                Assert.Greater(entry.EmissionColor.b, 0.3f * entry.EmissionColor.r, $"{row}: a warm white LED, not red or orange neon");
            }
        }

        [Test]
        public void Part3_Trees_UplitFromTheirPlanters()
        {
            foreach ((string material, string row) in new[] { ("AR_KioscoFoliage", "AR_KioscoFoliageLit"), ("AR_KioscoBark", "AR_KioscoBarkLit"),
                                                              ("AR_KioscoBarkAsh", "AR_KioscoBarkLit"), ("AR_KioscoBarkLaurel", "AR_KioscoBarkLit") })
            {
                Material m = Material(material);
                Assert.IsTrue(m.IsKeywordEnabled("_NM_EMISSIVE_SLOTS"), $"{material}: each vertex's share of the light");
                CollectionAssert.AreEqual(new[] { row }, SelvaMaterials.RowsOf(m));
            }

            var trunks = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", "KioscoTrees_Trunks"));
            var colors = new List<Color>();
            trunks.GetColors(colors);
            var vertices = trunks.vertices;
            float low = 0f, high = 0f;
            int nLow = 0, nHigh = 0;
            for (int i = 0; i < colors.Count; i++)
            {
                if (vertices[i].y < trunks.bounds.min.y + 1.5f) { low += colors[i].r; nLow++; }
                else if (vertices[i].y > trunks.bounds.min.y + 8f) { high += colors[i].r; nHigh++; }
            }

            Assert.Greater(low / Mathf.Max(1, nLow), 2f * high / Mathf.Max(1, nHigh), "brightest at their feet, fading up");
        }

        static string KioscoMaterialOf(string kit, string module)
        {
            foreach (KioscoWorldBuilder.Placement p in KioscoWorldBuilder.Static)
                if (p.Kit == kit && p.Module == module) return p.Material;
            return null;
        }

        [Test]
        public void Config_AirMigrated_IdleFogStillDenser()
        {
            var config = AssetDatabase.LoadAssetAtPath<KioscoConfig>(SetupKiosco.KioscoConfigPath);
            Assert.AreEqual(KioscoConfig.CurrentRevision, config.Revision);
            var defaults = ScriptableObject.CreateInstance<KioscoConfig>();
            Assert.AreEqual(defaults.FogDensity, config.FogDensity);
            Assert.AreEqual(defaults.FogColor, config.FogColor);
            Assert.AreEqual(defaults.AmbientSky, config.AmbientSky);
            Assert.Less(config.FogDensity, config.IdleFogDensity, "Idle still closes the fog in");
            Object.DestroyImmediate(defaults);
        }
    }
}
