using System;
using System.Text;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Scenario_Selva's baked lighting (PRD 5.2): its LightingSettings (Progressive GPU, SelvaConfig's lightmap density,
    /// compressed, baked AO, no realtime GI) and the bake itself, run on demand: only when the hash of everything the
    /// lightmaps depend on (the static renderers' meshes, materials, placement and lightmap scale; the lights; the probes;
    /// the ambient; the settings; NM_Lit's Meta pass and the configs EditorGlobals reads) differs from the stamp. Before a
    /// bake, EditorGlobals.PushIdle gives the Meta pass the idle emission. The GPU lightmapper needs a graphics device:
    /// in batch mode run <see cref="BakeLightingBatch"/> without -nographics.
    /// </summary>
    public static class SelvaLighting
    {
        public const string Folder = "Assets/Config/Lighting";
        public const string SettingsPath = Folder + "/SelvaLighting.lighting";
        public const string StampPath = Folder + "/SelvaLightingStamp.asset";
        const string LitShader = "NeonMarimba/NM_Lit";
        const string ReactiveConfigPath = "Assets/Config/ReactiveConfig.asset";
        const string SelvaConfigPath = "Assets/Config/SelvaConfig.asset";
        const string DefinitionPath = "Assets/Config/Scenarios/Selva.asset";

        /// <summary>The scene's LightingSettings asset, created once and kept in step with SelvaConfig.</summary>
        public static LightingSettings ApplySettings(Scene scene, SelvaConfig selva)
        {
            SetupUtils.EnsureFolder(Folder);
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath);
            if (settings == null)
            {
                settings = new LightingSettings { name = "SelvaLighting" };
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }

            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.autoGenerate = false;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            settings.lightmapResolution = selva.NearTexelsPerMeter;
            settings.lightmapMaxSize = selva.MaxLightmapSize;
            settings.lightmapPadding = 4;
            settings.lightmapCompression = LightmapCompression.NormalQuality;
            settings.directionalityMode = LightmapsMode.NonDirectional;
            settings.ao = true;
            settings.aoMaxDistance = 1f;
            settings.directSampleCount = 32;
            settings.indirectSampleCount = 256;
            settings.environmentSampleCount = 128;
            settings.maxBounces = 2;
            settings.filteringMode = LightingSettings.FilterMode.Auto;
            EditorUtility.SetDirty(settings);
            if (Lightmapping.GetLightingSettingsForScene(scene) != settings) Lightmapping.SetLightingSettingsForScene(scene, settings);
            return settings;
        }

        /// <summary>A hash of everything the active scene's lightmaps, light probes and reflection probe are baked from.</summary>
        public static string InputsHash(Scene scene)
        {
            var text = new StringBuilder();
            LightingSettings settings = Lightmapping.GetLightingSettingsForScene(scene);
            text.Append(settings != null ? EditorJsonUtility.ToJson(settings) : "no settings").Append('|');
            text.Append(RenderSettings.ambientMode).Append(RenderSettings.ambientSkyColor).Append(RenderSettings.ambientEquatorColor)
                .Append(RenderSettings.ambientGroundColor).Append('|');
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!GameObjectUtility.AreStaticEditorFlagsSet(renderer.gameObject, StaticEditorFlags.ContributeGI)) continue;
                    var filter = renderer.GetComponent<MeshFilter>();
                    text.Append(renderer.name).Append(Dependency(filter != null ? filter.sharedMesh : null));
                    foreach (Material material in renderer.sharedMaterials) text.Append(Dependency(material));
                    text.Append(renderer.transform.localToWorldMatrix).Append(renderer.scaleInLightmap).Append(renderer.shadowCastingMode)
                        .Append(renderer.enabled && renderer.gameObject.activeInHierarchy).Append('|');
                }

                foreach (Light light in root.GetComponentsInChildren<Light>(true))
                {
                    text.Append(light.name).Append(light.type).Append(light.color).Append(light.intensity).Append(light.range)
                        .Append(light.lightmapBakeType).Append(light.shadows).Append(light.transform.localToWorldMatrix)
                        .Append(light.enabled && light.gameObject.activeInHierarchy).Append('|');
                }

                foreach (LightProbeGroup group in root.GetComponentsInChildren<LightProbeGroup>(true))
                {
                    foreach (Vector3 position in group.probePositions) text.Append(group.transform.TransformPoint(position));
                    text.Append('|');
                }

                foreach (ReflectionProbe probe in root.GetComponentsInChildren<ReflectionProbe>(true))
                {
                    text.Append(probe.transform.position).Append(probe.size).Append(probe.center).Append(probe.resolution).Append(probe.mode)
                        .Append('|');
                }
            }

            text.Append(Dependency(Shader.Find(LitShader))).Append(Dependency(AssetDatabase.LoadAssetAtPath<Object>(ReactiveConfigPath)))
                .Append(Dependency(AssetDatabase.LoadAssetAtPath<Object>(SelvaConfigPath)));
            return Hash128.Compute(text.ToString()).ToString();
        }

        /// <summary>An asset's import dependency hash (its content and import settings), or "none".</summary>
        static string Dependency(Object asset)
        {
            string path = asset != null ? AssetDatabase.GetAssetPath(asset) : null;
            return string.IsNullOrEmpty(path) ? "none" : AssetDatabase.GetAssetDependencyHash(path).ToString();
        }

        /// <summary>True when the open Selva scene's lighting is missing or was baked from other inputs.</summary>
        public static bool IsStale(Scene scene)
        {
            var stamp = AssetDatabase.LoadAssetAtPath<SelvaLightingStamp>(StampPath);
            return stamp == null || Lightmapping.lightingDataAsset == null || stamp.InputsHash != InputsHash(scene);
        }

        [MenuItem("Tools/NeonMarimba/Setup/Bake Selva Lighting")]
        public static void BakeMenu() => Bake(true);

        /// <summary>Bakes Scenario_Selva when its lighting is stale; true if it baked.</summary>
        public static bool BakeIfStale() => Bake(false);

        /// <summary>Batch entry (with a graphics device): bake if stale, then quit with 0, or 1 on failure.</summary>
        public static void BakeLightingBatch()
        {
            try
            {
                BakeIfStale();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static bool Bake(bool force)
        {
            Scene scene = EditorSceneManager.OpenScene(SetupPhase7.SelvaScenePath, OpenSceneMode.Single);
            SceneManager.SetActiveScene(scene);
            if (!force && !IsStale(scene))
            {
                Debug.Log("[Lighting] Scenario_Selva's lighting is current.");
                return false;
            }

            var selva = AssetDatabase.LoadAssetAtPath<SelvaConfig>(SelvaConfigPath);
            EditorGlobals.PushIdle(AssetDatabase.LoadAssetAtPath<ReactiveConfig>(ReactiveConfigPath), selva,
                AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(DefinitionPath));
            double start = EditorApplication.timeSinceStartup;
            if (!Lightmapping.Bake()) throw new InvalidOperationException("[Lighting] The Scenario_Selva bake failed or was cancelled.");
            EditorSceneManager.SaveScene(scene);

            SelvaLightingStamp stamp = SetupUtils.EnsureAsset<SelvaLightingStamp>(StampPath);
            stamp.InputsHash = InputsHash(scene);
            EditorUtility.SetDirty(stamp);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Lighting] Baked Scenario_Selva in {EditorApplication.timeSinceStartup - start:F0} s.");
            return true;
        }
    }
}
