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
    /// A world scene's baked lighting (PRD 5.2): its LightingSettings (Progressive GPU, the world's lightmap density,
    /// compressed, baked AO, no realtime GI) and the bake itself, run on demand: only when the hash of everything the bake
    /// reads differs from the world's <see cref="LightingStamp"/>. The hash (formula 2, v2.1) covers the static renderers'
    /// meshes, placement and lightmap scale, what NM_Lit's Meta pass reads from their materials (keywords, albedo and
    /// emissive maps, the idle colours: <see cref="MetaPassVersion"/>), the lights, the probes, the ambient, the settings
    /// and the configs EditorGlobals reads; so a shader property the bake doesn't read doesn't stale every world. Before a
    /// bake, EditorGlobals.PushIdle gives the Meta pass the idle emission. After it, the baked reflection probes are rendered
    /// again on their own (<see cref="RebakeReflectionProbes"/>). The GPU lightmapper needs a graphics device: in batch mode
    /// run a world's BakeLightingBatch without -nographics.
    /// </summary>
    public static class WorldLighting
    {
        public const string Folder = "Assets/Config/Lighting";
        public const int Formula = 2;

        /// <summary>
        /// The version of NM_Lit's Meta pass: bump it when the pass's output changes for materials that exist (a new mode
        /// no material uses yet needs no bump), so every world's lightmaps go stale.
        /// </summary>
        public const int MetaPassVersion = 1;

        const string LitShader = "NeonMarimba/NM_Lit";
        const string ReactiveConfigPath = "Assets/Config/ReactiveConfig.asset";

        /// <summary>Which world: its scene, lighting assets, config (fog, key light) and definition (palette).</summary>
        public sealed class Target
        {
            public string Name;
            public string ScenePath;
            public string ConfigPath;
            public string DefinitionPath;

            public string SettingsPath => $"{Folder}/{Name}Lighting.lighting";
            public string StampPath => $"{Folder}/{Name}LightingStamp.asset";
        }

        /// <summary>The scene's LightingSettings asset, created once and kept in step with the world's densities.</summary>
        public static LightingSettings ApplySettings(Scene scene, Target target, float texelsPerMeter, int maxLightmapSize)
        {
            SetupUtils.EnsureFolder(Folder);
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(target.SettingsPath);
            if (settings == null)
            {
                settings = new LightingSettings { name = $"{target.Name}Lighting" };
                AssetDatabase.CreateAsset(settings, target.SettingsPath);
            }

            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.autoGenerate = false;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            settings.lightmapResolution = texelsPerMeter;
            settings.lightmapMaxSize = maxLightmapSize;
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

        /// <summary>A hash of everything the scene's lightmaps, light probes and reflection probe are baked from (formula 2).</summary>
        public static string InputsHash(Scene scene, Target target) => Hash(scene, target, MetaState);

        /// <summary>Phase 10's hash (formula 1): every material's and NM_Lit's import hashes. Kept to migrate a stamp once.</summary>
        static string LegacyInputsHash(Scene scene, Target target) =>
            Hash(scene, target, Dependency, Dependency(Shader.Find(LitShader)));

        static string Hash(Scene scene, Target target, Func<Material, string> material, string shader = null)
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
                    foreach (Material item in renderer.sharedMaterials) text.Append(material(item));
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

            text.Append(shader ?? $"meta{MetaPassVersion}").Append(Dependency(AssetDatabase.LoadAssetAtPath<Object>(ReactiveConfigPath)))
                .Append(Dependency(AssetDatabase.LoadAssetAtPath<Object>(target.ConfigPath)));
            return Hash128.Compute(text.ToString()).ToString();
        }

        /// <summary>The properties NM_Lit's Meta pass bakes from a material; any other shader: its import hash and its shader's.</summary>
        static string MetaState(Material material)
        {
            if (material == null) return "none";
            if (material.shader == null || material.shader.name != LitShader) return Dependency(material) + Dependency(material.shader);
            var text = new StringBuilder(material.shader.name);
            string[] keywords = material.shaderKeywords;
            Array.Sort(keywords, StringComparer.Ordinal);
            text.Append(string.Join(",", keywords)).Append(material.globalIlluminationFlags);
            foreach (string map in new[] { "_BaseMap", "_EmissionMap" })
            {
                text.Append(Dependency(material.GetTexture(map))).Append(material.GetTextureScale(map)).Append(material.GetTextureOffset(map));
            }

            foreach (string color in new[] { "_BaseColor", "_AlbedoIdle", "_EmissionColor", "_EmissionColor2", "_EmissionColor3" })
            {
                text.Append(material.GetColor(color));
            }

            foreach (string value in new[] { "_EmissionIdle", "_EmissionIdle2", "_EmissionIdle3", "_MetaEmissionScale", "_Cutoff" })
            {
                text.Append(material.GetFloat(value)).Append(',');
            }

            if (material.IsKeywordEnabled("_NM_ZONES")) text.Append(material.GetColor("_EmissionColor4")).Append(material.GetFloat("_EmissionIdle4"));
            return text.ToString();
        }

        /// <summary>An asset's import dependency hash (its content and import settings), or "none".</summary>
        static string Dependency(Object asset)
        {
            string path = asset != null ? AssetDatabase.GetAssetPath(asset) : null;
            return string.IsNullOrEmpty(path) ? "none" : AssetDatabase.GetAssetDependencyHash(path).ToString();
        }

        /// <summary>True when the open world scene's lighting is missing or was baked from other inputs.</summary>
        public static bool IsStale(Scene scene, Target target)
        {
            var stamp = AssetDatabase.LoadAssetAtPath<LightingStamp>(target.StampPath);
            return stamp == null || stamp.Formula != Formula || Lightmapping.lightingDataAsset == null ||
                   stamp.InputsHash != InputsHash(scene, target);
        }

        /// <summary>
        /// A stamp from an older formula is rewritten in the current one when it still matches its own formula (the
        /// lightmaps are current), so a formula change needs no rebake; otherwise it stays and the world reads stale.
        /// </summary>
        public static void MigrateStamp(Scene scene, Target target)
        {
            var stamp = AssetDatabase.LoadAssetAtPath<LightingStamp>(target.StampPath);
            if (stamp == null || stamp.Formula == Formula) return;
            if (stamp.Formula > 1 || stamp.InputsHash != LegacyInputsHash(scene, target))
            {
                Debug.LogWarning($"[Lighting] {target.Name}'s stamp (formula {stamp.Formula}) doesn't match its lightmaps: rebake it.");
                return;
            }

            stamp.InputsHash = InputsHash(scene, target);
            stamp.Formula = Formula;
            EditorUtility.SetDirty(stamp);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Lighting] {target.Name}'s stamp moved to formula {Formula} (what the bake reads); no rebake needed.");
        }

        /// <summary>Bakes the world when its lighting is stale (or always, with <paramref name="force"/>); true if it baked.</summary>
        public static bool Bake(Target target, bool force)
        {
            Scene scene = EditorSceneManager.OpenScene(target.ScenePath, OpenSceneMode.Single);
            SceneManager.SetActiveScene(scene);
            if (!force && !IsStale(scene, target))
            {
                Debug.Log($"[Lighting] {target.Name}'s lighting is current.");
                return false;
            }

            EditorGlobals.PushIdle(AssetDatabase.LoadAssetAtPath<ReactiveConfig>(ReactiveConfigPath),
                AssetDatabase.LoadAssetAtPath<ScriptableObject>(target.ConfigPath),
                AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(target.DefinitionPath));
            double start = EditorApplication.timeSinceStartup;
            if (!Lightmapping.Bake()) throw new InvalidOperationException($"[Lighting] The {target.Name} bake failed or was cancelled.");
            RebakeReflectionProbes(scene, target);
            EditorSceneManager.SaveScene(scene);

            LightingStamp stamp = SetupUtils.EnsureAsset<LightingStamp>(target.StampPath);
            stamp.InputsHash = InputsHash(scene, target);
            stamp.Formula = Formula;
            EditorUtility.SetDirty(stamp);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Lighting] Baked {target.Name} in {EditorApplication.timeSinceStartup - start:F0} s.");
            return true;
        }

        /// <summary>
        /// Renders the scene's baked reflection probes again on their own, over what the full bake wrote. Phase 16: the crypt's
        /// full GPU bake twice wrote its probe's +X face saturated (65504 in every texel), which washed every surface on the
        /// device toward white; a probe baked alone after it, with the same globals and lightmaps, came out clean.
        /// </summary>
        static void RebakeReflectionProbes(Scene scene, Target target)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (ReflectionProbe probe in root.GetComponentsInChildren<ReflectionProbe>(true))
                {
                    if (probe.mode != UnityEngine.Rendering.ReflectionProbeMode.Baked || probe.bakedTexture == null) continue;
                    string path = AssetDatabase.GetAssetPath(probe.bakedTexture);
                    if (!Lightmapping.BakeReflectionProbe(probe, path))
                        throw new InvalidOperationException($"[Lighting] {target.Name}: re-baking {probe.name} failed.");
                }
            }
        }

        /// <summary>Batch entry (with a graphics device): bake if stale, then quit with 0, or 1 on failure.</summary>
        public static void BakeBatch(params Target[] targets)
        {
            try
            {
                foreach (Target target in targets) Bake(target, false);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
