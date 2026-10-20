using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.MeshGen;
using UayBalam.NeonMarimba.Scenarios.SynthHorizon;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 3: the reactive engine and Synth Horizon. ReactiveConfig, LooperConfig (loop scales), the five
    /// ScenarioDefinitions and the ScenarioCatalog; Synth Horizon's meshes and PH_SynthHorizon_* materials; the
    /// scenario scene's Generated root rebuilt from SynthHorizonLayout (replacing Phase 1's gray box); and in Bootstrap
    /// ReactiveGlobals, DebugInputRouter and the ReactiveDebugPanel. Objects are updated in place by name, so reruns
    /// change nothing. Idempotent.
    /// </summary>
    public static class SetupPhase3
    {
        /// <summary>The Generated child whose presence tells SetupPhase1 the gray box was replaced.</summary>
        public const string ScenarioBuiltMarker = "Mountains";

        const string ConfigFolder = "Assets/_Project/Config";
        const string ReactiveConfigPath = ConfigFolder + "/ReactiveConfig.asset";
        const string LooperConfigPath = ConfigFolder + "/LooperConfig.asset";
        const string DebugConfigPath = ConfigFolder + "/DebugConfig.asset";
        const string InstrumentConfigPath = ConfigFolder + "/InstrumentConfig.asset";
        const string CatalogPath = ConfigFolder + "/ScenarioCatalog.asset";
        const string ScenariosFolder = ConfigFolder + "/Scenarios";
        const string InputActionsPath = "Assets/_Project/Input/NeonInput.inputactions";

        const string PlaceholderFolder = "Assets/_Project/Art/Placeholder";
        const string MeshFolder = PlaceholderFolder + "/Meshes";

        const string NeonUnlit = "NeonMarimba/NM_NeonUnlit";
        const string RippleSurface = "NeonMarimba/NM_RippleSurface";
        const string NeonSky = "NeonMarimba/NM_NeonSky";
        const string Glow = "NeonMarimba/NM_Glow";
        const string Sun = "NeonMarimba/NM_Sun";

        static readonly string[] Phase1GrayBoxMaterials = { "PH_DeckMat", "PH_GroundMat", "PH_MarkerMat" };

        [MenuItem("Tools/NeonMarimba/Setup/Phase 3 - Reactive & Synth Horizon")]
        public static void Run()
        {
            SetupUtils.EnsureAsset<ReactiveConfig>(ReactiveConfigPath);
            SetupUtils.EnsureAsset<LooperConfig>(LooperConfigPath);

            // Re-save configs whose fields changed this phase (InstrumentConfig lost InitialKeyColor, DebugConfig gained
            // the debug panel fields).
            MarkDirty<InstrumentConfig>(InstrumentConfigPath);
            MarkDirty<DebugConfig>(DebugConfigPath);

            BuildScenarioDefinitions();
            var layout = new SynthHorizonLayout(ScenarioDefinition.DefaultSeed(ScenarioId.SynthHorizon));
            BuildMeshes(layout);
            BuildMaterials();
            AssetDatabase.SaveAssets();

            BuildScenarioScene(layout);
            BuildBootstrapScene();

            foreach (string name in Phase1GrayBoxMaterials)
            {
                string path = $"{PlaceholderFolder}/{name}.mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 3 complete.");
        }

        static void MarkDirty<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) EditorUtility.SetDirty(asset);
        }

        // ---------------------------------------------------------------- scenario definitions (GM-19 – GM-24)

        static string DefinitionPath(ScenarioId id) => $"{ScenariosFolder}/{id}.asset";

        static void BuildScenarioDefinitions()
        {
            Define(ScenarioId.SynthHorizon, "Synth Horizon", 0.3f, AudioReverbPreset.Auditorium,
                "#0B0322", "#3A0CA3", "#07020F", "#7B2FF7", "#1A0633", "#FF5E7E", "#120318", "#FF2E97");
            Define(ScenarioId.Abyss, "Bioluminescent Abyss", 0f, AudioReverbPreset.Hangar,
                "#000814", "#003049", "#001D3D", "#00B4D8", "#03045E", "#0096C7", "#023E8A", "#FF7F7F");
            Define(ScenarioId.CrystalCavern, "Crystal Cavern", 0f, AudioReverbPreset.Cave,
                "#05000F", "#10002B", "#10002B", "#7209B7", "#12002B", "#3C096C", "#240046", "#F72585");
            Define(ScenarioId.Selva, "Selva Neón", 0.5f, AudioReverbPreset.Forest,
                "#020812", "#0B3D2E", "#081C15", "#2DC653", "#0A0F2C", "#5A189A", "#1B4332", "#FF9E00");
            Define(ScenarioId.Celestial, "Celestial Observatory", 1.0f, AudioReverbPreset.Concerthall,
                "#000000", "#10002B", "#0A0A1A", "#4CC9F0", "#03001C", "#3C096C", "#14102A", "#FFD60A");

            var catalog = SetupUtils.EnsureAsset<ScenarioCatalog>(CatalogPath);
            var scenarios = new ScenarioDefinition[5];
            foreach (ScenarioId id in Enum.GetValues(typeof(ScenarioId)))
            {
                scenarios[(int)id] = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(DefinitionPath(id));
            }

            if (catalog.Scenarios == null || !catalog.Scenarios.SequenceEqual(scenarios))
            {
                catalog.Scenarios = scenarios;
                EditorUtility.SetDirty(catalog);
            }
        }

        static void Define(ScenarioId id, string displayName, float starDensity, AudioReverbPreset reverb,
            string minorTop, string minorHorizon, string minorGround, string minorLine,
            string majorTop, string majorHorizon, string majorGround, string majorLine)
        {
            var definition = SetupUtils.EnsureAsset<ScenarioDefinition>(DefinitionPath(id));
            var serialized = new SerializedObject(definition);
            serialized.FindProperty(nameof(ScenarioDefinition.Id)).enumValueIndex = (int)id;
            serialized.FindProperty(nameof(ScenarioDefinition.DisplayName)).stringValue = displayName;
            serialized.FindProperty(nameof(ScenarioDefinition.SceneName)).stringValue = $"Scenario_{id}";
            SetColor(serialized, nameof(ScenarioDefinition.MinorSkyTop), minorTop);
            SetColor(serialized, nameof(ScenarioDefinition.MinorSkyHorizon), minorHorizon);
            SetColor(serialized, nameof(ScenarioDefinition.MinorGround), minorGround);
            SetColor(serialized, nameof(ScenarioDefinition.MinorLine), minorLine);
            SetColor(serialized, nameof(ScenarioDefinition.MajorSkyTop), majorTop);
            SetColor(serialized, nameof(ScenarioDefinition.MajorSkyHorizon), majorHorizon);
            SetColor(serialized, nameof(ScenarioDefinition.MajorGround), majorGround);
            SetColor(serialized, nameof(ScenarioDefinition.MajorLine), majorLine);
            serialized.FindProperty(nameof(ScenarioDefinition.KeyInfluence)).floatValue = 0.35f;
            serialized.FindProperty(nameof(ScenarioDefinition.StarDensity)).floatValue = starDensity;
            serialized.FindProperty(nameof(ScenarioDefinition.ReverbPreset)).intValue = (int)reverb;
            serialized.FindProperty(nameof(ScenarioDefinition.AmbienceDb)).floatValue = -20f;
            serialized.FindProperty(nameof(ScenarioDefinition.Seed)).intValue = ScenarioDefinition.DefaultSeed(id);
            SerializedProperty swatch = serialized.FindProperty(nameof(ScenarioDefinition.TileSwatch));
            swatch.arraySize = 2;
            swatch.GetArrayElementAtIndex(0).colorValue = Hex(minorHorizon);
            swatch.GetArrayElementAtIndex(1).colorValue = Hex(majorLine);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetColor(SerializedObject serialized, string field, string hex) =>
            serialized.FindProperty(field).colorValue = Hex(hex);

        static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color color)) throw new ArgumentException($"Bad color {hex}");
            return color;
        }

        // ---------------------------------------------------------------- meshes and materials

        static string MeshPath(string element) => $"{MeshFolder}/PH_SynthHorizon_{element}.asset";

        static string MaterialPath(string element) => $"{PlaceholderFolder}/PH_SynthHorizon_{element}Mat.mat";

        static void BuildMeshes(SynthHorizonLayout layout)
        {
            var data = new MeshData(4096);

            PlaneGridBuilder.Build(data, SynthHorizonLayout.GroundSize, SynthHorizonLayout.GroundSize,
                SynthHorizonLayout.GroundCells, SynthHorizonLayout.GroundCells);
            SaveMesh(data, "Ground");

            data.Clear();
            DiscBuilder.Build(data, SynthHorizonLayout.DeckRadius, SynthHorizonLayout.DeckSegments);
            SaveMesh(data, "Deck");

            data.Clear();
            IcosphereBuilder.Build(data, SynthHorizonLayout.SkySubdivisions, SynthHorizonLayout.SkyRadius, true);
            SaveMesh(data, "Sky");

            data.Clear();
            QuadBuilder.Build(data, SynthHorizonLayout.SunSize, SynthHorizonLayout.SunSize, new Vector2(0.5f, 0.5f));
            SaveMesh(data, "Sun");

            data.Clear();
            CylinderBandBuilder.Build(data, SynthHorizonLayout.HorizonRadius, SynthHorizonLayout.HorizonHeight,
                SynthHorizonLayout.HorizonSegments, SynthHorizonLayout.HorizonY, true);
            SaveMesh(data, "Horizon");

            data.Clear();
            QuadBuilder.Build(data, SynthHorizonLayout.LaserWidth, SynthHorizonLayout.LaserLength, new Vector2(0.5f, 0f));
            SaveMesh(data, "Laser");

            // The 12 mountains in one mesh (one draw call): each cone stamped with its lane, unshared for wire edges,
            // and placed on the ring in world space.
            data.Clear();
            var cone = new MeshData(64);
            var baked = new MeshData(256);
            foreach (SynthHorizonLayout.Peak peak in layout.Peaks)
            {
                cone.Clear();
                baked.Clear();
                ConeBuilder.Build(cone, SynthHorizonLayout.MountainSides, SynthHorizonLayout.MountainRings,
                    peak.BaseRadius, peak.Height, SynthHorizonLayout.MountainNoise, peak.Seed);
                LaneStamp.Stamp(cone, peak.PitchClass);
                BarycentricBaker.Bake(cone, baked);
                float yaw = (float)new System.Random(peak.Seed).NextDouble() * 360f;
                data.Append(baked, Matrix4x4.TRS(peak.Position, Quaternion.Euler(0f, yaw, 0f), Vector3.one));
            }

            SaveMesh(data, ScenarioBuiltMarker);
        }

        static void SaveMesh(MeshData data, string element)
        {
            Mesh mesh = data.ToMesh($"PH_SynthHorizon_{element}");
            Mesh saved = SetupUtils.SaveMeshAsset(mesh, MeshPath(element));
            if (saved != mesh) Object.DestroyImmediate(mesh);
        }

        static void BuildMaterials()
        {
            var definition = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(DefinitionPath(ScenarioId.SynthHorizon));

            Material ground = Ensure("Ground", RippleSurface);
            SetFloat(ground, "_Mode", 0f);
            SetFloat(ground, "_CellSize", SynthHorizonLayout.GroundGridCell);
            SetFloat(ground, "_LineWidth", SynthHorizonLayout.GroundLineWidth);
            SetFloat(ground, "_FadeStart", SynthHorizonLayout.GroundFadeStart);
            SetFloat(ground, "_FadeEnd", SynthHorizonLayout.GroundFadeEnd);

            Material deck = Ensure("Deck", RippleSurface);
            SetFloat(deck, "_Mode", 0f);
            SetFloat(deck, "_CellSize", SynthHorizonLayout.DeckGridCell);
            SetFloat(deck, "_LineWidth", SynthHorizonLayout.GroundLineWidth * 0.5f);
            SetFloat(deck, "_FadeStart", SynthHorizonLayout.GroundFadeStart);
            SetFloat(deck, "_FadeEnd", SynthHorizonLayout.GroundFadeEnd);

            Material sky = Ensure("Sky", NeonSky);
            SetFloat(sky, "_StarDensity", definition.StarDensity);
            SetFloat(sky, "_StarSize", 0.05f);
            SetFloat(sky, "_StarBrightness", 1.0f);

            Material sun = Ensure("Sun", Sun);
            SetColor(sun, "_MinorTop", Hex("#8338EC"));
            SetColor(sun, "_MinorBottom", Hex("#3A86FF"));
            SetColor(sun, "_MajorTop", Hex("#FFBE0B"));
            SetColor(sun, "_MajorBottom", Hex("#FF006E"));

            // Mountains: wire edges in the lane color at 0.2 + energy, height fill to energy (GM-20).
            Material mountains = Ensure(ScenarioBuiltMarker, NeonUnlit);
            SetFloat(mountains, "_EmissionSource", 0f);
            SetFloat(mountains, "_EmissionBase", 0.2f);
            SetFloat(mountains, "_EmissionGain", 1f);
            SetFloat(mountains, "_UseSafeRegister", 0f);
            SetKeyword(mountains, "_Wire", "_NM_WIRE", true);
            SetKeyword(mountains, "_HeightFill", "_NM_HEIGHTFILL", true);

            // Horizon band: line color × (0.4 + safe × boost × 2) on the Mid register (GM-20).
            Material horizon = Ensure("Horizon", NeonUnlit);
            SetColor(horizon, "_BaseColor", Color.black);
            SetFloat(horizon, "_EmissionSource", 3f);
            SetFloat(horizon, "_EmissionBase", 0.4f);
            SetFloat(horizon, "_EmissionGain", 2f);
            SetFloat(horizon, "_UseSafeRegister", 1f);
            SetFloat(horizon, "_SafeChannel", 1f);

            // Lasers: KeyColor, alpha = Surge × 0.8, soft across, fading toward the tip.
            Material laser = Ensure("Laser", Glow);
            SetFloat(laser, "_ColorSource", 1f);
            SetFloat(laser, "_SurgeDrive", 1f);
            SetFloat(laser, "_SurgeAlpha", SynthHorizonLayout.LaserSurgeAlpha);
            SetFloat(laser, "_AcrossAxis", 0f);
            SetFloat(laser, "_Softness", 0.5f);
            SetFloat(laser, "_AlongFade", 0.7f);

            // Shooting stars: the trail's vertex color (note color, fading to the tail).
            Material star = Ensure("ShootingStar", Glow);
            SetFloat(star, "_ColorSource", 0f);
            SetFloat(star, "_Intensity", 1.5f);
            SetFloat(star, "_AcrossAxis", 1f);
            SetFloat(star, "_Softness", 0.5f);
        }

        static Material Ensure(string element, string shader)
        {
            Material material = SetupUtils.EnsureMaterial(MaterialPath(element), shader);
            if (material == null) throw new InvalidOperationException($"[Setup] Shader '{shader}' is missing.");
            return material;
        }

        static void SetFloat(Material material, string property, float value)
        {
            if (Mathf.Approximately(material.GetFloat(property), value)) return;

            material.SetFloat(property, value);
            EditorUtility.SetDirty(material);
        }

        static void SetColor(Material material, string property, Color value)
        {
            if (material.GetColor(property) == value) return;

            material.SetColor(property, value);
            EditorUtility.SetDirty(material);
        }

        static void SetKeyword(Material material, string toggleProperty, string keyword, bool on)
        {
            SetFloat(material, toggleProperty, on ? 1f : 0f);
            if (material.IsKeywordEnabled(keyword) == on) return;

            if (on) material.EnableKeyword(keyword);
            else material.DisableKeyword(keyword);
            EditorUtility.SetDirty(material);
        }

        // ---------------------------------------------------------------- Scenario_SynthHorizon (GM-19, GM-20)

        static void BuildScenarioScene(SynthHorizonLayout layout)
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase1.ScenarioScenePath);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            // Load assets only now: opening a scene in Single mode unloads unreferenced assets.
            var definition = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(DefinitionPath(ScenarioId.SynthHorizon));
            var reactive = AssetDatabase.LoadAssetAtPath<ReactiveConfig>(ReactiveConfigPath);

            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            ScenarioRoot scenarioRoot = SetupUtils.EnsureComponent<ScenarioRoot>(root);
            GameObject generated = SetupUtils.EnsureChild(root, "Generated");

            // Phase 1's gray box (and anything else not built here) goes.
            var expected = new HashSet<string> { "Ground", "Deck", "Sky", "Sun", ScenarioBuiltMarker, "Horizon", "ShootingStars", "Surge" };
            for (int i = generated.transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = generated.transform.GetChild(i).gameObject;
                if (!expected.Contains(child.name)) Object.DestroyImmediate(child);
            }

            StaticMeshObject(generated, "Ground", new Vector3(0f, SynthHorizonLayout.GroundY, 0f), Quaternion.identity, "Ground");
            StaticMeshObject(generated, "Deck", Vector3.zero, Quaternion.identity, "Deck");
            StaticMeshObject(generated, "Sky", Vector3.zero, Quaternion.identity, "Sky");
            StaticMeshObject(generated, ScenarioBuiltMarker, Vector3.zero, Quaternion.identity, ScenarioBuiltMarker);
            StaticMeshObject(generated, "Horizon", Vector3.zero, Quaternion.identity, "Horizon");

            // Sun: faces the origin and breathes in Idle (not static: it scales).
            Vector3 sunPosition = SynthHorizonLayout.SunPosition;
            GameObject sun = MeshObject(generated, "Sun", sunPosition, Quaternion.LookRotation(sunPosition.normalized), "Sun", "Sun");
            IdleScaleBreath breath = SetupUtils.EnsureComponent<IdleScaleBreath>(sun);
            breath.Configure(SynthHorizonLayout.SunBreathScale, SynthHorizonLayout.SunBreathPeriod);
            EditorUtility.SetDirty(breath);

            TrailSpawner trails = BuildShootingStars(generated, reactive, out SynthHorizonShootingStars stars);
            SurgeSetPiece surge = BuildSurge(generated, layout, out List<Behaviour> sweeps);

            SetupUtils.Wire(scenarioRoot, "_definition", definition);
            var reactors = new List<Behaviour> { stars, trails, surge, breath };
            reactors.AddRange(sweeps);
            WireArray(scenarioRoot, "_reactors", reactors.Cast<Object>().ToArray());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static GameObject StaticMeshObject(GameObject parent, string name, Vector3 position, Quaternion rotation, string element)
        {
            GameObject go = MeshObject(parent, name, position, rotation, element, element);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static GameObject MeshObject(GameObject parent, string name, Vector3 position, Quaternion rotation, string meshElement, string materialElement)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one;
            SetupUtils.EnsureComponent<MeshFilter>(go).sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath(meshElement));
            SetupUtils.ConfigureUnlitRenderer(SetupUtils.EnsureComponent<MeshRenderer>(go),
                AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(materialElement)));
            return go;
        }

        /// <summary>Generated/ShootingStars: a TrailSpawner over a pool of 12 trails, driven by SynthHorizonShootingStars.</summary>
        static TrailSpawner BuildShootingStars(GameObject generated, ReactiveConfig reactive, out SynthHorizonShootingStars stars)
        {
            GameObject go = SetupUtils.EnsureChild(generated, "ShootingStars");
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath("ShootingStar"));

            var pool = new TrailRenderer[SynthHorizonLayout.ShootingStarPool];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject trailGo = SetupUtils.EnsureChild(go, $"Trail{i:00}");
                trailGo.transform.SetLocalPositionAndRotation(new Vector3(0f, -50f, 0f), Quaternion.identity);
                TrailRenderer trail = SetupUtils.EnsureComponent<TrailRenderer>(trailGo);
                trail.time = SynthHorizonLayout.ShootingStarTrailTime;
                trail.widthMultiplier = SynthHorizonLayout.ShootingStarTrailWidth;
                trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
                trail.minVertexDistance = 0.5f;
                trail.numCapVertices = 0;
                trail.autodestruct = false;
                trail.emitting = false;
                trail.alignment = LineAlignment.View;
                trail.textureMode = LineTextureMode.Stretch;
                SetupUtils.ConfigureUnlitRenderer(trail, material);
                pool[i] = trail;
            }

            TrailSpawner spawner = SetupUtils.EnsureComponent<TrailSpawner>(go);
            WireArray(spawner, "_trails", pool.Cast<Object>().ToArray());
            SetFloatProperty(spawner, "_maxPerSecond", SynthHorizonLayout.ShootingStarMaxPerSecond);

            stars = SetupUtils.EnsureComponent<SynthHorizonShootingStars>(go);
            SetupUtils.Wire(stars, "_config", reactive);
            SetupUtils.Wire(stars, "_spawner", spawner);
            return spawner;
        }

        /// <summary>Generated/Surge: 8 additive laser quads fanned from behind the sun, each sweeping ±10°.</summary>
        static SurgeSetPiece BuildSurge(GameObject generated, SynthHorizonLayout layout, out List<Behaviour> sweeps)
        {
            GameObject go = SetupUtils.EnsureChild(generated, "Surge");
            go.transform.SetLocalPositionAndRotation(SynthHorizonLayout.LaserOrigin, Quaternion.identity);
            sweeps = new List<Behaviour>();
            var renderers = new List<Object>();

            for (int i = 0; i < SynthHorizonLayout.LaserCount; i++)
            {
                GameObject laser = MeshObject(go, $"Laser{i}", Vector3.zero, Quaternion.Euler(0f, 0f, layout.LaserRolls[i]), "Laser", "Laser");
                MeshRenderer renderer = laser.GetComponent<MeshRenderer>();
                renderer.enabled = false; // SurgeSetPiece shows them during a Surge
                renderers.Add(renderer);

                SinusoidSweep sweep = SetupUtils.EnsureComponent<SinusoidSweep>(laser);
                sweep.Configure(Vector3.forward, SynthHorizonLayout.LaserSweepDegrees, SynthHorizonLayout.LaserSweepHz, layout.LaserPhases[i]);
                EditorUtility.SetDirty(sweep);
                sweeps.Add(sweep);
            }

            SurgeSetPiece surge = SetupUtils.EnsureComponent<SurgeSetPiece>(go);
            WireArray(surge, "_renderers", renderers.ToArray());
            return surge;
        }

        // ---------------------------------------------------------------- Bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);

            var reactive = AssetDatabase.LoadAssetAtPath<ReactiveConfig>(ReactiveConfigPath);
            var looper = AssetDatabase.LoadAssetAtPath<LooperConfig>(LooperConfigPath);
            var debug = AssetDatabase.LoadAssetAtPath<DebugConfig>(DebugConfigPath);
            var synthHorizon = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(DefinitionPath(ScenarioId.SynthHorizon));

            GameObject services = SetupUtils.EnsureRootObject(scene, "GameServices");
            GameBootstrap bootstrap = services.GetComponent<GameBootstrap>();
            SetupUtils.Wire(bootstrap, "_reactive", reactive);
            SetupUtils.Wire(bootstrap, "_looper", looper);

            // Reactive root: ReactiveGlobals (Phase 3 applies Synth Horizon directly) and the dev Surge shortcut.
            GameObject reactiveRoot = SetupUtils.EnsureRootObject(scene, "Reactive");
            ReactiveGlobals globals = SetupUtils.EnsureComponent<ReactiveGlobals>(reactiveRoot);
            SetupUtils.Wire(globals, "_config", reactive);
            SetupUtils.Wire(globals, "_looper", looper);
            SetupUtils.Wire(globals, "_startScenario", synthHorizon);

            DebugInputRouter debugInput = SetupUtils.EnsureComponent<DebugInputRouter>(reactiveRoot);
            SetupUtils.Wire(debugInput, "_config", debug);
            SetupUtils.Wire(debugInput, "_gripLeft", ActionReference("GripLeft"));
            SetupUtils.Wire(debugInput, "_gripRight", ActionReference("GripRight"));

            // Debug panel: under Camera Offset, DebugPanelDistance ahead and DebugPanelAzimuth to the side.
            XROrigin origin = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XROrigin>(true)).First(o => o != null);
            GameObject panel = SetupUtils.EnsureChild(origin.CameraFloorOffsetObject, "ReactiveDebugPanel");
            Vector3 direction = Quaternion.Euler(0f, debug.DebugPanelAzimuth, 0f) * Vector3.forward;
            panel.transform.SetLocalPositionAndRotation(direction * debug.DebugPanelDistance + Vector3.up * debug.DebugPanelHeight,
                Quaternion.LookRotation(direction));
            GameObject textGo = SetupUtils.EnsureChild(panel, "Text");
            TextMeshPro text = SetupUtils.EnsureComponent<TextMeshPro>(textGo);
            text.text = "Reactive debug";
            text.fontSize = 0.35f;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(0.9f, 1.1f);
            ReactiveDebugPanel debugPanel = SetupUtils.EnsureComponent<ReactiveDebugPanel>(panel);
            SetupUtils.Wire(debugPanel, "_config", debug);
            SetupUtils.Wire(debugPanel, "_text", text);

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

        // ---------------------------------------------------------------- serialized helpers

        static void WireArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetFloatProperty(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
