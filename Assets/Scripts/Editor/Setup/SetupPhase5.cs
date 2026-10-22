using System;
using System.Collections.Generic;
using System.Linq;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Scenarios.Celestial;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.MeshGen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UayBalam.NeonMarimba.Editor.Setup.ScenarioSetupUtils;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 5: Celestial Observatory. Checks the Selva and Celestial definitions' reverb and ambience and builds
    /// Scenario_Celestial from its layout (meshes, PH_ materials, BatchingStatic, ScenarioRoot and reactors). Objects
    /// update in place by name. Idempotent. Phase 7 builds Scenario_Selva (Selva Lacandona) and sets the build scenes.
    /// </summary>
    public static class SetupPhase5
    {
        public const string CelestialScenePath = "Assets/Scenes/Scenario_Celestial.unity";

        const string ConfigFolder = "Assets/Config";
        const string ReactiveConfigPath = ConfigFolder + "/ReactiveConfig.asset";

        [MenuItem("Tools/NeonMarimba/Setup/Phase 5 - Celestial")]
        public static void Run()
        {
            EnsureDefinition(ScenarioId.Selva, AudioReverbPreset.Forest);
            EnsureDefinition(ScenarioId.Celestial, AudioReverbPreset.Concerthall);

            var celestial = new CelestialLayout(ScenarioDefinition.DefaultSeed(ScenarioId.Celestial));
            BuildCelestialAssets(celestial);
            AssetDatabase.SaveAssets();

            BuildCelestialScene(celestial);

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
