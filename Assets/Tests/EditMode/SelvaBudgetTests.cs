using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Setup;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// PERF-02, PERF-03, PERF-09 for Scenario_Selva's World: at most 300k triangles and 100 draw calls even with nothing
    /// culled and the Surge lasers on, and its textures (Android formats, mipmaps, the lightmaps) within 256 MB.
    /// </summary>
    public class SelvaBudgetTests
    {
        const string ScenePath = "Assets/Scenes/Scenario_Selva.unity";

        [Test]
        public void Environment_300k_100Draws()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                long triangles = 0;
                int draws = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (!renderer.gameObject.activeInHierarchy) continue;
                        var filter = renderer.GetComponent<MeshFilter>();
                        if (filter == null || filter.sharedMesh == null) continue;
                        Mesh mesh = filter.sharedMesh;
                        for (int s = 0; s < mesh.subMeshCount; s++) triangles += mesh.GetIndexCount(s) / 3;
                        draws += Mathf.Max(1, renderer.sharedMaterials.Length);
                    }

                    draws += root.GetComponentsInChildren<ParticleSystemRenderer>(true).Length;
                }

                Debug.Log($"[Budget] Scenario_Selva: {triangles} triangles, {draws} draws (nothing culled).");
                Assert.LessOrEqual(triangles, 300000);
                Assert.LessOrEqual(draws, 100);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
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
