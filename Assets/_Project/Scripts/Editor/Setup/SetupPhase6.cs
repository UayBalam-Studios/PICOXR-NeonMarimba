using System;
using System.IO;
using System.Linq;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.MeshGen;
using UayBalam.NeonMarimba.UI;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.UI;
using MeshData = UayBalam.NeonMarimba.Scenarios.MeshGen.MeshData;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 6: menus, options, practice aids and persistence.
    /// - Generates the UI sprites, the label atlas and PH_UiPress if they're missing.
    /// - Saves the configs with their new fields (migrating the title-card size to millimeters) and the UITheme asset.
    /// - Builds the panel prefabs under Prefabs/UI (Safety, Calibration, ScenarioSelect, PauseMenu, Options, Notice,
    ///   TitleCard), updating existing prefabs in place so reruns leave them unchanged. Prefabs reference only their own
    ///   children and assets; scene services come from the registry at runtime.
    /// - In Bootstrap: places the panels under UI with the PanelRouter, UiButtonFeedback and UiRayLineGate; adds the
    ///   label renderer to the instrument and the PersistenceDriver to GameServices; wires GameBootstrap's XR Origin and
    ///   ScenarioService's title card; removes the Phase 1/4 placeholders. Idempotent.
    /// </summary>
    public static class SetupPhase6
    {
        public const string PrefabFolder = "Assets/_Project/Prefabs/UI";

        const string ConfigFolder = "Assets/_Project/Config";
        const string ThemePath = ConfigFolder + "/UITheme.asset";
        const string UIConfigPath = ConfigFolder + "/UIConfig.asset";
        const string PlacementConfigPath = ConfigFolder + "/PlacementConfig.asset";
        const string FeedbackConfigPath = ConfigFolder + "/FeedbackConfig.asset";
        const string CatalogPath = ConfigFolder + "/ScenarioCatalog.asset";
        const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        const string InputActionsPath = "Assets/_Project/Input/NeonInput.inputactions";
        const string LabelsMaterialPath = ScenarioSetupUtils.PlaceholderFolder + "/PH_BarLabelsMat.mat";
        const string GhostMesh = "PH_UI_CalibrationGhost";
        const string GhostMaterialPath = ScenarioSetupUtils.PlaceholderFolder + "/PH_UI_CalibrationGhostMat.mat";

        static readonly string[] ConfigsWithNewFields =
        {
            "InstrumentConfig", "StrikeConfig", "PlacementConfig", "LooperConfig", "PerformanceConfig",
        };

        const string SafetyBody =
            "Clear 1.5 m around you — you'll swing your arms. Wear your wrist straps. This experience has flashing colored " +
            "lights that react to music; if you're sensitive to flashing light, choose Calm. Take a break if you feel uncomfortable.";

        static string PrefabPath(string name) => $"{PrefabFolder}/{name}.prefab";

        [MenuItem("Tools/NeonMarimba/Setup/Phase 6 - Menus & Persistence")]
        public static void Run()
        {
            UiSpriteGenerator.GenerateIfMissing();
            LabelAtlasBaker.BakeIfMissing();
            UiSoundGenerator.GenerateIfMissing();

            SaveConfigs();
            UITheme theme = EnsureTheme();
            var ui = AssetDatabase.LoadAssetAtPath<UIConfig>(UIConfigPath);
            EnsureLabelsMaterial(theme);
            EnsureGhostAssets(theme, ui);
            AssetDatabase.SaveAssets();

            BuildPrefabs(new UiFactory(theme, ui));
            AssetDatabase.SaveAssets();

            BuildBootstrapScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 6 complete.");
        }

        // ---------------------------------------------------------------- assets

        /// <summary>Writes the configs that gained fields this phase; the title card size moves from meters to millimeters.</summary>
        static void SaveConfigs()
        {
            foreach (string name in ConfigsWithNewFields)
            {
                ScriptableObject config = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"{ConfigFolder}/{name}.asset");
                if (config != null) EditorUtility.SetDirty(config);
            }

            UIConfig ui = SetupUtils.EnsureAsset<UIConfig>(UIConfigPath);
            if (ui.TitleCardFontSize < 10f) ui.TitleCardFontSize = 120f; // Phase 4 stored a 3D TextMeshPro size (1.2)
            EditorUtility.SetDirty(ui);
        }

        static UITheme EnsureTheme()
        {
            UITheme theme = SetupUtils.EnsureAsset<UITheme>(ThemePath);
            var serialized = new SerializedObject(theme);
            serialized.FindProperty(nameof(UITheme.Font)).objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            serialized.FindProperty(nameof(UITheme.Rounded)).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteGenerator.RoundedPath);
            serialized.FindProperty(nameof(UITheme.Ring)).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteGenerator.RingPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (theme.Font == null || theme.Rounded == null || theme.Ring == null)
            {
                throw new InvalidOperationException("[Setup] UITheme is missing its font or sprites.");
            }

            return theme;
        }

        static void EnsureLabelsMaterial(UITheme theme)
        {
            Material material = SetupUtils.EnsureMaterial(LabelsMaterialPath, "NeonMarimba/NM_BarLabels");
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(LabelAtlasBaker.AtlasPath);
            if (material.GetTexture("_MainTex") != atlas)
            {
                material.SetTexture("_MainTex", atlas);
                EditorUtility.SetDirty(material);
            }

            ScenarioSetupUtils.SetColor(material, "_Tint", theme.TextPrimary);
        }

        /// <summary>The calibration ghost (UI-03): a flat 1.6 × 0.5 m plane, its pivot at the front edge's center like the anchor.</summary>
        static void EnsureGhostAssets(UITheme theme, UIConfig ui)
        {
            var data = new MeshData();
            float halfWidth = ui.CalibrationGhostSize.x * 0.5f;
            float depth = ui.CalibrationGhostSize.y;
            int a = data.AddVertex(new Vector3(-halfWidth, 0f, 0f), Vector3.up, new Vector2(0f, 0f));
            int b = data.AddVertex(new Vector3(halfWidth, 0f, 0f), Vector3.up, new Vector2(1f, 0f));
            int c = data.AddVertex(new Vector3(halfWidth, 0f, depth), Vector3.up, new Vector2(1f, 1f));
            int d = data.AddVertex(new Vector3(-halfWidth, 0f, depth), Vector3.up, new Vector2(0f, 1f));
            data.AddTriangleFacing(a, b, c, Vector3.up);
            data.AddTriangleFacing(a, c, d, Vector3.up);
            ScenarioSetupUtils.SaveMesh(data, GhostMesh);

            Material material = SetupUtils.EnsureMaterial(GhostMaterialPath, ScenarioSetupUtils.Glow);
            ScenarioSetupUtils.SetFloat(material, "_Shape", 3f);
            ScenarioSetupUtils.SetFloat(material, "_ColorSource", 0f);
            ScenarioSetupUtils.SetColor(material, "_Tint", theme.Accent);
            ScenarioSetupUtils.SetFloat(material, "_Intensity", ui.CalibrationGhostAlpha);
        }

        // ---------------------------------------------------------------- prefabs

        static void BuildPrefabs(UiFactory factory)
        {
            SetupUtils.EnsureFolder(PrefabFolder);
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);

            BuildPrefab("SafetyPanel", root => BuildSafety(factory, root));
            BuildPrefab("CalibrationPanel", root => BuildCalibration(factory, root));
            BuildPrefab("ScenarioSelectPanel", root => BuildSelect(factory, root, catalog));
            BuildPrefab("PauseMenu", root => BuildPause(factory, root));
            BuildPrefab("OptionsPanel", root => BuildOptions(factory, root));
            BuildPrefab("Notice", root => BuildNotice(factory, root));
            BuildPrefab("TitleCard", root => BuildTitleCard(factory, root));
        }

        /// <summary>Loads the prefab's contents (or starts a new root), builds into it by name, and saves it in place.</summary>
        static void BuildPrefab(string name, Action<GameObject> build)
        {
            string path = PrefabPath(name);
            bool exists = File.Exists(path);
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(name);
            try
            {
                build(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }

        static void WirePanel(PanelView view, RectTransform canvas)
        {
            SetupUtils.Wire(view, "_canvas", canvas.GetComponent<Canvas>());
            SetupUtils.Wire(view, "_raycaster", canvas.GetComponent<TrackedDeviceGraphicRaycaster>());
            SetupUtils.Wire(view, "_group", canvas.GetComponent<CanvasGroup>());
        }

        static void BuildSafety(UiFactory f, GameObject root)
        {
            Vector2 size = f.Config.SafetySize;
            RectTransform canvas = f.CreatePanel(root, size, true);
            f.CreateLabel(canvas, "Title", "Before you play", LabelRole.Title, new Vector2(0f, size.y * 0.5f - 60f), new Vector2(size.x - 80f, 80f));
            f.CreateLabel(canvas, "Body", SafetyBody, LabelRole.Body, new Vector2(0f, 25f), new Vector2(size.x - 80f, 270f), TextAlignmentOptions.TopLeft);
            float buttonY = -size.y * 0.5f + 70f;
            UiButton calm = f.CreateButton(canvas, "Calm", "Use Calm visuals", UiButtonStyle.Secondary, new Vector2(330f, 80f), new Vector2(-175f, buttonY));
            UiButton ready = f.CreateButton(canvas, "Ready", "I'm ready", UiButtonStyle.Primary, new Vector2(280f, 80f), new Vector2(190f, buttonY));

            SafetyPanelView view = SetupUtils.EnsureComponent<SafetyPanelView>(root);
            WirePanel(view, canvas);
            SetupUtils.Wire(view, "_ready", ready);
            SetupUtils.Wire(view, "_calm", calm);
        }

        static void BuildCalibration(UiFactory f, GameObject root)
        {
            Vector2 size = f.Config.CalibrationSize;
            RectTransform canvas = f.CreatePanel(root, size, true);
            f.CreateLabel(canvas, "Body", "Hold both mallets where you want the bars, then hold A.", LabelRole.Body,
                new Vector2(0f, size.y * 0.5f - 75f), new Vector2(size.x - 80f, 100f));

            var ringCenter = new Vector2(-210f, 5f);
            f.Ring(canvas, "HoldTrack", 120f, ringCenter, f.Theme.TextDim, false);
            Image fill = f.Ring(canvas, "HoldFill", 120f, ringCenter, f.Theme.Accent, true);
            f.CreateLabel(canvas, "HoldLabel", "A", LabelRole.Header, ringCenter, new Vector2(80f, 60f));
            TextMeshProUGUI height = f.CreateLabel(canvas, "Height", "Height not set", LabelRole.Header, new Vector2(90f, 5f),
                new Vector2(420f, 70f), TextAlignmentOptions.Left);

            float buttonY = -size.y * 0.5f + 65f;
            UiButton useMine = f.CreateButton(canvas, "UseMyHeight", "Use my height", UiButtonStyle.Secondary, new Vector2(320f, 80f),
                new Vector2(-150f, buttonY));
            UiButton done = f.CreateButton(canvas, "Done", "Done", UiButtonStyle.Primary, new Vector2(220f, 80f), new Vector2(190f, buttonY));

            // The ghost lies on its own transform beside the canvas; the view places it every frame.
            GameObject ghost = SetupUtils.EnsureChild(root, "Ghost");
            ghost.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ghost.layer = 0;
            SetupUtils.EnsureComponent<MeshFilter>(ghost).sharedMesh = ScenarioSetupUtils.LoadMesh(GhostMesh);
            MeshRenderer ghostRenderer = SetupUtils.EnsureComponent<MeshRenderer>(ghost);
            SetupUtils.ConfigureUnlitRenderer(ghostRenderer, AssetDatabase.LoadAssetAtPath<Material>(GhostMaterialPath));
            ghostRenderer.enabled = false;

            CalibrationPanelView view = SetupUtils.EnsureComponent<CalibrationPanelView>(root);
            WirePanel(view, canvas);
            SetupUtils.Wire(view, "_hold", ActionReference("LooperRec"));
            SetupUtils.Wire(view, "_useMyHeight", useMine);
            SetupUtils.Wire(view, "_done", done);
            SetupUtils.Wire(view, "_holdRing", fill);
            SetupUtils.Wire(view, "_heightText", height);
            SetupUtils.Wire(view, "_ghost", ghost.transform);
            SetupUtils.Wire(view, "_ghostRenderer", ghostRenderer);
        }

        static void BuildSelect(UiFactory f, GameObject root, ScenarioCatalog catalog)
        {
            Vector2 size = f.Config.SelectSize;
            RectTransform canvas = f.CreatePanel(root, size, true);
            f.CreateLabel(canvas, "Title", "NEON MARIMBA", LabelRole.Title, new Vector2(0f, size.y * 0.5f - 60f), new Vector2(size.x - 120f, 80f));

            int count = catalog.Count;
            var tiles = new Object[count];
            var tags = new Object[count];
            var names = new TMP_Text[count];
            float pitch = f.Config.TileSize.x + 20f;
            for (int i = 0; i < count; i++)
            {
                ScenarioDefinition definition = catalog.Get((ScenarioId)i);
                tiles[i] = f.CreateTile(canvas, $"Tile{i}", definition.DisplayName, definition.MinorSkyHorizon, definition.MajorSkyHorizon,
                    new Vector2((i - (count - 1) * 0.5f) * pitch, 20f), out GameObject now, out TextMeshProUGUI name);
                tags[i] = now;
                names[i] = name;
            }

            UiFactory.FitLongestWords(names);

            UiButton close = f.CreateButton(canvas, "Close", "Close", UiButtonStyle.Secondary, new Vector2(220f, 80f), new Vector2(0f, -size.y * 0.5f + 75f));

            ScenarioSelectPanelView view = SetupUtils.EnsureComponent<ScenarioSelectPanelView>(root);
            WirePanel(view, canvas);
            ScenarioSetupUtils.WireArray(view, "_tiles", tiles);
            ScenarioSetupUtils.WireArray(view, "_nowTags", tags);
            SetupUtils.Wire(view, "_close", close);
        }

        static void BuildPause(UiFactory f, GameObject root)
        {
            Vector2 size = f.Config.PauseSize;
            RectTransform canvas = f.CreatePanel(root, size, true);
            f.CreateLabel(canvas, "Title", "Paused", LabelRole.Title, new Vector2(0f, size.y * 0.5f - 55f), new Vector2(size.x - 100f, 80f));

            var buttonSize = new Vector2(420f, 80f);
            UiButton resume = f.CreateButton(canvas, "Resume", "Resume", UiButtonStyle.Primary, buttonSize, new Vector2(0f, 200f));
            UiButton worlds = f.CreateButton(canvas, "Worlds", "Worlds", UiButtonStyle.Secondary, buttonSize, new Vector2(0f, 108f));
            UiButton options = f.CreateButton(canvas, "Options", "Options", UiButtonStyle.Secondary, buttonSize, new Vector2(0f, 16f));
            UiButton adjust = f.CreateButton(canvas, "Adjust", "Adjust Instrument", UiButtonStyle.Secondary, buttonSize, new Vector2(0f, -76f));
            UiButton recenter = f.CreateButton(canvas, "Recenter", "Re-center Instrument", UiButtonStyle.Secondary, buttonSize, new Vector2(0f, -168f));
            UiButton quit = f.CreateButton(canvas, "Quit", "Quit", UiButtonStyle.Secondary, buttonSize, new Vector2(0f, -260f));
            f.CreateLabel(canvas, "Footer", "Menu to resume", LabelRole.Label, new Vector2(0f, -size.y * 0.5f + 22f), new Vector2(size.x - 100f, 36f),
                TextAlignmentOptions.Center, true);

            PauseMenuView view = SetupUtils.EnsureComponent<PauseMenuView>(root);
            WirePanel(view, canvas);
            SetupUtils.Wire(view, "_resume", resume);
            SetupUtils.Wire(view, "_worlds", worlds);
            SetupUtils.Wire(view, "_options", options);
            SetupUtils.Wire(view, "_adjust", adjust);
            SetupUtils.Wire(view, "_recenter", recenter);
            SetupUtils.Wire(view, "_quit", quit);
        }

        // Options layout (mm): rows step down from RowTop; labels on the left (from x = -480), controls start at ControlLeft.
        // The five scale segments are the widest control: they end at 472.
        const float RowTop = 100f;
        const float RowPitch = 100f;
        const float LabelCenterX = -337.5f;
        const float ControlLeft = -180f;
        static readonly Vector2 LabelSize = new Vector2(285f, 80f);
        static readonly Vector2 SegmentSize = new Vector2(160f, 76f);
        static readonly Vector2 ScaleSegmentSize = new Vector2(128f, 76f);
        const float StepperValueWidth = 170f;

        static void BuildOptions(UiFactory f, GameObject root)
        {
            Vector2 size = f.Config.OptionsSize;
            RectTransform canvas = f.CreatePanel(root, size, true);
            f.CreateLabel(canvas, "Title", "Options", LabelRole.Title, new Vector2(0f, size.y * 0.5f - 60f), new Vector2(400f, 80f));
            UiButton back = f.CreateButton(canvas, "Back", "Back", UiButtonStyle.Secondary, new Vector2(170f, 80f),
                new Vector2(-size.x * 0.5f + 120f, size.y * 0.5f - 60f));
            // Title case: "INSTRUMENT" in capitals is wider than a 180 mm tab at LabelFontSize.
            UiSegmented tabs = f.CreateTabs(canvas, "Tabs", new[] { "Instrument", "Practice", "Visuals", "Sound", "Comfort" },
                new Vector2(0f, size.y * 0.5f - 155f), new Vector2(180f, 70f));

            RectTransform instrument = Page(canvas, "PageInstrument", size);
            RectTransform practice = Page(canvas, "PagePractice", size);
            RectTransform visuals = Page(canvas, "PageVisuals", size);
            RectTransform sound = Page(canvas, "PageSound", size);
            RectTransform comfort = Page(canvas, "PageComfort", size);

            // INSTRUMENT
            UiSegmented range = Segmented(f, instrument, 0, "Range", new[] { "Compact", "Standard", "Concert" });
            UiSegmented mallets = Segmented(f, instrument, 1, "Mallets", new[] { "Soft", "Medium", "Hard" });
            StepperControl angle = Stepper(f, instrument, 2, "Mallet angle");
            StepperControl height = Stepper(f, instrument, 3, "Height");
            StepperControl distance = Stepper(f, instrument, 4, "Distance");

            // PRACTICE
            UiSegmented labels = Segmented(f, practice, 0, "Note labels", new[] { "Off", "Letters", "Solfège" });
            UiToggle highlight = Toggle(f, practice, 1, "Scale highlight");
            StepperControl rootStepper = Stepper(f, practice, 2, "Root");
            UiSegmented scale = Segmented(f, practice, 3, "Scale", new[] { "Maj", "Min", "Maj Pent", "Min Pent", "Blues" }, ScaleSegmentSize);

            // VISUALS
            UiSegmented reactivity = Segmented(f, visuals, 0, "Reactivity", new[] { "Calm", "Standard", "Vivid" });
            GameObject debugRow = SetupUtils.EnsureChild(visuals.gameObject, "ReactiveDebugRow");
            RectTransform debugRect = StretchRect(debugRow, size);
            UiToggle reactiveDebug = Toggle(f, debugRect, 1, "Reactive debug (dev)");

            // SOUND: four steppers, then reverb and haptics side by side
            StepperControl master = Stepper(f, sound, 0, "Master");
            StepperControl instrumentVolume = Stepper(f, sound, 1, "Instrument");
            StepperControl ambience = Stepper(f, sound, 2, "Ambience");
            StepperControl clicks = Stepper(f, sound, 3, "Clicks");
            float lastRowY = RowTop - 4f * RowPitch;
            f.CreateLabel(sound, "ReverbLabel", "Reverb", LabelRole.Label, new Vector2(LabelCenterX, lastRowY), LabelSize, TextAlignmentOptions.Left);
            UiToggle reverb = f.CreateToggle(sound, "Reverb", new Vector2(ControlLeft + f.Config.ToggleSize.x * 0.5f, lastRowY));
            f.CreateLabel(sound, "HapticsLabel", "Haptics", LabelRole.Label, new Vector2(240f, lastRowY), new Vector2(200f, 80f), TextAlignmentOptions.Left);
            UiToggle haptics = f.CreateToggle(sound, "Haptics", new Vector2(size.x * 0.5f - 40f - f.Config.ToggleSize.x * 0.5f, lastRowY));

            // COMFORT
            UiToggle seated = Toggle(f, comfort, 0, "Seated mode");
            UiSegmented hand = Segmented(f, comfort, 1, "Dominant hand", new[] { "Left", "Right" });

            // The prefab stores the first page open, like OptionsPanelView.ShowPage(0).
            instrument.gameObject.SetActive(true);
            practice.gameObject.SetActive(false);
            visuals.gameObject.SetActive(false);
            sound.gameObject.SetActive(false);
            comfort.gameObject.SetActive(false);

            OptionsPanelView view = SetupUtils.EnsureComponent<OptionsPanelView>(root);
            WirePanel(view, canvas);
            SetupUtils.Wire(view, "_tabs", tabs);
            ScenarioSetupUtils.WireArray(view, "_pages", new Object[] { instrument.gameObject, practice.gameObject, visuals.gameObject, sound.gameObject, comfort.gameObject });
            SetupUtils.Wire(view, "_back", back);
            SetupUtils.Wire(view, "_range", range);
            SetupUtils.Wire(view, "_mallets", mallets);
            SetupUtils.Wire(view, "_angle", angle);
            SetupUtils.Wire(view, "_height", height);
            SetupUtils.Wire(view, "_distance", distance);
            SetupUtils.Wire(view, "_labels", labels);
            SetupUtils.Wire(view, "_highlight", highlight);
            SetupUtils.Wire(view, "_root", rootStepper);
            SetupUtils.Wire(view, "_scale", scale);
            SetupUtils.Wire(view, "_reactivity", reactivity);
            SetupUtils.Wire(view, "_reactiveDebug", reactiveDebug);
            SetupUtils.Wire(view, "_reactiveDebugRow", debugRow);
            SetupUtils.Wire(view, "_master", master);
            SetupUtils.Wire(view, "_instrumentVolume", instrumentVolume);
            SetupUtils.Wire(view, "_ambience", ambience);
            SetupUtils.Wire(view, "_clicks", clicks);
            SetupUtils.Wire(view, "_reverb", reverb);
            SetupUtils.Wire(view, "_haptics", haptics);
            SetupUtils.Wire(view, "_seated", seated);
            SetupUtils.Wire(view, "_hand", hand);
        }

        static RectTransform Page(RectTransform canvas, string name, Vector2 size) => StretchRect(SetupUtils.EnsureChild(canvas.gameObject, name), size);

        static RectTransform StretchRect(GameObject go, Vector2 size)
        {
            go.layer = 5;
            RectTransform rect = SetupUtils.EnsureComponent<RectTransform>(go);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            return rect;
        }

        static float RowY(int row) => RowTop - row * RowPitch;

        static void RowLabel(UiFactory f, RectTransform page, int row, string text) =>
            f.CreateLabel(page, $"Label{row}", text, LabelRole.Label, new Vector2(LabelCenterX, RowY(row)), LabelSize, TextAlignmentOptions.Left);

        static UiSegmented Segmented(UiFactory f, RectTransform page, int row, string label, string[] options, Vector2? segment = null)
        {
            RowLabel(f, page, row, label);
            Vector2 segmentSize = segment ?? SegmentSize;
            float width = options.Length * segmentSize.x + 12f;
            return f.CreateSegmented(page, $"Control{row}", options, new Vector2(ControlLeft + width * 0.5f, RowY(row)), segmentSize);
        }

        static StepperControl Stepper(UiFactory f, RectTransform page, int row, string label)
        {
            RowLabel(f, page, row, label);
            float width = 2f * f.Config.MinButtonSizeMm + StepperValueWidth + 20f;
            return f.CreateStepper(page, $"Control{row}", new Vector2(ControlLeft + width * 0.5f, RowY(row)), StepperValueWidth);
        }

        static UiToggle Toggle(UiFactory f, RectTransform page, int row, string label)
        {
            RowLabel(f, page, row, label);
            return f.CreateToggle(page, $"Control{row}", new Vector2(ControlLeft + f.Config.ToggleSize.x * 0.5f, RowY(row)));
        }

        static void BuildNotice(UiFactory f, GameObject root)
        {
            RectTransform canvas = f.CreatePanel(root, f.Config.NoticeSize, false, false);
            TextMeshProUGUI text = f.CreateNoticePill(canvas);

            NoticeView view = SetupUtils.EnsureComponent<NoticeView>(root);
            SetupUtils.Wire(view, "_config", f.Config);
            SetupUtils.Wire(view, "_canvas", canvas.GetComponent<Canvas>());
            SetupUtils.Wire(view, "_group", canvas.GetComponent<CanvasGroup>());
            SetupUtils.Wire(view, "_text", text);
        }

        static void BuildTitleCard(UiFactory f, GameObject root)
        {
            var size = new Vector2(2400f, f.Config.TitleCardFontSize * 2f);
            RectTransform canvas = f.CreatePanel(root, size, false, false);
            TextMeshProUGUI text = f.CreateLabel(canvas, "Text", "Neon Marimba", LabelRole.TitleCard, Vector2.zero, size);

            TitleCardView view = SetupUtils.EnsureComponent<TitleCardView>(root);
            SetupUtils.Wire(view, "_config", f.Config);
            SetupUtils.Wire(view, "_canvas", canvas.GetComponent<Canvas>());
            SetupUtils.Wire(view, "_group", canvas.GetComponent<CanvasGroup>());
            SetupUtils.Wire(view, "_text", text);
        }

        // ---------------------------------------------------------------- Bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);

            // Load assets only now: opening a scene in Single mode unloads unreferenced assets.
            var ui = AssetDatabase.LoadAssetAtPath<UIConfig>(UIConfigPath);
            var placement = AssetDatabase.LoadAssetAtPath<PlacementConfig>(PlacementConfigPath);
            var feedback = AssetDatabase.LoadAssetAtPath<FeedbackConfig>(FeedbackConfigPath);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "PausePlaceholder" || root.name == "TitleCard")
                {
                    Debug.Log($"[Setup] Removing placeholder '{root.name}'.");
                    Object.DestroyImmediate(root);
                }
            }

            XROrigin origin = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XROrigin>(true)).First(o => o != null);
            InstrumentView instrumentView = origin.GetComponentInChildren<InstrumentView>(true);
            InstrumentController instrumentController = origin.GetComponentInChildren<InstrumentController>(true);
            InstrumentAnchor anchor = origin.GetComponentInChildren<InstrumentAnchor>(true);

            GameObject services = SetupUtils.EnsureRootObject(scene, "GameServices");
            SetupUtils.Wire(services.GetComponent<GameBootstrap>(), "_origin", origin);
            SetupUtils.EnsureComponent<PersistenceDriver>(services);

            BuildLabels(instrumentView);

            GameObject uiRoot = SetupUtils.EnsureRootObject(scene, "UI");
            var safety = Instance<SafetyPanelView>(uiRoot, "SafetyPanel");
            var calibration = Instance<CalibrationPanelView>(uiRoot, "CalibrationPanel");
            var select = Instance<ScenarioSelectPanelView>(uiRoot, "ScenarioSelectPanel");
            var pause = Instance<PauseMenuView>(uiRoot, "PauseMenu");
            var options = Instance<OptionsPanelView>(uiRoot, "OptionsPanel");
            Instance<NoticeView>(uiRoot, "Notice");
            var titleCard = Instance<TitleCardView>(uiRoot, "TitleCard");

            // UI press feedback: a 2D source that keeps playing while the game is paused.
            AudioSource source = SetupUtils.EnsureComponent<AudioSource>(uiRoot);
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.reverbZoneMix = 0f;
            source.ignoreListenerPause = true;
            UiButtonFeedback buttonFeedback = SetupUtils.EnsureComponent<UiButtonFeedback>(uiRoot);
            SetupUtils.Wire(buttonFeedback, "_source", source);
            SetupUtils.Wire(buttonFeedback, "_press", AssetDatabase.LoadAssetAtPath<AudioClip>(UiSoundGenerator.UiPressPath));
            SetupUtils.Wire(buttonFeedback, "_feedback", feedback);

            PanelRouter router = SetupUtils.EnsureComponent<PanelRouter>(uiRoot);
            SetupUtils.Wire(router, "_config", ui);
            SetupUtils.Wire(router, "_placement", placement);
            SetupUtils.Wire(router, "_camera", origin.Camera.transform);
            SetupUtils.Wire(router, "_anchor", anchor);
            SetupUtils.Wire(router, "_instrument", instrumentView);
            SetupUtils.Wire(router, "_strikes", instrumentController);
            SetupUtils.Wire(router, "_safety", safety);
            SetupUtils.Wire(router, "_calibration", calibration);
            SetupUtils.Wire(router, "_select", select);
            SetupUtils.Wire(router, "_pause", pause);
            SetupUtils.Wire(router, "_options", options);

            BuildRayLineGate(uiRoot, origin);

            ScenarioService scenarios = SetupUtils.EnsureRootObject(scene, "Scenarios").GetComponent<ScenarioService>();
            SetupUtils.Wire(scenarios, "_titleCard", titleCard);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>The note labels (GM-28): a mesh renderer beside the bars, in instrument space, with NM_BarLabels.</summary>
        static void BuildLabels(InstrumentView view)
        {
            var bars = (MeshFilter)new SerializedObject(view).FindProperty("_bars").objectReferenceValue;
            GameObject labels = SetupUtils.EnsureChild(bars.transform.parent.gameObject, "Labels");
            labels.layer = bars.gameObject.layer;
            labels.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            labels.transform.localScale = Vector3.one;
            MeshFilter filter = SetupUtils.EnsureComponent<MeshFilter>(labels);
            SetupUtils.ConfigureUnlitRenderer(SetupUtils.EnsureComponent<MeshRenderer>(labels), AssetDatabase.LoadAssetAtPath<Material>(LabelsMaterialPath));
            SetupUtils.Wire(view, "_labels", filter);
        }

        /// <summary>The prefab's instance under <paramref name="parent"/>, created once and kept; returns its component.</summary>
        static T Instance<T>(GameObject parent, string prefabName) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(prefabName));
            Transform existing = parent.transform.Find(prefabName);
            GameObject instance;
            if (existing != null && PrefabUtility.GetCorrespondingObjectFromSource(existing.gameObject) == prefab)
            {
                instance = existing.gameObject;
            }
            else
            {
                if (existing != null) Object.DestroyImmediate(existing.gameObject);
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
            }

            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            instance.transform.localScale = Vector3.one;
            return instance.GetComponent<T>();
        }

        /// <summary>XR-13: each Near-Far Interactor's line shows only while it points at UI.</summary>
        static void BuildRayLineGate(GameObject uiRoot, XROrigin origin)
        {
            var interactors = new System.Collections.Generic.List<Object>();
            var visuals = new System.Collections.Generic.List<Object>();
            var lines = new System.Collections.Generic.List<Object>();
            foreach (NearFarInteractor interactor in origin.GetComponentsInChildren<NearFarInteractor>(true))
            {
                CurveVisualController visual = interactor.GetComponentInChildren<CurveVisualController>(true);
                LineRenderer line = visual != null ? visual.GetComponent<LineRenderer>() : null;
                if (line == null)
                {
                    Debug.LogWarning($"[Setup] {interactor.name} has no CurveVisualController line; its ray line isn't gated.");
                    continue;
                }

                interactors.Add(interactor);
                visuals.Add(visual);
                lines.Add(line);
            }

            UiRayLineGate gate = SetupUtils.EnsureComponent<UiRayLineGate>(uiRoot);
            ScenarioSetupUtils.WireArray(gate, "_interactors", interactors.ToArray());
            ScenarioSetupUtils.WireArray(gate, "_visuals", visuals.ToArray());
            ScenarioSetupUtils.WireArray(gate, "_lines", lines.ToArray());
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
