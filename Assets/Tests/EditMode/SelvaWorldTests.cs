using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Scenarios.Selva;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Selva = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>Scenario_Selva's World (PRD GM-20, 5.2, 5.7; Phase 10): the kit's modules, their placement and the bake.</summary>
    public class SelvaWorldTests
    {
        const string ScenePath = "Assets/Scenes/Scenario_Selva.unity";
        static readonly string[] Kits =
        {
            "SelvaDeck", "SelvaTerrain", "SelvaSky", "SelvaFoliage", "SelvaHardware", "SelvaCeiba", "SelvaImpostor", "SelvaMegastructure",
            "SelvaCalendar", "SelvaMachinery", "SelvaDrone",
        };

        static Transform OpenWorld(out Scene scene)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform world = root.transform.Find(SetupPhase10.WorldRoot);
                if (world != null) return world;
            }

            return null;
        }

        [Test]
        public void KitModules_MeetTheMeshContract()
        {
            foreach (string kit in Kits)
            {
                var sidecar = JsonUtility.FromJson<ArtMeshBaker.KitSidecar>(System.IO.File.ReadAllText(ArtMeshBaker.SidecarPath("Selva", kit)));
                foreach (ArtMeshBaker.KitSidecarModule module in sidecar.modules)
                {
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Selva", module.mesh));
                    CollectionAssert.IsEmpty(ArtMeshBaker.CheckContract(mesh, module.budget, module.isStatic), module.mesh);
                }
            }
        }

        [Test]
        public void World_ReplacesTheGrayBox_DeckTerrainSky()
        {
            Transform world = OpenWorld(out Scene scene);
            try
            {
                Assert.IsNotNull(world);
                foreach (string group in new[] { "Deck", "Terrain", "Sky", "Foliage", "Hardware", "Machinery", "Ceibas", "FarCeibas", "Temple", "Crown", "Drones", "Lighting" })
                    Assert.IsNotNull(world.Find(group), group);
                Transform generated = world.parent.Find("Generated");
                foreach (string piece in new[] { "Deck", "Ground", "Sky", "Heliconias", "HardwareMarkers", "CeibaMarkers", "Temple", "TempleEdges", "Mandala" })
                    Assert.IsNull(generated.Find(piece), $"gray-box {piece}");

                // The deck's top is at y 0 and spans the layout's hexagon; the terrain meets its skirt.
                Bounds top = world.Find("Deck/DeckTop").GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.AreEqual(0f, top.max.y, 1e-3f);
                Assert.AreEqual(Selva.DeckHexRadius, top.max.x, 0.01f, "corners at ±90°");
                Bounds near = world.Find("Terrain/TerrainNear").GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.AreEqual(-Selva.DeckSkirtDepth, near.min.y, 0.02f);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Towers_KeepTheTempleAndWheelInView()
        {
            // No tower trunk in the sightline corridor to the temple, and no canopy panel between the player's eyes and the
            // calendar wheel (its disc and a degree round it).
            for (int i = 0; i < Selva.CeibaCount; i++)
                Assert.GreaterOrEqual(Mathf.Abs(Selva.Ceiba(i).Azimuth), Selva.CorridorHalfAngle + 10f, $"tower {i}");
            Transform world = OpenWorld(out Scene scene);
            try
            {
                var eye = new Vector3(0f, 1.65f, 0f);
                Vector3 toWheel = Selva.CrownPosition - eye;
                float wheelHalfAngle = Mathf.Atan2(9f, toWheel.magnitude) * Mathf.Rad2Deg + 1f;
                foreach (string canopy in new[] { "Ceibas/CanopiesA", "Ceibas/CanopiesB" })
                {
                    Transform piece = world.Find(canopy);
                    Assert.IsNotNull(piece, canopy);
                    Mesh mesh = piece.GetComponent<MeshFilter>().sharedMesh;
                    var vertices = new List<Vector3>();
                    mesh.GetVertices(vertices);
                    Assert.IsNotEmpty(vertices, canopy);
                    foreach (Vector3 v in vertices)
                    {
                        Vector3 toPanel = piece.TransformPoint(v) - eye;
                        Assert.Greater(Vector3.Angle(toPanel, toWheel), wheelHalfAngle, $"{canopy} hides the wheel at {piece.TransformPoint(v)}");
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Heliconias_CarryTheirPitchClass_CLeftBRight()
        {
            // GM-19/GM-20: each heliconia copy's vertices carry its pitch class's channel; C on the left, B on the right.
            Transform world = OpenWorld(out Scene scene);
            try
            {
                Transform front = world.Find("Foliage/HeliconiasFront");
                Mesh mesh = front.GetComponent<MeshFilter>().sharedMesh;
                var channels = new List<Vector2>();
                mesh.GetUVs(3, channels);
                Vector3[] vertices = mesh.vertices;
                var sums = new float[12];
                var counts = new int[12];
                for (int v = 0; v < vertices.Length; v++)
                {
                    int pc = Mathf.RoundToInt(channels[v].x) - 8;
                    Assert.That(pc, Is.InRange(0, 11), "a pitch-class channel");
                    sums[pc] += front.TransformPoint(vertices[v]).x;
                    counts[pc]++;
                }

                for (int pc = 1; pc < 12; pc++)
                {
                    Assert.Greater(counts[pc], 0);
                    Assert.Greater(sums[pc] / counts[pc], sums[pc - 1] / counts[pc - 1], $"pitch class {pc} right of {pc - 1}");
                }

                Assert.AreEqual("AR_Heliconia", front.GetComponent<MeshRenderer>().sharedMaterial.name);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void SodiumLights_AtEveryBollard_AllBaked()
        {
            Transform world = OpenWorld(out Scene scene);
            try
            {
                var sodium = new List<Light>();
                foreach (Light light in world.GetComponentsInChildren<Light>(true))
                {
                    Assert.AreEqual(LightmapBakeType.Baked, light.lightmapBakeType, light.name);
                    if (light.name.StartsWith("Sodium")) sodium.Add(light);
                }

                Assert.AreEqual(Selva.BollardAzimuths.Length, sodium.Count);
                for (int i = 0; i < sodium.Count; i++)
                {
                    Vector3 bollard = Selva.Bollard(i).Position;
                    Vector3 light = sodium[i].transform.position;
                    Assert.Less(Vector2.Distance(new Vector2(bollard.x, bollard.z), new Vector2(light.x, light.z)), 0.01f, sodium[i].name);
                    Assert.AreEqual(Selva.BollardLampHeight, light.y, 0.02f, $"{sodium[i].name} at its lens, the demo's lamp height");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void EveryWorldMaterial_HasASupportedShader()
        {
            Transform world = OpenWorld(out Scene scene);
            try
            {
                foreach (Renderer renderer in world.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        Assert.IsNotNull(material, renderer.name);
                        Assert.IsTrue(material.shader.isSupported, $"{renderer.name}: {material.shader.name}");
                        Assert.AreNotEqual("Hidden/InternalErrorShader", material.shader.name, renderer.name);
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Lightmaps_BakedFromTheCurrentWorld()
        {
            Scene previous = SceneManager.GetActiveScene();
            OpenWorld(out Scene scene);
            try
            {
                SceneManager.SetActiveScene(scene);
                Assert.IsFalse(SelvaLighting.IsStale(scene),
                    "Scenario_Selva's lightmaps are stale: run Tools/NeonMarimba/Setup/Bake Selva Lighting");
            }
            finally
            {
                if (previous.IsValid()) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    /// <summary>XR-06: nothing in view turns faster than 2°/s — the calendar wheel at any Surge level, the lasers' sweep.</summary>
    public class ComfortAuditTests
    {
        static SelvaConfig Config => AssetDatabase.LoadAssetAtPath<SelvaConfig>("Assets/Config/SelvaConfig.asset");

        [Test]
        public void CalendarWheel_NeverOver2DegreesPerSecond()
        {
            SelvaConfig config = Config;
            Assert.LessOrEqual(config.MaxSpinSpeed, 2f);
            var state = new CalendarSpinState();
            for (float envelope = -0.5f; envelope <= 1.5f; envelope += 0.05f)
            {
                float speed = CalendarSpinState.Speed(config.CalendarIdleSpeed, config.CalendarSurgeSpeed, config.MaxSpinSpeed, envelope);
                Assert.LessOrEqual(speed, 2f + 1e-5f, $"envelope {envelope}");
                Assert.GreaterOrEqual(speed, 0f);
                float numbers = state.NumbersAngle, days = state.DaysAngle;
                state.Step(1f, speed);
                Assert.AreEqual(speed, Mathf.DeltaAngle(numbers, state.NumbersAngle), 1e-3f);
                Assert.AreEqual(-speed * 13f / 20f, Mathf.DeltaAngle(days, state.DaysAngle), 1e-3f, "the day ring turns back, 13/20 as fast");
            }
        }

        [Test]
        public void Lasers_SweepUnder2DegreesPerSecond()
        {
            SelvaConfig config = Config;
            float peak = 2f * Mathf.PI * config.LaserSweepDegrees * config.LaserSweepHz;
            Assert.LessOrEqual(peak, 2f, "a sinusoid's peak angular speed: 2π × amplitude × frequency");
        }

        /// <summary>Phase 12 (XR-06): every sweep actually in the shipped scenes, as configured on its component.</summary>
        [Test]
        public void EverySweepInTheScenes_Under2DegreesPerSecond()
        {
            int sweeps = 0;
            foreach (string path in new[] { "Assets/Scenes/Bootstrap.unity", "Assets/Scenes/Scenario_Selva.unity" })
            {
                Scene previous = SceneManager.GetActiveScene();
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        foreach (Scenarios.Common.SinusoidSweep sweep in root.GetComponentsInChildren<Scenarios.Common.SinusoidSweep>(true))
                        {
                            var serialized = new SerializedObject(sweep);
                            float amplitude = serialized.FindProperty("_amplitudeDegrees").floatValue;
                            float hz = serialized.FindProperty("_frequencyHz").floatValue;
                            Assert.LessOrEqual(2f * Mathf.PI * Mathf.Abs(amplitude) * hz, 2f, $"{path}: {sweep.name}");
                            sweeps++;
                        }

                        Assert.IsEmpty(root.GetComponentsInChildren<Scenarios.Abyss.Orbit>(true), $"{path}: no orbits ship");
                    }
                }
                finally
                {
                    if (previous.IsValid()) SceneManager.SetActiveScene(previous);
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            Assert.Greater(sweeps, 0, "the lasers are found");
        }

        /// <summary>Phase 12 (v1.1 comfort audit): no shipped material scrolls its pattern (a band speed of 0).</summary>
        [Test]
        public void NoShippedMaterialScrolls()
        {
            foreach (string path in new[] { "Assets/Scenes/Bootstrap.unity", "Assets/Scenes/Scenario_Selva.unity" })
            {
                foreach (string dependency in AssetDatabase.GetDependencies(path, true))
                {
                    var material = AssetDatabase.LoadAssetAtPath<Material>(dependency);
                    if (material == null || !material.HasProperty("_BandSpeed")) continue;

                    Assert.AreEqual(0f, material.GetFloat("_BandSpeed"), $"{dependency} scrolls");
                }
            }
        }

        /// <summary>
        /// Phase 12 (PERF-03, GM-15): the far ceibas are impostor cards 30–73 m out (FarCeibasAndDrones_InTheirShells keeps
        /// them there), and a card spans more than 10° both ways, so NM_Impostor lights it only through the flash-limited
        /// channels; the understory turns to LOD1 at 12 m.
        /// </summary>
        [Test]
        public void FarCeibaCards_SafeChannelsOnly_UnderstoryLod1At12m()
        {
            string shader = System.IO.File.ReadAllText("Assets/Shaders/NM_Impostor.shader");
            StringAssert.Contains("NM_SafeChannelBoost", shader);
            StringAssert.DoesNotContain("_NM_Channels[", shader, "no raw channel reads");
            StringAssert.DoesNotContain("_NM_LaneEnergy", shader, "no raw lane reads");
            Assert.AreEqual(12f, Config.UnderstoryLod1Radius);
        }

        /// <summary>Phase 12 (XR-03, UI-01, XR-08): a 45° snap turn; menus between 1 and 2 m; every fade at most 0.4 s.</summary>
        [Test]
        public void SnapTurnMenuDistancesAndFades()
        {
            var comfort = AssetDatabase.LoadAssetAtPath<ComfortConfig>("Assets/Config/ComfortConfig.asset");
            var ui = AssetDatabase.LoadAssetAtPath<UIConfig>("Assets/Config/UIConfig.asset");
            Assert.AreEqual(45f, comfort.SnapTurnDegrees);

            // The reach panels (the height setup's plate, the RESONADOR, the looper console) stand at arm's length on purpose.
            float[] menus = { ui.SafetyDistance, ui.HeightSetupDistance, ui.SelectDistance, ui.PauseDistance, ui.NoticeDistance, ui.TitleCardDistance };
            foreach (float distance in menus) Assert.That(distance, Is.InRange(1f, 2f));

            float[] fades = { comfort.SceneFadeOutSeconds, comfort.SceneFadeInSeconds, ui.NoticeFadeSeconds, ui.TitleCardFadeSeconds };
            foreach (float fade in fades) Assert.That(fade, Is.InRange(0f, 0.4f));
        }
    }
}
