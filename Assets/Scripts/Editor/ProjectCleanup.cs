using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor
{
    /// <summary>
    /// One-off project cleanup (run once in batch mode, then deleted): moves the shipping placeholder assets to their
    /// final names through the AssetDatabase (their GUIDs, and so every reference, stay), deletes what nothing uses, and
    /// tidies the scenes the setups no longer build pieces of. Exits 0 on success, 1 on the first failure.
    /// </summary>
    public static class ProjectCleanup
    {
        const string StarterAssets = "Assets/Samples/XR Interaction Toolkit/3.4.0/Starter Assets";

        public static void RunBatch()
        {
            try
            {
                Run();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void Run()
        {
            MoveAssets();
            ClearProjectSettings();
            TidyBootstrap();
            TidySelva();
            RenameLessonStandNodes();
            DeleteUnused();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Cleanup] Done.");
        }

        // ---------------------------------------------------------------- moves (GUIDs kept)

        static void MoveAssets()
        {
            Move("Assets/Art/Placeholder/PH_Fade.mat", "Assets/Art/Materials/ScreenFade.mat");
            Move("Assets/Art/Placeholder/PH_BarLabelsMat.mat", "Assets/Art/Materials/Marimba/Marimba_Labels.mat");
            Move("Assets/Settings/SampleSceneProfile.asset", "Assets/Settings/Mobile_VolumeProfile.asset");

            foreach (string kind in new[] { "Marimba", "Drums", "UI" })
            {
                string from = $"Assets/Audio/Placeholder/{kind}";
                string to = $"Assets/Audio/{kind}";
                EnsureFolder(to);
                foreach (string path in Directory.GetFiles(from, "PH_*.wav"))
                {
                    string name = Path.GetFileName(path).Substring("PH_".Length);
                    Move($"{from}/{Path.GetFileName(path)}", $"{to}/{name}");
                }
            }

            // The rig's teleport arrow and interactable material use three of the XRI demo's textures: keep them with the
            // sample's own textures, so the demo content can go.
            Move($"{StarterAssets}/DemoAssets/Sprites/Forward.png", $"{StarterAssets}/Textures/Forward.png");
            Move($"{StarterAssets}/DemoAssets/Sprites/LegibilityMask.png", $"{StarterAssets}/Textures/LegibilityMask.png");
            Move($"{StarterAssets}/DemoAssets/Textures/Concrete_Normal.tif", $"{StarterAssets}/Textures/Concrete_Normal.tif");
        }

        static void Move(string from, string to)
        {
            if (!File.Exists(from))
            {
                if (File.Exists(to)) return;
                throw new InvalidOperationException($"[Cleanup] Missing {from}.");
            }

            EnsureFolder(Path.GetDirectoryName(to)?.Replace('\\', '/'));
            string error = AssetDatabase.MoveAsset(from, to);
            if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException($"[Cleanup] {from} → {to}: {error}");
            Debug.Log($"[Cleanup] Moved {from} → {to}.");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ---------------------------------------------------------------- settings

        static void ClearProjectSettings()
        {
            // The template's project-wide actions: the game reads NeonInput and the XRI rig its own actions.
            InputSystem.actions = null;

            // The Mobile asset is the only quality level's, so it is also the default pipeline; the PC asset goes.
            var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (mobile == null) throw new InvalidOperationException("[Cleanup] No Mobile_RPAsset.");
            GraphicsSettings.defaultRenderPipeline = mobile;
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- scenes and prefabs

        static void TidyBootstrap()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity", OpenSceneMode.Single);
            GameObject tools = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "DevTools");
            Transform bloom = tools != null ? tools.transform.Find("BloomExperiment") : null;
            if (bloom != null)
            {
                Object.DestroyImmediate(bloom.gameObject);
                Debug.Log("[Cleanup] Bootstrap: removed DevTools/BloomExperiment.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>The stelae join the World; the empty Generated root goes.</summary>
        static void TidySelva()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Scenario_Selva.unity", OpenSceneMode.Single);
            GameObject root = scene.GetRootGameObjects().First(r => r.name == "ScenarioRoot");
            Transform generated = root.transform.Find("Generated");
            Transform world = root.transform.Find("World");
            if (world == null) throw new InvalidOperationException("[Cleanup] Scenario_Selva has no World.");
            if (generated != null)
            {
                Transform stelae = generated.Find("Stelae");
                if (stelae != null) stelae.SetParent(world, true);
                if (generated.childCount != 0) throw new InvalidOperationException("[Cleanup] Scenario_Selva's Generated still holds pieces.");
                Object.DestroyImmediate(generated.gameObject);
                Debug.Log("[Cleanup] Scenario_Selva: the stelae moved under World; Generated removed.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>The lesson stand's numbered lines: Step0–2 → Instruction1–3, Number0–2 → Badge1–3, renamed in place.</summary>
        static void RenameLessonStandNodes()
        {
            const string path = "Assets/Prefabs/UI/LessonStand.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int renamed = 0;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    Match step = Regex.Match(t.name, @"^Step(\d)$");
                    Match number = Regex.Match(t.name, @"^Number(\d)$");
                    if (step.Success) t.name = $"Instruction{int.Parse(step.Groups[1].Value) + 1}";
                    else if (number.Success) t.name = $"Badge{int.Parse(number.Groups[1].Value) + 1}";
                    else continue;
                    renamed++;
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[Cleanup] LessonStand: {renamed} nodes renamed.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---------------------------------------------------------------- deletes

        static readonly string[] Unused =
        {
            // The gray boxes' meshes and materials, the first mallets and bars, the placeholder reflection cubemap.
            "Assets/Art/Placeholder",
            // The placeholder ambience beds (each world has its own).
            "Assets/Audio/Placeholder",
            // The bloom experiment (never shipped).
            "Assets/Settings/PH_BloomExperiment.asset",
            // The template's PC pipeline, its Readme, sample scene and project-wide actions.
            "Assets/Settings/PC_RPAsset.asset",
            "Assets/Settings/PC_Renderer.asset",
            "Assets/TutorialInfo",
            "Assets/Readme.asset",
            "Assets/Scenes/SampleScene.unity",
            "Assets/InputSystem_Actions.inputactions",
            // Shaders only the placeholders used.
            "Assets/Shaders/NM_Bars.shader",
            "Assets/Shaders/NM_NeonUnlit.shader",
            "Assets/Shaders/NM_RippleSurface.shader",
            // The XRI sample's demo scene and content.
            StarterAssets + "/DemoScene.unity",
            StarterAssets + "/DemoAssets",
        };

        static void DeleteUnused()
        {
            var failed = new List<string>();
            foreach (string path in Unused)
            {
                if (!AssetDatabase.IsValidFolder(path) && !File.Exists(path)) continue;
                if (AssetDatabase.DeleteAsset(path)) Debug.Log($"[Cleanup] Deleted {path}.");
                else failed.Add(path);
            }

            if (failed.Count > 0) throw new InvalidOperationException($"[Cleanup] Couldn't delete {string.Join(", ", failed)}.");
        }
    }
}
