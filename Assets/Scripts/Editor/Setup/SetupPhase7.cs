using System;
using System.Collections.Generic;
using System.Linq;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.MeshGen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UayBalam.NeonMarimba.Editor.Setup.ScenarioSetupUtils;
using Object = UnityEngine.Object;
using Layout = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 7 (PRD v2.0, v2.1): the shipping build. Sets Build Settings to Bootstrap and the shipping scenes that exist
    /// (Phase 14 adds Scenario_Pakal once it has built it); boots Selva Lacandona (ScenarioService, ReactiveGlobals with
    /// SelvaConfig as the default world look, also Selva's definition's World) and gives GameBootstrap the catalog, so
    /// world select and switching follow how many worlds ship; deletes Selva Neón's generated PH_Selva_ assets; rebuilds
    /// Scenario_Selva's Generated root as the GM-20 gray box (hex deck, ground, NM_Sky dome, PH_Lacandona_ markers), piece
    /// by piece until Phase 10's World replaces it; once the World replaces every piece, the PH_Lacandona_ assets go.
    /// Art (PRD 5.7): seeds the ReactiveMaterialTable from the demo's groups (once; Phase 10 tunes the asset), bakes the
    /// Blender stela into Art/Meshes, builds its NM_Lit material from the table and places four stelae at the GM-20
    /// positions. Objects update in place by name. Idempotent.
    /// </summary>
    public static class SetupPhase7
    {
        public const string SelvaScenePath = "Assets/Scenes/Scenario_Selva.unity";

        const string ConfigFolder = "Assets/Config";
        const string CatalogPath = ConfigFolder + "/ScenarioCatalog.asset";
        const string SelvaConfigPath = ConfigFolder + "/SelvaConfig.asset";
        const string OldSelvaPrefix = "PH_Selva_";
        const string SkyShader = "NeonMarimba/NM_Sky";
        const string LitShader = "NeonMarimba/NM_Lit";
        const string ReactiveConfigPath = ConfigFolder + "/ReactiveConfig.asset";
        const string TablePath = ConfigFolder + "/ReactiveMaterialTable.asset";
        const string TableSeedPath = "ArtSource/reactive_groups.json";
        const string ArtMaterialsFolder = "Assets/Art/Materials";
        const string StelaRow = "AR_Stela_Glyphs";

        [MenuItem("Tools/NeonMarimba/Setup/Phase 7 - Selva Lacandona")]
        public static void Run()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            if (catalog == null) throw new InvalidOperationException($"[Setup] Missing {CatalogPath}. Run Phase 3 first.");

            ScenarioDefinition[] shipping = catalog.Scenarios.Where(d => d != null && d.Shipping).ToArray();
            if (shipping.Length == 0) throw new InvalidOperationException("[Setup] No shipping scenario in the catalog.");

            var selva = SetupUtils.EnsureAsset<SelvaConfig>(SelvaConfigPath);
            SetWorld(catalog.Get(ScenarioId.Selva), selva);
            EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<ReactiveConfig>(ReactiveConfigPath)); // GM-13b fields
            ReactiveMaterialTable table = BuildReactiveTable();
            BuildSelvaAssets(ReplacedSelvaPieces());
            ArtMeshBaker.Bake("Selva", "MayaStela");
            BuildArtMaterial("Selva", "MayaStela", StelaRow, table, true);
            AssetDatabase.SaveAssets();
            BuildSelvaScene();
            DeleteSelvaNeonAssets();
            BuildBootstrapScene(shipping[0].Id);
            ApplyBuildScenes(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 7 complete.");
        }

        /// <summary>Build Settings: Bootstrap, then each shipping world's scene that has been built, in catalog order.</summary>
        public static void ApplyBuildScenes(ScenarioCatalog catalog)
        {
            var scenes = new List<string> { SetupPhase0.BootstrapScenePath };
            scenes.AddRange(catalog.Scenarios.Where(d => d != null && d.Shipping).Select(d => $"Assets/Scenes/{d.SceneName}.unity")
                .Where(System.IO.File.Exists));
            SetupUtils.SetBuildScenes(scenes.ToArray());
        }

        /// <summary>A world definition's config (its fog and key light follow it, GM-18).</summary>
        public static void SetWorld(ScenarioDefinition definition, ScriptableObject world)
        {
            if (definition == null || definition.World == world) return;

            var serialized = new SerializedObject(definition);
            serialized.FindProperty(nameof(ScenarioDefinition.World)).objectReferenceValue = world;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static string L(string element) => $"PH_Lacandona_{element}";

        /// <summary>The gray box's pieces under Scenario_Selva/ScenarioRoot/Generated (the stelae are the real art).</summary>
        static readonly string[] GrayBoxPieces =
        {
            "Deck", "Ground", "Sky", "Heliconias", "HardwareMarkers", "CeibaMarkers", "Temple", "TempleEdges", "Mandala",
        };

        /// <summary>Every PH_Lacandona_ mesh and material (and the single Markers mesh of the first gray box).</summary>
        static readonly string[] Placeholders =
        {
            "Deck", "Ground", "Sky", "Heliconias", "HardwareMarkers", "CeibaMarkers", "Markers", "Temple", "TempleEdges", "Mandala",
            "DeckMat", "GroundMat", "SkyMat", "HeliconiaMat", "MarkerMat", "TempleMat", "TempleEdgeMat", "MandalaMat",
        };

        /// <summary>The gray-box pieces Phase 10's World already replaces in Scenario_Selva (none before it exists).</summary>
        static HashSet<string> ReplacedSelvaPieces()
        {
            if (!System.IO.File.Exists(SelvaScenePath)) return new HashSet<string>();
            Scene scene = EditorSceneManager.OpenScene(SelvaScenePath, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "ScenarioRoot") return SetupPhase10.ReplacedGrayBox(root);
            }

            return new HashSet<string>();
        }

        // ---------------------------------------------------------------- Selva Lacandona gray box (GM-20)

        /// <summary>
        /// The gray box's meshes and materials, while any of its pieces is still in use; once Phase 10's World replaces
        /// them all, the PH_Lacandona_ assets are deleted instead.
        /// </summary>
        static void BuildSelvaAssets(HashSet<string> replaced)
        {
            if (replaced.IsSupersetOf(GrayBoxPieces))
            {
                foreach (string name in Placeholders)
                {
                    foreach (string path in new[] { MeshPath(L(name)), MaterialPath(L(name)) })
                    {
                        if (AssetDatabase.LoadAssetAtPath<Object>(path) != null && AssetDatabase.DeleteAsset(path)) Debug.Log($"[Setup] Deleted {path}.");
                    }
                }

                return;
            }

            var data = new MeshData(16384);
            var part = new MeshData(512);

            DiscBuilder.Build(data, Layout.DeckRadius, Layout.DeckSegments);
            SaveMesh(data, L("Deck"));

            // The ground starts at the deck's edge, so the two never overlap.
            data.Clear();
            AnnulusBuilder.Build(data, Layout.DeckRadius, Layout.GroundRadius, Layout.GroundSegments, false);
            SaveMesh(data, L("Ground"));

            data.Clear();
            IcosphereBuilder.Build(data, 3, Layout.SkyRadius, true);
            SaveMesh(data, L("Sky"));

            // Heliconias: a stem and a bract, stamped with their pitch class (GM-19: C on the left, B on the right).
            data.Clear();
            for (int ring = 0; ring < 2; ring++)
            {
                float height = ring == 0 ? 2.2f : 2.7f;
                for (int pc = 0; pc < 12; pc++)
                {
                    part.Clear();
                    SlabBuilder.Build(part, new Vector3(0f, height * 0.5f, 0f), 0.08f, height, 0.08f);
                    SlabBuilder.Build(part, new Vector3(0f, height + 0.25f, 0f), 0.35f, 0.5f, 0.12f);
                    LaneStamp.Stamp(part, pc);
                    Layout.Placement placement = Layout.Heliconia(ring, pc);
                    data.Append(part, Matrix4x4.TRS(placement.Position, placement.FacingDeck, Vector3.one));
                }
            }

            SaveMesh(data, L("Heliconias"));

            // The speakers, lamps and signs as dark blocks at their places, in one mesh.
            data.Clear();
            for (int i = 0; i < Layout.SpeakerAzimuths.Length; i++)
            {
                AppendSlab(data, part, Layout.Speaker(i), new Vector3(0f, 0.9f, 0f), new Vector3(1.0f, 1.8f, 0.8f));
            }

            for (int i = 0; i < Layout.LampAzimuths.Length; i++)
            {
                AppendSlab(data, part, Layout.Lamp(i), new Vector3(0f, 1.3f, 0f), new Vector3(0.15f, 2.6f, 0.15f));
                AppendSlab(data, part, Layout.Lamp(i), new Vector3(0f, 2.75f, 0f), new Vector3(0.4f, 0.3f, 0.4f));
            }

            foreach (Layout.Placement sign in Layout.Signs)
            {
                AppendSlab(data, part, sign, Vector3.zero, new Vector3(6.0f, 1.5f, 0.2f));
            }

            SaveMesh(data, L("HardwareMarkers"));

            // The hero ceibas as trunks with flat canopies.
            data.Clear();
            for (int i = 0; i < Layout.CeibaCount; i++)
            {
                part.Clear();
                CylinderBandBuilder.Build(part, 1.2f, 18f, 12, 9f, false);
                int canopy = part.VertexCount;
                AnnulusBuilder.Build(part, 0.5f, 7f, 16, true);
                for (int v = canopy; v < part.VertexCount; v++) part.Vertices[v] += new Vector3(0f, 18f, 0f);
                data.Append(part, Matrix4x4.Translate(Layout.Ceiba(i).Position));
            }

            SaveMesh(data, L("CeibaMarkers"));

            // The temple-megastructure and its edges, around its own base center.
            data.Clear();
            StepPyramidBuilder.Build(data, 5, Layout.TempleBase, 12f, Layout.TempleHeight);
            SaveMesh(data, L("Temple"));

            data.Clear();
            StepPyramidBuilder.BuildEdges(data, 5, Layout.TempleBase, 12f, Layout.TempleHeight, 0.3f);
            SaveMesh(data, L("TempleEdges"));

            // The mandala: a halo and a core ring, built flat and turned to face the deck in the scene.
            data.Clear();
            AnnulusBuilder.Build(data, Layout.CrownRadius - 1.5f, Layout.CrownRadius, 64, true);
            AnnulusBuilder.Build(data, 1.5f, 2.5f, 32, true);
            SaveMesh(data, L("Mandala"));

            // Materials.
            Material deck = EnsureMaterial(L("DeckMat"), RippleSurface);
            SetFloat(deck, "_Mode", 4f);
            SetFloat(deck, "_CellSize", Layout.DeckTile);
            SetFloat(deck, "_LineWidth", Layout.DeckSeamWidth);
            SetFloat(deck, "_SafeBand", 3f);
            SetFloat(deck, "_SafeLineGain", 2f);
            SetFloat(deck, "_RimOnsetGain", 2f);
            SetFloat(deck, "_RimInner", Layout.DeckRadius - Layout.DeckRimWidth);
            SetFloat(deck, "_RimStripe", 0.2f);
            SetColor(deck, "_RimColor", Hex("#FFB000"));
            SetFloat(deck, "_RimBrightness", 0.6f);

            Material ground = EnsureMaterial(L("GroundMat"), RippleSurface);
            SetFloat(ground, "_Mode", 3f);
            SetFloat(ground, "_FadeStart", Layout.GroundFadeStart);
            SetFloat(ground, "_FadeEnd", Layout.GroundFadeEnd);

            EnsureMaterial(L("SkyMat"), SkyShader);

            Material heliconia = EnsureMaterial(L("HeliconiaMat"), NeonUnlit);
            SetColor(heliconia, "_BaseColor", Hex("#06100C"));
            SetFloat(heliconia, "_EmissionSource", 0f);
            SetFloat(heliconia, "_EmissionBase", 0.35f);
            SetFloat(heliconia, "_EmissionGain", 1.2f);

            Material marker = EnsureMaterial(L("MarkerMat"), NeonUnlit);
            SetColor(marker, "_BaseColor", Hex("#0A0F12"));
            SetFloat(marker, "_EmissionSource", 3f);
            SetFloat(marker, "_EmissionBase", 0.08f);
            SetFloat(marker, "_EmissionGain", 0f);
            SetFloat(marker, "_RimPower", 2.5f);
            SetKeyword(marker, "_Rim", "_NM_RIM", true);

            Material temple = EnsureMaterial(L("TempleMat"), NeonUnlit);
            SetColor(temple, "_BaseColor", Hex("#07090C"));
            SetFloat(temple, "_EmissionBase", 0f);
            SetFloat(temple, "_EmissionGain", 0f);

            // Large-area elements read only the safe Low register (GM-15).
            Material edges = EnsureMaterial(L("TempleEdgeMat"), NeonUnlit);
            SetColor(edges, "_BaseColor", Hex("#07090C"));
            SetFloat(edges, "_EmissionSource", 2f);
            SetColor(edges, "_EmissionColor", Hex("#FF2E97"));
            SetFloat(edges, "_EmissionBase", 0.4f);
            SetFloat(edges, "_EmissionGain", 0.6f);
            SetFloat(edges, "_UseSafeRegister", 1f);
            SetFloat(edges, "_SafeChannel", 0f);

            Material mandala = EnsureMaterial(L("MandalaMat"), NeonUnlit);
            SetColor(mandala, "_BaseColor", Hex("#07090C"));
            SetFloat(mandala, "_EmissionSource", 3f);
            SetFloat(mandala, "_EmissionBase", 0.5f);
            SetFloat(mandala, "_EmissionGain", 0.6f);
            SetFloat(mandala, "_UseSafeRegister", 1f);
            SetFloat(mandala, "_SafeChannel", 0f);
        }

        // ---------------------------------------------------------------- art (PRD 5.7)

        [Serializable]
        sealed class TableSeed
        {
            public ReactiveMaterialTable.Entry[] Entries;
        }

        /// <summary>The table, seeded from the demo's 81 groups only while it is empty, so tuning in the asset stays.</summary>
        static ReactiveMaterialTable BuildReactiveTable()
        {
            var table = SetupUtils.EnsureAsset<ReactiveMaterialTable>(TablePath);
            if (table.Entries != null && table.Entries.Length > 0) return table;

            var seed = JsonUtility.FromJson<TableSeed>(System.IO.File.ReadAllText(TableSeedPath));
            table.Entries = seed.Entries;
            EditorUtility.SetDirty(table);
            return table;
        }

        /// <summary>
        /// The NM_Lit material Assets/Art/Materials/&lt;Area&gt;/&lt;row&gt;.mat: the asset's baked maps and its reactive
        /// table row (linear colours are set as gamma, which Unity linearizes).
        /// </summary>
        static Material BuildArtMaterial(string area, string asset, string row, ReactiveMaterialTable table, bool isStatic)
        {
            if (!table.TryGet(row, out ReactiveMaterialTable.Entry entry))
            {
                throw new InvalidOperationException($"[Setup] No '{row}' row in {TablePath}.");
            }

            string folder = $"{ArtMaterialsFolder}/{area}";
            SetupUtils.EnsureFolder(folder);
            Material material = SetupUtils.EnsureMaterial($"{folder}/{row}.mat", LitShader);
            foreach ((string property, string map) in new[]
                     {
                         ("_BaseMap", "Albedo"), ("_NormalMap", "Normal"), ("_ORMMap", "ORM"), ("_EmissionMap", "Emissive"),
                     })
            {
                string path = $"Assets/Art/Textures/{area}/{asset}_{map}.png";
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null) throw new InvalidOperationException($"[Setup] Missing {path}. Build the art first (docs/ART_PIPELINE.md).");
                if (material.GetTexture(property) != texture) material.SetTexture(property, texture);
            }

            SetFloat(material, "_Channel", entry.Channel);
            SetFloat(material, "_SafeChannel", entry.LargeArea ? entry.SafeChannel : -1);
            SetColor(material, "_EmissionColor", entry.EmissionColor.gamma);
            SetFloat(material, "_EmissionIdle", entry.EmissionIdle);
            SetFloat(material, "_EmissionPeak", entry.EmissionPeak);
            SetColor(material, "_AlbedoIdle", entry.AlbedoIdle.gamma);
            SetColor(material, "_AlbedoPeak", entry.AlbedoPeak.gamma);
            SetKeyword(material, "_Lightmapped", "_NM_LIGHTMAP", isStatic);
            material.enableInstancing = true;
            return material;
        }

        /// <summary>A static, lit renderer: probes until Phase 10 bakes the lightmaps; no shadows (5.5).</summary>
        static GameObject LitStaticObject(GameObject parent, string name, Vector3 position, Quaternion rotation, Mesh mesh, Material material)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one;
            SetupUtils.EnsureComponent<MeshFilter>(go).sharedMesh = mesh;
            var renderer = SetupUtils.EnsureComponent<MeshRenderer>(go);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.BlendProbes;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            return go;
        }

        static void AppendSlab(MeshData into, MeshData part, Layout.Placement placement, Vector3 center, Vector3 size)
        {
            part.Clear();
            SlabBuilder.Build(part, center, size.x, size.y, size.z);
            into.Append(part, Matrix4x4.TRS(placement.Position, placement.FacingDeck, Vector3.one));
        }

        static void BuildSelvaScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SelvaScenePath);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            // Load assets only now: opening a scene in Single mode unloads unreferenced assets.
            var definition = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>($"{ConfigFolder}/Scenarios/{ScenarioId.Selva}.asset");

            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            ScenarioRoot scenarioRoot = SetupUtils.EnsureComponent<ScenarioRoot>(root);
            GameObject generated = SetupUtils.EnsureChild(root, "Generated");

            // Selva Neón's objects (and anything else not built here) go, and so does each piece Phase 10's world has
            // replaced (SetupPhase10.ReplacedGrayBox).
            HashSet<string> replaced = SetupPhase10.ReplacedGrayBox(root);
            var expected = new HashSet<string>(GrayBoxPieces) { "Stelae" };
            expected.ExceptWith(replaced);
            RemoveUnexpectedChildren(generated, expected);
            bool Keep(string piece) => expected.Contains(piece);

            // Until Phase 10 bakes the lighting, NM_Lit's probe path sees this ambient: the palette's night, teal at the
            // horizon.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#1A0B2E");
            RenderSettings.ambientEquatorColor = Hex("#0E2A2A");
            RenderSettings.ambientGroundColor = Hex("#070D13");
            RenderSettings.ambientIntensity = 1f;

            // The ground sits just under the deck's plane so their edges never z-fight.
            if (Keep("Deck")) StaticMeshObject(generated, "Deck", Vector3.zero, Quaternion.identity, LoadMesh(L("Deck")), LoadMaterial(L("DeckMat")));
            if (Keep("Ground"))
            {
                StaticMeshObject(generated, "Ground", new Vector3(0f, -0.005f, 0f), Quaternion.identity, LoadMesh(L("Ground")),
                    LoadMaterial(L("GroundMat")));
            }

            if (Keep("Sky")) StaticMeshObject(generated, "Sky", Vector3.zero, Quaternion.identity, LoadMesh(L("Sky")), LoadMaterial(L("SkyMat")));
            if (Keep("Heliconias"))
            {
                StaticMeshObject(generated, "Heliconias", Vector3.zero, Quaternion.identity, LoadMesh(L("Heliconias")),
                    LoadMaterial(L("HeliconiaMat")));
            }

            foreach (string markers in new[] { "HardwareMarkers", "CeibaMarkers" })
            {
                if (Keep(markers)) StaticMeshObject(generated, markers, Vector3.zero, Quaternion.identity, LoadMesh(L(markers)), LoadMaterial(L("MarkerMat")));
            }
            if (Keep("Temple"))
            {
                StaticMeshObject(generated, "Temple", Layout.TemplePosition, Quaternion.identity, LoadMesh(L("Temple")), LoadMaterial(L("TempleMat")));
            }

            if (Keep("TempleEdges"))
            {
                StaticMeshObject(generated, "TempleEdges", Layout.TemplePosition, Quaternion.identity, LoadMesh(L("TempleEdges")),
                    LoadMaterial(L("TempleEdgeMat")));
            }

            if (Keep("Mandala"))
            {
                Quaternion facingDeck = Quaternion.FromToRotation(Vector3.up, -Layout.CrownPosition.normalized);
                StaticMeshObject(generated, "Mandala", Layout.CrownPosition, facingDeck, LoadMesh(L("Mandala")), LoadMaterial(L("MandalaMat")));
            }

            // The Maya numeral stelae (GM-20): the Blender pilot asset, its panel toward the deck.
            if (Keep("Stelae"))
            {
                GameObject stelae = SetupUtils.EnsureChild(generated, "Stelae");
                stelae.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var stelaMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Selva", "MayaStela"));
                var stelaMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{ArtMaterialsFolder}/Selva/{StelaRow}.mat");
                for (int i = 0; i < Layout.StelaAzimuths.Length; i++)
                {
                    Layout.Placement placement = Layout.Stela(i);
                    LitStaticObject(stelae, $"Stela{i}", placement.Position, placement.FacingDeck, stelaMesh, stelaMaterial);
                }
            }

            SetupUtils.Wire(scenarioRoot, "_definition", definition);
            WireArray(scenarioRoot, "_reactors", Array.Empty<Object>());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Selva Neón's generated meshes and materials (v1.1 GM-23), once nothing references them.</summary>
        static void DeleteSelvaNeonAssets()
        {
            var paths = new List<string>();
            foreach (string folder in new[] { PlaceholderFolder, MeshFolder })
            {
                foreach (string guid in AssetDatabase.FindAssets(OldSelvaPrefix, new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/') == folder &&
                        System.IO.Path.GetFileName(path).StartsWith(OldSelvaPrefix, StringComparison.Ordinal))
                    {
                        paths.Add(path);
                    }
                }
            }

            foreach (string path in paths.Distinct())
            {
                Debug.Log($"[Setup] Deleting {path}.");
                AssetDatabase.DeleteAsset(path);
            }
        }

        // ---------------------------------------------------------------- Bootstrap

        static void BuildBootstrapScene(ScenarioId boot)
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);

            // Load assets only now: opening a scene in Single mode unloads unreferenced assets.
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            var selva = AssetDatabase.LoadAssetAtPath<SelvaConfig>(SelvaConfigPath);

            GameBootstrap bootstrap = SetupUtils.EnsureRootObject(scene, "GameServices").GetComponent<GameBootstrap>();
            SetupUtils.Wire(bootstrap, "_scenarios", catalog);

            ScenarioService service = SetupUtils.EnsureRootObject(scene, "Scenarios").GetComponent<ScenarioService>();
            SetupUtils.WireEnum(service, "_bootScenario", (int)boot);

            ReactiveGlobals globals = SetupUtils.EnsureRootObject(scene, "Reactive").GetComponent<ReactiveGlobals>();
            SetupUtils.Wire(globals, "_startScenario", catalog.Get(boot));
            SetupUtils.Wire(globals, "_defaultWorld", selva);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
