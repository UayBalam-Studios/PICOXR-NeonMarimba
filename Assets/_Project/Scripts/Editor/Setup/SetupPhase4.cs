using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Scenarios.Abyss;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.CrystalCavern;
using UayBalam.NeonMarimba.Scenarios.MeshGen;
using UayBalam.NeonMarimba.UI;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static UayBalam.NeonMarimba.Editor.Setup.ScenarioSetupUtils;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 4: scenario switching, ambience and reverb, Bioluminescent Abyss and Crystal Cavern. Assigns the generated
    /// ambience beds; builds Scenario_Abyss and Scenario_CrystalCavern from their layouts (meshes, PH_ materials,
    /// BatchingStatic, ScenarioRoot and reactors); adds ScenarioService, ScenarioQuickSwitch, AmbiencePlayer, the reverb
    /// zone and the title card to Bootstrap; sets the build scenes. Objects update in place by name. Idempotent.
    /// </summary>
    public static class SetupPhase4
    {
        public const string AbyssScenePath = "Assets/_Project/Scenes/Scenario_Abyss.unity";
        public const string CavernScenePath = "Assets/_Project/Scenes/Scenario_CrystalCavern.unity";

        const string ConfigFolder = "Assets/_Project/Config";
        const string UIConfigPath = ConfigFolder + "/UIConfig.asset";
        const string AudioConfigPath = ConfigFolder + "/AudioConfig.asset";
        const string ComfortConfigPath = ConfigFolder + "/ComfortConfig.asset";
        const string FeedbackConfigPath = ConfigFolder + "/FeedbackConfig.asset";
        const string ReactiveConfigPath = ConfigFolder + "/ReactiveConfig.asset";
        const string CatalogPath = ConfigFolder + "/ScenarioCatalog.asset";
        const string InputActionsPath = "Assets/_Project/Input/NeonInput.inputactions";

        static readonly ScenarioId[] PhaseScenarios = { ScenarioId.SynthHorizon, ScenarioId.Abyss, ScenarioId.CrystalCavern };

        [MenuItem("Tools/NeonMarimba/Setup/Phase 4 - Switching, Abyss & Cavern")]
        public static void Run()
        {
            SetupUtils.EnsureAsset<UIConfig>(UIConfigPath);
            var audio = AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath);
            if (audio != null) EditorUtility.SetDirty(audio); // new ambience and reverb fields

            AssignAmbience();
            var abyss = new AbyssLayout(ScenarioDefinition.DefaultSeed(ScenarioId.Abyss));
            var cavern = new CrystalCavernLayout(ScenarioDefinition.DefaultSeed(ScenarioId.CrystalCavern));
            BuildAbyssAssets(abyss);
            BuildCavernAssets(cavern);
            AssetDatabase.SaveAssets();

            BuildAbyssScene(abyss);
            BuildCavernScene(cavern);
            BuildBootstrapScene();

            SetupUtils.SetBuildScenes(SetupPhase0.BootstrapScenePath, SetupPhase1.ScenarioScenePath, AbyssScenePath, CavernScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 4 complete.");
        }

        static ScenarioDefinition Definition(ScenarioId id) =>
            AssetDatabase.LoadAssetAtPath<ScenarioDefinition>($"{ConfigFolder}/Scenarios/{id}.asset");

        /// <summary>Every definition gets its PH_Amb clip; the three Phase 4 worlds must have one.</summary>
        static void AssignAmbience()
        {
            foreach (ScenarioId id in Enum.GetValues(typeof(ScenarioId)))
            {
                ScenarioDefinition definition = Definition(id);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AmbienceGenerator.ClipPath(id));
                if (clip == null && PhaseScenarios.Contains(id))
                {
                    throw new InvalidOperationException(
                        $"[Setup] Missing {AmbienceGenerator.ClipPath(id)}. Run Tools/NeonMarimba/Setup/Phase 4 - Generate Ambience first.");
                }

                if (definition == null || definition.AmbienceClip == clip) continue;

                var serialized = new SerializedObject(definition);
                serialized.FindProperty(nameof(ScenarioDefinition.AmbienceClip)).objectReferenceValue = clip;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ---------------------------------------------------------------- Abyss (GM-21)

        static string A(string element) => $"PH_Abyss_{element}";

        static void BuildAbyssAssets(AbyssLayout layout)
        {
            var data = new MeshData(8192);

            DiscBuilder.Build(data, AbyssLayout.SeabedRadius, AbyssLayout.SeabedSegments);
            SaveMesh(data, A("Seabed"));

            data.Clear();
            IcosphereBuilder.Build(data, 3, 450f, true);
            SaveMesh(data, A("Sky"));

            data.Clear();
            QuadBuilder.Build(data, AbyssLayout.ShaftWidth, AbyssLayout.ShaftHeight, new Vector2(0.5f, 0.5f));
            SaveMesh(data, A("Shaft"));

            // One jelly mesh per lane: a double-sided bell with tentacles hanging from under its rim.
            var part = new MeshData(1024);
            foreach (AbyssLayout.Jelly jelly in layout.Jellies)
            {
                data.Clear();
                HemisphereBuilder.Build(data, AbyssLayout.JellyBellRadius, AbyssLayout.JellyBellSegments, AbyssLayout.JellyBellRings, true);
                for (int k = 0; k < AbyssLayout.JellyTentacles; k++)
                {
                    float angle = 2f * Mathf.PI * k / AbyssLayout.JellyTentacles;
                    var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Vector3 top = radial * AbyssLayout.JellyBellRadius * 0.75f;
                    RibbonBuilder.BuildVertical(data, top + Vector3.down * AbyssLayout.JellyTentacleLength, AbyssLayout.JellyTentacleLength,
                        Vector3.Cross(Vector3.up, radial), AbyssLayout.JellyTentacleWidth, AbyssLayout.JellyTentacleSegments, true);
                }

                LaneStamp.Stamp(data, jelly.PitchClass);
                SaveMesh(data, A($"Jelly{jelly.PitchClass:00}"));
            }

            // Whale: the lathe body along +Z (nose forward), a slightly larger stripe band over its middle, a tail fin.
            Matrix4x4 alongZ = Matrix4x4.TRS(new Vector3(0f, 0f, -AbyssLayout.WhaleLength * 0.5f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            part.Clear();
            LatheBuilder.Build(part, AbyssLayout.WhaleProfile, AbyssLayout.WhaleSegments);
            data.Clear();
            data.Append(part, alongZ);
            SaveMesh(data, A("WhaleBody"));

            part.Clear();
            LatheBuilder.Build(part, StripeProfile(), AbyssLayout.WhaleSegments);
            data.Clear();
            data.Append(part, alongZ);
            SaveMesh(data, A("WhaleStripe"));

            data.Clear();
            WingBuilder.Build(data, 7f, 3f);
            SaveMesh(data, A("WhaleTail"));

            // Kelp: 48 double-sided ribbons in one mesh, lane 13 (Mid), height fraction per ribbon (sway grows upward).
            data.Clear();
            foreach (AbyssLayout.Kelp kelp in layout.Kelps)
            {
                part.Clear();
                Vector3 across = Quaternion.Euler(0f, kelp.Yaw, 0f) * Vector3.right;
                RibbonBuilder.BuildVertical(part, kelp.Base, kelp.Height, across, AbyssLayout.KelpWidth, AbyssLayout.KelpSegments, true);
                LaneStamp.Stamp(part, 13);
                data.Append(part, Matrix4x4.identity);
            }

            SaveMesh(data, A("Kelp"));

            data.Clear();
            WingBuilder.Build(data, AbyssLayout.MantaSpan, AbyssLayout.MantaLength);
            SaveMesh(data, A("Manta"));

            // Materials.
            Material seabed = EnsureMaterial(A("SeabedMat"), RippleSurface);
            SetFloat(seabed, "_Mode", 1f);
            SetFloat(seabed, "_FadeStart", AbyssLayout.SeabedFadeStart);
            SetFloat(seabed, "_FadeEnd", AbyssLayout.SeabedFadeEnd);
            SetFloat(seabed, "_Sparkle", AbyssLayout.SeabedSparkle);

            Material sky = EnsureMaterial(A("SkyMat"), NeonSky);
            SetFloat(sky, "_StarDensity", Definition(ScenarioId.Abyss).StarDensity);
            SetFloat(sky, "_StarSize", 0.05f);

            Material shaft = EnsureMaterial(A("ShaftMat"), Glow);
            SetFloat(shaft, "_ColorSource", 2f);
            SetFloat(shaft, "_Intensity", AbyssLayout.ShaftAlpha);
            SetFloat(shaft, "_Shape", 0f);
            SetFloat(shaft, "_Softness", 0.5f);
            SetFloat(shaft, "_AlongFade", 0.8f);

            Material jellyMat = EnsureMaterial(A("JellyMat"), NeonUnlit);
            SetFloat(jellyMat, "_EmissionSource", 0f);
            SetFloat(jellyMat, "_EmissionBase", 0.15f);
            SetFloat(jellyMat, "_EmissionGain", 1f);
            SetFloat(jellyMat, "_VertexPulse", AbyssLayout.JellyPulse);
            SetFloat(jellyMat, "_IdleBreath", 0.5f);
            SetFloat(jellyMat, "_IdleBreathPeriod", AbyssLayout.JellyIdlePulsePeriod);
            SetFloat(jellyMat, "_SurgeGain", AbyssLayout.JellySurgeGain);
            SetKeyword(jellyMat, "_Pulse", "_NM_PULSE", true);

            Material whale = EnsureMaterial(A("WhaleMat"), NeonUnlit);
            SetColor(whale, "_BaseColor", Hex("#020A14"));
            SetFloat(whale, "_EmissionBase", 0f);
            SetFloat(whale, "_EmissionGain", 0f);

            Material stripe = EnsureMaterial(A("WhaleStripeMat"), NeonUnlit);
            SetFloat(stripe, "_EmissionSource", 3f);
            SetFloat(stripe, "_EmissionBase", 0.05f);
            SetFloat(stripe, "_EmissionGain", AbyssLayout.WhaleStripeGain);
            SetFloat(stripe, "_UseSafeRegister", 1f);
            SetFloat(stripe, "_SafeChannel", 0f);

            Material kelpMat = EnsureMaterial(A("KelpMat"), NeonUnlit);
            SetFloat(kelpMat, "_EmissionSource", 0f);
            SetFloat(kelpMat, "_EmissionBase", 0.08f);
            SetFloat(kelpMat, "_EmissionGain", 1f);
            SetFloat(kelpMat, "_BandSpeed", AbyssLayout.KelpBandSpeed);
            SetFloat(kelpMat, "_BandPeriod", 16f);
            SetFloat(kelpMat, "_BandWidth", 1.5f);
            SetFloat(kelpMat, "_SwayAmplitude", AbyssLayout.KelpSway);
            SetFloat(kelpMat, "_SwayHz", AbyssLayout.KelpSwayHz);
            SetFloat(kelpMat, "_IdleGlow", AbyssLayout.KelpIdleGlow);

            Material plankton = EnsureMaterial(A("PlanktonMat"), Glow);
            SetFloat(plankton, "_Shape", 1f);
            SetFloat(plankton, "_Intensity", 1.5f);

            Material manta = EnsureMaterial(A("MantaMat"), NeonUnlit);
            SetFloat(manta, "_EmissionSource", 1f);
            SetFloat(manta, "_EmissionBase", 0.5f);
            SetFloat(manta, "_EmissionGain", 0f);
        }

        /// <summary>The whale profile between 6 and 18 m along the body, 6 cm proud of it, for the side stripe.</summary>
        static Vector2[] StripeProfile()
        {
            var points = new List<Vector2>();
            for (float y = 6f; y <= 18.001f; y += 1.5f) points.Add(new Vector2(WhaleRadiusAt(y) + 0.06f, y));
            return points.ToArray();
        }

        static float WhaleRadiusAt(float y)
        {
            Vector2[] profile = AbyssLayout.WhaleProfile;
            for (int i = 1; i < profile.Length; i++)
            {
                if (y > profile[i].y) continue;
                float t = Mathf.InverseLerp(profile[i - 1].y, profile[i].y, y);
                return Mathf.Lerp(profile[i - 1].x, profile[i].x, t);
            }

            return 0f;
        }

        static void BuildAbyssScene(AbyssLayout layout)
        {
            Scene scene = SetupUtils.OpenOrCreateScene(AbyssScenePath);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            var reactive = AssetDatabase.LoadAssetAtPath<ReactiveConfig>(ReactiveConfigPath);
            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            ScenarioRoot scenarioRoot = SetupUtils.EnsureComponent<ScenarioRoot>(root);
            GameObject generated = SetupUtils.EnsureChild(root, "Generated");
            RemoveUnexpectedChildren(generated, new HashSet<string> { "Seabed", "Sky", "Shafts", "Jellies", "Whale", "Kelp", "Plankton", "Manta" });

            StaticMeshObject(generated, "Seabed", Vector3.zero, Quaternion.identity, LoadMesh(A("Seabed")), LoadMaterial(A("SeabedMat")));
            StaticMeshObject(generated, "Sky", Vector3.zero, Quaternion.identity, LoadMesh(A("Sky")), LoadMaterial(A("SkyMat")));
            StaticMeshObject(generated, "Kelp", Vector3.zero, Quaternion.identity, LoadMesh(A("Kelp")), LoadMaterial(A("KelpMat")));

            GameObject shafts = SetupUtils.EnsureChild(generated, "Shafts");
            for (int i = 0; i < layout.Shafts.Length; i++)
            {
                AbyssLayout.Shaft shaft = layout.Shafts[i];
                Vector3 outward = new Vector3(shaft.Position.x, 0f, shaft.Position.z).normalized;
                // Facing the origin, flipped so the strip fades toward its bottom.
                Quaternion rotation = Quaternion.LookRotation(outward) * Quaternion.Euler(0f, 0f, 180f);
                StaticMeshObject(shafts, $"Shaft{i}", shaft.Position, rotation, LoadMesh(A("Shaft")), LoadMaterial(A("ShaftMat")));
            }

            var reactors = new List<Behaviour>();
            GameObject jellies = SetupUtils.EnsureChild(generated, "Jellies");
            foreach (AbyssLayout.Jelly jelly in layout.Jellies)
            {
                GameObject go = MeshObject(jellies, $"Jelly{jelly.PitchClass:00}", jelly.Position, Quaternion.identity,
                    LoadMesh(A($"Jelly{jelly.PitchClass:00}")), LoadMaterial(A("JellyMat")));
                JellyRise rise = SetupUtils.EnsureComponent<JellyRise>(go);
                rise.Configure(jelly.PitchClass, jelly.BobPhase);
                EditorUtility.SetDirty(rise);
                reactors.Add(rise);
            }

            GameObject whale = SetupUtils.EnsureChild(generated, "Whale");
            Orbit orbit = SetupUtils.EnsureComponent<Orbit>(whale);
            orbit.Configure(AbyssLayout.WhaleOrbitRadius, AbyssLayout.WhaleHeight, AbyssLayout.WhaleDegreesPerSecond, layout.WhaleStartDegrees);
            EditorUtility.SetDirty(orbit);
            whale.transform.SetLocalPositionAndRotation(Orbit.PositionAt(AbyssLayout.WhaleOrbitRadius, AbyssLayout.WhaleHeight, layout.WhaleStartDegrees),
                Quaternion.Euler(0f, layout.WhaleStartDegrees + 90f, 0f));
            MeshObject(whale, "Body", Vector3.zero, Quaternion.identity, LoadMesh(A("WhaleBody")), LoadMaterial(A("WhaleMat")));
            MeshObject(whale, "Stripe", Vector3.zero, Quaternion.identity, LoadMesh(A("WhaleStripe")), LoadMaterial(A("WhaleStripeMat")));
            MeshObject(whale, "Tail", new Vector3(0f, 0f, -AbyssLayout.WhaleLength * 0.5f - 0.5f), Quaternion.identity,
                LoadMesh(A("WhaleTail")), LoadMaterial(A("WhaleMat")));
            reactors.Add(orbit);

            GameObject planktonGo = SetupUtils.EnsureChild(generated, "Plankton");
            ParticleSystem plankton = ConfigurePlankton(planktonGo, LoadMaterial(A("PlanktonMat")));
            PlanktonEmitter emitter = SetupUtils.EnsureComponent<PlanktonEmitter>(planktonGo);
            SetupUtils.Wire(emitter, "_config", reactive);
            SetupUtils.Wire(emitter, "_particles", plankton);
            reactors.Add(emitter);

            GameObject mantaGo = MeshObject(generated, "Manta", AbyssLayout.MantaStart, Quaternion.identity, LoadMesh(A("Manta")), LoadMaterial(A("MantaMat")));
            mantaGo.GetComponent<MeshRenderer>().enabled = false;
            MantaPass manta = SetupUtils.EnsureComponent<MantaPass>(mantaGo);
            WireArray(manta, "_renderers", new Object[] { mantaGo.GetComponent<MeshRenderer>() });
            reactors.Add(manta);

            SetupUtils.Wire(scenarioRoot, "_definition", Definition(ScenarioId.Abyss));
            WireArray(scenarioRoot, "_reactors", reactors.Cast<Object>().ToArray());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static ParticleSystem ConfigurePlankton(GameObject go, Material material)
        {
            ParticleSystem particles = SetupUtils.EnsureComponent<ParticleSystem>(go);
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 5f;
            main.startLifetime = AbyssLayout.PlanktonLifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, AbyssLayout.PlanktonStartSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(AbyssLayout.PlanktonMinSize, AbyssLayout.PlanktonMaxSize);
            main.maxParticles = AbyssLayout.PlanktonMaxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;

            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0f);
            velocity.y = new ParticleSystem.MinMaxCurve(AbyssLayout.PlanktonDrift);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);

            ConfigureParticleRenderer(go, material);
            return particles;
        }

        static void ConfigureParticleRenderer(GameObject go, Material material)
        {
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        // ---------------------------------------------------------------- Crystal Cavern (GM-22)

        static string C(string element) => $"PH_CrystalCavern_{element}";

        static void BuildCavernAssets(CrystalCavernLayout layout)
        {
            var data = new MeshData(8192);
            var part = new MeshData(512);

            layout.BuildDome(data);
            SaveMesh(data, C("Dome"));

            data.Clear();
            DiscBuilder.Build(data, CrystalCavernLayout.FloorRadius, CrystalCavernLayout.FloorSegments);
            SaveMesh(data, C("Floor"));

            // One mesh per cluster, in cluster space; each prism carries its lane and its own height fraction.
            foreach (CrystalCavernLayout.Cluster cluster in layout.Clusters)
            {
                data.Clear();
                foreach (CrystalCavernLayout.Prism prism in cluster.Prisms)
                {
                    part.Clear();
                    HexPrismBuilder.Build(part, prism.Radius, prism.Length, prism.TipLength);
                    LaneStamp.Stamp(part, cluster.PitchClass);
                    data.Append(part, Matrix4x4.TRS(prism.Base, prism.Rotation, Vector3.one));
                }

                SaveMesh(data, C($"Cluster{cluster.RingIndex:00}"));
            }

            // Stalactites: cones flipped to hang from the dome; the fill starts at the tip (inverted stamp), lane 13.
            data.Clear();
            for (int i = 0; i < layout.Stalactites.Length; i++)
            {
                CrystalCavernLayout.Stalactite stalactite = layout.Stalactites[i];
                part.Clear();
                ConeBuilder.Build(part, CrystalCavernLayout.StalactiteSides, 1, stalactite.Radius, stalactite.Length, 0f, layout.Seed + i);
                LaneStamp.Stamp(part, 13, 0, -1, true);
                data.Append(part, Matrix4x4.TRS(stalactite.Base, Quaternion.Euler(180f, 0f, 0f), Vector3.one));
            }

            SaveMesh(data, C("Stalactites"));

            data.Clear();
            float columnHeight = layout.ColumnHeight();
            CylinderBandBuilder.Build(data, CrystalCavernLayout.ColumnRadius, columnHeight, CrystalCavernLayout.ColumnSegments, columnHeight * 0.5f, false);
            SaveMesh(data, C("Column"));

            // Materials.
            Material dome = EnsureMaterial(C("DomeMat"), RippleSurface);
            SetVeins(dome, CrystalCavernLayout.VeinSafeGain, true);

            Material floor = EnsureMaterial(C("FloorMat"), RippleSurface);
            SetVeins(floor, 0f, false);

            Material crystal = EnsureMaterial(C("CrystalMat"), NeonUnlit);
            SetFloat(crystal, "_EmissionSource", 0f);
            SetFloat(crystal, "_EmissionBase", 0.15f);
            SetFloat(crystal, "_EmissionGain", 1f);
            SetFloat(crystal, "_RimPower", 2f);
            SetFloat(crystal, "_FillStrength", 0.5f);
            SetFloat(crystal, "_IdleShimmer", CrystalCavernLayout.CrystalIdleShimmer);
            SetKeyword(crystal, "_Rim", "_NM_RIM", true);
            SetKeyword(crystal, "_HeightFill", "_NM_HEIGHTFILL", true);

            Material stalactiteMat = EnsureMaterial(C("StalactiteMat"), NeonUnlit);
            SetFloat(stalactiteMat, "_EmissionSource", 0f);
            SetFloat(stalactiteMat, "_EmissionBase", 0.05f);
            SetFloat(stalactiteMat, "_EmissionGain", 1f);
            SetFloat(stalactiteMat, "_FillStrength", 0.8f);
            SetKeyword(stalactiteMat, "_HeightFill", "_NM_HEIGHTFILL", true);

            Material glint = EnsureMaterial(C("GlintMat"), Glow);
            SetFloat(glint, "_Shape", 2f);
            SetFloat(glint, "_Intensity", 2f);

            Material column = EnsureMaterial(C("ColumnMat"), Glow);
            SetFloat(column, "_ColorSource", 1f);
            SetFloat(column, "_Shape", 3f);
            SetFloat(column, "_SurgeDrive", 1f);
            SetFloat(column, "_SurgeAlpha", CrystalCavernLayout.ColumnAlpha);
            SetFloat(column, "_AcrossAxis", 0f);
            SetFloat(column, "_AlongFade", 0.6f);
        }

        static void SetVeins(Material material, float safeGain, bool use3D)
        {
            SetFloat(material, "_Mode", 2f);
            SetFloat(material, "_CellSize", CrystalCavernLayout.VeinCell);
            SetFloat(material, "_LineWidth", CrystalCavernLayout.VeinWidth);
            SetFloat(material, "_LineBase", CrystalCavernLayout.VeinBase);
            SetFloat(material, "_SafeLineGain", safeGain);
            SetFloat(material, "_SafeChannel", 0f);
            SetFloat(material, "_Use3DDistance", use3D ? 1f : 0f);
            SetFloat(material, "_FadeStart", 100f);
            SetFloat(material, "_FadeEnd", 200f);
        }

        static void BuildCavernScene(CrystalCavernLayout layout)
        {
            Scene scene = SetupUtils.OpenOrCreateScene(CavernScenePath);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            var reactive = AssetDatabase.LoadAssetAtPath<ReactiveConfig>(ReactiveConfigPath);
            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            ScenarioRoot scenarioRoot = SetupUtils.EnsureComponent<ScenarioRoot>(root);
            GameObject generated = SetupUtils.EnsureChild(root, "Generated");
            RemoveUnexpectedChildren(generated, new HashSet<string> { "Dome", "Floor", "Clusters", "Stalactites", "Glints", "Surge" });

            StaticMeshObject(generated, "Dome", Vector3.zero, Quaternion.identity, LoadMesh(C("Dome")), LoadMaterial(C("DomeMat")));
            StaticMeshObject(generated, "Floor", Vector3.zero, Quaternion.identity, LoadMesh(C("Floor")), LoadMaterial(C("FloorMat")));
            StaticMeshObject(generated, "Stalactites", Vector3.zero, Quaternion.identity, LoadMesh(C("Stalactites")), LoadMaterial(C("StalactiteMat")));

            var reactors = new List<Behaviour>();
            GameObject clusters = SetupUtils.EnsureChild(generated, "Clusters");
            foreach (CrystalCavernLayout.Cluster cluster in layout.Clusters)
            {
                GameObject go = MeshObject(clusters, $"Cluster{cluster.RingIndex:00}", cluster.Position, cluster.Rotation,
                    LoadMesh(C($"Cluster{cluster.RingIndex:00}")), LoadMaterial(C("CrystalMat")));
                SurgeScale scale = SetupUtils.EnsureComponent<SurgeScale>(go);
                scale.Configure(go.transform, CrystalCavernLayout.SurgeCrystalScale);
                EditorUtility.SetDirty(scale);
                reactors.Add(scale);
            }

            GameObject glintsGo = SetupUtils.EnsureChild(generated, "Glints");
            ParticleSystem glints = ConfigureGlints(glintsGo, LoadMaterial(C("GlintMat")));
            GlintSpawner spawner = SetupUtils.EnsureComponent<GlintSpawner>(glintsGo);
            spawner.Configure(layout.Seed);
            SetupUtils.Wire(spawner, "_config", reactive);
            SetupUtils.Wire(spawner, "_particles", glints);
            EditorUtility.SetDirty(spawner);
            reactors.Add(spawner);

            GameObject surgeGo = SetupUtils.EnsureChild(generated, "Surge");
            surgeGo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            GameObject column = MeshObject(surgeGo, "Column", CrystalCavernLayout.ColumnBase, Quaternion.identity, LoadMesh(C("Column")), LoadMaterial(C("ColumnMat")));
            column.GetComponent<MeshRenderer>().enabled = false;
            SurgeSetPiece surge = SetupUtils.EnsureComponent<SurgeSetPiece>(surgeGo);
            WireArray(surge, "_renderers", new Object[] { column.GetComponent<MeshRenderer>() });
            reactors.Add(surge);

            SetupUtils.Wire(scenarioRoot, "_definition", Definition(ScenarioId.CrystalCavern));
            WireArray(scenarioRoot, "_reactors", reactors.Cast<Object>().ToArray());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static ParticleSystem ConfigureGlints(GameObject go, Material material)
        {
            ParticleSystem particles = SetupUtils.EnsureComponent<ParticleSystem>(go);
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 5f;
            main.startLifetime = CrystalCavernLayout.GlintSeconds;
            main.startSpeed = 0f;
            main.startSize = CrystalCavernLayout.GlintSize;
            main.maxParticles = CrystalCavernLayout.GlintPool;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;

            // Scale pop 0 → 1 → 0 over the glint's life.
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f)));

            ConfigureParticleRenderer(go, material);
            return particles;
        }

        // ---------------------------------------------------------------- Bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);

            var ui = AssetDatabase.LoadAssetAtPath<UIConfig>(UIConfigPath);
            var audio = AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath);
            var comfort = AssetDatabase.LoadAssetAtPath<ComfortConfig>(ComfortConfigPath);
            var feedback = AssetDatabase.LoadAssetAtPath<FeedbackConfig>(FeedbackConfigPath);
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);

            XROrigin origin = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XROrigin>(true)).First(o => o != null);
            Camera camera = origin.Camera;
            ScreenFade fade = camera.GetComponentInChildren<ScreenFade>(true);

            // Reverb zone on the XR Origin, large enough that the listener is always inside (AUD-02).
            GameObject reverbGo = SetupUtils.EnsureChild(origin.gameObject, "Reverb");
            reverbGo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            AudioReverbZone zone = SetupUtils.EnsureComponent<AudioReverbZone>(reverbGo);
            zone.minDistance = audio.ReverbZoneMinDistance;
            zone.maxDistance = audio.ReverbZoneMaxDistance;
            zone.reverbPreset = AudioReverbPreset.Off;
            ReverbController reverb = SetupUtils.EnsureComponent<ReverbController>(reverbGo);
            SetupUtils.Wire(reverb, "_zone", zone);

            // Ambience: Bootstrap/Audio/Ambience (its two sources are created at boot).
            GameObject audioRoot = SetupUtils.EnsureRootObject(scene, "Audio");
            GameObject ambienceGo = SetupUtils.EnsureChild(audioRoot, "Ambience");
            AmbiencePlayer ambience = SetupUtils.EnsureComponent<AmbiencePlayer>(ambienceGo);
            SetupUtils.Wire(ambience, "_config", audio);

            // Title card (UI-09), placeholder TMP.
            GameObject titleRoot = SetupUtils.EnsureRootObject(scene, "TitleCard");
            GameObject textGo = SetupUtils.EnsureChild(titleRoot, "Text");
            TextMeshPro text = SetupUtils.EnsureComponent<TextMeshPro>(textGo);
            text.text = "Neon Marimba";
            text.fontSize = ui.TitleCardFontSize;
            text.color = ui.TitleCardColor;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(4f, 1f);
            TitleCardPlaceholderView titleCard = SetupUtils.EnsureComponent<TitleCardPlaceholderView>(titleRoot);
            SetupUtils.Wire(titleCard, "_config", ui);
            SetupUtils.Wire(titleCard, "_camera", camera.transform);
            SetupUtils.Wire(titleCard, "_text", text);

            // Scenario service and quick switch.
            GameObject scenarios = SetupUtils.EnsureRootObject(scene, "Scenarios");
            ScenarioService service = SetupUtils.EnsureComponent<ScenarioService>(scenarios);
            SetupUtils.Wire(service, "_catalog", catalog);
            SetupUtils.Wire(service, "_comfort", comfort);
            SetupUtils.Wire(service, "_fade", fade);
            SetupUtils.Wire(service, "_ambience", ambience);
            SetupUtils.Wire(service, "_reverb", reverb);
            SetupUtils.Wire(service, "_titleCard", titleCard);

            ScenarioQuickSwitch quickSwitch = SetupUtils.EnsureComponent<ScenarioQuickSwitch>(scenarios);
            SetupUtils.Wire(quickSwitch, "_comfort", comfort);
            SetupUtils.Wire(quickSwitch, "_feedback", feedback);
            SetupUtils.Wire(quickSwitch, "_previous", ActionReference("ScenarioPrev"));
            SetupUtils.Wire(quickSwitch, "_next", ActionReference("ScenarioNext"));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static InputActionReference ActionReference(string actionName)
        {
            InputActionReference reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.action.name == actionName);
            if (reference == null) throw new InvalidOperationException($"[Setup] No InputActionReference for '{actionName}'.");
            return reference;
        }
    }
}
