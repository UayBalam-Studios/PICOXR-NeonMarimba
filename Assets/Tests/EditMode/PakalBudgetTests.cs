using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// PERF-02, PERF-09 for Scenario_Pakal's World (GM-30, Phase 15): at most 300k triangles and 100 draws in the worst view
    /// from the dais, 700k triangles in all, and the crypt's textures (Android formats, mipmaps, the lightmaps) within the
    /// whole build's 320 MB (PRD v2.2) beside Selva's and the plaza's.
    /// </summary>
    public class PakalBudgetTests
    {
        const string ScenePath = "Assets/Scenes/Scenario_Pakal.unity";

        [Test]
        public void Environment_WorstVisibleView_300k_100Draws()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                System.Collections.Generic.List<BudgetPiece> pieces = SceneBudget.Collect(scene, out long everything);
                (long worstTriangles, int worstDraws, _, float worstYaw) = SceneBudget.Worst(pieces);
                Debug.Log($"[Budget] Scenario_Pakal: worst view {worstTriangles} triangles (heading {worstYaw}°), {worstDraws} draws; " +
                          $"{everything} triangles in all.");
                Assert.LessOrEqual(worstTriangles, 300000, "visible triangles");
                Assert.LessOrEqual(worstDraws, 100, "visible draws");
                Assert.LessOrEqual(everything, 700000, "the whole scene");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void CryptTextures_Under96MB()
        {
            // Android sizes: ASTC 4×4 is 1 byte per texel, 6×6 is 16/36; mipmaps add a third. The lightmaps count too. The
            // build's whole 320 MB (PerformanceBudgetTests, PRD v2.2) holds Selva's ~143 MB and the plaza's ≤ 96 MB beside it.
            double bytes = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Textures/Pakal", "Assets/Scenes/Scenario_Pakal" }))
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

            Debug.Log($"[Budget] Pakal textures: {bytes / (1024 * 1024):F1} MB on Android.");
            Assert.LessOrEqual(bytes, 96.0 * 1024 * 1024);
        }
    }
}
