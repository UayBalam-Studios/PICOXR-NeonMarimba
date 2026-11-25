using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Reactive;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Layout = UayBalam.NeonMarimba.Scenarios.Kiosco.KioscoLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// The Kiosco garland-ring feature (GM-35 revised): the garland's dahlias close round the player, the front garland
    /// repeated over the eave's other five faces. Each repeated flower is its pitch class's twin at the front, lit in its
    /// colour and opening toward the middle on its strikes as the front's; each face is its own pair of meshes, so only those
    /// in view are drawn.
    /// </summary>
    public class KioscoGarlandRingTests
    {
        static readonly int[] RingFaces = { 2, 3, 4, 5, 6 };
        static readonly Vector3 Eye = Layout.PlayerSpot + Vector3.up * 1.6f;

        static Mesh KitMesh(string module) => AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", $"KioscoGarland_{module}"));

        static float Azimuth(Vector3 p) => Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;

        [Test]
        public void Layout_FlowersCloseRoundTheEave_OneBreakBehind()
        {
            int count = Layout.RingFlowerCount;
            Assert.AreEqual(32, count, "eight faces of four flowers");
            for (int pc = 0; pc < Layout.FlowerCount; pc++)
            {
                Assert.AreEqual(pc, Layout.RingFlowerPitchClass(pc), "the front's twelve come first");
                Assert.AreEqual(Layout.Flower(pc), Layout.RingFlower(pc), "the front's flowers stay where they hang");
            }

            var perFace = new int[8];
            var order = new List<int>();
            for (int i = 0; i < count; i++)
            {
                perFace[Layout.RingFlowerFace(i)]++;
                order.Add(i);
                Vector3 at = Layout.RingFlower(i);
                Assert.AreEqual(Layout.GarlandHeight, at.y, 1e-5f);
                Assert.Greater(Vector3.Distance(at, Eye), Layout.StillRadius + 0.5f, $"ring flower {i} beyond the still radius (XR-06)");
            }

            for (int k = 0; k < 8; k++) Assert.AreEqual(4, perFace[k], $"face {k}");

            // Clockwise from the front's C: no gap wider than the front's own spacing allows, the run of pitch classes
            // chromatic all the way round but for one break, behind the player.
            order.Sort((a, b) => Mathf.Repeat(Layout.RingFlowerAzimuth(a) + 62.5f, 360f).CompareTo(Mathf.Repeat(Layout.RingFlowerAzimuth(b) + 62.5f, 360f)));
            Assert.AreEqual(0, order[0], "the front's C starts the run");
            int breaks = 0;
            for (int n = 0; n < count; n++)
            {
                int a = order[n], b = order[(n + 1) % count];
                float gap = Mathf.Repeat(Layout.RingFlowerAzimuth(b) - Layout.RingFlowerAzimuth(a), 360f);
                Assert.That(gap, Is.InRange(10.5f, 12f), $"between ring flowers {a} and {b}");
                if ((Layout.RingFlowerPitchClass(a) + 1) % 12 == Layout.RingFlowerPitchClass(b)) continue;
                breaks++;
                float between = Mathf.Abs(Mathf.DeltaAngle(0f, Layout.RingFlowerAzimuth(a) + gap / 2f));
                Assert.Greater(between, 135f, "the run's break is behind the player");
            }

            Assert.AreEqual(1, breaks, "eight faces hold two and two-thirds runs: one break");
        }

        [Test]
        public void RepeatedFaces_TheFrontsTwins_LitAndOpenedAsTheFront()
        {
            Mesh front = KitMesh("Flowers");
            Assert.IsNotNull(front);
            Dictionary<int, HashSet<Vector3>> frontPoints = PointsByFlower(front.vertices);
            Assert.AreEqual(Layout.FlowerCount, frontPoints.Count, "the front's twelve");
            foreach (int i in frontPoints.Keys) Assert.Less(i, Layout.FlowerCount, "the front's flowers are the front's");

            foreach (int face in RingFaces)
            {
                Mesh mesh = KitMesh($"Flowers{face}");
                Assert.IsNotNull(mesh, $"Flowers{face}: build the KioscoGarland kit, then Run All");
                Assert.IsTrue(mesh.isReadable);
                Assert.AreEqual(front.GetIndexCount(0) / 3 / 3, mesh.GetIndexCount(0) / 3, $"face {face}: four of the front's dahlias");
                Assert.AreEqual("AR_KioscoGarland", MaterialOf($"Flowers{face}"), $"face {face}'s flowers in the garland's material");
                Assert.AreEqual("AR_KioscoPaper", MaterialOf($"Paper{face}"), $"face {face}'s twine and centres in paper");
                Assert.IsNotNull(KitMesh($"Paper{face}"), $"Paper{face}");

                Vector3[] vertices = mesh.vertices;
                var channels = new List<Vector4>();
                var motion = new List<Vector2>();
                mesh.GetUVs(3, channels);
                mesh.GetUVs(2, motion);
                Assert.AreEqual(vertices.Length, channels.Count, "every vertex has its channel");
                Assert.AreEqual(vertices.Length, motion.Count, "every petal has its weight");
                float heart = 1f, tip = 0f;
                for (int v = 0; v < vertices.Length; v++)
                {
                    int i = KioscoWorldBuilder.NearestRingFlower(vertices[v]);
                    Assert.AreEqual(face, Layout.RingFlowerFace(i), $"face {face}'s petals hang over it");
                    Assert.AreEqual(ChannelState.PitchClassStart + Layout.RingFlowerPitchClass(i), channels[v].x, 1e-4f, "lit in its pitch class's colour");
                    Vector3 at = Layout.RingFlower(i);
                    Vector2 inward = new Vector2(-at.x, -at.z).normalized;
                    Assert.AreEqual(inward.x, channels[v].z, 1e-3f, "opens toward the middle");
                    Assert.AreEqual(inward.y, channels[v].w, 1e-3f, "opens toward the middle");
                    heart = Mathf.Min(heart, motion[v].x);
                    tip = Mathf.Max(tip, motion[v].x);
                }

                Assert.Less(heart, 0.2f, "the heart stays");
                Assert.Greater(tip, 0.95f, "the tips open fully");
                Dictionary<int, HashSet<Vector3>> points = PointsByFlower(vertices);
                Assert.AreEqual(4, points.Count, $"face {face} holds four flowers");

                // Each is its pitch class's twin at the front, turned round the kiosk's axis to its place.
                foreach (KeyValuePair<int, HashSet<Vector3>> flower in points)
                {
                    int pc = Layout.RingFlowerPitchClass(flower.Key);
                    float turn = Layout.RingFlowerAzimuth(flower.Key) - Layout.FlowerAzimuth(pc);
                    Assert.AreEqual(frontPoints[pc].Count, flower.Value.Count, $"ring flower {flower.Key}: as many points as the front's {pc}");
                    Vector3 back = Quaternion.Euler(0f, -turn, 0f) * Centroid(flower.Value);
                    Assert.Less(Vector3.Distance(back, Centroid(frontPoints[pc])), 0.002f, $"ring flower {flower.Key}: the front's {pc}, turned {turn}°");
                }
            }
        }

        /// <summary>Each flower's distinct points (a vertex split along a seam counts once), by ring index.</summary>
        static Dictionary<int, HashSet<Vector3>> PointsByFlower(Vector3[] vertices)
        {
            var points = new Dictionary<int, HashSet<Vector3>>();
            foreach (Vector3 v in vertices)
            {
                int i = KioscoWorldBuilder.NearestRingFlower(v);
                if (!points.TryGetValue(i, out HashSet<Vector3> set)) points[i] = set = new HashSet<Vector3>();
                set.Add(v);
            }

            return points;
        }

        static Vector3 Centroid(HashSet<Vector3> points)
        {
            Vector3 sum = Vector3.zero;
            foreach (Vector3 p in points) sum += p;
            return sum / points.Count;
        }

        [Test]
        public void World_RepeatedFacesStaticAndBaked()
        {
            Scene scene = EditorSceneManager.OpenScene(SetupKiosco.KioscoScenePath, OpenSceneMode.Additive);
            try
            {
                Transform garland = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    Transform world = root.transform.Find(SetupKiosco.WorldRoot);
                    if (world != null) garland = world.Find("Garland");
                }

                Assert.IsNotNull(garland, "the World's Garland group");
                Material flowers = garland.Find("KioscoGarland_Flowers").GetComponent<MeshRenderer>().sharedMaterial;
                Material paper = garland.Find("KioscoGarland_Rope").GetComponent<MeshRenderer>().sharedMaterial;
                foreach (int face in RingFaces)
                {
                    foreach ((string module, Material material) in new[] { ($"Flowers{face}", flowers), ($"Paper{face}", paper) })
                    {
                        Transform piece = garland.Find($"KioscoGarland_{module}");
                        Assert.IsNotNull(piece, module);
                        var renderer = piece.GetComponent<MeshRenderer>();
                        Assert.AreSame(material, renderer.sharedMaterial, $"{module}: the front's material");
                        Assert.IsTrue(GameObjectUtility.GetStaticEditorFlags(piece.gameObject).HasFlag(StaticEditorFlags.ContributeGI), $"{module} is baked");
                        Assert.GreaterOrEqual(renderer.lightmapIndex, 0, $"{module} has its lightmap");
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static string MaterialOf(string module)
        {
            foreach (KioscoWorldBuilder.Placement p in KioscoWorldBuilder.Static)
                if (p.Kit == "KioscoGarland" && p.Module == module) return p.Material;
            return null;
        }
    }
}
