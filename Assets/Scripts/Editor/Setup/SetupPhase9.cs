using System;
using System.Collections.Generic;
using System.IO;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Instrument;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 9 — the marimba (PRD GM-11b, GM-28, 5.7). Idempotent:
    /// - Configs: MarimbaVisualConfig (its frame lights synced from the ReactiveMaterialTable, which gains the kit's five
    ///   frame-light rows); InstrumentConfig.LabelFrontInset moved off the inlay's front cross strip once.
    /// - The kit: every module of Art/Models/Marimba baked by ArtMeshBaker, the mallet head twice (left and right rim glow
    ///   slots); MarimbaKit from the kit's JSON sidecars.
    /// - Materials: Marimba_Wood, Marimba_Hardware and Marimba_Emissive (NM_Lit _NM_INLAY), the contact ring (NM_Glow).
    /// - The label atlas re-baked in Chakra Petch with underlines.
    /// - Bootstrap: the instrument's wood, hardware and lights renderers (lit by probes), the contact rings, the looper
    ///   console stand, the kit's mallets, and a light probe group and a reflection probe (a placeholder environment
    ///   cubemap until Phase 10 bakes the world's).
    /// </summary>
    public static class SetupPhase9
    {
        const string ConfigFolder = "Assets/Config";
        const string KitPath = ConfigFolder + "/MarimbaKit.asset";
        const string VisualPath = ConfigFolder + "/MarimbaVisualConfig.asset";
        const string InstrumentConfigPath = ConfigFolder + "/InstrumentConfig.asset";
        const string StrikeConfigPath = ConfigFolder + "/StrikeConfig.asset";
        const string TablePath = ConfigFolder + "/ReactiveMaterialTable.asset";
        const string TableSeedPath = "ArtSource/reactive_groups.json";

        const string Area = "Marimba";
        const string ModelsFolder = "Assets/Art/Models/Marimba";
        const string MaterialsFolder = "Assets/Art/Materials/Marimba";
        const string WoodMaterialPath = MaterialsFolder + "/Marimba_Wood.mat";
        const string HardwareMaterialPath = MaterialsFolder + "/Marimba_Hardware.mat";
        const string EmissiveMaterialPath = MaterialsFolder + "/Marimba_Emissive.mat";
        const string RingMaterialPath = MaterialsFolder + "/Marimba_ContactRing.mat";
        const string RingMeshPath = "Assets/Art/Meshes/Marimba/ContactRing.asset";
        const string EnvCubemapPath = "Assets/Art/Placeholder/PH_Marimba_EnvCubemap.cubemap";
        const string LitShader = "NeonMarimba/NM_Lit";
        const string GlowShader = "NeonMarimba/NM_Glow";

        static readonly string[] KitAssets = { "MarimbaWood", "MarimbaHardware", "MarimbaEmissive" };
        const string MalletShaft = "MarimbaHardware_MalletShaft";
        const string MalletHead = "MarimbaHardware_MalletHead";

        // InstrumentConfig.LabelFrontInset before Phase 9 (now on the plain wood behind the front cross strip).
        const float OldLabelFrontInset = 0.03f;

        [MenuItem("Tools/NeonMarimba/Setup/Phase 9 - The Marimba")]
        public static void Run()
        {
            ReactiveMaterialTable table = EnsureTableRows();
            MarimbaVisualConfig visual = EnsureVisualConfig(table);
            InstrumentConfig instrument = MigrateInstrumentConfig();
            MarimbaKit kit = BuildKit(visual);
            BuildKitMaterial(WoodMaterialPath, "MarimbaWood", false, instrument, visual);
            BuildKitMaterial(HardwareMaterialPath, "MarimbaHardware", false, instrument, visual);
            BuildKitMaterial(EmissiveMaterialPath, "MarimbaEmissive", true, instrument, visual);
            BuildRingMaterial();
            EnsureRingMesh();
            EnsureEnvCubemap();
            LabelAtlasBaker.EnsureCurrent();
            AssetDatabase.SaveAssets();

            BuildBootstrapScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 9 complete.");
        }

        // ---------------------------------------------------------------- configs

        [Serializable]
        sealed class TableSeed
        {
            public ReactiveMaterialTable.Entry[] Entries;
        }

        /// <summary>Appends the seed's rows the table lacks (the kit's frame lights), keeping every tuned row.</summary>
        static ReactiveMaterialTable EnsureTableRows()
        {
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            if (table == null) throw new InvalidOperationException("[Setup] Run SetupPhase7 first: no ReactiveMaterialTable.");

            var seed = JsonUtility.FromJson<TableSeed>(File.ReadAllText(TableSeedPath));
            var rows = new List<ReactiveMaterialTable.Entry>(table.Entries);
            foreach (ReactiveMaterialTable.Entry entry in seed.Entries)
            {
                if (!table.TryGet(entry.Name, out _)) rows.Add(entry);
            }

            if (rows.Count == table.Entries.Length) return table;

            table.Entries = rows.ToArray();
            EditorUtility.SetDirty(table);
            Debug.Log($"[Setup] ReactiveMaterialTable: {rows.Count} rows.");
            return table;
        }

        static MarimbaVisualConfig EnsureVisualConfig(ReactiveMaterialTable table)
        {
            var visual = SetupUtils.EnsureAsset<MarimbaVisualConfig>(VisualPath);
            bool changed = false;
            changed |= SyncLight(ref visual.Frieze, table);
            changed |= SyncLight(ref visual.Emblem, table);
            changed |= SyncLight(ref visual.LedStrip, table);
            changed |= SyncLight(ref visual.StatusLeds, table);
            changed |= SyncLight(ref visual.Display, table);
            if (changed) EditorUtility.SetDirty(visual);
            return visual;
        }

        /// <summary>A frame light takes its row's channel, colour (linear: vertex data isn't converted) and range.</summary>
        static bool SyncLight(ref MarimbaVisualConfig.Light light, ReactiveMaterialTable table)
        {
            if (!table.TryGet(light.Row, out ReactiveMaterialTable.Entry entry))
            {
                throw new InvalidOperationException($"[Setup] No '{light.Row}' row in {TablePath}.");
            }

            var color = new Color(entry.EmissionColor.r, entry.EmissionColor.g, entry.EmissionColor.b, 1f);
            if (light.Channel == entry.Channel && light.Color == color && Mathf.Approximately(light.Idle, entry.EmissionIdle) &&
                Mathf.Approximately(light.Peak, entry.EmissionPeak)) return false;

            light.Channel = entry.Channel;
            light.Color = color;
            light.Idle = entry.EmissionIdle;
            light.Peak = entry.EmissionPeak;
            return true;
        }

        static InstrumentConfig MigrateInstrumentConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<InstrumentConfig>(InstrumentConfigPath);
            if (config == null) throw new InvalidOperationException("[Setup] Run SetupPhase2 first: no InstrumentConfig.");

            if (Mathf.Approximately(config.LabelFrontInset, OldLabelFrontInset))
            {
                var defaults = ScriptableObject.CreateInstance<InstrumentConfig>();
                config.LabelFrontInset = defaults.LabelFrontInset;
                Object.DestroyImmediate(defaults);
                EditorUtility.SetDirty(config);
            }

            return config;
        }

        // ---------------------------------------------------------------- kit

        [Serializable]
        sealed class KitJson
        {
            public string asset;
            public KitModuleJson[] modules;
        }

        [Serializable]
        sealed class KitModuleJson
        {
            public string name;
            public string mesh;
            public string axis;
            public int sign = 1;
            public float length;
            public float start;
            public float end;
            public float tile;
            public float width;
            public float side;
            public float radius;
        }

        static MarimbaKit BuildKit(MarimbaVisualConfig visual)
        {
            var kit = SetupUtils.EnsureAsset<MarimbaKit>(KitPath);
            var modules = new List<MarimbaKit.Module>();
            foreach (string asset in KitAssets)
            {
                string path = $"{ModelsFolder}/{asset}.json";
                if (!File.Exists(path)) throw new InvalidOperationException($"[Setup] Missing {path}. Build the art first (docs/ART_PIPELINE.md).");

                var json = JsonUtility.FromJson<KitJson>(File.ReadAllText(path));
                foreach (KitModuleJson m in json.modules)
                {
                    Mesh mesh = ArtMeshBaker.Bake(Area, m.mesh);
                    modules.Add(new MarimbaKit.Module
                    {
                        Name = m.name,
                        Mesh = mesh,
                        Axis = ParseAxis(m.axis),
                        Sign = m.sign < 0 ? -1 : 1,
                        Length = m.length,
                        Start = m.start,
                        End = m.end,
                        Tile = m.tile,
                        Width = m.radius > 0f ? m.radius * 2f : m.width,
                        Side = m.side,
                    });
                }
            }

            // The mallets are drawn as they are: the heads carry their rim's glow slot (left, right).
            ArtMeshBaker.Bake(Area, MalletHead, mesh => AddChannels(mesh, visual.RimSlotLeft, visual.RimIdle, visual.RimPeak), MalletHead + "_Left");
            ArtMeshBaker.Bake(Area, MalletHead, mesh => AddChannels(mesh, visual.RimSlotRight, visual.RimIdle, visual.RimPeak), MalletHead + "_Right");
            ArtMeshBaker.Bake(Area, MalletShaft, mesh => AddChannels(mesh, -1, 0f, 0f), MalletShaft + "_Drawn");

            kit.Modules = modules.ToArray();
            EditorUtility.SetDirty(kit);
            return kit;
        }

        static KitAxis ParseAxis(string axis) => axis switch
        {
            "X" => KitAxis.X,
            "Y" => KitAxis.Y,
            "Z" => KitAxis.Z,
            _ => KitAxis.None,
        };

        /// <summary>NM_Lit _NM_INLAY data for a mesh drawn as it is: TEXCOORD1 (slot, no channel), TEXCOORD2 (idle, peak), COLOR (white, mask).</summary>
        static void AddChannels(Mesh mesh, int slot, float idle, float peak)
        {
            int count = mesh.vertexCount;
            Color[] colors = mesh.colors;
            var reactive = new List<Vector2>(count);
            var emission = new List<Vector2>(count);
            var tint = new List<Color>(count);
            for (int i = 0; i < count; i++)
            {
                reactive.Add(new Vector2(slot, -1f));
                emission.Add(new Vector2(idle, peak));
                tint.Add(new Color(1f, 1f, 1f, colors.Length == count ? colors[i].r : 0f));
            }

            mesh.SetUVs(1, reactive);
            mesh.SetUVs(2, emission);
            mesh.SetColors(tint);
        }

        // ---------------------------------------------------------------- materials

        /// <summary>An NM_Lit material for one kit texture set with per-vertex reactive emission (_NM_INLAY).</summary>
        static Material BuildKitMaterial(string path, string asset, bool useEmissiveMap, InstrumentConfig instrument, MarimbaVisualConfig visual)
        {
            SetupUtils.EnsureFolder(MaterialsFolder);
            Material material = SetupUtils.EnsureMaterial(path, LitShader);
            foreach ((string property, string map) in new[] { ("_BaseMap", "Albedo"), ("_NormalMap", "Normal"), ("_ORMMap", "ORM"), ("_EmissionMap", "Emissive") })
            {
                string texturePath = $"Assets/Art/Textures/{Area}/{asset}_{map}.png";
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (texture == null && map != "Emissive") throw new InvalidOperationException($"[Setup] Missing {texturePath}. Build the art first.");
                if (material.GetTexture(property) != texture)
                {
                    material.SetTexture(property, texture);
                    EditorUtility.SetDirty(material);
                }
            }

            ScenarioSetupUtils.SetFloat(material, "_Channel", -1f);
            ScenarioSetupUtils.SetFloat(material, "_SafeChannel", -1f);
            ScenarioSetupUtils.SetFloat(material, "_EmissionIdle", 0f);
            ScenarioSetupUtils.SetFloat(material, "_EmissionPeak", 0f);
            ScenarioSetupUtils.SetFloat(material, "_InlayUseMap", useEmissiveMap ? 1f : 0f);
            ScenarioSetupUtils.SetFloat(material, "_OutOfScaleScale", instrument.OutOfScaleScale);
            ScenarioSetupUtils.SetFloat(material, "_InlayWhiten", visual.InlayWhiten);
            ScenarioSetupUtils.SetKeyword(material, "_Lightmapped", "_NM_LIGHTMAP", false);
            ScenarioSetupUtils.SetKeyword(material, "_Inlay", "_NM_INLAY", true);
            if (!material.enableInstancing)
            {
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        static void BuildRingMaterial()
        {
            Material material = SetupUtils.EnsureMaterial(RingMaterialPath, GlowShader);
            ScenarioSetupUtils.SetFloat(material, "_Shape", 4f);   // Ring
            ScenarioSetupUtils.SetFloat(material, "_RingWidth", 0.07f);
            ScenarioSetupUtils.SetFloat(material, "_Intensity", 1f);
            ScenarioSetupUtils.SetFloat(material, "_ColorSource", 0f);
            ScenarioSetupUtils.SetColor(material, "_Tint", Color.white);
        }

        /// <summary>A unit quad facing up (+Y), UV 0–1, white vertex colour, for the contact rings.</summary>
        static void EnsureRingMesh()
        {
            var mesh = new Mesh { name = "ContactRing" };
            mesh.SetVertices(new List<Vector3> { new(-0.5f, 0f, -0.5f), new(0.5f, 0f, -0.5f), new(0.5f, 0f, 0.5f), new(-0.5f, 0f, 0.5f) });
            mesh.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            mesh.SetUVs(0, new List<Vector2> { new(0f, 0f), new(1f, 0f), new(1f, 1f), new(0f, 1f) });
            mesh.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            SetupUtils.SaveMeshAsset(mesh, RingMeshPath);
        }

        /// <summary>
        /// The reflection probe's placeholder environment until Phase 10 bakes the world's (PH_): a night-sky gradient in
        /// the Selva palette, a magenta glow at the horizon and a dark teal ground, made once by code.
        /// </summary>
        static void EnsureEnvCubemap()
        {
            if (File.Exists(EnvCubemapPath)) return;

            const int size = 64;
            var cubemap = new Cubemap(size, TextureFormat.RGBAHalf, true);
            var pixels = new Color[size * size];
            for (int face = 0; face < 6; face++)
            {
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f;
                        float v = (y + 0.5f) / size * 2f - 1f;
                        pixels[y * size + x] = Environment(FaceDirection((CubemapFace)face, u, v));
                    }
                }

                cubemap.SetPixels(pixels, (CubemapFace)face);
            }

            cubemap.Apply(true);
            SetupUtils.EnsureFolder(Path.GetDirectoryName(EnvCubemapPath));
            AssetDatabase.CreateAsset(cubemap, EnvCubemapPath);
        }

        static Vector3 FaceDirection(CubemapFace face, float u, float v) => (face switch
        {
            CubemapFace.PositiveX => new Vector3(1f, -v, -u),
            CubemapFace.NegativeX => new Vector3(-1f, -v, u),
            CubemapFace.PositiveY => new Vector3(u, 1f, v),
            CubemapFace.NegativeY => new Vector3(u, -1f, -v),
            CubemapFace.PositiveZ => new Vector3(u, -v, 1f),
            _ => new Vector3(-u, -v, -1f),
        }).normalized;

        static Color Environment(Vector3 direction)
        {
            var zenith = new Color(0.020f, 0.010f, 0.045f);
            var sky = new Color(0.060f, 0.020f, 0.090f);
            var horizon = new Color(0.300f, 0.040f, 0.140f);
            var ground = new Color(0.008f, 0.025f, 0.028f);
            float y = direction.y;
            Color color = y >= 0f ? Color.Lerp(sky, zenith, Mathf.SmoothStep(0f, 1f, y)) : Color.Lerp(sky, ground, Mathf.SmoothStep(0f, 1f, -y * 4f));
            float glow = Mathf.Exp(-y * y / 0.004f);
            color += horizon * glow;
            return new Color(color.r, color.g, color.b, 1f);
        }

        // ---------------------------------------------------------------- Bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);

            // Load every asset only now: opening a scene in Single mode unloads unreferenced assets.
            var visual = AssetDatabase.LoadAssetAtPath<MarimbaVisualConfig>(VisualPath);
            var kit = AssetDatabase.LoadAssetAtPath<MarimbaKit>(KitPath);
            var wood = AssetDatabase.LoadAssetAtPath<Material>(WoodMaterialPath);
            var hardware = AssetDatabase.LoadAssetAtPath<Material>(HardwareMaterialPath);
            var lights = AssetDatabase.LoadAssetAtPath<Material>(EmissiveMaterialPath);
            var ringMaterial = AssetDatabase.LoadAssetAtPath<Material>(RingMaterialPath);
            var ringMesh = AssetDatabase.LoadAssetAtPath<Mesh>(RingMeshPath);
            var cubemap = AssetDatabase.LoadAssetAtPath<Cubemap>(EnvCubemapPath);

            XROrigin origin = FindOrigin(scene);
            Transform anchorTransform = origin.CameraFloorOffsetObject.transform.Find("InstrumentAnchor");
            if (anchorTransform == null) throw new InvalidOperationException("[Setup] Run SetupPhase1 first: no InstrumentAnchor.");

            GameObject instrument = anchorTransform.Find("Instrument")?.gameObject;
            if (instrument == null) throw new InvalidOperationException("[Setup] Run SetupPhase2 first: no Instrument.");

            int layer = LayerMask.NameToLayer("Instrument");
            LitRenderer(SetupUtils.EnsureChild(instrument, "Bars"), wood, layer);
            LitRenderer(SetupUtils.EnsureChild(instrument, "ResonatorsFrame"), hardware, layer);
            MeshFilter lightsFilter = LitRenderer(SetupUtils.EnsureChild(instrument, "Lights"), lights, layer);

            InstrumentView view = instrument.GetComponent<InstrumentView>();
            SetupUtils.Wire(view, "_visual", visual);
            SetupUtils.Wire(view, "_kit", kit);
            SetupUtils.Wire(view, "_lights", lightsFilter);
            SetupUtils.Wire(instrument.GetComponent<InstrumentGlobals>(), "_visual", visual);

            // Contact rings (GM-11b), under the Instrument: they're placed in instrument space.
            ContactRingView leftRing = Ring(instrument, "ContactRingLeft", visual, ringMesh, ringMaterial, layer);
            ContactRingView rightRing = Ring(instrument, "ContactRingRight", visual, ringMesh, ringMaterial, layer);
            InstrumentController controller = instrument.GetComponent<InstrumentController>();
            SetupUtils.Wire(controller, "_marimba", visual);
            SetupUtils.Wire(controller, "_leftRing", leftRing);
            SetupUtils.Wire(controller, "_rightRing", rightRing);

            // The looper console's stand, beside the instrument on the dominant side.
            GameObject stand = SetupUtils.EnsureChild(anchorTransform.gameObject, "LooperStand");
            MeshFilter standFilter = LitRenderer(stand, hardware, layer);
            LooperStandView standView = SetupUtils.EnsureComponent<LooperStandView>(stand);
            SetupUtils.Wire(standView, "_visual", visual);
            SetupUtils.Wire(standView, "_kit", kit);
            SetupUtils.Wire(standView, "_view", view);
            SetupUtils.Wire(standView, "_filter", standFilter);
            SetupUtils.Wire(standView, "_renderer", stand.GetComponent<MeshRenderer>());

            // The kit's mallets (SetupPhase2 builds the rig).
            var shaftMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath(Area, MalletShaft + "_Drawn"));
            Mallet(controller.LeftMallet, shaftMesh, AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath(Area, MalletHead + "_Left")), hardware);
            Mallet(controller.RightMallet, shaftMesh, AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath(Area, MalletHead + "_Right")), hardware);

            BuildProbes(scene, cubemap);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>A dynamic lit renderer: light and reflection probes, no shadows (5.5). Returns its MeshFilter.</summary>
        static MeshFilter LitRenderer(GameObject go, Material material, int layer)
        {
            go.layer = layer;
            MeshFilter filter = SetupUtils.EnsureComponent<MeshFilter>(go);
            var renderer = SetupUtils.EnsureComponent<MeshRenderer>(go);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return filter;
        }

        static ContactRingView Ring(GameObject instrument, string name, MarimbaVisualConfig visual, Mesh mesh, Material material, int layer)
        {
            GameObject go = SetupUtils.EnsureChild(instrument, name);
            go.layer = layer;
            SetupUtils.EnsureComponent<MeshFilter>(go).sharedMesh = mesh;
            var renderer = SetupUtils.EnsureComponent<MeshRenderer>(go);
            SetupUtils.ConfigureUnlitRenderer(renderer, material);
            ContactRingView view = SetupUtils.EnsureComponent<ContactRingView>(go);
            SetupUtils.Wire(view, "_visual", visual);
            SetupUtils.Wire(view, "_renderer", renderer);
            return view;
        }

        static void Mallet(MalletRig rig, Mesh shaftMesh, Mesh headMesh, Material material)
        {
            var serialized = new SerializedObject(rig);
            var shaft = (Transform)serialized.FindProperty("_shaft").objectReferenceValue;
            var head = (Transform)serialized.FindProperty("_head").objectReferenceValue;
            foreach ((Transform part, Mesh mesh) in new[] { (shaft, shaftMesh), (head, headMesh) })
            {
                MeshFilter filter = part.GetComponent<MeshFilter>();
                if (filter.sharedMesh != mesh) filter.sharedMesh = mesh;
                LitRenderer(part.gameObject, material, part.gameObject.layer);
            }
        }

        /// <summary>
        /// A light probe group on a 0.5 m grid around the play area (unbaked until Phase 10: the ambient probe lights the
        /// marimba meanwhile) and a box reflection probe on the placeholder environment.
        /// </summary>
        static void BuildProbes(Scene scene, Cubemap cubemap)
        {
            GameObject root = SetupUtils.EnsureRootObject(scene, "MarimbaProbes");
            var group = SetupUtils.EnsureComponent<LightProbeGroup>(root);
            var positions = new List<Vector3>();
            for (float x = -1.5f; x <= 1.501f; x += 0.5f)
            {
                for (float y = 0.5f; y <= 2.001f; y += 0.5f)
                {
                    for (float z = -1.0f; z <= 1.501f; z += 0.5f) positions.Add(new Vector3(x, y, z));
                }
            }

            group.probePositions = positions.ToArray();

            GameObject probeObject = SetupUtils.EnsureChild(root, "ReflectionProbe");
            probeObject.transform.localPosition = new Vector3(0f, 1.2f, 0.3f);
            var probe = SetupUtils.EnsureComponent<ReflectionProbe>(probeObject);
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = cubemap;
            probe.size = new Vector3(6f, 3f, 6f);
            probe.center = Vector3.zero;
            probe.boxProjection = false;
            probe.importance = 1;
        }

        static XROrigin FindOrigin(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var origin = root.GetComponentInChildren<XROrigin>(true);
                if (origin != null) return origin;
            }

            throw new InvalidOperationException("[Setup] Run SetupPhase1 first: Bootstrap has no XR Origin.");
        }
    }
}
