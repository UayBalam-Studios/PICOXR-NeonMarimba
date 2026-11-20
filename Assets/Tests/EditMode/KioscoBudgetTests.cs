using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// PERF-02, PERF-09 for Scenario_Kiosco's World (GM-35, R27; the Kiosco feature, part 2): at most 300k triangles and 100
    /// draws in the worst view from the bandstand, 700k triangles in all, and the plaza's textures (Android formats,
    /// mipmaps, the lightmaps) within 96 MB, so the whole build stays under its 320 MB (PRD v2.2).
    /// </summary>
    public class KioscoBudgetTests
    {
        const string ScenePath = "Assets/Scenes/Scenario_Kiosco.unity";

        [Test]
        public void Environment_WorstVisibleView_300k_100Draws()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                System.Collections.Generic.List<BudgetPiece> pieces = SceneBudget.Collect(scene, out long everything);
                (long worstTriangles, int worstDraws, _, float worstYaw) = SceneBudget.Worst(pieces);
                Debug.Log($"[Budget] Scenario_Kiosco: worst view {worstTriangles} triangles (heading {worstYaw}°), {worstDraws} draws; " +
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
        public void PlazaTextures_Under96MB()
        {
            // Android sizes: ASTC 4×4 is 1 byte per texel, 6×6 is 16/36; mipmaps add a third. The lightmaps count too.
            double bytes = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Textures/Kiosco", "Assets/Scenes/Scenario_Kiosco" }))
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

            Debug.Log($"[Budget] Kiosco textures: {bytes / (1024 * 1024):F1} MB on Android.");
            Assert.LessOrEqual(bytes, 96.0 * 1024 * 1024);
        }
    }
}
