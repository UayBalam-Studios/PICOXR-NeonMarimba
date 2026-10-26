using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Scenarios.Selva;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// PERF-02, PERF-03, PERF-09 for Scenario_Selva's World: at most 300k triangles and 100 draw calls in the worst view
    /// from the deck (Surge lasers on), 700k triangles in all, and its textures (Android formats, mipmaps, the lightmaps)
    /// within 256 MB.
    /// </summary>
    public class SelvaBudgetTests
    {
        const string ScenePath = "Assets/Scenes/Scenario_Selva.unity";

        /// <summary>
        /// PERF-02 as written: what the player sees from the deck in the worst of eight headings, through a frustum wider than
        /// both eyes' together (120° × 100°, at eye height, so whole merged meshes count once any part shows), Surge lasers on
        /// and the drones in full: ≤ 300k triangles and ≤ 100 draws. The whole scene stays ≤ 700k triangles (memory).
        /// </summary>
        [Test]
        public void Environment_WorstVisibleView_300k_100Draws()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var go = new GameObject("BudgetCamera") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var pieces = new System.Collections.Generic.List<(Bounds bounds, long triangles, int draws)>();
                long everything = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (!renderer.gameObject.activeInHierarchy) continue;
                        var filter = renderer.GetComponent<MeshFilter>();
                        if (filter == null || filter.sharedMesh == null) continue;
                        long triangles = Triangles(filter.sharedMesh);
                        pieces.Add((renderer.bounds, triangles, Mathf.Max(1, renderer.sharedMaterials.Length)));
                        everything += triangles;
                    }

                    // The drones are drawn instanced (one call per set) and their halos as one particle system, wherever they
                    // fly: counted in every view.
                    foreach (ParticleSystemRenderer halos in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    {
                        long cards = 2L * halos.GetComponent<ParticleSystem>().main.maxParticles;
                        pieces.Add((new Bounds(Vector3.zero, Vector3.one * 1e4f), cards, 1));
                        everything += cards;
                    }

                    foreach (DroneSwarm swarm in root.GetComponentsInChildren<DroneSwarm>(true))
                    {
                        var serialized = new SerializedObject(swarm);
                        var mesh = (Mesh)serialized.FindProperty("_mesh").objectReferenceValue;
                        long triangles = Triangles(mesh) * serialized.FindProperty("_homes").arraySize;
                        pieces.Add((new Bounds(Vector3.zero, Vector3.one * 1e4f), triangles, serialized.FindProperty("_materials").arraySize));
                        everything += triangles;
                    }
                }

                var camera = go.AddComponent<Camera>();
                camera.fieldOfView = 100f;
                camera.aspect = Mathf.Tan(60f * Mathf.Deg2Rad) / Mathf.Tan(50f * Mathf.Deg2Rad);
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = 1000f;
                long worstTriangles = 0;
                int worstDraws = 0;
                float worstYaw = 0f;
                for (float yaw = 0f; yaw < 360f; yaw += 45f)
                {
                    go.transform.SetPositionAndRotation(new Vector3(0f, 1.65f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    Plane[] planes = GeometryUtility.CalculateFrustumPlanes(camera);
                    long triangles = 0;
                    int draws = 0;
                    foreach ((Bounds bounds, long t, int d) in pieces)
                    {
                        if (!GeometryUtility.TestPlanesAABB(planes, bounds)) continue;
                        triangles += t;
                        draws += d;
                    }

                    if (triangles > worstTriangles) (worstTriangles, worstYaw) = (triangles, yaw);
                    worstDraws = Mathf.Max(worstDraws, draws);
                }

                Debug.Log($"[Budget] Scenario_Selva: worst view {worstTriangles} triangles (heading {worstYaw}°), {worstDraws} draws; " +
                          $"{everything} triangles in all.");
                Assert.LessOrEqual(worstTriangles, 300000, "visible triangles");
                Assert.LessOrEqual(worstDraws, 100, "visible draws");
                Assert.LessOrEqual(everything, 700000, "the whole scene");
            }
            finally
            {
                Object.DestroyImmediate(go);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static long Triangles(Mesh mesh)
        {
            long triangles = 0;
            for (int s = 0; s < mesh.subMeshCount; s++) triangles += mesh.GetIndexCount(s) / 3;
            return triangles;
        }

        [Test]
        public void TextureMemory_Under256MB()
        {
            // Android sizes: ASTC 4×4 is 1 byte per texel, 6×6 is 16/36; mipmaps add a third. The lightmaps count too.
            double bytes = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Textures/Selva", "Assets/Scenes/Scenario_Selva" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null) continue;
                double texels = (double)texture.width * texture.height;
                double perTexel = 1.0;
                if (AssetImporter.GetAtPath(path) is TextureImporter importer)
                {
                    TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                    perTexel = android.format == TextureImporterFormat.ASTC_6x6 ? 16.0 / 36.0 : 1.0;
                    if (importer.mipmapEnabled) texels *= 4.0 / 3.0;
                }

                bytes += texels * perTexel;
            }

            Debug.Log($"[Budget] Selva textures: {bytes / (1024 * 1024):F1} MB on Android.");
            Assert.LessOrEqual(bytes, 256.0 * 1024 * 1024);
        }

        [Test]
        public void EveryWorldMaterial_KnownKit()
        {
            // Every NM_Lit material the World uses is built from the Selva kit (Assets/Art/Materials/Selva).
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    Transform world = root.transform.Find(SetupPhase10.WorldRoot);
                    if (world == null) continue;
                    foreach (Renderer renderer in world.GetComponentsInChildren<Renderer>(true))
                    {
                        foreach (Material material in renderer.sharedMaterials)
                        {
                            if (material.shader.name != "NeonMarimba/NM_Lit") continue;
                            StringAssert.StartsWith(SelvaMaterials.Folder, AssetDatabase.GetAssetPath(material), renderer.name);
                        }
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
