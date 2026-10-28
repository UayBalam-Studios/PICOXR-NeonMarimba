using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.Pakal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools.Constraints; // AllocatingGCMemory()
using Is = UnityEngine.TestTools.Constraints.Is;
using Layout = UayBalam.NeonMarimba.Scenarios.Pakal.PakalLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// The crypt in motion (PRD GM-30, XR-06, TECH-10; Phase 16): its sweeps under 2°/s, its bodies within 8 cm, nothing within
    /// 2.5 m of the player moving, the lords' cones pumping on their channels toward the vault's middle, the drift, the
    /// Ascension Surge, Idle and the console's screens, as built in Scenario_Pakal.
    /// </summary>
    public class PakalMotionTests
    {
        const string ScenePath = "Assets/Scenes/Scenario_Pakal.unity";
        const string TablePath = "Assets/Config/ReactiveMaterialTable.asset";

        static PakalConfig Config => AssetDatabase.LoadAssetAtPath<PakalConfig>(SetupPhase14.PakalConfigPath);

        static Material Material(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>(SelvaMaterials.MaterialPath(PakalWorldBuilder.Area, name));

        static float Horizontal(Vector3 p) => new Vector2(p.x, p.z).magnitude;

        static T Serialized<T>(Object target, string field, System.Func<SerializedProperty, T> read) =>
            read(new SerializedObject(target).FindProperty(field));

        static void WithWorld(System.Action<Transform> check)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                Transform world = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                    world = world != null ? world : root.transform.Find(SetupPhase15.WorldRoot);
                Assert.IsNotNull(world, "Scenario_Pakal has its World");
                check(world);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Sweeps_Under2DegreesPerSecond_BodiesWithin8cm_NothingNearThePlayerMoves()
        {
            WithWorld(world =>
            {
                int sweeps = 0, slides = 0;
                foreach (SinusoidSweep sweep in world.GetComponentsInChildren<SinusoidSweep>(true))
                {
                    float degrees = Serialized(sweep, "_amplitudeDegrees", p => p.floatValue);
                    float hz = Serialized(sweep, "_frequencyHz", p => p.floatValue);
                    Assert.LessOrEqual(MotionCurves.PeakSpeed(MotionCurves.Wave.Sine, degrees, hz), 2f, $"{sweep.name}: XR-06");
                    Assert.Greater(Horizontal(sweep.transform.position), Layout.StillRadius, $"{sweep.name} sweeps near the player");
                    sweeps++;
                }

                foreach (SinusoidSlide slide in world.GetComponentsInChildren<SinusoidSlide>(true))
                {
                    float amplitude = Serialized(slide, "_amplitude", p => p.floatValue);
                    float hz = Serialized(slide, "_frequencyHz", p => p.floatValue);
                    var wave = (MotionCurves.Wave)Serialized(slide, "_wave", p => p.enumValueIndex);
                    Assert.Greater(Horizontal(slide.transform.position) - amplitude, Layout.StillRadius, $"{slide.name} slides near the player");
                    Assert.LessOrEqual(MotionCurves.PeakSpeed(wave, amplitude, hz), 0.8f, $"{slide.name}: slow");
                    // A body (anything lit, not an additive light) moves no more than XR-06's 8 cm; the scans are light.
                    bool light = true;
                    foreach (Renderer renderer in slide.GetComponentsInChildren<Renderer>(true))
                        light &= renderer.sharedMaterial.shader.name == "NeonMarimba/NM_Glow";
                    if (slide.name == "MaskPivot" || !light)
                        Assert.LessOrEqual(MotionCurves.Reach(amplitude), SelvaMaterials.MaxReactAmplitude, $"{slide.name}: XR-06");
                    slides++;
                }

                Assert.AreEqual(2, sweeps, "the mask's sway and the scanner");
                Assert.AreEqual(3, slides, "the mask's float, the scan sheet and the bust's ring");

                var motion = new List<Vector2>();
                foreach (Renderer renderer in world.GetComponentsInChildren<Renderer>(true))
                {
                    Material material = renderer.sharedMaterial;
                    if (material == null) continue;
                    if (material.IsKeywordEnabled("_NM_REACT"))
                    {
                        // Audio motion moves only the vertices Blender's Motion weights (the lords' cones).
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

                    bool moves = material.HasProperty("_Drift") && material.GetVector("_Drift").y > 0f ||
                                 renderer.GetComponentInParent<StairAscent>() != null;
                    if (!moves) continue;
                    Bounds bounds = renderer.bounds;
                    Vector3 nearest = bounds.ClosestPoint(new Vector3(0f, bounds.center.y, 0f));
                    float reach = material.HasProperty("_Drift") ? material.GetVector("_Drift").z : 0f;
                    Assert.Greater(Horizontal(nearest) - reach, Layout.StillRadius, $"{renderer.name} moves within 2.5 m");
                }
            });
        }

        [Test]
        public void Mask_FloatsSwaysAndBreathes_AsTheStandalone()
        {
            PakalConfig config = Config;
            Assert.AreEqual(0.08f, config.MaskFloat, 1e-4f, "crypt.js: 0.08 sin 0.6t");
            Assert.AreEqual(0.6f / (2f * Mathf.PI), config.MaskFloatHz, 1e-3f);
            Assert.AreEqual(0.07f * Mathf.Rad2Deg, config.MaskSwayDegrees, 0.05f, "crypt.js: 0.07 rad");
            Assert.AreEqual(0.23f / (2f * Mathf.PI), config.MaskSwayHz, 1e-3f);
            Assert.AreEqual(6f, config.ScannerSweepDegrees, "GM-30: the standalone's ±13.8° cut to ±6°");
            Assert.AreEqual(0.05f, config.ScannerSweepHz);
            WithWorld(world =>
            {
                Transform pivot = world.Find("Mask/MaskPivot");
                Assert.IsNotNull(pivot);
                Assert.AreEqual(Layout.MaskPosition.y, pivot.localPosition.y, 0.01f);
                foreach (string part in new[] { "PakalMask_Tiles", "PakalMask_Accents", "PakalMask_Holo" })
                    Assert.IsNotNull(pivot.Find(part), part);
                IdleScaleBreath breath = pivot.GetComponent<IdleScaleBreath>();
                Assert.IsNotNull(breath, "GM-30 Idle: the mask breathes");
                Assert.AreEqual(1.03f, Serialized(breath, "_maxScale", p => p.floatValue), 1e-4f, "3 %");
                Assert.AreEqual(8f, Serialized(breath, "_period", p => p.floatValue), 1e-4f, "over 8 s");
                Assert.IsNotNull(world.Find("Scaffold/ScannerPivot").GetComponent<SinusoidSweep>(), "the scanner sweeps");

                // The shell (onset) and the spools (click) share one material, their channels per vertex (PERF-07).
                var accents = pivot.Find("PakalMask_Accents").GetComponent<MeshFilter>().sharedMesh;
                var channels = new List<Vector2>();
                accents.GetUVs(1, channels);
                var found = new HashSet<int>();
                foreach (Vector2 c in channels) found.Add(Mathf.RoundToInt(c.x));
                CollectionAssert.AreEquivalent(new[] { ChannelState.BandClick, ChannelState.Onset }, found);
                Assert.AreEqual(1f, Material("AR_PakalMaskAccents").GetFloat("_VertexChannel"));
            });
        }

        [Test]
        public void LordCones_PumpOnTheirLordsChannel_TowardTheMiddle()
        {
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            var motion = new List<Vector2>();
            var channels = new List<Vector4>();
            int cones = 0;
            foreach (string group in new[] { "A", "B", "C" })
            {
                Material material = Material($"AR_PakalLords{group}");
                Assert.IsTrue(material.IsKeywordEnabled("_NM_REACT"), material.name);
                Assert.AreEqual((float)ReactMode.Pump, material.GetFloat("_ReactMode"));
                Assert.AreEqual((float)StrikeMatch.PerVertexOrAny, material.GetFloat("_ReactMatch"));
                Assert.AreEqual(1f, material.GetFloat("_ReactVertexAxis"));
                Assert.LessOrEqual(material.GetFloat("_ReactAmplitude"), 0.03f, "XR-06: woofer cones 3 cm");

                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Pakal", $"PakalLords_Lords{group}"));
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord3), $"{mesh.name}: Unity's TEXCOORD3");
                Vector3[] vertices = mesh.vertices;
                mesh.GetUVs(2, motion);
                mesh.GetUVs(3, channels);
                for (int i = 0; i < vertices.Length; i++)
                {
                    int lord = PakalWorldBuilder.NearestLord(vertices[i]);
                    Assert.IsTrue(table.TryGet($"AR_PakalLord{lord + 1}", out ReactiveMaterialTable.Entry row));
                    Assert.AreEqual(row.Channel, Mathf.RoundToInt(channels[i].x), $"{mesh.name} vertex {i}: G{lord + 1}'s channel");
                    if (motion[i].x < 0.5f) continue;
                    cones++;
                    var axis = new Vector2(channels[i].z, channels[i].w);
                    Vector2 toMiddle = lord < 8 ? new Vector2(-Mathf.Sign(vertices[i].x), 0f) : new Vector2(0f, 1f);
                    Assert.Greater(Vector2.Dot(axis, toMiddle), 0.99f, $"{mesh.name}: G{lord + 1}'s cones pump toward the middle");
                }
            }

            Assert.Greater(cones, 0, "the cones carry Blender's Motion");
        }

        [Test]
        public void ResolveMatch_PerVertexOrAny_LordsOnRmsOnsetHarmonyAnswerEveryStrike()
        {
            void Check(int match, Vector2 data, int kind, float value)
            {
                ReactiveEmissionModel.ResolveMatch(match, 0f, data, out int resolved, out float resolvedValue);
                Assert.AreEqual(kind, resolved, $"{match} {data}");
                Assert.AreEqual(value, resolvedValue, 1e-6f, $"{match} {data}");
            }

            const int perVertex = ReactiveEmissionModel.MatchPerVertex, orAny = ReactiveEmissionModel.MatchPerVertexOrAny;
            foreach (int match in new[] { perVertex, orAny })
            {
                Check(match, new Vector2(ChannelState.BandMid, 0f), ReactiveEmissionModel.MatchBand, ChannelState.BandMid);
                Check(match, new Vector2(ChannelState.PitchClassStart + 7, 0f), ReactiveEmissionModel.MatchPitchClass, 7f);
                Check(match, new Vector2(0f, 64f), ReactiveEmissionModel.MatchNote, 64f);
            }

            foreach (int channel in new[] { ChannelState.Rms, ChannelState.Onset, ChannelState.Harmony })
            {
                Check(perVertex, new Vector2(channel, 0f), ReactiveEmissionModel.MatchNone, -1f);
                Check(orAny, new Vector2(channel, 0f), ReactiveEmissionModel.MatchAny, 0f);
            }

            Check(ReactiveEmissionModel.MatchBand, new Vector2(ChannelState.Rms, 0f), ReactiveEmissionModel.MatchBand, 0f);
        }

        [Test]
        public void Drift_RisesWrapsAndFades_MeshesFillTheirHeight()
        {
            const float speed = 0.18f, height = 9f;
            Assert.AreEqual(0.25f * height, ReactiveEmissionModel.DriftHeight(0.25f, 0.5f, 0f, speed, height), 1e-4f, "at rest: its phase");
            Assert.AreEqual(0.25f * height + speed, ReactiveEmissionModel.DriftHeight(0.25f, 0.5f, 1f, speed, height), 1e-4f, "rises");
            for (float t = 0f; t < 200f; t += 0.37f)
                Assert.That(ReactiveEmissionModel.DriftHeight(0.9f, 1f, t, speed, height), Is.InRange(0f, height), "wraps");
            Assert.AreEqual(0f, ReactiveEmissionModel.DriftFade(0f, height), 1e-6f);
            Assert.AreEqual(1f, ReactiveEmissionModel.DriftFade(0.5f * height, height), 1e-6f);
            Assert.AreEqual(0f, ReactiveEmissionModel.DriftFade(height, height), 1e-6f);
            Assert.LessOrEqual(ReactiveEmissionModel.DriftSway(0.3f, 12f, 0.35f).magnitude, 0.35f * Mathf.Sqrt(2f) + 1e-5f);

            PakalConfig config = Config;
            foreach ((string module, string material, Vector3 drift) in new[]
                     {
                         ("PakalMotion_Motes", "AR_PakalMotes", config.MotesDrift), ("PakalMotion_Smoke", "AR_PakalSmoke", config.SmokeDrift),
                     })
            {
                Assert.AreEqual((Vector4)drift, Material(material).GetVector("_Drift"), material);
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Pakal", module));
                Assert.That(mesh.bounds.size.y, Is.InRange(0.95f * drift.y, drift.y + 0.06f), $"{module} fills the height it drifts through");
                var uv = new List<Vector2>();
                mesh.GetUVs(0, uv);
                foreach (Vector2 seed in uv) Assert.That(seed.x, Is.InRange(0f, 1f), $"{module}: phases");
            }
        }

        [Test]
        public void Scope_TriggersOnARisingCrossing_FollowsThePeak_SilenceFlat_NoAllocations()
        {
            var trace = new ScopeTrace(1024, 0.6f, 0.05f);
            var samples = new float[trace.BlockLength];
            for (int n = 0; n < samples.Length; n++) samples[n] = 0.3f * Mathf.Sin(2f * Mathf.PI * (n + 100) / 256f);
            trace.Process(samples, samples.Length, 0.016f);
            Assert.AreEqual(0f, trace.Trace[0], 0.25f, "it starts at the crossing (its first point averages 1/64 of the window)");
            Assert.Greater(trace.Trace[2], trace.Trace[0], "rising");
            float peak = 0f;
            foreach (float v in trace.Trace) peak = Mathf.Max(peak, Mathf.Abs(v));
            Assert.AreEqual(1f, peak, 0.05f, "scaled to its peak");

            var silence = new float[trace.BlockLength];
            for (int frame = 0; frame < 300; frame++) trace.Process(silence, silence.Length, 0.016f);
            foreach (float v in trace.Trace) Assert.AreEqual(0f, v, 1e-6f, "silence draws a flat line");
            Assert.AreEqual(0.05f, trace.Peak, 1e-3f, "the gain falls back to its floor");
            Assert.That(() => trace.Process(samples, samples.Length, 0.016f), Is.Not.AllocatingGCMemory());
            Assert.That(() => { MotionCurves.Value(MotionCurves.Wave.Rise, 3f, 0.1f, 0f); }, Is.Not.AllocatingGCMemory());
            Assert.That(() => { AscentModel.Position(Vector3.zero, Vector3.one, 2f, 6.5f); }, Is.Not.AllocatingGCMemory());
            Assert.That(() => { ReactiveEmissionModel.DriftHeight(0.3f, 0.5f, 7f, 0.18f, 9f); }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Console_SpectrumInTheLordsColours_ScopeOnTheOtherScreen()
        {
            Material console = Material("AR_PakalConsole");
            Assert.IsTrue(console.IsKeywordEnabled("_NM_EQ"));
            Assert.AreEqual(1f, console.GetFloat("_EqPalette"));
            for (int bar = 0; bar < 6; bar++)
            {
                ColorUtility.TryParseHtmlString(Layout.LordColors[bar], out Color lord);
                Assert.Less(Vector4.Distance(lord, console.GetColor($"_EqColor{bar}")), 1e-4f, $"bar {bar}: G{bar + 1}'s colour");
            }

            Vector4 spectrum = console.GetVector("_EqRect"), scope = console.GetVector("_ScopeRect");
            Assert.AreEqual(0.5f, spectrum.y, 1e-6f);
            Assert.AreEqual(0.5f, scope.x, 1e-6f);
            Assert.AreEqual(1f, scope.y, 1e-6f);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Pakal", "PakalConsole_Console"));
            var uv = new List<Vector2>();
            mesh.GetUVs(0, uv);
            int left = 0, right = 0;
            foreach (Vector2 p in uv)
            {
                if (p.y < spectrum.z - 1e-4f || p.y > spectrum.w + 1e-4f) continue;
                if (p.x <= 0.5f + 1e-4f) left++;
                if (p.x >= 0.5f - 1e-4f) right++;
            }

            Assert.Greater(left, 0, "the spectrum's screen");
            Assert.Greater(right, 0, "the scope's screen");
            WithWorld(world => Assert.IsNotNull(world.GetComponent<ScopeFeed>(), "the scope's feed"));
            Assert.AreEqual(64, ScopeTrace.Points, "NM_SCOPE_POINTS");
        }

        [Test]
        public void Ascension_FloodsTheLidAndRings_BeamsAndColumnOnlyInTheSurge()
        {
            Assert.AreEqual(Vector4.one, Material("AR_PakalLid").GetVector("_SurgeFlood"), "the lid's four zones");
            foreach (string group in new[] { "A", "B", "C" })
                Assert.AreEqual(new Vector4(1f, 1f, 1f, 0f), Material($"AR_PakalLords{group}").GetVector("_SurgeFlood"), "the lords' rings");
            Assert.Greater(Material("AR_PakalHolo").GetFloat("_SurgeBoost"), 0f, "the holo cone peaks");
            Material beams = Material("AR_PakalSurgeBeams");
            Assert.AreEqual(1f, beams.GetFloat("_SurgeDrive"));
            Assert.AreEqual(1f, beams.GetFloat("_SurgeRise"), "they rise up the corbels with the envelope");
            Assert.AreEqual(1f, beams.GetFloat("_ColorSource"), "in the KeyColor");

            Assert.AreEqual(0f, AscentModel.Progress(0f, 6.5f), 1e-6f);
            Assert.AreEqual(1f, AscentModel.Progress(6.5f, 6.5f), 1e-6f);
            Assert.AreEqual(1f, AscentModel.Progress(8f, 6.5f), 1e-6f, "it stays at the top while the Surge fades");
            WithWorld(world =>
            {
                Transform column = world.Find("Stair/PakalMotion_Ascent");
                var climb = column.GetComponent<StairAscent>();
                Assert.IsNotNull(climb);
                Assert.IsFalse(column.GetComponent<MeshRenderer>().enabled, "hidden until a Surge");
                Vector3 foot = Serialized(climb, "_foot", p => p.vector3Value), top = Serialized(climb, "_top", p => p.vector3Value);
                Assert.AreEqual(Layout.StairZ0, foot.z, 0.01f);
                Assert.AreEqual(Layout.StairZ1, top.z, 0.01f);
                Assert.AreEqual(Layout.StairTop, top.y, 0.01f);
                Transform rising = world.Find("Lords/PakalMotion_SurgeBeams");
                Assert.IsFalse(rising.GetComponent<MeshRenderer>().enabled, "hidden until a Surge");
                Assert.IsNotNull(rising.GetComponent<SurgeSetPiece>());
            });
        }

        /// <summary>
        /// The room answers every note (after Phase 16), within GM-15: ripples run on from the floor up the vault's stone, the
        /// large emissive surfaces lean toward the notes' colours (all four zones) and swell, the panels fill as you play, and
        /// light runs out along the LED lines.
        /// </summary>
        [Test]
        public void Room_RipplesClimbTheStone_SurfacesTakeTheNotesColours_LinesPulse()
        {
            PakalConfig config = Config;
            Material stone = Material("AR_PakalStone");
            Assert.IsTrue(stone.IsKeywordEnabled("_NM_RIPPLES"), "the strikes' rings climb the walls and the vault");
            Assert.AreEqual(config.StoneRippleGain, stone.GetFloat("_RippleGain"), 1e-5f);
            Assert.Greater(config.StoneRippleGain, 1f, "lifted for the fade by the time they reach the walls");
            Assert.AreEqual(1f, stone.GetFloat("_Ripples3D"), "spheres from the strike: thin arcs up the walls, not full-height curtains");
            Assert.AreEqual(0f, Material("AR_PakalFloor").GetFloat("_Ripples3D"), "the floor keeps its rings");
            foreach (string name in new[] { "AR_PakalBand", "AR_PakalPanels", "AR_PakalFloor" })
            {
                Material material = Material(name);
                Assert.AreEqual(config.RoomTintAmount, material.GetFloat("_TintAmount"), 1e-5f, $"{name} takes the notes' colours");
                Assert.AreEqual(config.RoomSwellLift, material.GetFloat("_SwellLift"), 1e-5f, $"{name} swells");
            }

            Assert.AreEqual(Vector4.one, Material("AR_PakalBand").GetVector("_TintSlots"), "every zone leans, the fourth too");
            Material panels = Material("AR_PakalPanels");
            Assert.AreEqual(1.2f, panels.GetFloat("_FillBase"), 1e-5f, "from the panels' foot");
            Assert.AreEqual(config.PanelFillHeight, panels.GetFloat("_FillHeight"), 1e-5f);
            Assert.AreEqual(0f, Material("AR_PakalLid").GetFloat("_TintAmount"), "the lid keeps its jade and rose");
            Material lines = Material("AR_PakalLines");
            Assert.IsTrue(lines.IsKeywordEnabled("_NM_PULSE"));
            Assert.AreEqual((float)PulseSpec.PulseAxis.DistanceFromDeck, lines.GetFloat("_PulseAxis"), "outward from the marimba");
            Assert.AreEqual(new Vector4(1f, 0f, 0f, 0f), lines.GetVector("_PulseSlots"), "the mid lines; the neon and the white LEDs stay");
        }

        [Test]
        public void Idle_TheLidFillsFromTheMawToTheBird()
        {
            Material lid = Material("AR_PakalLid");
            Assert.AreEqual(Layout.LidPivot.y, lid.GetFloat("_FillBase"), 1e-4f, "from the maw, at the pivot");
            Assert.Greater(lid.GetFloat("_FillHeight"), 4.5f, "to the bird");
            Assert.AreEqual(0f, lid.GetFloat("_TintAmount"), "the lid keeps its jade and rose");
        }

        [Test]
        public void CryptBed_Unpitched_IsTheCryptsAmbience()
        {
            float[] loop = PakalBedGenerator.Render();
            Assert.AreEqual(PakalBedGenerator.LoopSeconds * PakalBedGenerator.SampleRate, loop.Length, 0.01f * PakalBedGenerator.SampleRate);
            float peak = 0f;
            foreach (float s in loop) peak = Mathf.Max(peak, Mathf.Abs(s));
            Assert.AreEqual(-12f, 20f * Mathf.Log10(peak), 0.1f);
            BedSpectrum.AssertUnpitched(loop, PakalBedGenerator.SampleRate);

            var definition = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(SetupPhase16.DefinitionPath);
            Assert.AreEqual(PakalBedGenerator.Path, AssetDatabase.GetAssetPath(definition.AmbienceClip), "AUD-03: the crypt's own bed");
        }
    }

    /// <summary>AUD-03's check for a bed: in the marimba's range (C2–C7, 65–2100 Hz) no bin stands 12 dB over its neighbours.</summary>
    public static class BedSpectrum
    {
        public static void AssertUnpitched(float[] loop, int sampleRate)
        {
            // Three windows of 4096 samples, Hann, by direct DFT: noise, not a pitch.
            const int size = 4096;
            float binHz = (float)sampleRate / size;
            for (int w = 0; w < 3; w++)
            {
                int start = (w + 1) * loop.Length / 4;
                var power = new float[size / 2];
                for (int k = 1; k < size / 2; k++)
                {
                    if (k * binHz < 40f || k * binHz > 2300f) continue;
                    double re = 0, im = 0;
                    for (int n = 0; n < size; n++)
                    {
                        double x = loop[start + n] * (0.5 - 0.5 * System.Math.Cos(2 * System.Math.PI * n / (size - 1)));
                        double a = -2 * System.Math.PI * k * n / size;
                        re += x * System.Math.Cos(a);
                        im += x * System.Math.Sin(a);
                    }

                    power[k] = (float)(re * re + im * im);
                }

                for (int k = 8; k < size / 2 - 8; k++)
                {
                    float hz = k * binHz;
                    if (hz < 65f || hz > 2100f) continue;
                    var neighbours = new float[16];
                    for (int j = 0; j < 8; j++)
                    {
                        neighbours[j] = power[k - 8 + j];
                        neighbours[8 + j] = power[k + 1 + j];
                    }

                    System.Array.Sort(neighbours);
                    float median = 0.5f * (neighbours[7] + neighbours[8]);
                    Assert.Less(10f * Mathf.Log10(power[k] / Mathf.Max(median, 1e-20f)), 12f, $"a tone at {hz:F0} Hz (window {w})");
                }
            }
        }
    }
}
