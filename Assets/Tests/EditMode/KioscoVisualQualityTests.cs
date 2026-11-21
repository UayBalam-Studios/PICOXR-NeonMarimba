using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Setup;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Layout = UayBalam.NeonMarimba.Scenarios.Kiosco.KioscoLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// The Kiosco visual-quality pass (GM-35 revised): a castillo on every diagonal walk, the cathedral dressed for the fiesta
    /// (festoon bulbs and neon) at a finer texture, the roof's underside at 2048, the festoon bulbs in the papel picado's
    /// colours, and the plaza's corners closed by corner houses with the town behind.
    /// </summary>
    public class KioscoVisualQualityTests
    {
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

        static Mesh KitMesh(string name) => AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", name));

        /// <summary>The portales' fronts' vertices and triangles, all eight sectors together (the third round).</summary>
        static (List<Vector3> vertices, long triangles) Fronts()
        {
            var vertices = new List<Vector3>();
            long triangles = 0;
            for (int k = 1; k <= 8; k++)
            {
                Mesh m = KitMesh($"KioscoPortales_Fronts{k}");
                Assert.IsNotNull(m, $"fronts sector {k}");
                vertices.AddRange(m.vertices);
                triangles += m.GetIndexCount(0) / 3;
            }

            return (vertices, triangles);
        }

        [Test]
        public void Castillos_AllLit_AsTheFrontRightOne()
        {
            // The third round: every castillo's LEDs chase up its legs (in the one Chase mesh), and the standing castillos'
            // fire carries the front-right one's rings, spokes and jets.
            Mesh chase = KitMesh("KioscoCastillo_Chase");
            var bases = new List<Vector3> { Layout.CastilloBase };
            bases.AddRange(Layout.CastilloOthers);
            foreach (Vector3 b in bases)
            {
                int near = 0;
                foreach (Vector3 v in chase.vertices)
                    if (new Vector2(v.x - b.x, v.z - b.z).magnitude < 2f && v.y > b.y + 1f) near++;
                Assert.Greater(near, 20, $"LEDs up the castillo at {b}");
            }

            // ...and each stands in its own baked rosa light, as the front-right one does, 3 m in front of its tower.
            var config = AssetDatabase.LoadAssetAtPath<UayBalam.NeonMarimba.Config.KioscoConfig>(SetupKiosco.KioscoConfigPath);
            UayBalam.NeonMarimba.Config.BakedPointLight original = System.Array.Find(config.PointLights, l => l.Name == "Castillo");
            foreach (Vector3 b in bases)
            {
                bool found = System.Array.Exists(config.PointLights, l =>
                    l.Color == original.Color && Mathf.Approximately(l.Intensity, original.Intensity) && Mathf.Approximately(l.Range, original.Range) &&
                    new Vector2(l.Position.x - b.x, l.Position.z - b.z).magnitude < 3.5f &&
                    new Vector2(l.Position.x, l.Position.z).magnitude < new Vector2(b.x, b.z).magnitude);
                Assert.IsTrue(found, $"the castillo at {b} lit as the front-right one");
            }

            long front = 0;
            for (int k = 1; k <= Layout.CastilloWheels.Length; k++) front += KitMesh($"KioscoCastillo_Wheel{k}").GetIndexCount(0) / 3;
            front += KitMesh("KioscoCastillo_Crown").GetIndexCount(0) / 3;
            for (int i = 0; i < Layout.CastilloOthers.Length; i++)
                Assert.Greater(KitMesh($"KioscoCastillo_Fire{i + 2}").GetIndexCount(0) / 3, front * 0.6f, $"castillo {i + 2}'s fire as full as the front-right one's");
        }

        [Test]
        public void Bandstand_Iron_InSectors_WithGilt()
        {
            // The third round: the iron joined as a casting, in eight sectors (each one face's railing, column and spandrel)
            // so only those in view are drawn; the ring round the whole; its gilt on the trim's gilt band.
            for (int k = 1; k <= 8; k++)
            {
                Mesh sector = KitMesh($"KioscoBandstand_Iron{k}");
                Assert.IsNotNull(sector, $"sector {k}");
                Assert.Less(Mathf.Max(sector.bounds.size.x, sector.bounds.size.z), 6f, $"sector {k} is one face, not the ring");
                Assert.Greater(sector.GetIndexCount(0) / 3, 5000, $"sector {k}'s scrollwork");
            }

            Assert.IsNotNull(KitMesh("KioscoBandstand_IronRing"), "the beam and the deck's edge");
            Assert.IsNull(KitMesh("KioscoBandstand_Iron"), "no single mesh round the bandstand");
            string gilt = null;
            foreach (KioscoWorldBuilder.Placement p in KioscoWorldBuilder.Static)
                if (p.Kit == "KioscoBandstand" && p.Module == "Gilt") gilt = p.Material;
            Assert.AreEqual("AR_KioscoTrim", gilt, "the gilt on the trim's gilt band, as the chandelier's brass");
        }

        [Test]
        public void Trees_TheirOwnBark_BranchesIntoTheCanopy()
        {
            // The third round: the broadleaf trees each on their own bark at true scale (tiling round the trunk), growing as
            // trees: limbs and branches up into the canopy.
            foreach ((string module, string material, string set) in new[] { ("TrunksAsh", "AR_KioscoBarkAsh", "KioscoBarkAsh"),
                                                                           ("TrunksLaurel", "AR_KioscoBarkLaurel", "KioscoBarkLaurel") })
            {
                Mesh trunks = KitMesh($"KioscoTrees_{module}");
                Assert.IsNotNull(trunks, module);
                string placed = null;
                foreach (KioscoWorldBuilder.Placement p in KioscoWorldBuilder.Static)
                    if (p.Kit == "KioscoTrees" && p.Module == module) placed = p.Material;
                Assert.AreEqual(material, placed, module);
                var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Materials/Kiosco/{material}.mat");
                Assert.AreEqual($"{set}_Albedo", m.GetTexture("_BaseMap").name, $"{material}'s own bark");
                var uvs = new List<Vector2>();
                trunks.GetUVs(0, uvs);
                float vMax = 0f;
                foreach (Vector2 uv in uvs) vMax = Mathf.Max(vMax, uv.y);
                Assert.Greater(vMax, 1.5f, $"{module}: the bark repeats round the trunk at true scale");
                Assert.Greater(trunks.bounds.max.y, Layout.Floor + 9f, $"{module}: the branches reach up into the canopy");
            }
        }

        [Test]
        public void Portales_DressedInRelief_InSectors()
        {
            // The third round: archivolts, keystones, imposts, pilasters, architraves, hoods, quoins and a deep cornice in
            // real relief; the fronts in eight sectors round the plaza.
            (List<Vector3> vertices, long triangles) = Fronts();
            Assert.Greater(triangles, 25000, "the fronts dressed in relief");
            for (int k = 1; k <= 8; k++)
            {
                Bounds b = KitMesh($"KioscoPortales_Fronts{k}").bounds;
                Assert.Less(Mathf.Min(b.size.x, b.size.z), 60f, $"sector {k} is a part of the plaza, not the whole ring");
            }
        }

        [Test]
        public void Castillos_StandingOnTheOtherWalks()
        {
            Transform world = OpenWorld(out Scene scene);
            try
            {
                for (int i = 0; i < Layout.CastilloOthers.Length; i++)
                {
                    Transform tower = world.Find($"Castillo/KioscoCastillo_Tower{i + 2}");
                    Assert.IsNotNull(tower, $"castillo {i + 2}");
                    Bounds b = tower.GetComponent<MeshRenderer>().bounds;
                    Vector3 at = world.TransformPoint(Layout.CastilloOthers[i]);
                    Assert.Less(new Vector2(b.center.x - at.x, b.center.z - at.z).magnitude, 1.5f, $"castillo {i + 2} on its walk");
                    Assert.Greater(b.size.y, Layout.CastilloHeight - 1f, $"castillo {i + 2}'s height");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Castillos_AllAnimated_FireInTheSurge()
        {
            var config = AssetDatabase.LoadAssetAtPath<UayBalam.NeonMarimba.Config.KioscoConfig>(SetupKiosco.KioscoConfigPath);
            Assert.AreEqual(0f, UayBalam.NeonMarimba.Scenarios.Kiosco.CastilloModel.OthersGlow(config, -1f), "their fire dark at rest");
            Assert.AreEqual(config.WheelSurgeGlow, UayBalam.NeonMarimba.Scenarios.Kiosco.CastilloModel.OthersGlow(config, 5f), 1e-4f, "lit in the Surge");
            Transform world = OpenWorld(out Scene scene);
            try
            {
                var surge = world.GetComponentInChildren<UayBalam.NeonMarimba.Scenarios.Kiosco.CastilloSurge>(true);
                var serialized = new SerializedObject(surge);
                int wheels = Layout.CastilloWheels.Length, others = Layout.CastilloOthers.Length;
                Assert.AreEqual(others * wheels, serialized.FindProperty("_otherWheels").arraySize, "every standing castillo's wheels turn");
                Assert.AreEqual(others, serialized.FindProperty("_otherCrowns").arraySize, "and their crowns");
                Assert.AreEqual(others, serialized.FindProperty("_otherFire").arraySize, "and their fire lights");
                Vector3 eye = world.TransformPoint(Layout.PlayerSpot + Vector3.up * 1.6f);
                for (int i = 0; i < others; i++)
                {
                    for (int k = 0; k < wheels; k++)
                    {
                        var pivot = (Transform)serialized.FindProperty("_otherWheels").GetArrayElementAtIndex(i * wheels + k).objectReferenceValue;
                        Assert.IsNotNull(pivot.GetComponentInChildren<MeshRenderer>(), $"castillo {i + 2} wheel {k + 1}'s cane");
                        Vector3 at = world.TransformPoint(Layout.CastilloOthers[i]);
                        Assert.Less(new Vector2(pivot.position.x - at.x, pivot.position.z - at.z).magnitude, 2.5f, $"castillo {i + 2} wheel {k + 1} on its tower");
                        Assert.AreEqual(at.y + Layout.CastilloWheels[k].x, pivot.position.y, 0.05f, $"castillo {i + 2} wheel {k + 1}'s height");
                        float degrees = 2f * Mathf.Atan(Layout.CastilloWheels[k].y / Vector3.Distance(eye, pivot.position)) * Mathf.Rad2Deg;
                        Assert.LessOrEqual(degrees, 6f, $"XR-06: castillo {i + 2} wheel {k + 1} small in view");
                    }
                }

                // XR-06 from where the wheels really turn (their pivots stand out in front of the towers): the front-right
                // castillo's too, its bottom wheel the nearest of all.
                for (int k = 0; k < wheels; k++)
                {
                    var pivot = (Transform)serialized.FindProperty("_wheels").GetArrayElementAtIndex(k).objectReferenceValue;
                    float degrees = 2f * Mathf.Atan(Layout.CastilloWheels[k].y / Vector3.Distance(eye, pivot.position)) * Mathf.Rad2Deg;
                    Assert.LessOrEqual(degrees, 6f, $"XR-06: the front-right castillo's wheel {k + 1} small in view");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Cathedral_DressedForTheFiesta_FinerTexture()
        {
            Assert.Greater(KitMesh("KioscoCathedral_Bulbs").GetIndexCount(0) / 3, 500, "festoon bulbs along its lines");
            Assert.Greater(KitMesh("KioscoCathedral_Neon").GetIndexCount(0) / 3, 400, "neon ornaments");
            Mesh carved = KitMesh("KioscoCathedral_White");
            Assert.Greater(carved.GetIndexCount(0) / 3, 20000, "carved cornices, dentils, archivolts, niches, rosettes, columns");
            var washes = new List<Color>();
            carved.GetColors(washes);
            int lit = 0, graded = 0;
            foreach (Color c in washes)
            {
                float w = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                if (w > 0.3f) lit++;
                if (w > 0.05f && w < 0.9f) graded++;
            }

            Assert.Greater(lit, washes.Count / 4, "the stone floodlit");
            Assert.Greater(graded, washes.Count / 5, "the light falling off up each storey, not a flat glow");
            Transform world = OpenWorld(out Scene scene);
            try
            {
                var neon = world.Find("Cathedral/KioscoCathedral_Neon");
                Assert.IsNotNull(neon, "the neon");
                Assert.AreEqual("NeonMarimba/NM_Glow", neon.GetComponent<MeshRenderer>().sharedMaterial.shader.name);
                var facade = world.Find("Cathedral/KioscoCathedral_Facade").GetComponent<MeshRenderer>().sharedMaterial;
                Assert.AreEqual(2048, facade.GetTexture("_BaseMap").width, "the façade at 2048");
                // The carved stone: a far richer mesh, lit by the floods per vertex on the façade's own rows.
                var stone = world.Find("Cathedral/KioscoCathedral_White").GetComponent<MeshRenderer>().sharedMaterial;
                Assert.AreEqual("AR_KioscoCathedralStone", stone.name);
                Assert.IsTrue(stone.IsKeywordEnabled("_NM_EMISSIVE_SLOTS"), "each vertex's share of the floods");
                CollectionAssert.AreEqual(new[] { "AR_KioscoCathedral_Low", "AR_KioscoCathedral_LowMid", "AR_KioscoCathedral_Mid" },
                    SelvaMaterials.RowsOf(stone));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Roof_Underside_2048_AndBulbsInThePapelColours()
        {
            var roof = AssetDatabase.LoadAssetAtPath<Material>(SelvaMaterials.MaterialPath(KioscoWorldBuilder.Area, "AR_KioscoRoof"));
            Assert.AreEqual(2048, roof.GetTexture("_BaseMap").width, "the roof's underside at 2048");
            // The festoon bulbs (the strings, the trees, the stalls, the church) in many colours, not warm white alone.
            var hues = new HashSet<int>();
            foreach (string module in new[] { "KioscoPapel_Fairy", "KioscoTrees_Lights", "KioscoStreetLife_Bulbs", "KioscoCathedral_Bulbs" })
            {
                var colours = new List<Color>();
                KitMesh(module).GetColors(colours);
                foreach (Color c in colours)
                {
                    Color.RGBToHSV(c, out float h, out float s, out float v);
                    if (s > 0.35f && v > 0.05f) hues.Add(Mathf.FloorToInt(h * 12f));
                }
            }

            Assert.GreaterOrEqual(hues.Count, 5, "rosa, cempasúchil, green, turquesa, violeta …");
        }

        [Test]
        public void Corners_Closed_TheTownBehind()
        {
            // The portales' fronts reach past the corners and the town's blocks stand behind the rows (beyond 50 m).
            (List<Vector3> vertices, _) = Fronts();
            float reach = 0f;
            foreach (Vector3 v in vertices) reach = Mathf.Max(reach, Mathf.Abs(v.x));
            Assert.Greater(reach, 50f, "the town behind the side rows");
            int corners = 0;
            foreach (Vector3 v in vertices)
                if (Mathf.Abs(Mathf.Abs(v.x) - Mathf.Abs(v.z)) < 3f && Mathf.Abs(v.x) > 36f && Mathf.Abs(v.x) < 44f) corners++;
            Assert.Greater(corners, 100, "a house across every corner");
        }
    }
}
