using System;
using System.Collections.Generic;
using System.Linq;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Scenarios.Celestial;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.MeshGen;
using UayBalam.NeonMarimba.Scenarios.Selva;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UayBalam.NeonMarimba.Editor.Setup.ScenarioSetupUtils;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 5: Selva Neón and Celestial Observatory. Checks both definitions' reverb and ambience; builds
    /// Scenario_Selva and Scenario_Celestial from their layouts (meshes, PH_ materials, BatchingStatic, ScenarioRoot and
    /// reactors); sets the build scenes in ScenarioId order. Objects update in place by name. Idempotent.
    /// </summary>
    public static class SetupPhase5
    {
        public const string SelvaScenePath = "Assets/_Project/Scenes/Scenario_Selva.unity";
        public const string CelestialScenePath = "Assets/_Project/Scenes/Scenario_Celestial.unity";

        const string ConfigFolder = "Assets/_Project/Config";
        const string ReactiveConfigPath = ConfigFolder + "/ReactiveConfig.asset";

        [MenuItem("Tools/NeonMarimba/Setup/Phase 5 - Selva & Celestial")]
        public static void Run()
        {
            EnsureDefinition(ScenarioId.Selva, AudioReverbPreset.Forest);
            EnsureDefinition(ScenarioId.Celestial, AudioReverbPreset.Concerthall);

            var selva = new SelvaLayout(ScenarioDefinition.DefaultSeed(ScenarioId.Selva));
            var celestial = new CelestialLayout(ScenarioDefinition.DefaultSeed(ScenarioId.Celestial));
            BuildSelvaAssets(selva);
            BuildCelestialAssets(celestial);
            AssetDatabase.SaveAssets();

            BuildSelvaScene(selva);
            BuildCelestialScene(celestial);

            // Build index = ScenarioId + 1, after Bootstrap.
            SetupUtils.SetBuildScenes(SetupPhase0.BootstrapScenePath, SetupPhase1.ScenarioScenePath, SetupPhase4.AbyssScenePath,
                SetupPhase4.CavernScenePath, SelvaScenePath, CelestialScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 5 complete.");
        }

        static ScenarioDefinition Definition(ScenarioId id) =>
            AssetDatabase.LoadAssetAtPath<ScenarioDefinition>($"{ConfigFolder}/Scenarios/{id}.asset");

        /// <summary>The definition has its GM-23/GM-24 reverb preset and its PH_Amb bed (AUD-02, AUD-03).</summary>
        static void EnsureDefinition(ScenarioId id, AudioReverbPreset reverb)
        {
            ScenarioDefinition definition = Definition(id);
            if (definition == null) throw new InvalidOperationException($"[Setup] Missing the {id} definition. Run Phase 3 first.");

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AmbienceGenerator.ClipPath(id));
            if (clip == null)
            {
                throw new InvalidOperationException(
                    $"[Setup] Missing {AmbienceGenerator.ClipPath(id)}. Run Tools/NeonMarimba/Setup/Phase 4 - Generate Ambience first.");
            }

            if (definition.ReverbPreset == reverb && definition.AmbienceClip == clip) return;

            var serialized = new SerializedObject(definition);
            serialized.FindProperty(nameof(ScenarioDefinition.ReverbPreset)).intValue = (int)reverb;
            serialized.FindProperty(nameof(ScenarioDefinition.AmbienceClip)).objectReferenceValue = clip;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Selva Neón (GM-23)

        static string S(string element) => $"PH_Selva_{element}";

        static void BuildSelvaAssets(SelvaLayout layout)
        {
            var data = new MeshData(16384);
            var part = new MeshData(512);

            DiscBuilder.Build(data, SelvaLayout.GroundRadius, SelvaLayout.GroundSegments);
            SaveMesh(data, S("Ground"));

            data.Clear();
            DiscBuilder.Build(data, SelvaLayout.DeckRadius, SelvaLayout.DeckSegments);
            SaveMesh(data, S("Deck"));

            data.Clear();
            IcosphereBuilder.Build(data, 3, 450f, true);
            SaveMesh(data, S("Sky"));

            // The treeline in one mesh: 64 trees placed in world space.
            data.Clear();
            foreach (SelvaLayout.Tree tree in layout.Trees)
            {
                part.Clear();
                TreeBuilder.Build(part, tree.Height, tree.Seed);
                data.Append(part, Matrix4x4.TRS(tree.Base, Quaternion.Euler(0f, tree.Yaw, 0f), Vector3.one));
            }

            SaveMesh(data, S("Treeline"));

            // The pyramid with its temple, around its own base center; the tier edges as a separate mesh whose height
            // fraction runs from the ground (0) to the temple roof (1), so the Low register fills it bottom to top.
            var temple = new Vector3(0f, SelvaLayout.PyramidHeight, 0f);
            data.Clear();
            StepPyramidBuilder.Build(data, SelvaLayout.PyramidTiers, SelvaLayout.PyramidBase, SelvaLayout.PyramidTop, SelvaLayout.PyramidHeight);
            SlabBuilder.Build(data, temple, SelvaLayout.TempleWidth, SelvaLayout.TempleHeight, SelvaLayout.TempleWidth);
            SaveMesh(data, S("Pyramid"));

            data.Clear();
            StepPyramidBuilder.BuildEdges(data, SelvaLayout.PyramidTiers, SelvaLayout.PyramidBase, SelvaLayout.PyramidTop,
                SelvaLayout.PyramidHeight, SelvaLayout.PyramidEdgeThickness);
            SlabBuilder.BuildEdges(data, temple, SelvaLayout.TempleWidth, SelvaLayout.TempleHeight, SelvaLayout.TempleWidth,
                SelvaLayout.PyramidEdgeThickness);
            LaneStamp.Stamp(data, 12);
            SaveMesh(data, S("PyramidEdges"));

            // Steles and their motifs, each in one mesh; every motif is stamped with its stele's lane.
            data.Clear();
            var motifs = new MeshData(1024);
            float motifZ = -(SelvaLayout.SteleDepth * 0.5f + SelvaLayout.MotifOffset);
            foreach (SelvaLayout.Stele stele in layout.Steles)
            {
                Matrix4x4 placement = Matrix4x4.TRS(stele.Position, stele.Rotation, Vector3.one);
                part.Clear();
                SlabBuilder.Build(part, Vector3.zero, SelvaLayout.SteleWidth, SelvaLayout.SteleHeight, SelvaLayout.SteleDepth);
                data.Append(part, placement);

                part.Clear();
                MotifQuadBuilder.Build(part, SelvaLayout.Motifs[stele.Motif], SelvaLayout.MotifGridWidth, SelvaLayout.MotifCell, 0f, motifZ);
                LaneStamp.Stamp(part, stele.PitchClass);
                motifs.Append(part, placement);
            }

            SaveMesh(data, S("Steles"));
            SaveMesh(motifs, S("Motifs"));

            // One flower mesh per pitch class (flowers k and k + 12 share one).
            for (int pc = 0; pc < 12; pc++)
            {
                data.Clear();
                PetalClusterBuilder.Build(data, SelvaLayout.FlowerPetals, SelvaLayout.PetalLength, SelvaLayout.PetalWidth,
                    SelvaLayout.PetalTiltDegrees, SelvaLayout.FlowerCenterHeight);
                LaneStamp.Stamp(data, pc);
                SaveMesh(data, S($"Flower{pc:00}"));
            }

            // The fireflies' spawn points, as the vertices of a mesh for the particle system's Mesh shape.
            data.Clear();
            foreach (Vector3 point in layout.Fireflies) data.AddVertex(point, Vector3.up, Vector2.zero);
            for (int i = 0; i + 2 < data.VertexCount; i += 3)
            {
                data.Triangles.Add(i);
                data.Triangles.Add(i + 1);
                data.Triangles.Add(i + 2);
            }

            SaveMesh(data, S("FireflyPoints"));

            // Constellation stars: one quad facing the origin at each distinct jaguar point.
            data.Clear();
            Vector3[] points = SelvaLayout.ConstellationPoints();
            for (int i = 0; i < points.Length - 1; i++)
            {
                part.Clear();
                QuadBuilder.Build(part, SelvaLayout.ConstellationStarSize, SelvaLayout.ConstellationStarSize, new Vector2(0.5f, 0.5f));
                data.Append(part, Matrix4x4.TRS(points[i], Quaternion.LookRotation(points[i].normalized), Vector3.one));
            }

            SaveMesh(data, S("ConstellationStars"));

            // Materials.
            Material ground = EnsureMaterial(S("GroundMat"), RippleSurface);
            SetFloat(ground, "_Mode", 1f);
            SetFloat(ground, "_FadeStart", SelvaLayout.GroundFadeStart);
            SetFloat(ground, "_FadeEnd", SelvaLayout.GroundFadeEnd);

            Material deck = EnsureMaterial(S("DeckMat"), RippleSurface);
            SetFloat(deck, "_Mode", 0f);
            SetFloat(deck, "_CellSize", SelvaLayout.DeckGridCell);
            SetFloat(deck, "_LineWidth", SelvaLayout.DeckLineWidth);
            SetFloat(deck, "_FadeStart", SelvaLayout.GroundFadeStart);
            SetFloat(deck, "_FadeEnd", SelvaLayout.GroundFadeEnd);

            Material sky = EnsureMaterial(S("SkyMat"), NeonSky);
            SetFloat(sky, "_StarDensity", Definition(ScenarioId.Selva).StarDensity);
            SetFloat(sky, "_StarSize", 0.05f);

            Material treeMat = EnsureMaterial(S("TreeMat"), NeonUnlit);
            SetColor(treeMat, "_BaseColor", Hex("#030B07"));
            SetFloat(treeMat, "_EmissionSource", 1f);
            SetFloat(treeMat, "_EmissionBase", SelvaLayout.TreeEdgeGlow);
            SetFloat(treeMat, "_EmissionGain", 0f);
            SetFloat(treeMat, "_RimPower", 2.5f);
            SetKeyword(treeMat, "_Rim", "_NM_RIM", true);

            Material pyramid = EnsureMaterial(S("PyramidMat"), NeonUnlit);
            SetColor(pyramid, "_BaseColor", Hex("#08140F"));
            SetFloat(pyramid, "_EmissionBase", 0f);
            SetFloat(pyramid, "_EmissionGain", 0f);

            Material edges = EnsureMaterial(S("PyramidEdgeMat"), NeonUnlit);
            SetColor(edges, "_BaseColor", Hex("#050C08"));
            SetFloat(edges, "_EmissionSource", 3f);
            SetFloat(edges, "_EmissionBase", 0.08f);
            SetFloat(edges, "_EmissionGain", SelvaLayout.PyramidEdgeGain);
            SetFloat(edges, "_UseSafeRegister", 1f);
            SetFloat(edges, "_SafeChannel", 0f);
            SetFloat(edges, "_FillScale", SelvaLayout.PyramidEdgeGain);
            SetFloat(edges, "_FillGate", 1f);
            SetFloat(edges, "_FillStrength", 0f);
            SetKeyword(edges, "_HeightFill", "_NM_HEIGHTFILL", true);

            Material steleMat = EnsureMaterial(S("SteleMat"), NeonUnlit);
            SetColor(steleMat, "_BaseColor", Hex("#0C1813"));
            SetFloat(steleMat, "_EmissionBase", 0f);
            SetFloat(steleMat, "_EmissionGain", 0f);

            Material motif = EnsureMaterial(S("MotifMat"), NeonUnlit);
            SetFloat(motif, "_EmissionSource", 0f);
            SetFloat(motif, "_EmissionBase", 0.15f);
            SetFloat(motif, "_EmissionGain", 1.2f);
            SetFloat(motif, "_IdleBreath", 0.5f);
            SetFloat(motif, "_IdleBreathPeriod", SelvaLayout.SteleIdleBreathPeriod);

            Material flower = EnsureMaterial(S("FlowerMat"), NeonUnlit);
            SetFloat(flower, "_EmissionSource", 0f);
            SetFloat(flower, "_EmissionBase", 0.3f);
            SetFloat(flower, "_EmissionGain", 1f);

            Material firefly = EnsureMaterial(S("FireflyMat"), Glow);
            SetFloat(firefly, "_Shape", 1f);
            SetFloat(firefly, "_ColorSource", 2f);
            SetFloat(firefly, "_Intensity", 1.5f);
            SetFloat(firefly, "_UseLaneEnergy", 1f);
            SetFloat(firefly, "_Lane", 13f);
            SetFloat(firefly, "_LaneBase", SelvaLayout.FireflyIdleBrightness);

            Material line = EnsureMaterial(S("ConstellationLineMat"), Glow);
            SetFloat(line, "_ColorSource", 1f);
            SetFloat(line, "_Shape", 0f);
            SetFloat(line, "_AcrossAxis", 1f);
            SetFloat(line, "_Softness", 0.35f);
            SetFloat(line, "_Intensity", 3f);
            SetFloat(line, "_SurgeDrive", 1f);
            SetFloat(line, "_SurgeAlpha", 1f);

            Material star = EnsureMaterial(S("ConstellationStarMat"), Glow);
            SetFloat(star, "_ColorSource", 1f);
            SetFloat(star, "_Shape", 2f);
            SetFloat(star, "_Intensity", 2f);
            SetFloat(star, "_SurgeDrive", 1f);
            SetFloat(star, "_SurgeAlpha", 1f);
        }

        static void BuildSelvaScene(SelvaLayout layout)
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SelvaScenePath);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            var reactive = AssetDatabase.LoadAssetAtPath<ReactiveConfig>(ReactiveConfigPath);
            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            ScenarioRoot scenarioRoot = SetupUtils.EnsureComponent<ScenarioRoot>(root);
            GameObject generated = SetupUtils.EnsureChild(root, "Generated");
            RemoveUnexpectedChildren(generated, new HashSet<string>
            {
                "Ground", "Deck", "Sky", "Treeline", "Pyramid", "PyramidEdges", "Steles", "Motifs", "Fireflies", "Flowers", "Surge",
            });

            // The ground sits just under the deck so the two never z-fight.
            StaticMeshObject(generated, "Ground", new Vector3(0f, -0.005f, 0f), Quaternion.identity, LoadMesh(S("Ground")), LoadMaterial(S("GroundMat")));
            StaticMeshObject(generated, "Deck", Vector3.zero, Quaternion.identity, LoadMesh(S("Deck")), LoadMaterial(S("DeckMat")));
            StaticMeshObject(generated, "Sky", Vector3.zero, Quaternion.identity, LoadMesh(S("Sky")), LoadMaterial(S("SkyMat")));
            StaticMeshObject(generated, "Treeline", Vector3.zero, Quaternion.identity, LoadMesh(S("Treeline")), LoadMaterial(S("TreeMat")));
            StaticMeshObject(generated, "Pyramid", SelvaLayout.PyramidPosition, Quaternion.identity, LoadMesh(S("Pyramid")), LoadMaterial(S("PyramidMat")));
            StaticMeshObject(generated, "PyramidEdges", SelvaLayout.PyramidPosition, Quaternion.identity, LoadMesh(S("PyramidEdges")),
                LoadMaterial(S("PyramidEdgeMat")));
            StaticMeshObject(generated, "Steles", Vector3.zero, Quaternion.identity, LoadMesh(S("Steles")), LoadMaterial(S("SteleMat")));
            StaticMeshObject(generated, "Motifs", Vector3.zero, Quaternion.identity, LoadMesh(S("Motifs")), LoadMaterial(S("MotifMat")));

            GameObject firefliesGo = SetupUtils.EnsureChild(generated, "Fireflies");
            firefliesGo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ConfigureFireflies(firefliesGo, LoadMaterial(S("FireflyMat")), LoadMesh(S("FireflyPoints")));

            var reactors = new List<Behaviour>();
            GameObject flowersGo = SetupUtils.EnsureChild(generated, "Flowers");
            flowersGo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var flowerTransforms = new List<Object>();
            foreach (SelvaLayout.Flower flower in layout.Flowers)
            {
                GameObject go = MeshObject(flowersGo, $"Flower{flower.Index:00}", flower.Position, Quaternion.Euler(0f, flower.Yaw, 0f),
                    LoadMesh(S($"Flower{flower.PitchClass:00}")), LoadMaterial(S("FlowerMat")));
                flowerTransforms.Add(go.transform);
            }

            FlowerBloom bloom = SetupUtils.EnsureComponent<FlowerBloom>(flowersGo);
            SetupUtils.Wire(bloom, "_config", reactive);
            WireArray(bloom, "_flowers", flowerTransforms.ToArray());
            reactors.Add(bloom);

            GameObject surgeGo = SetupUtils.EnsureChild(generated, "Surge");
            surgeGo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            GameObject lineGo = SetupUtils.EnsureChild(surgeGo, "Line");
            lineGo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            LineRenderer line = SetupUtils.EnsureComponent<LineRenderer>(lineGo);
            line.useWorldSpace = true;
            line.positionCount = 0;
            line.loop = false;
            line.widthMultiplier = SelvaLayout.ConstellationLineWidth;
            line.widthCurve = AnimationCurve.Constant(0f, 1f, 1f);
            line.startColor = Color.white;
            line.endColor = Color.white;
            line.numCapVertices = 0;
            line.numCornerVertices = 0;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            SetupUtils.ConfigureUnlitRenderer(line, LoadMaterial(S("ConstellationLineMat")));
            line.enabled = false;

            GameObject stars = MeshObject(surgeGo, "Stars", Vector3.zero, Quaternion.identity, LoadMesh(S("ConstellationStars")),
                LoadMaterial(S("ConstellationStarMat")));
            stars.GetComponent<MeshRenderer>().enabled = false;

            ConstellationDraw draw = SetupUtils.EnsureComponent<ConstellationDraw>(surgeGo);
            SetupUtils.Wire(draw, "_line", line);
            WireArray(draw, "_renderers", new Object[] { line, stars.GetComponent<MeshRenderer>() });
            reactors.Add(draw);

            SetupUtils.Wire(scenarioRoot, "_definition", Definition(ScenarioId.Selva));
            WireArray(scenarioRoot, "_reactors", reactors.Cast<Object>().ToArray());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>
        /// A steady population of fireflies: each lives FireflyLifetime seconds, fading in and out, spawning at one of
        /// the layout's points and drifting on noise, so the count stays near FireflyCount and they never wander off.
        /// </summary>
        static void ConfigureFireflies(GameObject go, Material material, Mesh points)
        {
            ParticleSystem particles = SetupUtils.EnsureComponent<ParticleSystem>(go);
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.duration = SelvaLayout.FireflyLifetime;
            main.startLifetime = SelvaLayout.FireflyLifetime;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(SelvaLayout.FireflyMinSize, SelvaLayout.FireflyMaxSize);
            main.startColor = Color.white;
            main.maxParticles = SelvaLayout.FireflyCount;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = SelvaLayout.FireflyCount / SelvaLayout.FireflyLifetime;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Mesh;
            shape.meshShapeType = ParticleSystemMeshShapeType.Vertex;
            shape.mesh = points;
            shape.useMeshColors = false;
            shape.position = Vector3.zero;
            shape.rotation = Vector3.zero;
            shape.scale = Vector3.one;

            ParticleSystem.NoiseModule noise = particles.noise;
            noise.enabled = true;
            noise.strength = SelvaLayout.FireflyDrift;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.1f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;

            ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            ConfigureParticleRenderer(go, material);
        }

        static void ConfigureParticleRenderer(GameObject go, Material material)
        {
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;
            renderer.maxParticleSize = 1f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        // ---------------------------------------------------------------- Celestial Observatory (GM-24)

        static string C(string element) => $"PH_Celestial_{element}";

        static void BuildCelestialAssets(CelestialLayout layout)
        {
            var data = new MeshData(16384);
            var part = new MeshData(1024);

            // The platform: its top carries the ripples; the side and underside are a separate dark mesh.
            DiscBuilder.Build(data, CelestialLayout.PlatformRadius, CelestialLayout.PlatformSegments);
            SaveMesh(data, C("PlatformTop"));

            data.Clear();
            CylinderBandBuilder.Build(data, CelestialLayout.PlatformRadius, CelestialLayout.PlatformThickness, CelestialLayout.PlatformSegments,
                -CelestialLayout.PlatformThickness * 0.5f, false);
            part.Clear();
            DiscBuilder.Build(part, CelestialLayout.PlatformRadius, CelestialLayout.PlatformSegments);
            part.Invert();
            data.Append(part, Matrix4x4.Translate(Vector3.down * CelestialLayout.PlatformThickness));
            SaveMesh(data, C("PlatformBody"));

            // The rim torus, the railing torus and its posts, in one KeyColor mesh.
            data.Clear();
            TorusBuilder.Build(data, CelestialLayout.PlatformRadius, CelestialLayout.RimTube, CelestialLayout.TorusSegments,
                CelestialLayout.TorusTubeSegments, 0f);
            TorusBuilder.Build(data, CelestialLayout.RailingRadius, CelestialLayout.RailingTube, CelestialLayout.TorusSegments,
                CelestialLayout.TorusTubeSegments, CelestialLayout.RailingHeight);
            for (int i = 0; i < CelestialLayout.RailingPosts; i++)
            {
                part.Clear();
                LatheBuilder.Build(part, new[]
                {
                    new Vector2(CelestialLayout.RailingPostRadius, 0f), new Vector2(CelestialLayout.RailingPostRadius, CelestialLayout.RailingHeight),
                }, 6);
                Vector3 position = Quaternion.Euler(0f, (i + 0.5f) * 360f / CelestialLayout.RailingPosts, 0f) * Vector3.forward * CelestialLayout.RailingRadius;
                data.Append(part, Matrix4x4.Translate(position));
            }

            SaveMesh(data, C("Rims"));

            data.Clear();
            IcosphereBuilder.Build(data, 3, 450f, true);
            SaveMesh(data, C("Sky"));

            // Orbs and their rings, each set in one mesh, stamped per lane.
            data.Clear();
            var rings = new MeshData(4096);
            foreach (CelestialLayout.Orb orb in layout.Orbs)
            {
                part.Clear();
                IcosphereBuilder.Build(part, CelestialLayout.OrbSubdivisions, orb.Radius, false);
                LaneStamp.Stamp(part, orb.PitchClass);
                data.Append(part, Matrix4x4.Translate(orb.Position));

                part.Clear();
                AnnulusBuilder.Build(part, orb.Radius * CelestialLayout.OrbRingInner, orb.Radius * CelestialLayout.OrbRingOuter,
                    CelestialLayout.OrbRingSegments, true);
                LaneStamp.Stamp(part, orb.PitchClass);
                rings.Append(part, Matrix4x4.TRS(orb.Position, orb.RingRotation, Vector3.one));
            }

            SaveMesh(data, C("Orbs"));
            SaveMesh(rings, C("OrbRings"));

            data.Clear();
            QuadBuilder.Build(data, CelestialLayout.NebulaSize, CelestialLayout.NebulaSize, new Vector2(0.5f, 0.5f));
            SaveMesh(data, C("Nebula"));

            data.Clear();
            for (int i = 0; i < layout.Arcs.Length; i++)
            {
                RibbonBuilder.Build(data, layout.ArcPath(i), Vector3.up, CelestialLayout.AuroraWidth, false);
            }

            SaveMesh(data, C("Aurora"));

            data.Clear();
            QuadBuilder.Build(data, CelestialLayout.GalaxySize, CelestialLayout.GalaxySize, new Vector2(0.5f, 0.5f));
            SaveMesh(data, C("Galaxy"));

            // Materials.
            Material top = EnsureMaterial(C("PlatformTopMat"), RippleSurface);
            SetFloat(top, "_Mode", 3f);
            SetFloat(top, "_FadeStart", 100f);
            SetFloat(top, "_FadeEnd", 200f);

            Material body = EnsureMaterial(C("PlatformBodyMat"), NeonUnlit);
            SetColor(body, "_BaseColor", Hex("#0B0A18"));
            SetFloat(body, "_EmissionBase", 0f);
            SetFloat(body, "_EmissionGain", 0f);

            Material rim = EnsureMaterial(C("RimMat"), NeonUnlit);
            SetFloat(rim, "_EmissionSource", 1f);
            SetFloat(rim, "_EmissionBase", CelestialLayout.RimGlow);
            SetFloat(rim, "_EmissionGain", 0f);

            Material sky = EnsureMaterial(C("SkyMat"), NeonSky);
            SetFloat(sky, "_StarDensity", Definition(ScenarioId.Celestial).StarDensity);
            SetFloat(sky, "_StarSize", 0.05f);
            SetFloat(sky, "_Mirror", 1f);

            Material orbMat = EnsureMaterial(C("OrbMat"), NeonUnlit);
            SetColor(orbMat, "_BaseColor", Hex("#05040C"));
            SetFloat(orbMat, "_EmissionSource", 0f);
            SetFloat(orbMat, "_EmissionBase", 0.15f);
            SetFloat(orbMat, "_EmissionGain", 1.2f);
            SetFloat(orbMat, "_StripeCount", CelestialLayout.OrbStripes);
            SetFloat(orbMat, "_StripeFloor", 0.25f);
            SetFloat(orbMat, "_IdleBreath", 0.5f);
            SetFloat(orbMat, "_IdleBreathPeriod", CelestialLayout.OrbIdleBreathPeriod);

            Material ringMat = EnsureMaterial(C("OrbRingMat"), NeonUnlit);
            SetColor(ringMat, "_BaseColor", Hex("#05040C"));
            SetFloat(ringMat, "_EmissionSource", 0f);
            SetFloat(ringMat, "_EmissionBase", 0.25f);
            SetFloat(ringMat, "_EmissionGain", 1f);

            Material halo = EnsureMaterial(C("HaloMat"), Glow);
            SetFloat(halo, "_Shape", 4f);
            SetFloat(halo, "_RingWidth", 0.06f);
            SetFloat(halo, "_Intensity", 1.5f);

            Material nebula = EnsureMaterial(C("NebulaMat"), Nebula);
            SetFloat(nebula, "_ColorSource", 0f);
            SetFloat(nebula, "_UseSafeRegister", 1f);
            SetFloat(nebula, "_SafeChannel", 0f);
            SetFloat(nebula, "_SafeBase", CelestialLayout.NebulaBase);
            SetFloat(nebula, "_SafeGain", CelestialLayout.NebulaSafeGain);
            SetFloat(nebula, "_NoiseScale", 2.5f);

            Material aurora = EnsureMaterial(C("AuroraMat"), Glow);
            SetFloat(aurora, "_ColorSource", 2f);
            SetFloat(aurora, "_Shape", 0f);
            SetFloat(aurora, "_AcrossAxis", 0f);
            SetFloat(aurora, "_Softness", 0.5f);
            SetFloat(aurora, "_EndSoftness", 0.15f);
            SetFloat(aurora, "_UseSafeRegister", 1f);
            SetFloat(aurora, "_SafeChannel", 1f);
            SetFloat(aurora, "_SafeBase", CelestialLayout.AuroraBase);
            SetFloat(aurora, "_SafeGain", CelestialLayout.AuroraSafeGain);
            SetFloat(aurora, "_WaveAmplitude", CelestialLayout.AuroraWave);
            SetFloat(aurora, "_WaveHz", CelestialLayout.AuroraWaveHz);
            SetFloat(aurora, "_WaveCycles", 2f);

            Material star = EnsureMaterial(C("StarMat"), Glow);
            SetFloat(star, "_Shape", 2f);
            SetFloat(star, "_Intensity", 2f);

            Material galaxy = EnsureMaterial(C("GalaxyMat"), Nebula);
            SetFloat(galaxy, "_ColorSource", 0f);
            SetFloat(galaxy, "_Intensity", 1.5f);
            SetFloat(galaxy, "_UseSafeRegister", 0f);
            SetFloat(galaxy, "_SurgeDrive", 1f);
            SetFloat(galaxy, "_SurgeAlpha", 1f);
            SetFloat(galaxy, "_Arms", 2f);
            SetFloat(galaxy, "_Twist", 5f);
            SetFloat(galaxy, "_NoiseScale", 3f);
        }

        static void BuildCelestialScene(CelestialLayout layout)
        {
            Scene scene = SetupUtils.OpenOrCreateScene(CelestialScenePath);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            var reactive = AssetDatabase.LoadAssetAtPath<ReactiveConfig>(ReactiveConfigPath);
            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            ScenarioRoot scenarioRoot = SetupUtils.EnsureComponent<ScenarioRoot>(root);
            GameObject generated = SetupUtils.EnsureChild(root, "Generated");
            RemoveUnexpectedChildren(generated, new HashSet<string>
            {
                "PlatformTop", "PlatformBody", "Rims", "Sky", "Orbs", "OrbRings", "Halos", "Nebulae", "Aurora", "Stars", "Surge",
            });

            StaticMeshObject(generated, "PlatformTop", Vector3.zero, Quaternion.identity, LoadMesh(C("PlatformTop")), LoadMaterial(C("PlatformTopMat")));
            StaticMeshObject(generated, "PlatformBody", Vector3.zero, Quaternion.identity, LoadMesh(C("PlatformBody")), LoadMaterial(C("PlatformBodyMat")));
            StaticMeshObject(generated, "Rims", Vector3.zero, Quaternion.identity, LoadMesh(C("Rims")), LoadMaterial(C("RimMat")));
            StaticMeshObject(generated, "Sky", Vector3.zero, Quaternion.identity, LoadMesh(C("Sky")), LoadMaterial(C("SkyMat")));
            StaticMeshObject(generated, "Orbs", Vector3.zero, Quaternion.identity, LoadMesh(C("Orbs")), LoadMaterial(C("OrbMat")));
            StaticMeshObject(generated, "OrbRings", Vector3.zero, Quaternion.identity, LoadMesh(C("OrbRings")), LoadMaterial(C("OrbRingMat")));
            StaticMeshObject(generated, "Aurora", Vector3.zero, Quaternion.identity, LoadMesh(C("Aurora")), LoadMaterial(C("AuroraMat")));

            // Nebulae aren't static-batched: NM_Nebula seeds its noise with each object's position.
            GameObject nebulae = SetupUtils.EnsureChild(generated, "Nebulae");
            nebulae.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            for (int i = 0; i < layout.NebulaDirections.Length; i++)
            {
                Vector3 direction = layout.NebulaDirections[i];
                MeshObject(nebulae, $"Nebula{i}", direction * CelestialLayout.NebulaDistance, Quaternion.LookRotation(direction),
                    LoadMesh(C("Nebula")), LoadMaterial(C("NebulaMat")));
            }

            var reactors = new List<Behaviour>();
            GameObject halosGo = SetupUtils.EnsureChild(generated, "Halos");
            halosGo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ParticleSystem halos = ConfigureHalos(halosGo, LoadMaterial(C("HaloMat")));
            OrbHaloSpawner haloSpawner = SetupUtils.EnsureComponent<OrbHaloSpawner>(halosGo);
            haloSpawner.Configure(layout.Seed);
            SetupUtils.Wire(haloSpawner, "_config", reactive);
            SetupUtils.Wire(haloSpawner, "_particles", halos);
            EditorUtility.SetDirty(haloSpawner);
            reactors.Add(haloSpawner);

            GameObject starsGo = SetupUtils.EnsureChild(generated, "Stars");
            starsGo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ParticleSystem stars = ConfigureStars(starsGo, LoadMaterial(C("StarMat")));
            StarFlareSet flares = SetupUtils.EnsureComponent<StarFlareSet>(starsGo);
            flares.Configure(layout.Seed);
            SetupUtils.Wire(flares, "_config", reactive);
            SetupUtils.Wire(flares, "_particles", stars);
            EditorUtility.SetDirty(flares);
            reactors.Add(flares);

            GameObject surgeGo = SetupUtils.EnsureChild(generated, "Surge");
            surgeGo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Vector3 galaxyDirection = CelestialLayout.GalaxyDirection;
            GameObject galaxy = MeshObject(surgeGo, "Galaxy", galaxyDirection * CelestialLayout.GalaxyDistance, Quaternion.LookRotation(galaxyDirection),
                LoadMesh(C("Galaxy")), LoadMaterial(C("GalaxyMat")));
            galaxy.GetComponent<MeshRenderer>().enabled = false;
            SurgeSetPiece surge = SetupUtils.EnsureComponent<SurgeSetPiece>(surgeGo);
            WireArray(surge, "_renderers", new Object[] { galaxy.GetComponent<MeshRenderer>() });
            reactors.Add(surge);

            SetupUtils.Wire(scenarioRoot, "_definition", Definition(ScenarioId.Celestial));
            WireArray(scenarioRoot, "_reactors", reactors.Cast<Object>().ToArray());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>A pool of 12 billboard halo rings that grow 1× → 3× and fade over their 1.2 s life.</summary>
        static ParticleSystem ConfigureHalos(GameObject go, Material material)
        {
            ParticleSystem particles = SetupUtils.EnsureComponent<ParticleSystem>(go);
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 5f;
            main.startLifetime = CelestialLayout.HaloSeconds;
            main.startSpeed = 0f;
            main.maxParticles = CelestialLayout.HaloPool;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;

            float growth = CelestialLayout.HaloEndScale / CelestialLayout.HaloStartScale;
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(growth, AnimationCurve.Linear(0f, 1f / growth, 1f, 1f));

            ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            ConfigureParticleRenderer(go, material);
            return particles;
        }

        /// <summary>48 persistent star quads, emitted and restyled by StarFlareSet.</summary>
        static ParticleSystem ConfigureStars(GameObject go, Material material)
        {
            ParticleSystem particles = SetupUtils.EnsureComponent<ParticleSystem>(go);
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 5f;
            main.startSpeed = 0f;
            main.startSize = CelestialLayout.StarSize;
            main.maxParticles = CelestialLayout.StarCount;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;

            ConfigureParticleRenderer(go, material);
            return particles;
        }
    }
}
