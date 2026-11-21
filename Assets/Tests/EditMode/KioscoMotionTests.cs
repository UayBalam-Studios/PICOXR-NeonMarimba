using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.Kiosco;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools.Constraints; // AllocatingGCMemory()
using Is = UnityEngine.TestTools.Constraints.Is;
using Layout = UayBalam.NeonMarimba.Scenarios.Kiosco.KioscoLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// The plaza in motion (PRD GM-35, XR-06, AUD-03; the Kiosco feature, part 3): nothing within 2.5 m of the player moves,
    /// the vane sweeps under 2°/s, the flowers open within 8 cm on their pitch classes, the castillo's pinwheels stay small in
    /// view, the globos and sparks drift, the castillo's Surge, Idle's fog and mist, and the plaza's bed.
    /// </summary>
    public class KioscoMotionTests
    {
        static KioscoConfig Config => AssetDatabase.LoadAssetAtPath<KioscoConfig>(SetupKiosco.KioscoConfigPath);

        static Material Material(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>(SelvaMaterials.MaterialPath(KioscoWorldBuilder.Area, name));

        static float Horizontal(Vector3 p) => new Vector2(p.x, p.z).magnitude;

        static T Serialized<T>(Object target, string field, System.Func<SerializedProperty, T> read) =>
            read(new SerializedObject(target).FindProperty(field));

        static void WithWorld(System.Action<Transform> check)
        {
            Scene scene = EditorSceneManager.OpenScene(SetupKiosco.KioscoScenePath, OpenSceneMode.Additive);
            try
            {
                Transform world = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                    world = world != null ? world : root.transform.Find(SetupKiosco.WorldRoot);
                Assert.IsNotNull(world, "Scenario_Kiosco has its World");
                check(world);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void NothingNearThePlayerMoves_VaneUnder2DegreesPerSecond_FlowersWithin8cm()
        {
            WithWorld(world =>
            {
                int sweeps = 0;
                foreach (SinusoidSweep sweep in world.GetComponentsInChildren<SinusoidSweep>(true))
                {
                    float degrees = Serialized(sweep, "_amplitudeDegrees", p => p.floatValue);
                    float hz = Serialized(sweep, "_frequencyHz", p => p.floatValue);
                    Assert.LessOrEqual(MotionCurves.PeakSpeed(MotionCurves.Wave.Sine, degrees, hz), 2f, $"{sweep.name}: XR-06");
                    // The vane turns 11 m over the player's head: far from the eyes, though straight above them.
                    Assert.Greater(Vector3.Distance(sweep.transform.position, new Vector3(0f, 1.6f, 0f)), Layout.StillRadius, sweep.name);
                    sweeps++;
                }

                Assert.AreEqual(1, sweeps, "the vane");

                var motion = new List<Vector2>();
                foreach (Renderer renderer in world.GetComponentsInChildren<Renderer>(true))
                {
                    Material material = renderer.sharedMaterial;
                    if (material == null) continue;
                    if (material.IsKeywordEnabled("_NM_REACT"))
                    {
                        Assert.LessOrEqual(material.GetFloat("_ReactAmplitude"), SelvaMaterials.MaxReactAmplitude, $"{material.name}: XR-06");
                        Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                        Vector3[] vertices = mesh.vertices;
                        mesh.GetUVs(2, motion);
                        for (int i = 0; i < motion.Count; i++)
                        {
                            if (Mathf.Abs(motion[i].x) < 1e-3f) continue;
                            float distance = Horizontal(renderer.transform.TransformPoint(vertices[i])) - material.GetFloat("_ReactAmplitude");
                            Assert.Greater(distance, Layout.StillRadius, $"{renderer.name} moves within 2.5 m");
                        }

                        continue;
                    }

                    bool drifts = material.HasProperty("_Drift") && material.GetVector("_Drift").y > 0f;
                    bool castillo = renderer.GetComponentInParent<CastilloSurge>() != null;
                    if (!drifts && !castillo) continue;
                    // Vertex by vertex: the globos and the mist ring the player, so their bounds hold the player's axis.
                    float reach = drifts ? material.GetVector("_Drift").z : 0f;
                    float nearest = float.MaxValue;
                    foreach (Vector3 v in renderer.GetComponent<MeshFilter>().sharedMesh.vertices)
                        nearest = Mathf.Min(nearest, Horizontal(renderer.transform.TransformPoint(v)));
                    Assert.Greater(nearest - reach, Layout.StillRadius, $"{renderer.name} moves within 2.5 m");
                }
            });
        }

        [Test]
        public void CastilloWheels_SmallInView_FromTheBandstand()
        {
            // GM-35: the pinwheels spin as fireworks do; XR-06's audit takes them by their size in view, ≤ 6° each from the
            // player's eyes on the bandstand (the largest is under 6° from its pivot, from the realism feature's spot 1.5 m toward the
            // cathedral), where its 2°/s is for set pieces that fill the view.
            Vector3 eye = Layout.PlayerSpot + Vector3.up * 1.6f;
            float largest = 0f;
            for (int k = 0; k < Layout.CastilloWheels.Length; k++)
            {
                Vector3 centre = Layout.CastilloBase + Vector3.up * Layout.CastilloWheels[k].x;
                float degrees = 2f * Mathf.Atan(Layout.CastilloWheels[k].y / Vector3.Distance(eye, centre)) * Mathf.Rad2Deg;
                Assert.LessOrEqual(degrees, 6f, $"wheel {k + 1}");
                largest = Mathf.Max(largest, degrees);
            }

            Assert.Greater(largest, 4f, "the bottom wheel is about 5° across");
        }

        [Test]
        public void Flowers_OpenOnTheirPitchClass_TipsMost_TowardTheMiddle()
        {
            Material garland = Material("AR_KioscoGarland");
            Assert.IsTrue(garland.IsKeywordEnabled("_NM_REACT"));
            Assert.AreEqual((float)ReactMode.Pump, garland.GetFloat("_ReactMode"));
            Assert.AreEqual((float)StrikeMatch.PerVertex, garland.GetFloat("_ReactMatch"), "each flower answers its own pitch class");
            Assert.AreEqual(1f, garland.GetFloat("_ReactVertexAxis"), "along TEXCOORD3.zw");
            Assert.AreEqual(Config.FlowerOpen, garland.GetFloat("_ReactAmplitude"), 1e-6f);

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", "KioscoGarland_Flowers"));
            Vector3[] vertices = mesh.vertices;
            var motion = new List<Vector2>();
            var channels = new List<Vector4>();
            mesh.GetUVs(2, motion);
            mesh.GetUVs(3, channels);
            Assert.AreEqual(vertices.Length, motion.Count, "every petal has its weight");
            float heart = 1f, tip = 0f;
            for (int i = 0; i < vertices.Length; i++)
            {
                Assert.That(motion[i].x, Is.InRange(0f, 1f));
                heart = Mathf.Min(heart, motion[i].x);
                tip = Mathf.Max(tip, motion[i].x);
                int pc = Mathf.RoundToInt(channels[i].x) - ChannelState.PitchClassStart;
                Vector3 flower = Layout.Flower(pc);
                Vector2 inward = new Vector2(-flower.x, -flower.z).normalized;
                Assert.AreEqual(inward.x, channels[i].z, 1e-3f);
                Assert.AreEqual(inward.y, channels[i].w, 1e-3f);
            }

            Assert.Less(heart, 0.2f, "the heart stays");
            Assert.Greater(tip, 0.95f, "the tips open fully");
        }

        [Test]
        public void Castillo_WheelsLightBottomUp_CrownFliesAndBursts_ThenRests()
        {
            KioscoConfig c = Config;
            Assert.AreEqual(0f, CastilloModel.WheelOn(c, 0, -1f), "at rest");
            Assert.AreEqual(c.WheelIdleSpin, CastilloModel.WheelSpin(c, 0, -1f), 1e-6f, "turning slowly at rest");
            Assert.AreEqual(-c.WheelIdleSpin, CastilloModel.WheelSpin(c, 1, -1f), 1e-6f, "the next the other way");
            for (int k = 0; k < Layout.CastilloWheels.Length - 1; k++)
            {
                float t = c.WheelStagger * k + 0.5f * c.WheelLightUp;
                Assert.Greater(CastilloModel.WheelOn(c, k, t), CastilloModel.WheelOn(c, k + 1, t), $"wheel {k + 1} lights before {k + 2}");
            }

            Assert.AreEqual(1f, CastilloModel.WheelOn(c, 4, 5f), 1e-5f, "all lit");
            Assert.AreEqual(c.WheelSurgeGlow, CastilloModel.WheelGlow(c, 2, 5f), 1e-4f);
            Assert.AreEqual(0f, CastilloModel.WheelOn(c, 2, c.WheelFadeEnd + 0.1f), "dark again");
            Assert.AreEqual(0f, CastilloModel.CrownHeight(c, c.CrownRiseStart - 0.1f), 1e-5f);
            Assert.AreEqual(c.CrownRise, CastilloModel.CrownHeight(c, c.CrownRiseEnd), 1e-4f, "flown");
            Assert.AreEqual(0f, CastilloModel.CrownHeight(c, c.CrownEnd + 0.1f), "back on its tower");
            Assert.Less(CastilloModel.BurstSize(c, c.CrownRiseEnd - 0.1f), 0.05f, "no burst before the top");
            Assert.Greater(CastilloModel.BurstSize(c, c.CrownRiseEnd + 1f), CastilloModel.BurstSize(c, c.CrownRiseEnd + 0.2f), "it grows");
            Assert.Greater(CastilloModel.BurstGlow(c, c.CrownRiseEnd + 0.2f), CastilloModel.BurstGlow(c, c.CrownRiseEnd + 2f), "and fades");
            Assert.AreEqual(0f, CastilloModel.BurstGlow(c, c.CrownRiseEnd + c.BurstSeconds + 0.1f));
            Assert.LessOrEqual(CastilloModel.Length(c), 10f);

            float sum = 0f;
            Assert.That(() =>
            {
                for (int i = 0; i < 100; i++)
                {
                    float s = i * 0.1f;
                    sum += CastilloModel.WheelSpin(c, i % 5, s) + CastilloModel.CrownHeight(c, s) + CastilloModel.BurstSize(c, s);
                }
            }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Castillo_SurgeWired_SparksBurstAndGlobosOnlyInTheSurge()
        {
            WithWorld(world =>
            {
                var surge = world.Find("Castillo").GetComponent<CastilloSurge>();
                Assert.IsNotNull(surge, "the castillo's Surge");
                Assert.AreEqual(Layout.CastilloWheels.Length, Serialized(surge, "_wheels", p => p.arraySize));
                Assert.IsNotNull(Serialized(surge, "_crown", p => p.objectReferenceValue));
                Assert.IsNotNull(Serialized(surge, "_burst", p => p.objectReferenceValue));
                Assert.AreEqual(3, Serialized(surge, "_renderers", p => p.arraySize), "the wheels' sparks, the burst and the Surge's globos");
                foreach (string name in new[] { "Castillo/KioscoCastillo_Sparks", "Castillo/BurstPivot/KioscoCastillo_Burst",
                             "Motion/KioscoMotion_GlobosSurge" })
                    Assert.IsFalse(world.Find(name).GetComponent<MeshRenderer>().enabled, $"{name} waits for the Surge");
                Assert.AreEqual(1f, Material("AR_KioscoSparks").GetFloat("_SurgeDrive"));
                Assert.AreEqual(1f, Material("AR_KioscoGlobosSurge").GetFloat("_SurgeDrive"));
            });
        }

        [Test]
        public void Drift_GlobosRise_SparksFall_MeshesFillTheirHeight()
        {
            KioscoConfig config = Config;
            Assert.Less(config.SparksDrift.x, 0f, "the sparks fall");
            Assert.Less(ReactiveEmissionModel.DriftOffset(0.2f, 0.5f, 1f, config.SparksDrift.x, config.SparksDrift.y), 0f, "down");
            Assert.Greater(ReactiveEmissionModel.DriftOffset(0.2f, 0.5f, 1f, config.GlobosDrift.x, config.GlobosDrift.y), 0f, "up");
            foreach ((string module, string material, Vector3 drift) in new[]
                     {
                         ("KioscoMotion_Globos", "AR_KioscoGlobos", config.GlobosDrift),
                         ("KioscoMotion_GlobosSurge", "AR_KioscoGlobosSurge", config.GlobosSurgeDrift),
                         ("KioscoCastillo_Sparks", "AR_KioscoSparks", config.SparksDrift),
                     })
            {
                Assert.AreEqual((Vector4)drift, Material(material).GetVector("_Drift"), material);
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", module));
                Assert.That(mesh.bounds.size.y, Is.InRange(0.85f * drift.y, drift.y + 20f), $"{module} fills the height it drifts through");
                var uv = new List<Vector2>();
                mesh.GetUVs(0, uv);
                foreach (Vector2 seed in uv) Assert.That(seed.x, Is.InRange(0f, 1f), $"{module}: phases");
            }
        }

        [Test]
        public void Idle_FogClosesIn_MistThickens_OtherWorldsUnchanged()
        {
            WorldLook plaza = Config.Look;
            Assert.IsTrue(plaza.HasIdleFog);
            Vector4 awake = ReactiveGlobalsWriter.Fog(plaza, Color.black, 0f);
            Vector4 idle = ReactiveGlobalsWriter.Fog(plaza, Color.black, 1f);
            Assert.AreEqual(Config.FogDensity, awake.w, 1e-6f);
            Assert.AreEqual(Config.IdleFogDensity, idle.w, 1e-6f, "the mist closes in");
            Assert.Greater(idle.w, 2f * awake.w);
            Color idleColour = Config.IdleFogColor.linear;
            Assert.AreEqual(idleColour.b, idle.z, 1e-4f, "a lamplit grey-violet");

            Material mist = Material("AR_KioscoMist");
            Assert.AreEqual(ChannelState.Idle, mist.GetFloat("_Channel"), "the mist on the Idle channel");
            Assert.Greater(mist.GetFloat("_ChannelGain"), 0f);

            foreach (string path in new[] { "Assets/Config/SelvaConfig.asset", SetupPhase14.PakalConfigPath })
            {
                Assert.IsTrue(WorldLook.TryRead(AssetDatabase.LoadAssetAtPath<ScriptableObject>(path), out WorldLook look), path);
                Assert.IsFalse(look.HasIdleFog, $"{path}: Idle leaves the fog as it is");
                Assert.AreEqual(ReactiveGlobalsWriter.Fog(look, Color.gray, 0f), ReactiveGlobalsWriter.Fog(look, Color.gray, 1f), path);
            }
        }

        [Test]
        public void PlazaBed_Unpitched_IsTheKioscosAmbience()
        {
            float[] loop = KioscoBedGenerator.Render();
            Assert.AreEqual(KioscoBedGenerator.LoopSeconds * KioscoBedGenerator.SampleRate, loop.Length, 0.01f * KioscoBedGenerator.SampleRate);
            float peak = 0f;
            foreach (float s in loop) peak = Mathf.Max(peak, Mathf.Abs(s));
            Assert.AreEqual(-12f, 20f * Mathf.Log10(peak), 0.1f);
            Assert.Less(Mathf.Abs(loop[loop.Length - 1] - loop[0]), 0.02f, "the loop's seam");
            BedSpectrum.AssertUnpitched(loop, KioscoBedGenerator.SampleRate);

            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>("Assets/Config/ScenarioCatalog.asset");
            Assert.AreEqual(KioscoBedGenerator.Path, AssetDatabase.GetAssetPath(catalog.Get(ScenarioId.Kiosco).AmbienceClip),
                "AUD-03: the plaza's own bed");
        }
    }
}
