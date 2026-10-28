using System;
using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.MeshGen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UayBalam.NeonMarimba.Editor.Setup.ScenarioSetupUtils;
using Object = UnityEngine.Object;
using Layout = UayBalam.NeonMarimba.Scenarios.Pakal.PakalLayout;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 14 (PRD v2.1): Tumba de Pakal ships beside Selva Lacandona. Creates PakalConfig (the crypt's fog, key light and
    /// ambient) and makes it the Pakal definition's World; writes ArtSource/pakal_layout.json for the Blender kit; builds
    /// Scenario_Pakal as the GM-30 gray box from PakalLayout (the vault's walls and corbel courses, the floor, the dais
    /// with ripples, the sarcophagus's tiers and box with its cinnabar bed, the lid tilted at 68°, the mask's twelve
    /// pitch-class columns, the Nine Lords as markers, the beams, the stairway and the night sky at its top), all PH_Pakal_
    /// meshes and materials; then puts the scene in Build Settings. Phase 15's world replaces the gray box: once
    /// ScenarioRoot/World exists, the gray box isn't built. Idempotent.
    /// </summary>
    public static class SetupPhase14
    {
        public const string PakalScenePath = "Assets/Scenes/Scenario_Pakal.unity";
        public const string PakalConfigPath = ConfigFolder + "/PakalConfig.asset";

        const string ConfigFolder = "Assets/Config";
        const string CatalogPath = ConfigFolder + "/ScenarioCatalog.asset";
        const string SkyShader = "NeonMarimba/NM_Sky";

        /// <summary>The gray box's pieces under Scenario_Pakal/ScenarioRoot/Generated.</summary>
        public static readonly string[] GrayBoxPieces =
        {
            "Vault", "Floor", "Dais", "DaisTop", "Sarcophagus", "Cinnabar", "Lid", "Mask", "Lords", "Beams", "Stair", "Sky",
        };

        [MenuItem("Tools/NeonMarimba/Setup/Phase 14 - Tumba de Pakal")]
        public static void Run()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            if (catalog == null || catalog.Get(ScenarioId.Pakal) == null)
            {
                throw new InvalidOperationException($"[Setup] Missing the Pakal definition in {CatalogPath}. Run Phase 3 first.");
            }

            var config = SetupUtils.EnsureAsset<PakalConfig>(PakalConfigPath);
            SetupPhase7.SetWorld(catalog.Get(ScenarioId.Pakal), config);
            PakalLayoutExport.Write();
            BuildMeshes();
            BuildMaterials();
            AssetDatabase.SaveAssets();
            BuildScene();
            SetupPhase7.ApplyBuildScenes(AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath));
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 14 complete.");
        }

        static string P(string element) => $"PH_Pakal_{element}";

        // ---------------------------------------------------------------- meshes

        /// <summary>A box from its extents (SlabBuilder grows up from the centre's y).</summary>
        static void Box(MeshData into, MeshData part, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            part.Clear();
            SlabBuilder.Build(part, new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f), x1 - x0, y1 - y0, z1 - z0);
            into.Append(part, Matrix4x4.Translate(new Vector3(0f, y0, 0f)));
        }

        static void BuildMeshes()
        {
            var data = new MeshData(8192);
            var part = new MeshData(64);
            const float wall = 0.4f;
            float halfWidth = Layout.HalfWidth, floor = Layout.Floor;

            // The vault: side walls to WallHeight, then the corbel courses stepping in to the capstone; the end walls follow
            // the same profile, the back one open at the door to the stairway.
            data.Clear();
            for (int side = -1; side <= 1; side += 2)
            {
                float outer = side * (halfWidth + wall);
                Box(data, part, Mathf.Min(outer, side * halfWidth), Mathf.Max(outer, side * halfWidth), floor, Layout.WallHeight,
                    Layout.BackZ - wall, Layout.FrontZ + wall);
                for (int course = 0; course < Layout.CourseCount; course++)
                {
                    float inner = side * (halfWidth - (course + 1) * Layout.CourseIn);
                    float y0 = Layout.WallHeight + course * Layout.CourseUp;
                    Box(data, part, Mathf.Min(outer, inner), Mathf.Max(outer, inner), y0, y0 + Layout.CourseUp, Layout.BackZ - wall,
                        Layout.FrontZ + wall);
                }
            }

            float capstone = Layout.CapstoneHeight;
            Box(data, part, -halfWidth - wall, halfWidth + wall, capstone, capstone + 0.6f, Layout.BackZ - wall, Layout.FrontZ + wall);
            Box(data, part, -halfWidth, halfWidth, floor, capstone, Layout.FrontZ, Layout.FrontZ + wall);
            Box(data, part, -halfWidth, -Layout.DoorHalfWidth, floor, capstone, Layout.BackZ - wall, Layout.BackZ);
            Box(data, part, Layout.DoorHalfWidth, halfWidth, floor, capstone, Layout.BackZ - wall, Layout.BackZ);
            Box(data, part, -Layout.DoorHalfWidth, Layout.DoorHalfWidth, floor + Layout.DoorHeight, capstone, Layout.BackZ - wall, Layout.BackZ);
            SaveMesh(data, P("Vault"));

            data.Clear();
            Box(data, part, -halfWidth, halfWidth, floor - 0.3f, floor, Layout.BackZ, Layout.FrontZ);
            SaveMesh(data, P("Floor"));

            // The dais the marimba stands on, and its top: GM-19's deck with ripples.
            data.Clear();
            Box(data, part, -Layout.DaisHalfX, Layout.DaisHalfX, floor, Layout.DaisTop - 0.002f, Layout.DaisZ0, Layout.DaisZ1);
            SaveMesh(data, P("Dais"));

            data.Clear();
            PlaneGridBuilder.Build(data, 2f * Layout.DaisHalfX, Layout.DaisZ1 - Layout.DaisZ0, 14, 12);
            SaveMesh(data, P("DaisTop"));

            // The sarcophagus: three tiers and the open box, its walls BoxWall thick, around its own centre.
            data.Clear();
            foreach (Vector4 tier in Layout.Tiers) Box(data, part, -tier.x, tier.x, tier.z, tier.w, -tier.y, tier.y);
            Vector4 box = Layout.Box;
            float t = Layout.BoxWall;
            Box(data, part, -box.x, box.x, box.z, box.w, -box.y, -box.y + t);
            Box(data, part, -box.x, box.x, box.z, box.w, box.y - t, box.y);
            Box(data, part, -box.x, -box.x + t, box.z, box.w, -box.y + t, box.y - t);
            Box(data, part, box.x - t, box.x, box.z, box.w, -box.y + t, box.y - t);
            SaveMesh(data, P("Sarcophagus"));

            // The cinnabar bed inside the box.
            data.Clear();
            PlaneGridBuilder.Build(data, 2f * (box.x - t), 2f * (box.y - t), 4, 6);
            SaveMesh(data, P("Cinnabar"));

            // The lid: its length along +Z from the pivot, its carved face up (local +Y).
            data.Clear();
            Box(data, part, -Layout.LidWidth * 0.5f, Layout.LidWidth * 0.5f, 0f, Layout.LidThickness, 0f, Layout.LidLength);
            SaveMesh(data, P("Lid"));

            // The mask's hologram as twelve columns of tiles, C on the player's left to B on the right (GM-19), facing −Z.
            data.Clear();
            const float column = 0.18f, gap = 0.02f;
            float left = -(12 * column + 11 * gap) * 0.5f;
            for (int pc = 0; pc < 12; pc++)
            {
                part.Clear();
                float x = left + pc * (column + gap) + column * 0.5f;
                float lift = 0.35f * Mathf.Cos((pc - 5.5f) / 5.5f * Mathf.PI * 0.5f);
                SlabBuilder.Build(part, new Vector3(x, -Layout.MaskHeight * 0.5f + 0.4f - lift, 0f), column, Layout.MaskHeight - 0.8f + 2f * lift, 0.05f);
                LaneStamp.Stamp(part, pc);
                data.Append(part, Matrix4x4.identity);
            }

            SaveMesh(data, P("Mask"));

            // The Nine Lords: a plinth and a cabinet each, in one mesh, facing the middle of the crypt.
            data.Clear();
            for (int k = 0; k < Layout.LordCount; k++)
            {
                var lord = new MeshData(64);
                Box(lord, part, -0.7f, 0.7f, 0f, 0.35f, -0.48f, 0.48f);
                Box(lord, part, -0.58f, 0.58f, 0.35f, 3.45f, -0.36f, 0.38f);
                data.Append(lord, Matrix4x4.TRS(Layout.Lord(k), Quaternion.Euler(0f, Layout.LordYaw(k), 0f), Vector3.one));
            }

            SaveMesh(data, P("Lords"));

            // The stone beams across the vault.
            data.Clear();
            foreach (float z in Layout.BeamZ) Box(data, part, -4f, 4f, Layout.BeamHeight, Layout.BeamHeight + 0.62f, z - 0.3f, z + 0.3f);
            SaveMesh(data, P("Beams"));

            // The stairway: forty steps from the floor to its top, the landing, and the passage's walls.
            data.Clear();
            float run = (Layout.StairZ0 - Layout.StairZ1) / Layout.StairSteps;
            float rise = (Layout.StairTop - floor) / Layout.StairSteps;
            float half = Layout.StairWidth * 0.5f;
            for (int step = 0; step < Layout.StairSteps; step++)
            {
                float z0 = Layout.StairZ0 - step * run;
                Box(data, part, -half, half, floor, floor + (step + 1) * rise, z0 - run, z0);
            }

            Box(data, part, -half, half, floor, Layout.StairTop, Layout.StairZ1 - Layout.StairLanding, Layout.StairZ1);
            for (int side = -1; side <= 1; side += 2)
            {
                float x0 = side * half, x1 = side * (half + wall);
                Box(data, part, Mathf.Min(x0, x1), Mathf.Max(x0, x1), floor, Layout.StairTop + Layout.StairHeadroom,
                    Layout.StairZ1 - Layout.StairLanding, Layout.BackZ - wall);
            }

            SaveMesh(data, P("Stair"));

            // The night sky at the stairway's top: a card facing the crypt.
            data.Clear();
            QuadBuilder.Build(data, Layout.StairWidth, Layout.StairHeadroom + 1f, new Vector2(0.5f, 0f));
            SaveMesh(data, P("Sky"));
        }

        // ---------------------------------------------------------------- materials

        static void BuildMaterials()
        {
            // Dark limestone that reads by its silhouettes (the gray box has no lighting yet).
            Material stone = EnsureMaterial(P("StoneMat"), NeonUnlit);
            SetColor(stone, "_BaseColor", Hex("#14130F"));
            SetFloat(stone, "_EmissionSource", 2f);
            SetColor(stone, "_EmissionColor", Hex(Layout.Palette.Bone));
            SetFloat(stone, "_EmissionBase", 0.06f);
            SetFloat(stone, "_EmissionGain", 0f);
            SetFloat(stone, "_RimPower", 2.5f);
            SetKeyword(stone, "_Rim", "_NM_RIM", true);

            // The dais top: GM-19's deck, hex-tiled with the ripples (a large area: the safe register only, GM-15).
            Material dais = EnsureMaterial(P("DaisMat"), RippleSurface);
            SetFloat(dais, "_Mode", 4f);
            SetFloat(dais, "_CellSize", 0.6f);
            SetFloat(dais, "_LineWidth", 0.012f);
            SetFloat(dais, "_SafeBand", 3f);
            SetFloat(dais, "_SafeLineGain", 2f);

            // The cinnabar bed on the bass (safe Low), the lid's glow and the lords' rims on the safe registers (large areas).
            Material cinnabar = EnsureMaterial(P("CinnabarMat"), NeonUnlit);
            SetColor(cinnabar, "_BaseColor", Hex("#1A0603"));
            SetFloat(cinnabar, "_EmissionSource", 2f);
            SetColor(cinnabar, "_EmissionColor", Hex(Layout.Palette.Cinnabar));
            SetFloat(cinnabar, "_EmissionBase", 0.2f);
            SetFloat(cinnabar, "_EmissionGain", 0.8f);
            SetFloat(cinnabar, "_UseSafeRegister", 1f);
            SetFloat(cinnabar, "_SafeChannel", 0f);

            Material lid = EnsureMaterial(P("LidMat"), NeonUnlit);
            SetColor(lid, "_BaseColor", Hex("#060A09"));
            SetFloat(lid, "_EmissionSource", 2f);
            SetColor(lid, "_EmissionColor", Hex(Layout.Palette.Jade));
            SetFloat(lid, "_EmissionBase", 0.15f);
            SetFloat(lid, "_EmissionGain", 0.6f);
            SetFloat(lid, "_UseSafeRegister", 1f);
            SetFloat(lid, "_SafeChannel", 0f);
            SetFloat(lid, "_RimPower", 2f);
            SetKeyword(lid, "_Rim", "_NM_RIM", true);

            // The mask's columns light with their pitch classes (GM-19).
            Material mask = EnsureMaterial(P("MaskMat"), NeonUnlit);
            SetColor(mask, "_BaseColor", Hex("#04100B"));
            SetFloat(mask, "_EmissionSource", 0f);
            SetFloat(mask, "_EmissionBase", 0.3f);
            SetFloat(mask, "_EmissionGain", 1.2f);

            Material lords = EnsureMaterial(P("LordMat"), NeonUnlit);
            SetColor(lords, "_BaseColor", Hex("#0B0B0E"));
            SetFloat(lords, "_EmissionSource", 2f);
            SetColor(lords, "_EmissionColor", Hex(Layout.Palette.Jade));
            SetFloat(lords, "_EmissionBase", 0.12f);
            SetFloat(lords, "_EmissionGain", 0.6f);
            SetFloat(lords, "_UseSafeRegister", 1f);
            SetFloat(lords, "_SafeChannel", 3f);
            SetFloat(lords, "_RimPower", 2.5f);
            SetKeyword(lords, "_Rim", "_NM_RIM", true);

            Material sky = EnsureMaterial(P("SkyMat"), SkyShader);
            SetFloat(sky, "_StarDensity", 0.3f);
        }

        // ---------------------------------------------------------------- scene

        static void BuildScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(PakalScenePath);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            // Load assets only now: opening a scene in Single mode unloads unreferenced assets.
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            var config = AssetDatabase.LoadAssetAtPath<PakalConfig>(PakalConfigPath);

            GameObject root = SetupUtils.EnsureRootObject(scene, "ScenarioRoot");
            ScenarioRoot scenarioRoot = SetupUtils.EnsureComponent<ScenarioRoot>(root);
            SetupUtils.Wire(scenarioRoot, "_definition", catalog.Get(ScenarioId.Pakal));
            if (SetupPhase15.HasWorld(root))
            {
                Transform replaced = root.transform.Find("Generated");
                if (replaced != null) Object.DestroyImmediate(replaced.gameObject);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                return;
            }

            GameObject generated = SetupUtils.EnsureChild(root, "Generated");
            RemoveUnexpectedChildren(generated, new HashSet<string>(GrayBoxPieces));

            // Until Phase 15 bakes the crypt, NM_Lit's probe path (the marimba) sees the standalone's hemisphere ambient.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = config.AmbientSky;
            RenderSettings.ambientEquatorColor = Color.Lerp(config.AmbientSky, config.AmbientGround, 0.5f);
            RenderSettings.ambientGroundColor = config.AmbientGround;
            RenderSettings.ambientIntensity = config.AmbientIntensity;

            Material stone = LoadMaterial(P("StoneMat"));
            StaticMeshObject(generated, "Vault", Vector3.zero, Quaternion.identity, LoadMesh(P("Vault")), stone);
            StaticMeshObject(generated, "Floor", Vector3.zero, Quaternion.identity, LoadMesh(P("Floor")), stone);
            StaticMeshObject(generated, "Dais", Vector3.zero, Quaternion.identity, LoadMesh(P("Dais")), stone);
            StaticMeshObject(generated, "DaisTop", new Vector3(0f, Layout.DaisTop, (Layout.DaisZ0 + Layout.DaisZ1) * 0.5f), Quaternion.identity,
                LoadMesh(P("DaisTop")), LoadMaterial(P("DaisMat")));
            StaticMeshObject(generated, "Sarcophagus", new Vector3(0f, 0f, Layout.SarcophagusZ), Quaternion.identity, LoadMesh(P("Sarcophagus")),
                stone);
            StaticMeshObject(generated, "Cinnabar", new Vector3(0f, 1.03f, Layout.SarcophagusZ), Quaternion.identity, LoadMesh(P("Cinnabar")),
                LoadMaterial(P("CinnabarMat")));
            StaticMeshObject(generated, "Lid", Layout.LidPivot, Layout.LidRotation, LoadMesh(P("Lid")), LoadMaterial(P("LidMat")));
            StaticMeshObject(generated, "Mask", Layout.MaskPosition, Quaternion.identity, LoadMesh(P("Mask")), LoadMaterial(P("MaskMat")));
            StaticMeshObject(generated, "Lords", Vector3.zero, Quaternion.identity, LoadMesh(P("Lords")), LoadMaterial(P("LordMat")));
            StaticMeshObject(generated, "Beams", Vector3.zero, Quaternion.identity, LoadMesh(P("Beams")), stone);
            StaticMeshObject(generated, "Stair", Vector3.zero, Quaternion.identity, LoadMesh(P("Stair")), stone);
            StaticMeshObject(generated, "Sky", new Vector3(0f, Layout.StairTop, Layout.StairZ1 - Layout.StairLanding + 0.01f),
                Quaternion.Euler(0f, 180f, 0f), LoadMesh(P("Sky")), LoadMaterial(P("SkyMat")));

            SetupUtils.Wire(scenarioRoot, "_definition", catalog.Get(ScenarioId.Pakal));
            WireArray(scenarioRoot, "_reactors", Array.Empty<Object>());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
