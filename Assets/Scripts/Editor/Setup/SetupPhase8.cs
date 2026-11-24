using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.UI;
using UayBalam.NeonMarimba.XR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 8: the V2 interface (UI-01 – UI-03, UI-05 – UI-07, UI-09, UI-11, UI-12).
    /// - Generates the chamfer sprites and the TMP fonts if missing; resets UITheme and UIConfig to their V2 defaults once
    ///   (their Version field) and assigns the fonts, sprites and line icons.
    /// - Adds Play/TriggerLeft and Play/TriggerRight to NeonInput if missing (the height setup's placement).
    /// - Builds the panel prefabs under Prefabs/UI from the mockups' numbers (1 canvas unit = 1 mockup px): SafetyPanel,
    ///   HeightSetupPanel, ScenarioSelectPanel, PauseMenu (with Controls), OptionsPanel, Notice, TitleCard and
    ///   ResonadorPanel. A Phase 6 prefab is cleared once (its canvas still has the V1 Base or Fill), then every rerun
    ///   updates by name and changes nothing. Deletes the Phase 6 CalibrationPanel prefab and its ghost assets.
    /// - In Bootstrap: places the panels under UI and the RESONADOR under the InstrumentAnchor, wires the PanelRouter and
    ///   ScenarioService's title card, and removes the CalibrationPanel instance. Idempotent.
    /// </summary>
    public static class SetupPhase8
    {
        public const string PrefabFolder = SetupPhase6.PrefabFolder;

        const string ConfigFolder = "Assets/Config";
        const string ThemePath = ConfigFolder + "/UITheme.asset";
        const string UIConfigPath = ConfigFolder + "/UIConfig.asset";
        const string PlacementConfigPath = ConfigFolder + "/PlacementConfig.asset";
        const string CatalogPath = ConfigFolder + "/ScenarioCatalog.asset";
        const string InputActionsPath = "Assets/Input/NeonInput.inputactions";
        const string IconsFolder = "Assets/Art/UI/Icons";
        const string MaterialsFolder = "Assets/Art/Materials/UI";
        const string GhostMaterialPath = MaterialsFolder + "/UI_HeightGhost.mat";

        static readonly string[] Obsolete =
        {
            PrefabFolder + "/CalibrationPanel.prefab",
            ScenarioSetupUtils.PlaceholderFolder + "/Meshes/PH_UI_CalibrationGhost.asset",
            ScenarioSetupUtils.PlaceholderFolder + "/PH_UI_CalibrationGhostMat.mat",
        };

        internal static string PrefabPath(string name) => $"{PrefabFolder}/{name}.prefab";

        [MenuItem("Tools/NeonMarimba/Setup/Phase 8 - V2 Interface")]
        public static void Run()
        {
            UiSpriteGenerator.GenerateIfMissing();
            UiFontBuilder.BuildIfMissing();
            UITheme theme = EnsureTheme();
            UIConfig ui = EnsureUIConfig();
            EnsureTriggerActions();
            EnsureGhostMaterial(theme, ui);
            AssetDatabase.SaveAssets();

            BuildPrefabs(new UiFactory(theme, ui));
            AssetDatabase.SaveAssets();

            BuildBootstrapScene();
            DeleteObsolete(); // after the scene lost its CalibrationPanel instance
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 8 complete.");
        }

        // ---------------------------------------------------------------- assets

        /// <summary>UITheme with the V2 defaults (reset once) and its fonts, sprites and icons. Also used by Phase 6.</summary>
        public static UITheme EnsureTheme()
        {
            UITheme theme = SetupUtils.EnsureAsset<UITheme>(ThemePath);
            if (theme.Version < UITheme.CurrentVersion)
            {
                UITheme defaults = ScriptableObject.CreateInstance<UITheme>();
                EditorUtility.CopySerialized(defaults, theme);
                Object.DestroyImmediate(defaults);
                theme.name = Path.GetFileNameWithoutExtension(ThemePath);
                theme.Version = UITheme.CurrentVersion;
                Debug.Log("[Setup] UITheme reset to the V2 defaults.");
            }

            theme.TitleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiFontBuilder.TitlePath);
            theme.BodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiFontBuilder.BodyPath);
            theme.MonoFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiFontBuilder.MonoPath);
            theme.Chamfer4 = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteGenerator.Chamfer4Path);
            theme.Chamfer4Line = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteGenerator.Chamfer4LinePath);
            theme.Chamfer2 = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteGenerator.Chamfer2Path);
            theme.Chamfer2Line = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteGenerator.Chamfer2LinePath);
            theme.Glow = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteGenerator.GlowPath);
            theme.Glow2 = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteGenerator.Glow2Path);
            theme.Rounded = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteGenerator.RoundedPath);
            theme.Ring = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteGenerator.RingPath);
            theme.White = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteGenerator.WhitePath);
            theme.RoundLine = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteGenerator.RoundLinePath);
            theme.GlowRound = AssetDatabase.LoadAssetAtPath<Sprite>(UiSpriteGenerator.GlowRoundPath);

            var icons = new System.Collections.Generic.List<UITheme.IconSprite>();
            foreach (UiIcon icon in Enum.GetValues(typeof(UiIcon)))
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsFolder}/{icon}.png");
                if (sprite == null) Debug.LogError($"[Setup] Icon {IconsFolder}/{icon}.png is missing (build the art: kit/UI/LineIcons.py).");
                icons.Add(new UITheme.IconSprite { Icon = icon, Sprite = sprite });
            }

            theme.Icons = icons.ToArray();
            EditorUtility.SetDirty(theme);
            if (theme.TitleFont == null || theme.BodyFont == null || theme.MonoFont == null || theme.Chamfer4 == null || theme.Glow == null)
            {
                throw new InvalidOperationException("[Setup] UITheme is missing its fonts or sprites.");
            }

            return theme;
        }

        internal static UIConfig EnsureUIConfig()
        {
            UIConfig ui = SetupUtils.EnsureAsset<UIConfig>(UIConfigPath);
            if (ui.Version >= UIConfig.CurrentVersion) return ui;

            UIConfig defaults = ScriptableObject.CreateInstance<UIConfig>();
            EditorUtility.CopySerialized(defaults, ui);
            Object.DestroyImmediate(defaults);
            ui.name = Path.GetFileNameWithoutExtension(UIConfigPath);
            ui.Version = UIConfig.CurrentVersion;
            EditorUtility.SetDirty(ui);
            Debug.Log("[Setup] UIConfig reset to the V2 layout.");
            return ui;
        }

        /// <summary>UI-03 places the marimba with either trigger (5.4); added to the Play map once, keeping every action's id.</summary>
        static void EnsureTriggerActions()
        {
            InputActionAsset asset = InputActionAsset.FromJson(File.ReadAllText(InputActionsPath));
            InputActionMap play = asset.FindActionMap("Play", true);
            bool changed = false;
            if (play.FindAction("TriggerLeft") == null)
            {
                play.AddAction("TriggerLeft", InputActionType.Button, "<XRController>{LeftHand}/triggerPressed");
                changed = true;
            }

            if (play.FindAction("TriggerRight") == null)
            {
                play.AddAction("TriggerRight", InputActionType.Button, "<XRController>{RightHand}/triggerPressed");
                changed = true;
            }

            if (changed)
            {
                File.WriteAllText(InputActionsPath, asset.ToJson());
                AssetDatabase.ImportAsset(InputActionsPath, ImportAssetOptions.ForceSynchronousImport);
                Debug.Log("[Setup] Added Play/TriggerLeft and Play/TriggerRight to NeonInput.");
            }

            Object.DestroyImmediate(asset);
        }

        /// <summary>The ghost bars (UI-03): flat Presence dashes.</summary>
        static void EnsureGhostMaterial(UITheme theme, UIConfig ui)
        {
            SetupUtils.EnsureFolder(MaterialsFolder);
            Material material = SetupUtils.EnsureMaterial(GhostMaterialPath, ScenarioSetupUtils.Glow);
            ScenarioSetupUtils.SetFloat(material, "_Shape", 3f);
            ScenarioSetupUtils.SetFloat(material, "_ColorSource", 0f);
            ScenarioSetupUtils.SetColor(material, "_Tint", theme.Presence);
            ScenarioSetupUtils.SetFloat(material, "_Intensity", ui.GhostAlpha);
        }

        static void DeleteObsolete()
        {
            foreach (string path in Obsolete)
            {
                if (!File.Exists(path)) continue;

                Debug.Log($"[Setup] Deleting {path}.");
                AssetDatabase.DeleteAsset(path);
            }
        }

        // ---------------------------------------------------------------- prefabs

        static void BuildPrefabs(UiFactory f)
        {
            SetupUtils.EnsureFolder(PrefabFolder);
            var catalog = AssetDatabase.LoadAssetAtPath<ScenarioCatalog>(CatalogPath);
            EnsureWorldCards(catalog);

            BuildPrefab("SafetyPanel", f, root => BuildSafety(f, root));
            BuildPrefab("HeightSetupPanel", f, root => BuildHeightSetup(f, root));
            BuildPrefab("ScenarioSelectPanel", f, root => BuildSelect(f, root, catalog));
            BuildPrefab("PauseMenu", f, root => BuildPause(f, root));
            BuildPrefab("OptionsPanel", f, root => BuildOptions(f, root));
            BuildPrefab("Notice", f, root => BuildNotice(f, root));
            BuildPrefab("TitleCard", f, root => BuildTitleCard(f, root));
            BuildPrefab("ResonadorPanel", f, root => BuildResonador(f, root));
        }

        /// <summary>
        /// Loads the prefab's contents (or starts a new root), clears a V1 canvas once, builds into it by name, and saves it
        /// in place (the root and its components keep their ids, so scene references stay). UI-18: with a string table it
        /// builds once per language (LocalizedPanelBaker.PassOrder, English last) and stores what differs in the root's
        /// LocalizedPanel.
        /// </summary>
        internal static void BuildPrefab(string name, UiFactory f, Action<GameObject> build)
        {
            string path = PrefabPath(name);
            bool exists = File.Exists(path);
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(name);
            try
            {
                Transform canvas = root.transform.Find("Canvas");
                if (canvas != null && (canvas.Find("Base") != null || canvas.Find("Fill") != null))
                {
                    Debug.Log($"[Setup] Clearing the V1 layout of {name}.");
                    SetupUtils.ClearChildren(root);
                }

                Dictionary<string, Vector4>[] snapshots = null;
                if (f.Localizes)
                {
                    snapshots = new Dictionary<string, Vector4>[Languages.Count];
                    foreach (GameLanguage language in LocalizedPanelBaker.PassOrder)
                    {
                        LocalizedPanelBaker.Restore(root, f, language);
                        f.BeginPass(language);
                        build(root);
                        snapshots[Languages.Index(language)] = LocalizedPanelBaker.Snapshot(root);
                    }
                }
                else
                {
                    f.BeginPass(GameLanguage.English);
                    build(root);
                }

                LocalizedPanelBaker.Bake(root, f, snapshots, name);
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

        static Vector2 V(float x, float y) => new Vector2(x, y);

        // ---------------------------------------------------------------- Safety (UI-02, mockup "Safety notice")

        const string FlashText =
            "Your playing makes the world flash and change color. A small number of people can have seizures triggered by " +
            "flashing lights or patterns, even with no history of them. If you have epilepsy or have had a seizure, talk to a " +
            "doctor before playing. Stop right away if you feel dizzy or unwell, or your vision changes.";

        static void BuildSafety(UiFactory f, GameObject root)
        {
            UITheme t = f.Theme;
            Vector2 size = f.Config.SafetySize;
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, f.Config.CanvasScale, true);
            f.Panel(canvas, "Face", 0f, 0f, size);
            f.Text(canvas, "Eyebrow", "Neon Marimba", UiFont.Title, 20f, t.Value, 49f, 49f, V(300f, 26f), upper: true, spacing: 6f);
            f.Text(canvas, "Launch", "First launch", UiFont.Mono, 14f, t.Label, 571f, 53f, V(300f, 18f), TextAlignmentOptions.TopRight, true, spacing: 14f);
            f.Text(canvas, "Title", "Before you play", UiFont.Title, 47f, t.Ink, 49f, 97f, V(562f, 49f), upper: true);
            // UI-18: English · Español · 中文 at the title row's right, so the warning can be read in any of them.
            f.LanguageChips(canvas, "Languages", 627f, 95.5f, V(76f, 52f), 8f, 16f);

            IconBox(f, canvas, "FlashIcon", 49f, 173f, UiIcon.Flash, t.Amber);
            f.Text(canvas, "FlashTitle", "Flashing lights and color", UiFont.Title, 23f, t.Ink, 126f, 173f, V(745f, 30f));
            f.Text(canvas, "FlashBody", FlashText, UiFont.Body, 18f, t.Soft, 126f, 209f, V(745f, 104f), wrap: true);

            IconBox(f, canvas, "SpaceIcon", 49f, 335f, UiIcon.Space, t.Presence);
            f.Text(canvas, "SpaceTitle", "Clear 1.5 × 1.5 m around you", UiFont.Title, 23f, t.Ink, 126f, 335f, V(745f, 30f));
            f.Text(canvas, "SpaceBody", "You’ll swing your arms while you play. Standing or seated both work.", UiFont.Body, 18f, t.Soft,
                126f, 372f, V(745f, 26f), wrap: true);

            RectTransform calmBox = f.Box(canvas, "Calm", 49f, 420f, V(822f, 120f), UITheme.Fade(t.Presence, t.ButtonFillAlpha),
                UITheme.Fade(t.Presence, t.ButtonLineAlpha));
            IconBox(f, calmBox, "Icon", 21f, 31f, UiIcon.Eye, t.Presence);
            f.Text(calmBox, "Title", "Calm visuals", UiFont.Title, 23f, t.Ink, 98f, 19f, V(607f, 30f));
            f.Text(calmBox, "Body", "The gentlest world reactions. Recommended if you’re sensitive to light. Change it any time in Options › Visuals.",
                UiFont.Body, 17f, t.Soft, 98f, 53f, V(607f, 48f), wrap: true);
            UiToggle calm = f.Toggle(calmBox, "Toggle", 725f, 38f);

            f.Icon(canvas, "FootIcon", UiIcon.Comfort, 49f, 609f, 20f, t.Presence);
            f.Text(canvas, "Foot", "Big areas like the sky never flash quickly, at any setting.", UiFont.Body, 16f, t.Dim, 79f, 609f, V(500f, 21f));

            UiFactory.ButtonParts go = f.Button(canvas, "Continue", UiButtonStyle.Primary, 611f, 587f, V(260f, 64f));
            TextMeshProUGUI label = f.Text(go.Body, "Label", "Continue", UiFont.Title, 22f, t.OnLow, 0f, 0f, V(135f, 64f), TextAlignmentOptions.Right);
            f.HintChip(go.Body, "Hint", "TRIGGER", 147f, 21f, V(79f, 23f), t.OnLow, Dark(0.18f), Color.clear);
            UiButton continueButton = f.Finish(go, new TMP_Text[] { label });

            SafetyPanelView view = SetupUtils.EnsureComponent<SafetyPanelView>(root);
            WirePanel(view, canvas);
            SetupUtils.Wire(view, "_continue", continueButton);
            SetupUtils.Wire(view, "_calm", calm);
        }

        /// <summary>A 58-unit tinted icon tile (Safety sections).</summary>
        static void IconBox(UiFactory f, RectTransform parent, string name, float x, float y, UiIcon icon, Color color)
        {
            RectTransform box = f.Box(parent, name, x, y, V(58f, 58f), UITheme.Fade(color, 0.11f), UITheme.Fade(color, 0.4f));
            f.Icon(box, "Icon", icon, 15f, 15f, 28f, color);
        }

        /// <summary>The dark tint behind hint chips on primary buttons (rgba(26, 8, 32, a)).</summary>
        static Color Dark(float alpha) => new Color(26f / 255f, 8f / 255f, 32f / 255f, alpha);

        // ---------------------------------------------------------------- Height setup (UI-03, mockup "Height setup")

        static readonly string[] SizeTitles = { "Compact", "Standard", "Concert" };
        static readonly string[] SizeSubs = { "3 octaves", "4.3 octaves · 52 bars", "5 octaves" };
        static readonly string[] SizeNotes = { "Seated play and small rooms", "The most common real marimba", "The full range" };

        static void BuildHeightSetup(UiFactory f, GameObject root)
        {
            UITheme t = f.Theme;
            UIConfig c = f.Config;
            Vector2 size = c.HeightSetupSize;
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, c.CanvasScale, true);
            f.Panel(canvas, "Face", 0f, 0f, size);
            f.Text(canvas, "Title", "Set your playing height", UiFont.Title, 35f, t.Ink, 41f, 35f, V(718f, 39f), upper: true);
            f.Text(canvas, "Body", "Hold both mallets where you’d like the bars, then pull either trigger. The marimba appears at that height.",
                UiFont.Body, 19f, t.Soft, 41f, 87f, V(718f, 55f), wrap: true);
            UiSegmented sizes = f.Group(canvas, "Sizes", (parent, i) =>
                f.Card(parent, $"Size{i}", 41f + i * 242.5f, 162f, V(233f, 66f), SizeTitles[i], 19f, SizeSubs[i], 14f), 3);
            f.Text(canvas, "Hint", "Compact suits seated play and small rooms. You can change size later in Options › Instrument.", UiFont.Body,
                15f, t.Dim, 41f, 242f, V(718f, 20f));

            // The readout plate: its own canvas, placed by the view 0.8 m ahead above the mallets.
            GameObject plateRoot = SetupUtils.EnsureChild(root, "Plate");
            plateRoot.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            RectTransform plate = f.CreateCanvas(plateRoot, "Canvas", c.PlateSize, c.PlateScale, false);
            Glow(f, plate, "Glow", 0f, 0f, c.PlateSize, UITheme.Fade(t.Presence, 0.35f));
            f.Box(plate, "Face", 0f, 0f, c.PlateSize, new Color(8f / 255f, 20f / 255f, 32f / 255f, UITheme.Veil(0.82f)), UITheme.Fade(t.Presence, 0.6f));
            f.Icon(plate, "Icon", UiIcon.Adjust, 23f, 25f, 26f, t.Presence);
            f.Text(plate, "Label", "Bar height", UiFont.Mono, 13f, t.Tag, 67f, 13f, V(110f, 17f), upper: true, spacing: 14f);
            TextMeshProUGUI height = f.Text(plate, "Height", "94 cm", UiFont.Title, 32f, t.Ink, 67f, 30f, V(115f, 34f), upper: true);
            f.Rect(plate, "Divider", 184f, 18f, V(1f, 40f), UITheme.Fade(t.Presence, 0.3f));
            f.HintChip(plate, "Hint", "TRIGGER", 203f, 25f, V(83f, 26f), t.Soft, Color.clear, t.Soft);
            f.Text(plate, "Action", "Place marimba", UiFont.Title, 19f, t.Ink, 298f, 25f, V(250f, 26f), TextAlignmentOptions.Left);

            // The ghost bars: a mesh the view rebuilds per size and places every frame.
            GameObject ghost = SetupUtils.EnsureChild(root, "Ghost");
            ghost.layer = 0;
            ghost.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            MeshFilter ghostFilter = SetupUtils.EnsureComponent<MeshFilter>(ghost);
            ghostFilter.sharedMesh = null;
            MeshRenderer ghostRenderer = SetupUtils.EnsureComponent<MeshRenderer>(ghost);
            SetupUtils.ConfigureUnlitRenderer(ghostRenderer, AssetDatabase.LoadAssetAtPath<Material>(GhostMaterialPath));
            ghostRenderer.enabled = false;

            HeightSetupPanelView view = SetupUtils.EnsureComponent<HeightSetupPanelView>(root);
            WirePanel(view, canvas);
            SetupUtils.Wire(view, "_config", c);
            SetupUtils.Wire(view, "_sizes", sizes);
            SetupUtils.Wire(view, "_triggerLeft", ActionReference("TriggerLeft"));
            SetupUtils.Wire(view, "_triggerRight", ActionReference("TriggerRight"));
            SetupUtils.Wire(view, "_plate", plateRoot.transform);
            SetupUtils.Wire(view, "_plateCanvas", plate.GetComponent<Canvas>());
            SetupUtils.Wire(view, "_heightText", height);
            SetupUtils.Wire(view, "_ghost", ghost.transform);
            SetupUtils.Wire(view, "_ghostFilter", ghostFilter);
            SetupUtils.Wire(view, "_ghostRenderer", ghostRenderer);
        }

        /// <summary>A soft glow around a rect (CSS box-shadow), drawn hollow behind it.</summary>
        static void Glow(UiFactory f, RectTransform parent, string name, float x, float y, Vector2 size, Color color)
        {
            float g = f.Theme.GlowSize;
            Image image = f.Rect(parent, name, x - g, y - g, size + Vector2.one * (2f * g), color);
            image.sprite = f.Theme.Glow;
            image.type = Image.Type.Sliced;
            image.fillCenter = false;
            image.pixelsPerUnitMultiplier = UITheme.GlowMultiplier(g);
        }

        // ---------------------------------------------------------------- Choose a world (UI-04, mockup "World select")

        /// <summary>
        /// The cards' copy (mockup "World select"): a line about each world and its chips (what the notes light, the reverb),
        /// and the pause menu's eyebrow in that world (UI-05).
        /// </summary>
        /// <summary>The select line's count in words ("All three are open…").</summary>
        static readonly string[] CountWords = { "none", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };

        static readonly (ScenarioId Id, string Description, string[] Tags, string Eyebrow)[] WorldCards =
        {
            (ScenarioId.Selva, "An artificial Lacandon jungle of steel ceibas, circuit-leaf palms and a glowing temple.", new[] { "Notes · Heliconias", "Forest" },
                "Selva Lacandona · Forest"),
            (ScenarioId.Pakal, "Pakal's crypt under the Temple of the Inscriptions, its lid lifted on hydraulics and glowing jade.",
                new[] { "Notes · The mask", "Crypt" }, "Tumba de Pakal · Crypt"),
            (ScenarioId.Kiosco, "San Cristóbal's 1897 kiosk on a fiesta night: play its bandstand over papel picado and lights.",
                new[] { "Notes · Paper flowers", "Plaza" }, "Kiosco de Jovel · Plaza"),
        };

        static void EnsureWorldCards(ScenarioCatalog catalog)
        {
            foreach ((ScenarioId id, string description, string[] tags, string eyebrow) in WorldCards)
            {
                ScenarioDefinition definition = catalog.Get(id);
                if (definition == null) continue;

                definition.Description = description;
                definition.CardTags = tags;
                definition.Eyebrow = eyebrow;
                EditorUtility.SetDirty(definition);
            }
        }

        /// <summary>
        /// Choose a world: the title, a line, one card per shipping world (v2.2: Selva Lacandona, Tumba de Pakal and Kiosco de
        /// Jovel; the cards fan out as more worlds ship), and Close.
        /// </summary>
        static void BuildSelect(UiFactory f, GameObject root, ScenarioCatalog catalog)
        {
            UITheme t = f.Theme;
            UIConfig c = f.Config;
            Vector2 size = c.SelectSize;
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, c.CanvasScale, true);
            if (canvas.Find("Face") != null) SetupUtils.ClearChildren(canvas.gameObject); // the first V2 layout had a panel face
            f.Text(canvas, "Title", "Choose a world", UiFont.Title, 47f, t.Ink, 0f, 24f, V(size.x, 52f), TextAlignmentOptions.Top, true);

            var shipping = new System.Collections.Generic.List<ScenarioDefinition>();
            foreach (ScenarioDefinition definition in catalog.Scenarios)
            {
                if (definition != null && definition.Shipping) shipping.Add(definition);
            }

            int count = shipping.Count;
            string line = count == 1 ? "More worlds arrive in a later update. Every note you play changes the one you’re in."
                : count == 2 ? "Both are open from the start. Every note you play changes the one you’re in."
                : $"All {(count < CountWords.Length ? CountWords[count] : count.ToString())} are open from the start. Every note you play changes the one you’re in.";
            f.Text(canvas, "Line", line, UiFont.Body, 20f, t.Soft, 0f, 86f, V(size.x, 26f), TextAlignmentOptions.Top);

            // Cards fan out like the mockup: the middle one highest, 10 then 30 units lower toward the ends.
            Vector2 card = c.TileSize;
            float row = count * card.x + (count - 1) * c.TileGap;
            float left = (size.x - row) * 0.5f;
            var tiles = new Object[count];
            var tags = new Object[count];
            var worlds = new int[count];
            for (int i = 0; i < count; i++)
            {
                float distance = Mathf.Abs(i - (count - 1) * 0.5f);
                float drop = 5f * distance * (distance + 1f);
                ScenarioDefinition definition = shipping[i];
                tiles[i] = WorldCard(f, canvas, $"Tile{i}", definition, left + i * (card.x + c.TileGap), 140f + drop, out GameObject now);
                tags[i] = now;
                worlds[i] = (int)definition.Id;
            }

            // Stale cards from a catalog that shipped more worlds.
            for (int i = count; canvas.Find($"Tile{i}") != null; i++) Object.DestroyImmediate(canvas.Find($"Tile{i}").gameObject);

            UiButton close = f.LabelButton(canvas, "Close", UiButtonStyle.Secondary, "Close", (size.x - 220f) * 0.5f, size.y - 84f, V(220f, 64f), 21f);

            ScenarioSelectPanelView view = SetupUtils.EnsureComponent<ScenarioSelectPanelView>(root);
            WirePanel(view, canvas);
            ScenarioSetupUtils.WireArray(view, "_tiles", tiles);
            ScenarioSetupUtils.WireArray(view, "_nowTags", tags);
            var serialized = new SerializedObject(view);
            SerializedProperty ids = serialized.FindProperty("_worlds");
            ids.arraySize = count;
            for (int i = 0; i < count; i++) ids.GetArrayElementAtIndex(i).intValue = worlds[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SetupUtils.Wire(view, "_close", close);
        }

        /// <summary>
        /// A world card (mockup): a thumbnail drawn from the world's palette, the NOW tag, the name, a line and the chips.
        /// </summary>
        static UiButton WorldCard(UiFactory f, RectTransform parent, string name, ScenarioDefinition definition, float x, float y, out GameObject now)
        {
            UITheme t = f.Theme;
            Vector2 size = f.Config.TileSize;
            UiFactory.ButtonParts card = f.Button(parent, name, UiButtonStyle.Tile, x, y, size);
            Thumbnail(f, card.Body, definition, new Vector2(size.x, 210f));

            RectTransform tag = f.Box(card.Body, "Now", 14f, 14f, V(56f, 26f), new Color(3f / 255f, 10f / 255f, 12f / 255f, UITheme.Veil(0.75f)),
                UITheme.Fade(Color.white, 0.25f), 4f);
            f.Text(tag, "Text", "Now", UiFont.Mono, 12f, Color.white, 0f, 0f, V(56f, 26f), TextAlignmentOptions.Center, true, spacing: 14f);
            now = tag.gameObject;

            TextMeshProUGUI title = f.Text(card.Body, "Name", definition.DisplayName, UiFont.Title, 23f, Color.white, 18f, 226f, V(size.x - 36f, 26f),
                upper: true);
            f.Text(card.Body, "Description", definition.Description ?? string.Empty, UiFont.Body, 16f, t.Soft, 18f, 260f, V(size.x - 36f, 90f), wrap: true);

            float chipX = 18f;
            string[] tags = definition.CardTags ?? new string[0];
            for (int i = 0; i < tags.Length; i++)
            {
                TextMeshProUGUI measure = f.Text(card.Body, "Measure", tags[i], UiFont.Title, 13f, t.Chip, 0f, 0f, V(200f, 18f));
                float width = Mathf.Ceil(measure.GetPreferredValues(measure.text).x) + 20f;
                Object.DestroyImmediate(measure.gameObject);
                RectTransform chip = f.Box(card.Body, $"Chip{i}", chipX, size.y - 46f, V(width, 28f), UITheme.Fade(t.Presence, t.ChipFillAlpha), Color.clear, 4f);
                f.Text(chip, "Text", tags[i], UiFont.Title, 13f, t.Chip, 0f, 0f, V(width, 28f), TextAlignmentOptions.Center);
                chipX += width + 6f;
            }

            for (int i = tags.Length; card.Body.Find($"Chip{i}") != null; i++) Object.DestroyImmediate(card.Body.Find($"Chip{i}").gameObject);
            card.Body.Find("Line").SetAsLastSibling(); // the outline over the picture
            return f.Finish(card, new TMP_Text[] { title });
        }

        /// <summary>
        /// The card's picture, each world's own as in the mockup, over a night drawn from the world's minor palette (the sky
        /// with two glows, the six reactive colours along the horizon, the ground with two glints): Selva's mandala over its
        /// stepped temple, Pakal's corbel vault with the lid lifted under the mask, Kiosco's kiosk with its onion dome under
        /// papel picado and strings of lights. Clipped to its rect; rebuilt from scratch, so no other world's shapes linger.
        /// </summary>
        static void Thumbnail(UiFactory f, RectTransform body, ScenarioDefinition d, Vector2 size)
        {
            UITheme t = f.Theme;
            RectTransform art = UiFactory.Node(body, "Thumbnail", 0f, 0f, size);
            SetupUtils.ClearChildren(art.gameObject);
            SetupUtils.EnsureComponent<RectMask2D>(art.gameObject);
            const float horizon = 122f;

            Image sky = f.Rect(art, "Sky", 0f, 0f, size, d.MinorSkyTop);
            sky.sprite = t.Chamfer2;
            sky.type = Image.Type.Sliced;
            sky.pixelsPerUnitMultiplier = UITheme.ChamferMultiplier(t.TileChamfer);
            f.Rect(art, "Haze", 0f, horizon - 50f, V(size.x, 50f), UITheme.Fade(d.MinorSkyHorizon, 0.8f));
            f.Rect(art, "GlowLeft", -70f, horizon - 56f, V(220f, 60f), UITheme.Fade(t.Low, 0.16f), 30f);
            f.Rect(art, "GlowRight", 120f, horizon - 64f, V(220f, 60f), UITheme.Fade(t.Click, 0.16f), 30f);
            f.Rect(art, "Ground", 0f, horizon, V(size.x, size.y - horizon), d.MinorGround);

            switch (d.Id)
            {
                case ScenarioId.Pakal:
                    CryptPicture(f, art, d, size, horizon);
                    break;
                case ScenarioId.Kiosco:
                    KioskPicture(f, art, d, size, horizon);
                    break;
                default:
                    TemplePicture(f, art, d, size, horizon);
                    break;
            }

            Color[] stripe = { t.Low, t.Lowmid, t.Mid, t.Presence, t.Brilliance, t.Click };
            for (int i = 0; i < stripe.Length; i++) f.Rect(art, $"Horizon{i}", i * size.x / stripe.Length, horizon - 1f, V(size.x / stripe.Length, 2f), stripe[i]);
            f.Rect(art, "GlintTeal", 142f, 158f, V(20f, 6f), UITheme.Fade(d.MinorLine, 0.5f), 3f);
            f.Rect(art, "GlintPink", 45f, 188f, V(24f, 8f), UITheme.Fade(t.Low, 0.45f), 4f);
        }

        /// <summary>Selva Lacandona: the mandala ring over a stepped temple of three tiers with Low edges.</summary>
        static void TemplePicture(UiFactory f, RectTransform art, ScenarioDefinition d, Vector2 size, float horizon)
        {
            UITheme t = f.Theme;
            Image ring = f.Rect(art, "Mandala", size.x * 0.5f - 34f, 10f, V(68f, 68f), t.Low);
            ring.sprite = t.Ring;
            ring.type = Image.Type.Simple;
            float[] widths = { 120f, 88f, 56f };
            float top = horizon;
            for (int i = 0; i < widths.Length; i++)
            {
                top -= 20f;
                f.Box(art, $"Tier{i}", (size.x - widths[i]) * 0.5f, top, V(widths[i], 20f), d.MinorSkyTop, UITheme.Fade(t.Low, 0.8f), 2f);
            }
        }

        /// <summary>Tumba de Pakal: the vault's corbel courses stepping in toward the capstone, the sarcophagus, its lid
        /// tilted up on the hydraulics, and the jade mask's hologram above it.</summary>
        static void CryptPicture(UiFactory f, RectTransform art, ScenarioDefinition d, Vector2 size, float horizon)
        {
            Color edge = UITheme.Fade(d.MinorLine, 0.7f);
            for (int i = 0; i < 6; i++)
            {
                float y = horizon - 16f * (i + 1), width = 24f + 15f * i;
                f.Box(art, $"CourseL{i}", 0f, y, V(width, 16f), d.MinorGround, edge, 1f);
                f.Box(art, $"CourseR{i}", size.x - width, y, V(width, 16f), d.MinorGround, edge, 1f);
            }

            f.Box(art, "Sarcophagus", size.x * 0.5f - 44f, horizon - 14f, V(88f, 14f), d.MinorGround, edge, 1f);
            RectTransform lid = f.Box(art, "Lid", size.x * 0.5f - 22f, horizon - 78f, V(44f, 62f), d.MinorSkyTop, UITheme.Fade(d.MinorLine, 0.9f), 2f);
            lid.localEulerAngles = new Vector3(0f, 0f, -14f);
            f.Rect(art, "Mask", size.x * 0.5f - 13f, 14f, V(26f, 30f), UITheme.Fade(d.MinorLine, 0.55f), 13f);
            f.Rect(art, "MaskEyeL", size.x * 0.5f - 8f, 24f, V(5f, 3f), UITheme.Fade(Color.white, 0.8f));
            f.Rect(art, "MaskEyeR", size.x * 0.5f + 3f, 24f, V(5f, 3f), UITheme.Fade(Color.white, 0.8f));
            f.Rect(art, "Beam", size.x * 0.5f - 1f, 44f, V(2f, 20f), UITheme.Fade(d.MinorLine, 0.35f));
        }

        /// <summary>Kiosco de Jovel: the kiosk on its plinth (the café's warm windows, the bandstand's railing and columns,
        /// the umbrella roof with its rosa valance, the drum, the red onion dome and the spire), papel picado strung out to
        /// the sides and strings of lights tented from the dome.</summary>
        static void KioskPicture(UiFactory f, RectTransform art, ScenarioDefinition d, Vector2 size, float horizon)
        {
            UITheme t = f.Theme;
            float cx = size.x * 0.5f;
            Color edge = UITheme.Fade(t.Presence, 0.75f);
            Color warm = new Color(1f, 0.71f, 0.35f, 0.9f);

            // Strings of lights from the dome out to the corners, behind the kiosk.
            for (int s = 0; s < 4; s++)
            {
                float endX = s < 2 ? -6f + 46f * s : size.x + 6f - 46f * (s - 2);
                for (int k = 1; k <= 7; k++)
                {
                    float u = k / 8f, x = Mathf.Lerp(cx, endX, u), y = Mathf.Lerp(30f, 92f, u) + 10f * u * (1f - u);
                    f.Rect(art, $"Light{s}_{k}", x - 1f, y - 1f, V(2f, 2f), k % 2 == 0 ? warm : UITheme.Fade(t.Click, 0.9f));
                }
            }

            f.Box(art, "Plinth", cx - 76f, horizon - 10f, V(152f, 10f), d.MinorGround, UITheme.Fade(t.Low, 0.6f), 1f);
            f.Box(art, "Body", cx - 46f, horizon - 32f, V(92f, 22f), d.MinorSkyTop, edge, 1f);
            for (int i = 0; i < 3; i++) f.Rect(art, $"Window{i}", cx - 30f + 24f * i, horizon - 26f, V(12f, 12f), warm);
            f.Rect(art, "Deck", cx - 56f, horizon - 36f, V(112f, 4f), UITheme.Fade(t.Presence, 0.5f));
            f.Rect(art, "Railing", cx - 54f, horizon - 44f, V(108f, 2f), edge);
            for (int i = 0; i < 5; i++) f.Rect(art, $"Column{i}", cx - 53f + 26f * i, horizon - 58f, V(2f, 22f), edge);

            float[] roof = { 132f, 106f, 82f, 58f, 36f };
            for (int i = 0; i < roof.Length; i++)
                f.Box(art, $"Roof{i}", cx - roof[i] * 0.5f, horizon - 63f - 5f * i, V(roof[i], 5f), d.MinorGround, UITheme.Fade(t.Presence, 0.5f), 1f);
            f.Rect(art, "Valance", cx - 66f, horizon - 59f, V(132f, 2f), UITheme.Fade(t.Click, 0.95f));
            f.Box(art, "Drum", cx - 10f, horizon - 92f, V(20f, 8f), d.MinorSkyTop, edge, 1f);
            f.Rect(art, "Dome", cx - 12f, horizon - 116f, V(24f, 26f), t.Low, 12f);
            f.Rect(art, "Finial", cx - 3f, horizon - 121f, V(6f, 7f), t.Low, 3f);
            f.Rect(art, "Spire", cx - 1f, 0f, V(2f, horizon - 120f), UITheme.Fade(t.Mid, 0.9f));

            // Papel picado strung from the eave out to both sides, in the six reactive colours.
            Color[] papel = { t.Low, t.Lowmid, t.Mid, t.Presence, t.Brilliance, t.Click };
            for (int side = 0; side < 2; side++)
            {
                for (int k = 0; k < 8; k++)
                {
                    float u = (k + 0.5f) / 8f, x0 = side == 0 ? cx - 66f : cx + 66f, x1 = side == 0 ? -4f : size.x + 4f;
                    float x = Mathf.Lerp(x0, x1, u), y = Mathf.Lerp(horizon - 58f, horizon - 50f, u) + 8f * u * (1f - u);
                    f.Rect(art, $"Papel{side}_{k}", x - 3f, y, V(6f, 7f), papel[(k + side * 3) % papel.Length]);
                }
            }
        }

        // ---------------------------------------------------------------- Pause + Controls (UI-05, mockup "Pause menu")

        static readonly string[,] ControlRows =
        {
            { "Play", "Swing a mallet" },
            { "Drag across the bars", "Hold grip" }, // GM-05b: slides only while the grip is held (2026-11-24)
            { "Turn 45°", "Right stick" },
            { "Slide an octave", "Left stick ← →" },
            { "Raise or lower 1 cm", "Left stick ↑ ↓" },
            { "Bring marimba back", "Click left stick" },
            { "Record · overdub", "A" },
            { "Undo · clear loop", "Tap X · hold X" },
            { "Stop a song", "Strike a bar" },
            { "Menus", "Point + trigger" },
        };

        /// <summary>
        /// Both pause panels' height (mockup "Pause menu", v2.1 GM-31): the songs' row (GM-31's Play demo song, Songs since
        /// GM-32) added a menu row (the last, Quit, at y 577, 72 tall, 55 below it) and a Controls row.
        /// </summary>
        const float PauseHeight = 704f;

        /// <summary>The songs' row hint (GM-32): how many songs Pause › Songs lists.</summary>
        const string SongsHint = "Listen or learn · 4 songs";

        static void BuildPause(UiFactory f, GameObject root)
        {
            UITheme t = f.Theme;
            UIConfig c = f.Config;
            if (c.PauseSize.y < PauseHeight || c.ControlsSize.y < PauseHeight)
            {
                c.PauseSize.y = PauseHeight;
                c.ControlsSize.y = PauseHeight;
                EditorUtility.SetDirty(c);
            }

            Vector2 menu = c.PauseSize;
            Vector2 controls = c.ControlsSize;
            var size = new Vector2(menu.x + c.PauseGap + controls.x, Mathf.Max(menu.y, controls.y));
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, c.CanvasScale, true);

            RectTransform face = f.Panel(canvas, "Menu", 0f, 0f, menu, 0.9f);
            // The current world's eyebrow replaces this at runtime (PauseMenuView).
            TextMeshProUGUI eyebrow = f.Text(face, "Eyebrow", "Selva Lacandona · Forest", UiFont.Mono, 15f, t.Label, 41f, 41f, V(478f, 20f),
                upper: true);
            f.Text(face, "Title", "Paused", UiFont.Title, 50f, t.Ink, 41f, 69f, V(478f, 64f), upper: true);

            UiFactory.ButtonParts resume = f.Button(face, "Resume", UiButtonStyle.Primary, 41f, 157f, V(478f, 72f));
            Image resumeIcon = f.Icon(resume.Body, "Icon", UiIcon.Resume, 23f, 24f, 24f, t.OnLow);
            TextMeshProUGUI resumeLabel = f.Text(resume.Body, "Label", "Resume", UiFont.Title, 22f, t.OnLow, 63f, 22f, V(250f, 28f));
            f.HintChip(resume.Body, "Hint", "MENU", 396f, 24f, V(59f, 23f), t.OnLow, Dark(0.16f), Color.clear);
            UiButton resumeButton = f.Finish(resume, new TMP_Text[] { resumeLabel }, new[] { resumeIcon });

            UiButton worlds = MenuRow(f, face, "Worlds", UiButtonStyle.Secondary, 241f, UiIcon.ChooseWorld, "Choose world", "Selva Lacandona",
                out TextMeshProUGUI worldsHint);
            UiButton adjust = MenuRow(f, face, "Adjust", UiButtonStyle.Secondary, 325f, UiIcon.Adjust, "Adjust instrument", "Redo height setup", out _);
            UiButton options = MenuRow(f, face, "Options", UiButtonStyle.Secondary, 409f, UiIcon.Options, "Options", "Practice, sound, comfort", out _);
            Transform legacyDemo = face.Find("Demo"); // GM-31's Play demo song row, replaced by Songs (GM-32)
            if (legacyDemo != null) Object.DestroyImmediate(legacyDemo.gameObject);
            UiButton songs = MenuRow(f, face, "Songs", UiButtonStyle.Secondary, 493f, UiIcon.Sound, "Songs", SongsHint, out _);
            UiButton quit = MenuRow(f, face, "Quit", UiButtonStyle.Ghost, 577f, UiIcon.Quit, "Quit", null, out _);

            float x = menu.x + c.PauseGap;
            RectTransform panel = f.Panel(canvas, "Controls", x, 0f, controls, 0.82f, 0.18f);
            f.Text(panel, "Title", "Controls", UiFont.Title, 24f, t.Ink, 31f, 33f, V(318f, 31f));
            for (int i = 0; i < ControlRows.GetLength(0); i++) ControlRow(f, panel, $"Row{i}", i, ControlRows[i, 0], ControlRows[i, 1]);
            RectTransform worldRow = ControlRow(f, panel, "RowWorlds", ControlRows.GetLength(0), "Next / previous world", "B · Y");

            ControlsPanelView controlsView = SetupUtils.EnsureComponent<ControlsPanelView>(panel.gameObject);
            SetupUtils.Wire(controlsView, "_worldRow", worldRow.gameObject);

            PauseMenuView view = SetupUtils.EnsureComponent<PauseMenuView>(root);
            WirePanel(view, canvas);
            SetupUtils.Wire(view, "_eyebrow", eyebrow);
            SetupUtils.Wire(view, "_resume", resumeButton);
            SetupUtils.Wire(view, "_worlds", worlds);
            SetupUtils.Wire(view, "_worldsHint", worldsHint);
            SetupUtils.Wire(view, "_adjust", adjust);
            SetupUtils.Wire(view, "_options", options);
            SetupUtils.Wire(view, "_songs", songs);
            SetupUtils.Wire(view, "_quit", quit);
        }

        /// <summary>A 478 × 72 pause-menu row: icon, label, and a hint on the right.</summary>
        static UiButton MenuRow(UiFactory f, RectTransform parent, string name, UiButtonStyle style, float y, UiIcon icon, string text, string hint,
            out TextMeshProUGUI hintText)
        {
            UiFactory.ButtonParts parts = f.Button(parent, name, style, 41f, y, V(478f, 72f));
            Image iconImage = f.Icon(parts.Body, "Icon", icon, 23f, 24f, 24f, Color.white);
            TextMeshProUGUI label = f.Text(parts.Body, "Label", text, UiFont.Title, 21f, Color.white, 63f, 22f, V(260f, 27f));
            hintText = hint != null
                ? f.Text(parts.Body, "Hint", hint, UiFont.Body, 15f, f.Theme.Dim, 256f, 26f, V(200f, 20f), TextAlignmentOptions.TopRight)
                : null;
            return f.Finish(parts, new TMP_Text[] { label }, new[] { iconImage });
        }

        /// <summary>A Controls row (55 units apart from y 84): the action, its control chip on the right, a rule below.</summary>
        static RectTransform ControlRow(UiFactory f, RectTransform panel, string name, int index, string action, string control)
        {
            UITheme t = f.Theme;
            RectTransform row = UiFactory.Node(panel, name, 31f, 84f + index * 55f, V(318f, 41f));
            f.Text(row, "Action", action, UiFont.Body, 16f, t.Ink, 0f, 10f, V(200f, 21f));
            TextMeshProUGUI measure = f.Text(row, "Measure", control, UiFont.Title, 14f, t.Chip, 0f, 0f, V(300f, 18f));
            float width = Mathf.Ceil(measure.GetPreferredValues(measure.text).x) + 20f;
            Object.DestroyImmediate(measure.gameObject);
            RectTransform chip = f.Box(row, "Chip", 318f - width, 6f, V(width, 28f), UITheme.Fade(t.Presence, t.ChipFillAlpha), Color.clear, 4f);
            f.Text(chip, "Text", control, UiFont.Title, 14f, t.Chip, 0f, 0f, V(width, 28f), TextAlignmentOptions.Center);
            f.Rect(row, "Rule", 0f, 40f, V(318f, 1f), UITheme.Fade(t.Presence, t.RuleAlpha));
            return row;
        }

        // ---------------------------------------------------------------- Options (UI-06, mockup "Options")

        static readonly string[] Tabs = { "Practice", "Instrument", "Visuals", "Sound", "Comfort" };
        static readonly UiIcon[] TabIcons = { UiIcon.Practice, UiIcon.Instrument, UiIcon.Visuals, UiIcon.Sound, UiIcon.Comfort };

        static readonly string[] TabDescriptions =
        {
            "Note labels and scale highlighting help anyone sound good within a minute.",
            "Size, mallets, and where the marimba sits in your space.",
            "How strongly the world reacts to your playing.",
            "Volume, world reverb and controller vibration.",
            "Seated play, handedness and the safety features that are always on.",
        };

        static void BuildOptions(UiFactory f, GameObject root)
        {
            UITheme t = f.Theme;
            Vector2 size = f.Config.OptionsSize;
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, f.Config.CanvasScale, true);
            f.Panel(canvas, "Face", 0f, 0f, size, 0.92f);
            f.Box(canvas, "Rail", 1f, 1f, V(260f, size.y - 2f), t.Rail, Color.clear);
            f.Rect(canvas, "RailEdge", 261f, 1f, V(1f, size.y - 2f), UITheme.Fade(t.Presence, 0.14f));
            f.Text(canvas, "Title", "Options", UiFont.Title, 29f, t.Ink, 33f, 33f, V(205f, 46f), upper: true);

            UiSegmented tabs = f.Group(canvas, "Tabs", (parent, i) =>
            {
                UiFactory.ButtonParts tab = f.Button(parent, $"Tab{i}", UiButtonStyle.Rail, 23f, 87f + i * 68f, V(215f, 60f));
                Image icon = f.Icon(tab.Body, "Icon", TabIcons[i], 17f, 19f, 22f, Color.white);
                TextMeshProUGUI label = f.Text(tab.Body, "Label", Tabs[i], UiFont.Title, 19f, Color.white, 53f, 17f, V(150f, 25f));
                return f.Finish(tab, new TMP_Text[] { label }, new[] { icon });
            }, Tabs.Length);

            // UI-18: the language, under the tabs, from every page.
            f.SectionLabel(canvas, "LanguageLabel", "Language", 33f, 451f, 205f);
            f.LanguageChips(canvas, "Languages", 23f, 478f, V(67f, 52f), 7f, 14f);

            f.Icon(canvas, "SavedIcon", UiIcon.Check, 29f, 637f, 16f, t.Presence);
            f.Text(canvas, "Saved", "Settings save automatically", UiFont.Body, 14f, t.Dim, 53f, 636f, V(190f, 18f));
            UiButton done = f.LabelButton(canvas, "Done", UiButtonStyle.Primary, "Done", 23f, 667f, V(215f, 60f), 20f);

            var pages = new RectTransform[Tabs.Length];
            for (int i = 0; i < Tabs.Length; i++)
            {
                pages[i] = UiFactory.Node(canvas, $"Page{Tabs[i]}", 0f, 0f, size);
                f.Text(pages[i], "Title", Tabs[i], UiFont.Title, 29f, t.Ink, 301f, 34f, V(600f, 38f), upper: true);
                f.Text(pages[i], "Description", TabDescriptions[i], UiFont.Body, 17f, t.Soft, 301f, 75f, V(898f, 22f));
            }

            OptionsPanelView view = SetupUtils.EnsureComponent<OptionsPanelView>(root);
            WirePanel(view, canvas);
            BuildPractice(f, pages[0], view);
            BuildInstrument(f, pages[1], view);
            BuildVisuals(f, pages[2], view);
            BuildSound(f, pages[3], view);
            BuildComfort(f, pages[4], view);

            // The prefab stores the first page open, like OptionsPanelView.ShowPage(0).
            for (int i = 0; i < pages.Length; i++) pages[i].gameObject.SetActive(i == 0);

            SetupUtils.Wire(view, "_theme", t);
            SetupUtils.Wire(view, "_tabs", tabs);
            ScenarioSetupUtils.WireArray(view, "_pages", pages.Select(p => (Object)p.gameObject).ToArray());
            SetupUtils.Wire(view, "_done", done);
        }

        static readonly string[] LabelTitles = { "Off", "Letters", "Solfège" };
        static readonly string[] LabelSubs = { "No labels", "C  D  E", "Do  Re  Mi" };
        static readonly string[] ScaleNames = { "Major", "Minor", "Major pentatonic", "Minor pentatonic", "Blues" };
        static readonly float[] ScaleX = { 301f, 391f, 481f, 739f, 920f };
        static readonly float[] ScaleWidths = { 82f, 82f, 249f, 173f, 82f };

        static void BuildPractice(UiFactory f, RectTransform page, OptionsPanelView view)
        {
            UITheme t = f.Theme;
            f.SectionLabel(page, "LabelsLabel", "Note labels", 301f, 119f);
            UiSegmented labels = f.Group(page, "Labels", (parent, i) =>
                f.Card(parent, $"Label{i}", 301f + i * 147.5f, 148f, V(140f, 64f), LabelTitles[i], 18f, LabelSubs[i], 13f), 3);

            f.SectionLabel(page, "HighlightLabel", "Scale highlight", 764f, 119f);
            RectTransform row = f.Box(page, "HighlightRow", 764f, 148f, V(435f, 64f), UITheme.Fade(t.Presence, t.CardFillAlpha),
                UITheme.Fade(t.Presence, t.GhostLineAlpha));
            f.Text(row, "Text", "Dim the bars outside the scale", UiFont.Body, 16f, t.Soft, 19f, 0f, V(320f, 64f), TextAlignmentOptions.Left);
            UiToggle highlight = f.Toggle(row, "Toggle", 435f - 12f - f.Config.ToggleSize.x, (64f - f.Config.ToggleSize.y) * 0.5f);

            f.SectionLabel(page, "KeyLabel", "Key", 301f, 230f);
            UiSegmented keys = f.Group(page, "Keys", (parent, i) =>
                f.Card(parent, $"Key{i}", 301f + i * 72f, 260f, V(64f, 52f), ScalePreview.KeyIds[i], 18f), ScaleMath.RootCount);

            f.SectionLabel(page, "ScaleLabel", "Scale", 301f, 330f);
            UiSegmented scale = f.Group(page, "Scales", (parent, i) =>
            {
                UiFactory.ButtonParts chip = f.Button(parent, $"Scale{i}", UiButtonStyle.Card, ScaleX[i], 359f, V(ScaleWidths[i], 52f));
                // From 19 units in, to 6 short of the chip's edge or the Default tag (UI-18: room for a longer word).
                float room = i == (int)ScaleType.MajorPentatonic ? 165f - 19f - 6f : ScaleWidths[i] - 19f - 6f;
                TextMeshProUGUI title = f.Text(chip.Body, "Title", ScaleNames[i], UiFont.Title, 17f, Color.white, 19f, 0f, V(room, 52f),
                    TextAlignmentOptions.Left);
                if (i == (int)ScaleType.MajorPentatonic) f.Tag(chip.Body, "Default", "Default", 165f, 17f, V(66f, 18f));
                return f.Finish(chip, new TMP_Text[] { title });
            }, ScaleNames.Length);

            // The preview: the whole marimba at the chosen size (GM-28), naturals along the bottom, accidentals along the top, low
            // on the left, bars shortening toward the high end. OptionsPanelView lays it out per size; the prefab shows Standard.
            Transform oneOctave = page.Find("Preview");
            if (oneOctave != null && oneOctave.Find("Bar0") != null) Object.DestroyImmediate(oneOctave.gameObject); // the one-octave preview
            RectTransform well = f.Box(page, "Preview", 301f, 429f, V(898f, 288f), t.Well, UITheme.Fade(t.Presence, 0.12f));
            TextMeshProUGUI sizeLine = f.Text(well, "PreviewLabel", ScalePreview.SizeLine(RangePreset.Standard), UiFont.Mono, 14f, t.Label, 23f, 14f,
                V(600f, 18f), upper: true);
            TextMeshProUGUI title = f.Text(well, "PreviewTitle", "C major pentatonic", UiFont.Title, 24f, t.Ink, 23f, 36f, V(600f, 31f), upper: true);
            f.Text(well, "PreviewNote", "Bars outside the scale dim. Nothing is disabled, so every bar still plays.", UiFont.Body, 15f, t.Dim,
                23f, 72f, V(852f, 20f));
            RectTransform area = UiFactory.Node(well, "Marimba", 23f, 104f, V(852f, 170f));
            var layout = new PreviewBar[MarimbaPreviewLayout.MaxBars];
            int count = MarimbaPreviewLayout.Build(RangePreset.Standard, area.sizeDelta, layout);
            var bars = new Object[MarimbaPreviewLayout.MaxBars];
            var barLabels = new Object[MarimbaPreviewLayout.MaxBars];
            var dots = new Object[MarimbaPreviewLayout.MaxBars];
            for (int i = 0; i < MarimbaPreviewLayout.MaxBars; i++)
            {
                BuildPreviewBar(f, area, i, i < count ? layout[i] : (PreviewBar?)null, bars, barLabels, dots);
            }

            SetupUtils.Wire(view, "_previewArea", area);
            SetupUtils.Wire(view, "_previewSize", sizeLine);

            SetupUtils.Wire(view, "_labels", labels);
            SetupUtils.Wire(view, "_highlight", highlight);
            SetupUtils.Wire(view, "_keys", keys);
            SetupUtils.Wire(view, "_scale", scale);
            ScenarioSetupUtils.WireArray(view, "_previewBars", bars);
            ScenarioSetupUtils.WireArray(view, "_previewLabels", barLabels);
            ScenarioSetupUtils.WireArray(view, "_previewDots", dots);
            SetupUtils.Wire(view, "_previewTitle", title);
        }

        /// <summary>
        /// One preview bar: rounded wood with its name and note-colour underline anchored to its bottom, so the view only
        /// moves and sizes the bar. Bars past this size's count are built hidden.
        /// </summary>
        static void BuildPreviewBar(UiFactory f, RectTransform area, int index, PreviewBar? spec, Object[] bars, Object[] labels, Object[] dots)
        {
            UITheme t = f.Theme;
            Image bar = f.Rect(area, $"Bar{index}", 0f, 0f, V(10f, 10f), t.WoodLit, 4f);
            TextMeshProUGUI label = f.Text(bar.rectTransform, "Label", string.Empty, UiFont.Title, 11f, t.WoodText, 0f, 0f, V(10f, 14f),
                TextAlignmentOptions.Bottom);
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 0f);
            labelRect.pivot = new Vector2(0.5f, 0f);
            labelRect.sizeDelta = new Vector2(0f, 14f);
            labelRect.anchoredPosition = new Vector2(0f, 11f);
            Image dot = f.Rect(bar.rectTransform, "Dot", 0f, 0f, V(12f, 3f), Color.white, 1.5f);
            RectTransform dotRect = dot.rectTransform;
            dotRect.anchorMin = dotRect.anchorMax = new Vector2(0.5f, 0f);
            dotRect.pivot = new Vector2(0.5f, 0f);
            dotRect.anchoredPosition = new Vector2(0f, 5f);

            if (spec.HasValue)
            {
                MarimbaPreviewLayout.Place(bar.rectTransform, spec.Value.Rect);
                bool named = !spec.Value.Accidental && spec.Value.Rect.width >= MarimbaPreviewLayout.MinLabelWidth;
                label.text = named ? ScalePreview.Label(NoteLabelMode.Letters, spec.Value.Midi) : string.Empty;
                label.enabled = named;
            }

            bar.gameObject.SetActive(spec.HasValue);
            bars[index] = bar;
            labels[index] = label;
            dots[index] = dot;
        }

        static readonly string[] MalletTitles = { "Soft", "Medium", "Hard" };
        static readonly string[] MalletSubs = { "Warm", "Balanced", "Brighter" };

        static void BuildInstrument(UiFactory f, RectTransform page, OptionsPanelView view)
        {
            UITheme t = f.Theme;
            f.SectionLabel(page, "SizeLabel", "Size", 301f, 119f);
            UiSegmented size = f.Group(page, "Sizes", (parent, i) =>
                f.Card(parent, $"Size{i}", 301f + i * 303.5f, 148f, V(291f, 104f), SizeTitles[i], 22f, SizeSubs[i], 15f, SizeNotes[i], 14f, true), 3);

            f.SectionLabel(page, "MalletsLabel", "Mallets", 301f, 274f);
            UiSegmented mallets = f.Group(page, "Mallets", (parent, i) =>
                f.Card(parent, $"Mallet{i}", 301f + i * 147f, 304f, V(139f, 64f), StringTable.Id("mallet", MalletTitles[i]), 18f, MalletSubs[i], 13f), 3);

            UiSlider angle = f.Slider(page, "Angle", "Mallet angle", 766f, 274f, 433f);
            UiSlider height = f.Slider(page, "Height", "Height", 301f, 399f, 433f);
            UiSlider distance = f.Slider(page, "Distance", "Distance", 766f, 399f, 433f);

            UiFactory.ButtonParts redo = f.Button(page, "Redo", UiButtonStyle.Secondary, 301f, 497f, V(235f, 56f));
            Image icon = f.Icon(redo.Body, "Icon", UiIcon.Adjust, 23f, 17f, 22f, Color.white);
            TextMeshProUGUI label = f.Text(redo.Body, "Label", "Redo height setup", UiFont.Title, 18f, Color.white, 57f, 15f, V(170f, 26f));
            UiButton redoButton = f.Finish(redo, new TMP_Text[] { label }, new[] { icon });
            f.Text(page, "Hint", "Or flick the left stick while playing: left/right slides an octave, up/down moves 1 cm.", UiFont.Body, 15f, t.Dim,
                552f, 515f, V(640f, 20f));

            SetupUtils.Wire(view, "_size", size);
            SetupUtils.Wire(view, "_mallets", mallets);
            SetupUtils.Wire(view, "_angle", angle);
            SetupUtils.Wire(view, "_height", height);
            SetupUtils.Wire(view, "_distance", distance);
            SetupUtils.Wire(view, "_redo", redoButton);
        }

        static readonly string[] ReactTitles = { "Calm", "Standard", "Vivid" };

        static readonly string[] ReactSubs =
        {
            "The gentlest reactions. Recommended for light-sensitive players.",
            "The world answers every note you play.",
            "The biggest, brightest reactions.",
        };

        static readonly float[][] ReactLevels =
        {
            new[] { 0.22f, 0.32f, 0.26f, 0.36f, 0.24f },
            new[] { 0.5f, 0.74f, 0.6f, 0.84f, 0.55f },
            new[] { 0.8f, 1f, 0.9f, 1f, 0.85f },
        };

        static void BuildVisuals(UiFactory f, RectTransform page, OptionsPanelView view)
        {
            UITheme t = f.Theme;
            f.SectionLabel(page, "ReactivityLabel", "Reactivity", 301f, 119f);
            UiSegmented reactivity = f.Group(page, "Reactivity", (parent, i) =>
            {
                UiFactory.ButtonParts card = f.Button(parent, $"Level{i}", UiButtonStyle.Card, 301f + i * 304f, 148f, V(290f, 262f));
                RectTransform well = f.Box(card.Body, "Meter", 21f, 21f, V(249f, 100f), t.Well, Color.clear, 4f);
                for (int k = 0; k < 5; k++)
                {
                    // The mockup's Low-to-Presence bars: a Low bar with a Presence cap, brighter the higher the level.
                    float level = ReactLevels[i][k];
                    float h = Mathf.Round(level * 70f);
                    float alpha = 0.35f + level * 0.65f;
                    Image bar = f.Rect(well, $"Bar{k}", 50f + k * 32f, 86f - h, V(20f, h), UITheme.Fade(t.Low, alpha), 6f);
                    f.Rect(bar.rectTransform, "Cap", 0f, 0f, V(20f, Mathf.Min(8f, h)), UITheme.Fade(t.Presence, alpha), 4f);
                }

                TextMeshProUGUI title = f.Text(card.Body, "Title", ReactTitles[i], UiFont.Title, 22f, Color.white, 21f, 131f, V(200f, 28f));
                if (i == (int)ReactivityLevel.Standard) f.Tag(card.Body, "Default", "Default", 127f, 136f, V(66f, 18f));
                TextMeshProUGUI sub = f.Text(card.Body, "Sub", ReactSubs[i], UiFont.Body, 15f, Color.white, 21f, 169f, V(248f, 62f), wrap: true);
                return f.Finish(card, new TMP_Text[] { title, sub });
            }, 3);

            RectTransform note = f.Box(page, "FlashSafety", 301f, 432f, V(898f, 111f), UITheme.Fade(t.Presence, t.ButtonFillAlpha),
                UITheme.Fade(t.Presence, t.ButtonLineAlpha));
            f.Icon(note, "Icon", UiIcon.Comfort, 23f, 19f, 28f, t.Presence);
            f.Text(note, "Title", "Flash safety is always on", UiFont.Title, 18f, t.Ink, 67f, 19f, V(809f, 23f));
            f.Text(note, "Body", "At every setting, large areas like the sky, ground and walls never flash quickly, even during fast rolls. " +
                                 "Only small objects light up per note.", UiFont.Body, 16f, t.Soft, 67f, 46f, V(809f, 46f), wrap: true);

            RectTransform debugRow = ToggleRow(f, page, "ReactiveDebugRow", 563f, "Reactive debug", "Development builds only: shows the reactive channels.",
                out UiToggle reactiveDebug);

            SetupUtils.Wire(view, "_reactivity", reactivity);
            SetupUtils.Wire(view, "_reactiveDebug", reactiveDebug);
            SetupUtils.Wire(view, "_reactiveDebugRow", debugRow.gameObject);
        }

        static void BuildSound(UiFactory f, RectTransform page, OptionsPanelView view)
        {
            UiSlider master = f.Slider(page, "Master", "Master", 301f, 119f, 431f);
            UiSlider instrument = f.Slider(page, "Instrument", "Instrument", 768f, 119f, 431f);
            UiSlider ambience = f.Slider(page, "Ambience", "Ambience", 301f, 218f, 431f);
            UiSlider metronome = f.Slider(page, "Metronome", "Metronome", 768f, 218f, 431f);
            ToggleRow(f, page, "ReverbRow", 320f, "World reverb", "Each world's own space around you.", out UiToggle reverb);
            ToggleRow(f, page, "VibrationRow", 414f, "Vibration", "Controller buzz on every hit.", out UiToggle vibration);

            SetupUtils.Wire(view, "_master", master);
            SetupUtils.Wire(view, "_instrumentVolume", instrument);
            SetupUtils.Wire(view, "_ambience", ambience);
            SetupUtils.Wire(view, "_clicks", metronome);
            SetupUtils.Wire(view, "_reverb", reverb);
            SetupUtils.Wire(view, "_haptics", vibration);
        }

        static readonly string[] HandTitles = { "Left-handed", "Right-handed" };
        static readonly string[] HandSubs = { "Looper console on your left", "Looper console on your right" };

        static readonly string[] AlwaysOn =
        {
            "No artificial movement. You stand at the instrument and turn in 45° steps.",
            "Nothing scrolls or spins around you, and there’s no camera shake, even in a Surge.",
            "The game pauses when you take the headset off or open the system menu.",
        };

        static void BuildComfort(UiFactory f, RectTransform page, OptionsPanelView view)
        {
            UITheme t = f.Theme;
            ToggleRow(f, page, "SeatedRow", 119f, "Seated mode",
                "Raises your view to standing height while you sit. Set the marimba height separately in Instrument.", out UiToggle seated);

            f.SectionLabel(page, "HandLabel", "Handedness", 301f, 222f);
            UiSegmented hand = f.Group(page, "Hands", (parent, i) =>
                f.Card(parent, $"Hand{i}", 301f + i * 284f, 251f, V(276f, 64f), HandTitles[i], 18f, HandSubs[i], 13f), 2);

            RectTransform box = f.Box(page, "AlwaysOn", 301f, 335f, V(898f, 195f), UITheme.Fade(t.Presence, t.ButtonFillAlpha),
                UITheme.Fade(t.Presence, t.ButtonLineAlpha));
            f.Text(box, "Label", "Always on", UiFont.Mono, 15f, t.Tag, 23f, 19f, V(853f, 25f), upper: true);
            for (int i = 0; i < AlwaysOn.Length; i++)
            {
                f.Icon(box, $"Check{i}", UiIcon.Check, 23f, 58f + i * 44f, 20f, t.Presence);
                f.Text(box, $"Line{i}", AlwaysOn[i], UiFont.Body, 17f, t.Ink, 55f, 48f + i * 44f, V(820f, 40f), TextAlignmentOptions.Left);
            }

            f.Text(page, "Space", "Space needed: 1.5 × 1.5 m, standing or seated.", UiFont.Body, 15f, t.Dim, 301f, 550f, V(898f, 20f));

            SetupUtils.Wire(view, "_seated", seated);
            SetupUtils.Wire(view, "_hand", hand);
        }

        /// <summary>A 898 × 82 option row: title, description and a toggle on the right.</summary>
        static RectTransform ToggleRow(UiFactory f, RectTransform page, string name, float y, string title, string description, out UiToggle toggle)
        {
            UITheme t = f.Theme;
            RectTransform row = f.Box(page, name, 301f, y, V(898f, 82f), UITheme.Fade(t.Presence, t.CardFillAlpha), UITheme.Fade(t.Presence, t.GhostLineAlpha));
            f.Text(row, "Title", title, UiFont.Title, 19f, t.Ink, 21f, 16f, V(760f, 25f));
            f.Text(row, "Description", description, UiFont.Body, 15f, t.Dim, 21f, 45f, V(760f, 20f));
            toggle = f.Toggle(row, "Toggle", 898f - 21f - f.Config.ToggleSize.x, (82f - f.Config.ToggleSize.y) * 0.5f);
            return row;
        }

        // ---------------------------------------------------------------- Notice and title card (UI-07, UI-09)

        static void BuildNotice(UiFactory f, GameObject root)
        {
            Vector2 size = f.Config.NoticeSize;
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, f.Config.CanvasScale, false);
            f.Panel(canvas, "Face", 0f, 0f, size, 0.92f, 0.6f);
            TextMeshProUGUI text = f.Text(canvas, "Text", "Notice", UiFont.Title, f.Config.NoticeFontSize, f.Theme.Ink, 0f, 0f, size,
                TextAlignmentOptions.Center);

            NoticeView view = SetupUtils.EnsureComponent<NoticeView>(root);
            SetupUtils.Wire(view, "_config", f.Config);
            SetupUtils.Wire(view, "_canvas", canvas.GetComponent<Canvas>());
            SetupUtils.Wire(view, "_group", canvas.GetComponent<CanvasGroup>());
            SetupUtils.Wire(view, "_text", text);
        }

        static void BuildTitleCard(UiFactory f, GameObject root)
        {
            var size = new Vector2(2400f, f.Config.TitleCardFontSize * 2f);
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, f.Config.CanvasScale, false);
            TextMeshProUGUI text = f.Text(canvas, "Text", "Selva Lacandona", UiFont.Title, f.Config.TitleCardFontSize, f.Theme.Ink, 0f, 0f, size,
                TextAlignmentOptions.Center, true, spacing: 6f);

            TitleCardView view = SetupUtils.EnsureComponent<TitleCardView>(root);
            SetupUtils.Wire(view, "_config", f.Config);
            SetupUtils.Wire(view, "_canvas", canvas.GetComponent<Canvas>());
            SetupUtils.Wire(view, "_group", canvas.GetComponent<CanvasGroup>());
            SetupUtils.Wire(view, "_text", text);
        }

        // ---------------------------------------------------------------- RESONADOR (UI-12)

        static void BuildResonador(UiFactory f, GameObject root)
        {
            UITheme t = f.Theme;
            UIConfig c = f.Config;
            Vector2 size = c.ResonadorSize;
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, c.ResonadorScale, false);
            f.Box(canvas, "Face", 0f, 0f, size, new Color(0x0A / 255f, 0x14 / 255f, 0x1A / 255f, UITheme.Veil(0.95f)), UITheme.Fade(t.Presence, 0.28f), t.DisplayChamfer, true);
            TextMeshProUGUI header = f.Text(canvas, "Header", "CEIBA-07 · 52 CH", UiFont.Mono, 14f, t.Amber, 24f, 22f, V(300f, 20f));
            f.Text(canvas, "Title", "Resonador", UiFont.Title, 20f, t.Ink, 236f, 17f, V(300f, 26f), TextAlignmentOptions.TopRight, true, spacing: 8f);

            Color[] colors = { t.Low, t.Lowmid, t.Mid, t.Presence, t.Brilliance, t.Click, t.Ink, t.Amber };
            var meters = new Object[colors.Length];
            var readouts = new Object[colors.Length];
            const float trackX = 148f;
            float trackWidth = size.x - 48f - 112f - 48f - 24f;
            for (int i = 0; i < colors.Length; i++)
            {
                float top = 58f + i * 36.75f;
                RectTransform row = UiFactory.Node(canvas, $"Meter{i}", 0f, top, V(size.x, 24.75f));
                f.Text(row, "Name", ResonadorFormat.MeterNames[i], UiFont.Mono, 15f, t.Dim, 24f, 0f, V(112f, 24.75f), TextAlignmentOptions.Left);
                f.Rect(row, "Track", trackX, 7.4f, V(trackWidth, 10f), UITheme.Fade(Color.white, t.MeterTrackAlpha));
                Image fill = f.Rect(row, "Fill", trackX, 7.4f, V(trackWidth, 10f), colors[i]);
                fill.sprite = t.White;
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                fill.fillAmount = 0f;
                meters[i] = fill;
                readouts[i] = f.Text(row, "Readout", "0", UiFont.Mono, 15f, t.Ink, size.x - 24f - 48f, 0f, V(48f, 24.75f), TextAlignmentOptions.Right);
            }

            ResonadorPanelView view = SetupUtils.EnsureComponent<ResonadorPanelView>(root);
            SetupUtils.Wire(view, "_config", c);
            SetupUtils.Wire(view, "_canvas", canvas.GetComponent<Canvas>());
            SetupUtils.Wire(view, "_header", header);
            ScenarioSetupUtils.WireArray(view, "_meters", meters);
            ScenarioSetupUtils.WireArray(view, "_readouts", readouts);
        }

        // ---------------------------------------------------------------- Bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);

            // Load assets only now: opening a scene in Single mode unloads unreferenced assets.
            var ui = AssetDatabase.LoadAssetAtPath<UIConfig>(UIConfigPath);
            var placement = AssetDatabase.LoadAssetAtPath<PlacementConfig>(PlacementConfigPath);

            XROrigin origin = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XROrigin>(true)).First(o => o != null);
            InstrumentView instrumentView = origin.GetComponentInChildren<InstrumentView>(true);
            InstrumentController instrumentController = origin.GetComponentInChildren<InstrumentController>(true);
            InstrumentAnchor anchor = origin.GetComponentInChildren<InstrumentAnchor>(true);

            GameObject uiRoot = SetupUtils.EnsureRootObject(scene, "UI");
            for (int i = uiRoot.transform.childCount - 1; i >= 0; i--)
            {
                // Also matches "CalibrationPanel (Missing Prefab …)" if the prefab went first.
                GameObject child = uiRoot.transform.GetChild(i).gameObject;
                if (!child.name.StartsWith("CalibrationPanel", StringComparison.Ordinal)) continue;

                Debug.Log("[Setup] Removing the CalibrationPanel instance.");
                Object.DestroyImmediate(child);
            }

            var safety = Instance<SafetyPanelView>(uiRoot, "SafetyPanel");
            var heightSetup = Instance<HeightSetupPanelView>(uiRoot, "HeightSetupPanel");
            var select = Instance<ScenarioSelectPanelView>(uiRoot, "ScenarioSelectPanel");
            var pause = Instance<PauseMenuView>(uiRoot, "PauseMenu");
            var options = Instance<OptionsPanelView>(uiRoot, "OptionsPanel");
            Instance<NoticeView>(uiRoot, "Notice");
            var titleCard = Instance<TitleCardView>(uiRoot, "TitleCard");
            var resonador = Instance<ResonadorPanelView>(anchor.gameObject, "ResonadorPanel");

            PanelRouter router = SetupUtils.EnsureComponent<PanelRouter>(uiRoot);
            SetupUtils.Wire(router, "_config", ui);
            SetupUtils.Wire(router, "_placement", placement);
            SetupUtils.Wire(router, "_camera", origin.Camera.transform);
            SetupUtils.Wire(router, "_anchor", anchor);
            SetupUtils.Wire(router, "_instrument", instrumentView);
            SetupUtils.Wire(router, "_strikes", instrumentController);
            SetupUtils.Wire(router, "_safety", safety);
            SetupUtils.Wire(router, "_heightSetup", heightSetup);
            SetupUtils.Wire(router, "_select", select);
            SetupUtils.Wire(router, "_pause", pause);
            SetupUtils.Wire(router, "_options", options);
            SetupUtils.Wire(router, "_resonador", resonador);

            if (uiRoot.GetComponent<UiRayLineGate>() == null) Debug.LogError("[Setup] UI has no UiRayLineGate (Phase 6).");

            ScenarioService scenarios = SetupUtils.EnsureRootObject(scene, "Scenarios").GetComponent<ScenarioService>();
            SetupUtils.Wire(scenarios, "_titleCard", titleCard);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>The prefab's instance under <paramref name="parent"/>, created once and kept; returns its component.</summary>
        internal static T Instance<T>(GameObject parent, string prefabName) where T : Component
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

        internal static InputActionReference ActionReference(string actionName)
        {
            InputActionReference reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.action.name == actionName);
            if (reference == null) throw new InvalidOperationException($"[Setup] No InputActionReference for '{actionName}'.");
            return reference;
        }
    }
}
