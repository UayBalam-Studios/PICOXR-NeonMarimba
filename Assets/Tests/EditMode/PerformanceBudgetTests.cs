using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// Phase 12's whole-build budgets: PERF-02's worst view (the world's worst heading + the Standard marimba + the costliest
    /// front panel — Options, Songs, or the lesson stand with its cue — and the RESONADOR, looper console and notice)
    /// ≤ 400k triangles and ≤ 150 draws; PERF-07's ≤ 800 particles and ≤ 40 transparent draws in that view; PERF-09's
    /// ≤ 320 MB of textures (256 MB until PRD v2.2 added the third world) for everything the build scenes use, and their
    /// Android formats.
    /// </summary>
    public class PerformanceBudgetTests
    {
        /// <summary>Bootstrap, then the shipping worlds (PRD v2.1: Selva Lacandona and Tumba de Pakal).</summary>
        static string[] BuildScenes => EditorBuildSettings.scenes.Select(s => s.path).ToArray();
        static readonly string[] SidePanels = { "ResonadorPanel", "LooperConsole", "Notice" };

        /// <summary>The front panels, one at a time: Options, Songs (UI-13), or the lesson stand with its cue (UI-14).</summary>
        static readonly string[][] FrontPanels = { new[] { "OptionsPanel" }, new[] { "SongsPanel" }, new[] { "LessonStand", "LessonCue" } };

        /// <summary>Each world in turn with Bootstrap: only one world is ever loaded beside it.</summary>
        [Test]
        public void WholeWorstView_400k_150Draws_40Transparent()
        {
            string[] scenes = BuildScenes;
            Assert.Greater(scenes.Length, 1, "Bootstrap and at least one world");
            foreach (string world in scenes.Skip(1)) WorstView(scenes[0], world);
        }

        /// <summary>The panels' UI draws (one per distinct material and texture on each canvas), unbatched runs and triangles.</summary>
        static (int draws, int runs, long triangles) UiCost(string[] panels)
        {
            int draws = 0, runs = 0;
            long triangles = 0;
            foreach (string panel in panels)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/UI/{panel}.prefab");
                Assert.IsNotNull(prefab, panel);
                (int panelDraws, long panelTriangles) = SceneBudget.Ui(prefab, out int panelRuns);
                TestContext.WriteLine($"{panel}: {panelDraws} draws ({panelRuns} without batching), {panelTriangles} triangles");
                draws += panelDraws;
                runs += panelRuns;
                triangles += panelTriangles;
            }

            return (draws, runs, triangles);
        }

        static void WorstView(string bootstrapPath, string worldPath)
        {
            Scene world = EditorSceneManager.OpenScene(worldPath, OpenSceneMode.Additive);
            Scene bootstrap = EditorSceneManager.OpenScene(bootstrapPath, OpenSceneMode.Additive);
            try
            {
                (long envTriangles, int envDraws, int envTransparent, float yaw) = SceneBudget.Worst(SceneBudget.Collect(world, out _));

                // The marimba is in front of the player in every view: its built meshes, both mallets, the stand and rings
                // (as MarimbaKitTests counts them), and every Bootstrap renderer's draws.
                long marimbaTriangles = MarimbaTriangles();
                int marimbaDraws = 0, marimbaTransparent = 0;
                foreach (GameObject root in bootstrap.GetRootGameObjects())
                {
                    foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (!renderer.gameObject.activeInHierarchy) continue;
                        marimbaDraws += Mathf.Max(1, renderer.sharedMaterials.Length);
                        foreach (Material material in renderer.sharedMaterials)
                        {
                            if (material != null && material.renderQueue > SceneBudget.TransparentQueue) marimbaTransparent++;
                        }
                    }
                }

                (int uiDraws, int uiRuns, long uiTriangles) = UiCost(SidePanels);
                (int frontDraws, int frontRuns, long frontTriangles) = (0, 0, 0L);
                foreach (string[] front in FrontPanels)
                {
                    (int draws, int runs, long triangles) cost = UiCost(front);
                    if (cost.draws < frontDraws || (cost.draws == frontDraws && cost.triangles <= frontTriangles)) continue;
                    (frontDraws, frontRuns, frontTriangles) = cost;
                }

                uiDraws += frontDraws;
                uiRuns += frontRuns;
                uiTriangles += frontTriangles;

                long triangles = envTriangles + marimbaTriangles + uiTriangles;
                int draws = envDraws + marimbaDraws + uiDraws;
                int transparent = envTransparent + marimbaTransparent + uiDraws;
                Debug.Log($"[Budget] {world.name} worst view: {triangles} triangles (world {envTriangles} at {yaw}°, marimba {marimbaTriangles}, UI {uiTriangles}); " +
                          $"{draws} draws (world {envDraws}, Bootstrap {marimbaDraws}, UI {uiDraws}; UI without batching {uiRuns}); " +
                          $"{transparent} transparent.");
                Assert.LessOrEqual(triangles, 400000, $"{world.name}: PERF-02 triangles");
                Assert.LessOrEqual(draws, 150, $"{world.name}: PERF-02 draws");
                Assert.LessOrEqual(transparent, 40, $"{world.name}: PERF-07 transparent draws");
            }
            finally
            {
                EditorSceneManager.CloseScene(bootstrap, true);
                EditorSceneManager.CloseScene(world, true);
            }
        }

        static long MarimbaTriangles()
        {
            var config = ScriptableObject.CreateInstance<InstrumentConfig>();
            var visual = ScriptableObject.CreateInstance<MarimbaVisualConfig>();
            try
            {
                var kit = AssetDatabase.LoadAssetAtPath<MarimbaKit>("Assets/Config/MarimbaKit.asset");
                var builder = new InstrumentMeshBuilder(config, visual, new MarimbaKitModules(kit));
                InstrumentLayout layout = InstrumentLayout.Build(config, RangePreset.Standard);
                var data = new MeshData(32768);
                long triangles = 0;
                builder.BuildBars(layout, data);
                triangles += data.TriangleCount;
                builder.BuildHardware(layout, -0.95f, data);
                triangles += data.TriangleCount;
                builder.BuildLights(layout, data);
                triangles += data.TriangleCount;
                BarLabelMeshBuilder.Build(layout, NoteLabelMode.Letters, config, data);
                triangles += data.TriangleCount;
                long Module(string name) => kit.Find(name).Mesh.GetIndexCount(0) / 3;
                return triangles + 2 * (Module("MalletShaft") + Module("MalletHead")) + Module("LooperStand") + 2 * 2;
            }
            finally
            {
                Object.DestroyImmediate(config);
                Object.DestroyImmediate(visual);
            }
        }

        /// <summary>Bootstrap's particles plus the most of any one world's (only one world is loaded at a time).</summary>
        [Test]
        public void Particles_Under800()
        {
            string[] scenes = BuildScenes;
            int bootstrap = Particles(scenes[0]);
            int world = scenes.Skip(1).Select(Particles).DefaultIfEmpty(0).Max();
            int particles = bootstrap + world;
            TestContext.WriteLine($"{particles} particles at most ({bootstrap} in Bootstrap, {world} in the busiest world)");
            Assert.LessOrEqual(particles, 800, "PERF-07");
        }

        static int Particles(string path)
        {
            int particles = 0;
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (ParticleSystem system in root.GetComponentsInChildren<ParticleSystem>(true)) particles += system.main.maxParticles;
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            return particles;
        }

        /// <summary>Every texture the build scenes use (recursively), with its importer when it has one.</summary>
        static IEnumerable<(string path, Texture2D texture, TextureImporter importer)> BuildTextures()
        {
            var seen = new HashSet<Texture2D>();
            foreach (string scene in BuildScenes)
            {
                foreach (string path in AssetDatabase.GetDependencies(scene, true))
                {
                    // The project's own assets (packages' textures here are editor icons), never a scene file itself.
                    if (!path.StartsWith("Assets/") || path.EndsWith(".unity")) continue;

                    foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                    {
                        if (!(asset is Texture2D texture) || !seen.Add(texture)) continue;
                        yield return (path, texture, AssetImporter.GetAtPath(path) as TextureImporter);
                    }
                }
            }
        }

        static TextureImporterFormat AndroidFormat(TextureImporter importer)
        {
            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            return android.overridden ? android.format : importer.GetAutomaticFormat("Android");
        }

        /// <summary>Bytes per texel on Android for the formats the project uses (block formats per texel).</summary>
        static double BytesPerTexel(TextureImporterFormat format)
        {
            switch (format)
            {
                case TextureImporterFormat.ASTC_4x4:
                case TextureImporterFormat.ASTC_HDR_4x4:
                    return 1.0;
                case TextureImporterFormat.ASTC_5x5:
                case TextureImporterFormat.ASTC_HDR_5x5:
                    return 16.0 / 25.0;
                case TextureImporterFormat.ASTC_6x6:
                case TextureImporterFormat.ASTC_HDR_6x6:
                    return 16.0 / 36.0;
                case TextureImporterFormat.ASTC_8x8:
                case TextureImporterFormat.ASTC_HDR_8x8:
                    return 16.0 / 64.0;
                case TextureImporterFormat.Alpha8:
                case TextureImporterFormat.R8:
                    return 1.0;
                case TextureImporterFormat.RGBAHalf:
                    return 8.0;
                default:
                    return 4.0; // RGBA32 and anything uncompressed
            }
        }

        [Test]
        public void TextureMemory_WholeBuild_Under320MB()
        {
            double bytes = 0;
            var biggest = new List<(double mb, string path)>();
            foreach ((string path, Texture2D texture, TextureImporter importer) in BuildTextures())
            {
                double texels = (double)texture.width * texture.height;
                double perTexel;
                if (importer != null)
                {
                    perTexel = BytesPerTexel(AndroidFormat(importer));
                    if (importer.mipmapEnabled) texels *= 4.0 / 3.0;
                }
                else
                {
                    // Sub-asset textures (the TMP font atlases): their own format.
                    perTexel = texture.format == TextureFormat.Alpha8 || texture.format == TextureFormat.R8 ? 1.0 : 4.0;
                    if (texture.mipmapCount > 1) texels *= 4.0 / 3.0;
                }

                bytes += texels * perTexel;
                biggest.Add((texels * perTexel / (1024 * 1024), path));
            }

            biggest.Sort((a, b) => b.mb.CompareTo(a.mb));
            for (int i = 0; i < Mathf.Min(8, biggest.Count); i++) TestContext.WriteLine($"{biggest[i].mb:F1} MB  {biggest[i].path}");
            Debug.Log($"[Budget] Textures in the build: {bytes / (1024 * 1024):F1} MB on Android.");
            Assert.LessOrEqual(bytes, 320.0 * 1024 * 1024, "PERF-09");
        }

        /// <summary>
        /// PERF-09's formats: every importer-backed texture the build uses is ASTC on Android, normal maps ASTC 4x4, except
        /// the named uncompressed set (the UI shape sprites and line icons' atlas-free sprites, the bar-label atlas), kept
        /// sharp on purpose.
        /// </summary>
        [Test]
        public void TextureFormats_AstcOnAndroid()
        {
            var offenders = new List<string>();
            foreach ((string path, _, TextureImporter importer) in BuildTextures())
            {
                if (importer == null) continue;
                if (importer.textureType == TextureImporterType.Lightmap || importer.textureType == TextureImporterType.DirectionalLightmap) continue;
                if (path.StartsWith("Assets/Art/UI/") || path.EndsWith("LabelAtlas.png")) continue; // uncompressed on purpose
                if (path.StartsWith("Assets/Samples/")) continue; // the XRI starter assets, as imported

                TextureImporterFormat format = AndroidFormat(importer);
                bool astc = format.ToString().StartsWith("ASTC");
                if (!astc) offenders.Add($"{path}: {format}");
                else if (importer.textureType == TextureImporterType.NormalMap && format != TextureImporterFormat.ASTC_4x4) offenders.Add($"{path}: normal map {format}");
            }

            Assert.IsEmpty(offenders, string.Join("\n", offenders));
        }
    }
}
