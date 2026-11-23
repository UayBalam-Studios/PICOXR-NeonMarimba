using System;
using System.Linq;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Demo;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.UI;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// The playtest feature (a feature, not a numbered phase; PRD "Feature — Menus at eye level and the tour"). Idempotent:
    /// - The Menu layer, and the menu camera (UI-15): an overlay camera under the XR camera that draws only the Menu layer
    ///   over the world, stacked on the XR camera, whose culling leaves the Menu layer out. The PanelRouter turns it on
    ///   only while the pause menu, Options or Songs shows.
    /// - The pause menu, Options, Songs and the tour card on the Menu layer (their prefabs; Phase 8 and SetupSongs build them
    ///   on the UI layer, so this runs after them).
    /// - The TourCard prefab (UI-17) and the MenuHint prefab (UI-16), from the mockups' numbers.
    /// - DemoConfig moved to version 2 (GM-31: no attract mode; GM-33's reachable soft, loud and roll steps).
    /// - In Bootstrap: the tour card and the menu hint under UI, wired to the PanelRouter and the WarmupService.
    /// </summary>
    public static class SetupTour
    {
        public const string MenuLayerName = "Menu";
        public const string TourCardPrefab = "TourCard";
        public const string MenuHintPrefab = "MenuHint";
        const string ThemePath = "Assets/Config/UITheme.asset";
        const string UIConfigPath = "Assets/Config/UIConfig.asset";
        const string MenuCameraName = "MenuCamera";

        /// <summary>The prefabs drawn over the world (UI-15).</summary>
        public static readonly string[] MenuPrefabs = { "PauseMenu", "OptionsPanel", SetupSongs.SongsPrefab, TourCardPrefab };

        [MenuItem("Tools/NeonMarimba/Setup/Tour - Menus at Eye Level, Menu Hint and Tour")]
        public static void Run()
        {
            int menuLayer = SetupUtils.EnsureLayer(MenuLayerName);
            if (menuLayer < 0) throw new InvalidOperationException("[Setup] No free layer for Menu.");

            SetupPhase8.EnsureUIConfig();
            MigrateDemoConfig();
            UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            UIConfig ui = AssetDatabase.LoadAssetAtPath<UIConfig>(UIConfigPath);
            if (theme == null || ui == null) throw new InvalidOperationException("[Setup] Run SetupPhase8 first (UITheme, UIConfig).");

            var f = new UiFactory(theme, ui);
            SetupPhase8.BuildPrefab(TourCardPrefab, f, root => BuildTourCard(f, root));
            SetupPhase8.BuildPrefab(MenuHintPrefab, f, root => BuildMenuHint(f, root));
            foreach (string prefab in MenuPrefabs) SetPrefabLayer(prefab, menuLayer);
            AssetDatabase.SaveAssets();

            BuildBootstrapScene(menuLayer);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Tour feature complete.");
        }

        /// <summary>DemoConfig version 2: the tour's first bar, and soft, loud and roll steps within a beginner's reach.</summary>
        static void MigrateDemoConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<DemoConfig>(SetupSongs.DemoConfigPath);
            if (config == null) throw new InvalidOperationException("[Setup] Run SetupSongs first (DemoConfig).");
            if (config.Version >= DemoConfig.CurrentVersion) return;

            DemoConfig defaults = ScriptableObject.CreateInstance<DemoConfig>();
            config.WarmupStrikeMidi = defaults.WarmupStrikeMidi;
            config.WarmupSoftMax = defaults.WarmupSoftMax;
            config.WarmupLoudMin = defaults.WarmupLoudMin;
            config.WarmupRollStrikes = defaults.WarmupRollStrikes;
            config.WarmupRollGap = defaults.WarmupRollGap;
            Object.DestroyImmediate(defaults);
            config.Version = DemoConfig.CurrentVersion;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] DemoConfig moved to version 2 (the tour).");
        }

        /// <summary>Puts every object of an existing prefab on <paramref name="layer"/>, saving only when one changed.</summary>
        static void SetPrefabLayer(string name, int layer)
        {
            string path = SetupPhase8.PrefabPath(name);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool changed = false;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.gameObject.layer == layer) continue;
                    t.gameObject.layer = layer;
                    changed = true;
                }

                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        // ---------------------------------------------------------------- Tour card (UI-17, mockup "Tour card")

        static void BuildTourCard(UiFactory f, GameObject root)
        {
            UITheme t = f.Theme;
            Vector2 size = f.Config.TourCardSize;
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, f.Config.CanvasScale, true);
            RectTransform face = f.Panel(canvas, "Face", 0f, 0f, size, 0.94f);
            f.Rect(face, "Accent", 0f, 0f, V(6f, size.y), UITheme.Fade(t.Amber, 0.9f));
            TextMeshProUGUI eyebrow = f.Text(face, "Eyebrow", "Tour · Step 9 of 12", UiFont.Mono, 14f, t.Amber, 30f, 20f, V(480f, 18f), upper: true);
            TextMeshProUGUI title = f.Text(face, "Title", "Note names", UiFont.Title, 24f, t.Ink, 30f, 42f, V(500f, 30f), upper: true);
            // Not "Line": a box's hairline is its child "Line".
            TextMeshProUGUI line = f.Text(face, "Instruction", "Open Options, then Practice › Note labels: pick Letters or Solfège.", UiFont.Body,
                17f, t.Soft, 30f, 80f, V(500f, 50f), wrap: true);
            UiButton skip = SetupSongs.IconButton(f, face, "SkipStep", UiButtonStyle.Secondary, 548f, 43f, 170f, UiIcon.Resume, "Skip step", 18f);
            UiButton end = SetupSongs.IconButton(f, face, "EndTour", UiButtonStyle.Ghost, 730f, 43f, 166f, UiIcon.Quit, "End tour", 18f);

            TourCardView view = SetupUtils.EnsureComponent<TourCardView>(root);
            SetupUtils.Wire(view, "_canvas", canvas.GetComponent<Canvas>());
            SetupUtils.Wire(view, "_raycaster", canvas.GetComponent<TrackedDeviceGraphicRaycaster>());
            SetupUtils.Wire(view, "_group", canvas.GetComponent<CanvasGroup>());
            SetupUtils.Wire(view, "_eyebrow", eyebrow);
            SetupUtils.Wire(view, "_title", title);
            SetupUtils.Wire(view, "_line", line);
            SetupUtils.Wire(view, "_skipStep", skip);
            SetupUtils.Wire(view, "_endTour", end);
        }

        // ---------------------------------------------------------------- Menu hint (UI-16, mockup "Menu hint")

        static void BuildMenuHint(UiFactory f, GameObject root)
        {
            UITheme t = f.Theme;
            UIConfig c = f.Config;
            Vector2 size = c.MenuHintSize;
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, c.MenuHintScale, false);
            RectTransform face = f.Box(canvas, "Face", 0f, 0f, size, UITheme.Fade(t.Void, 0.9f), UITheme.Fade(t.Presence, 0.55f), 8f);
            f.HintChip(face, "Button", "Menu", 8f, 8f, V(96f, 36f), t.OnLow, t.Low, Color.clear);
            f.Text(face, "Label", "Pause menu", UiFont.Title, 24f, t.Ink, 116f, 0f, V(176f, size.y), TextAlignmentOptions.MidlineLeft, true);

            MenuHintView view = SetupUtils.EnsureComponent<MenuHintView>(root);
            SetupUtils.Wire(view, "_config", c);
            SetupUtils.Wire(view, "_canvas", canvas.GetComponent<Canvas>());
            SetupUtils.Wire(view, "_group", canvas.GetComponent<CanvasGroup>());
        }

        // ---------------------------------------------------------------- Bootstrap

        static void BuildBootstrapScene(int menuLayer)
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);

            XROrigin origin = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XROrigin>(true)).First(o => o != null);
            GameObject uiRoot = SetupUtils.EnsureRootObject(scene, "UI");
            PanelRouter router = uiRoot.GetComponent<PanelRouter>();
            WarmupService warmup = SetupUtils.EnsureRootObject(scene, "Demo").GetComponent<WarmupService>();
            MalletRig left = origin.GetComponentsInChildren<MalletRig>(true).FirstOrDefault(m => m.Hand == Hand.Left);
            if (origin.Camera == null || router == null || warmup == null || left == null)
            {
                throw new InvalidOperationException("[Setup] Run SetupPhase8 and SetupSongs first (PanelRouter, WarmupService, mallets).");
            }

            Camera menuCamera = EnsureMenuCamera(origin.Camera, menuLayer);
            TourCardView card = SetupPhase8.Instance<TourCardView>(uiRoot, TourCardPrefab);
            MenuHintView hint = SetupPhase8.Instance<MenuHintView>(uiRoot, MenuHintPrefab);
            SetupUtils.Wire(hint, "_left", left);
            SetupUtils.Wire(router, "_tourCard", card);
            SetupUtils.Wire(router, "_menuCamera", menuCamera);
            SetupUtils.Wire(warmup, "_card", card);
            SetupUtils.Wire(warmup, "_menuHint", hint);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>
        /// UI-15: an overlay camera under the XR camera that draws only the Menu layer, its depth cleared so menus sit over
        /// the world, stacked on the XR camera; the XR camera leaves the Menu layer out. Off until a menu shows.
        /// </summary>
        static Camera EnsureMenuCamera(Camera xrCamera, int menuLayer)
        {
            int menuMask = 1 << menuLayer;
            xrCamera.cullingMask &= ~menuMask;
            EditorUtility.SetDirty(xrCamera);

            GameObject go = SetupUtils.EnsureChild(xrCamera.gameObject, MenuCameraName);
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one;
            Camera camera = SetupUtils.EnsureComponent<Camera>(go);
            camera.cullingMask = menuMask;
            camera.clearFlags = CameraClearFlags.Depth;
            camera.nearClipPlane = xrCamera.nearClipPlane;
            camera.farClipPlane = 20f;
            camera.fieldOfView = xrCamera.fieldOfView;
            camera.allowHDR = xrCamera.allowHDR;
            camera.allowMSAA = xrCamera.allowMSAA;
            camera.enabled = false;

            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Overlay;
            var serialized = new SerializedObject(data);
            serialized.FindProperty("m_ClearDepth").boolValue = true; // read-only property in URP 17; its field defaults to true
            serialized.ApplyModifiedPropertiesWithoutUndo();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            data.requiresDepthOption = CameraOverrideOption.Off;
            data.requiresColorOption = CameraOverrideOption.Off;
            EditorUtility.SetDirty(data);

            UniversalAdditionalCameraData baseData = xrCamera.GetUniversalAdditionalCameraData();
            baseData.cameraStack.RemoveAll(c => c == null);
            if (!baseData.cameraStack.Contains(camera)) baseData.cameraStack.Add(camera);
            EditorUtility.SetDirty(baseData);
            return camera;
        }
    }
}
