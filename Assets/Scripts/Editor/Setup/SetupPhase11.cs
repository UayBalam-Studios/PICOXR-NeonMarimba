using System;
using System.Linq;
using TMPro;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.UI;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Phase 11 — Looper and metronome (GM-26, GM-27, UI-08, AUD-05, XR-11, XR-13, XR-14). Idempotent:
    /// - Generates PH_Click and PH_ClickAccent and the REC's sprites if missing; UITheme gets the new sprites.
    /// - MarimbaVisualConfig: the console stand's bracket rises behind the console's center (only if still at its Phase 9
    ///   or Phase 11 default); the stand view stands it under the console (StandBehind) with UIConfig wired.
    /// - Builds Prefabs/UI/LooperConsole from the mockup "Looper console" (1 canvas unit = 1 mockup px, at
    ///   UIConfig.LooperScale), with the PLAY/STOP tile the human chose and 54-unit targets (UI-01), and since GM-34 its
    ///   BEAT row: Click and the drum loops, named from the grooves (<see cref="SetupDrums.EnsureDrumConfig"/>).
    /// - Bootstrap: a Looper root with LooperService (two 2D click sources) and LooperInputRouter (A, X); the console
    ///   under the InstrumentAnchor; the PanelRouter shows it; both XRPokeInteractors poke UIConfig.PokeDepthMm deep.
    /// </summary>
    public static class SetupPhase11
    {
        public const string ConsolePrefab = "LooperConsole";

        const string ConfigFolder = "Assets/Config";
        const string UIConfigPath = ConfigFolder + "/UIConfig.asset";
        const string LooperConfigPath = ConfigFolder + "/LooperConfig.asset";
        const string AudioConfigPath = ConfigFolder + "/AudioConfig.asset";
        const string FeedbackConfigPath = ConfigFolder + "/FeedbackConfig.asset";
        const string VisualPath = ConfigFolder + "/MarimbaVisualConfig.asset";
        const int ClickSources = 2;

        [MenuItem("Tools/NeonMarimba/Setup/Phase 11 - Looper")]
        public static void Run()
        {
            UiSoundGenerator.GenerateIfMissing();
            UiSpriteGenerator.GenerateIfMissing();
            UITheme theme = SetupPhase8.EnsureTheme();
            var ui = Load<UIConfig>(UIConfigPath);
            MigrateStand();
            AssetDatabase.SaveAssets();

            DrumConfig drums = SetupDrums.EnsureDrumConfig();
            AssetDatabase.SaveAssets();
            string[] beats = new[] { "Click" }.Concat(drums.Grooves.Select(g => g.Title)).ToArray();
            string[] meters = new[] { "4/4" }.Concat(drums.Grooves.Select(g => g.Meter)).ToArray();

            var f = new UiFactory(theme, ui);
            SetupPhase8.BuildPrefab(ConsolePrefab, f, root => BuildConsole(f, root, beats, meters));
            AssetDatabase.SaveAssets();

            BuildBootstrapScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Phase 11 complete.");
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException($"[Setup] Missing {path}.");
            return asset;
        }

        /// <summary>
        /// The Phase 9 stand's bracket was 5 cm above the bars, Phase 11's 8.5 cm under a console 10 cm up; the console now
        /// stands like a monitor over the marimba, and the bracket sits behind its center.
        /// </summary>
        static void MigrateStand()
        {
            var visual = Load<MarimbaVisualConfig>(VisualPath);
            if (!Mathf.Approximately(visual.StandHeight, 0.05f) && !Mathf.Approximately(visual.StandHeight, 0.085f)) return;

            var defaults = ScriptableObject.CreateInstance<MarimbaVisualConfig>();
            visual.StandHeight = defaults.StandHeight;
            Object.DestroyImmediate(defaults);
            EditorUtility.SetDirty(visual);
            Debug.Log("[Setup] The looper stand's bracket moved behind the console.");
        }

        // ---------------------------------------------------------------- the console (UI-08, mockup "Looper console")

        static Vector2 V(float x, float y) => new Vector2(x, y);

        static void BuildConsole(UiFactory f, GameObject root, string[] beatNames, string[] beatMeters)
        {
            UITheme t = f.Theme;
            UIConfig c = f.Config;
            Vector2 size = c.LooperSize;
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, c.LooperScale, true);
            f.Panel(canvas, "Face", 0f, 0f, size);
            f.Rect(canvas, "AccentLow", 28f, -1f, V(252f, 2f), UITheme.Fade(t.Low, 0.85f), 1f);
            f.Rect(canvas, "AccentPresence", 280f, -1f, V(252f, 2f), UITheme.Fade(t.Presence, 0.85f), 1f);

            // Header: LOOPER, the status chip (it grows leftward from x = 426 to fit its text) and the time.
            f.Text(canvas, "Title", "LOOPER", UiFont.Title, 18f, t.Ink, 22f, 20f, V(160f, 30f), TextAlignmentOptions.Left, true, spacing: 10f);
            RectTransform chip = f.Box(canvas, "Chip", 326f, 20f, V(100f, 30f), t.ChipIdle, UITheme.Fade(t.Presence, 0f), 4f);
            Image chipFill = chip.Find("Fill").GetComponent<Image>();
            Image chipDot = f.Rect(chip, "Dot", 12f, 11f, V(8f, 8f), t.ChipIdleDot, 4f);
            TextMeshProUGUI chipText = f.Text(chip, "Text", LooperFormat.Ready, UiFont.Body, 14f, t.Soft, 28f, 0f, V(60f, 30f), TextAlignmentOptions.Left);
            TextMeshProUGUI time = f.Text(canvas, "Time", "0:00 / 0:32", UiFont.Mono, 15f, t.Soft, 418f, 20f, V(120f, 30f), TextAlignmentOptions.Right);

            // Lanes L1–L4: a label, the lane (recording fill, marks, playhead).
            RectTransform lanes = f.Box(canvas, "Lanes", 22f, 64f, V(516f, 104f), t.Well, UITheme.Fade(t.Presence, t.LanesLineAlpha));
            var labels = new Object[4];
            var marks = new Object[4];
            var fills = new Object[4];
            var heads = new Object[4];
            for (int i = 0; i < 4; i++)
            {
                float y = 11f + i * 22f;
                labels[i] = f.Text(lanes, $"Label{i}", $"L{i + 1}", UiFont.Title, 12f, t.LaneEmptyLabel, 13f, y, V(22f, 16f), TextAlignmentOptions.Left);
                RectTransform lane = UiFactory.Node(lanes, $"Lane{i}", 45f, y, V(458f, 16f));
                Image fill = f.Rect(lane, "Fill", 0f, 0f, V(0f, 16f), UITheme.Fade(t.Low, t.LaneRecFillAlpha));
                fill.gameObject.SetActive(false);
                RectTransform markRect = UiFactory.Stretch(lane, "Marks", 0f);
                LooperLaneGraphic graphic = SetupUtils.EnsureComponent<LooperLaneGraphic>(markRect.gameObject);
                graphic.raycastTarget = false;
                SetupUtils.Wire(graphic, "_theme", t);
                ScenarioSetupUtils.SetFloatProperty(graphic, "_dashWidth", c.LooperDashWidth);
                Image head = f.Rect(lane, "Head", 0f, 0f, V(2f, 16f), UITheme.Fade(Color.white, 0.9f));
                head.gameObject.SetActive(false);
                fill.transform.SetSiblingIndex(0);
                markRect.SetSiblingIndex(1);
                head.transform.SetSiblingIndex(2);
                marks[i] = graphic;
                fills[i] = fill.rectTransform;
                heads[i] = head.rectTransform;
            }

            // REC (96, round) with its A chip; UNDO, CLEAR and PLAY/STOP tiles (64) bottom-aligned with it.
            UiFactory.RoundParts rec = f.RoundButton(canvas, "Rec", 22f, 182f, 96f);
            Image recDot = f.Rect(rec.Body, "Dot", 35f, 25f, V(26f, 26f), t.Low, 13f);
            TextMeshProUGUI recLabel = f.Text(rec.Body, "Label", "REC", UiFont.Mono, 13f, t.Value, 0f, 55f, V(96f, 16f), TextAlignmentOptions.Center, true, spacing: 12f);
            KeyHint(f, canvas, "RecKey", 70f, 286f, "A", null, false);

            UiButton undo = Tile(f, canvas, "Undo", 128f, UiIcon.Undo, "UNDO", out _, out _);
            KeyHint(f, canvas, "UndoKey", 160f, 286f, "X", "tap", false);
            UiButton clear = Tile(f, canvas, "Clear", 202f, UiIcon.Clear, "CLEAR", out Image clearFill, out _);
            KeyHint(f, canvas, "ClearKey", 234f, 286f, "X", "hold", true);
            UiButton play = Tile(f, canvas, "Play", 276f, UiIcon.Resume, "PLAY", out _, out Image stopIcon);
            Image playIcon = play.transform.Find("Body/Icon").GetComponent<Image>();
            TMP_Text playLabel = play.transform.Find("Body/Label").GetComponent<TMP_Text>();

            f.Rect(canvas, "Divider", 352f, 182f, V(1f, 158f), UITheme.Fade(t.Presence, t.DividerAlpha));

            // Metronome: icon and label, the toggle (60 × 34 in a 60 × 54 hit area), BPM − value +, beat dots, caption.
            const float m = 365f;
            f.Icon(canvas, "MetronomeIcon", UiIcon.Metronome, m, 190f, 18f, t.Soft);
            f.Text(canvas, "MetronomeLabel", "Metronome", UiFont.Body, 14f, t.Soft, m + 24f, 182f, V(90f, 34f), TextAlignmentOptions.Left);
            UiToggle metronome = f.Toggle(canvas, "Metronome", 478f, 182f, V(60f, 34f), 26f);
            f.HitArea((RectTransform)metronome.transform, V(60f, c.ConsoleMinButtonUnits));
            UiButton slower = Stepper(f, canvas, "Slower", m, 228f, false);
            UiButton faster = Stepper(f, canvas, "Faster", 484f, 228f, true);
            TextMeshProUGUI bpm = f.Text(canvas, "Bpm", "100", UiFont.Title, 32f, t.Label, 419f, 230f, V(65f, 34f), TextAlignmentOptions.Center);
            f.Text(canvas, "BpmLabel", "BPM", UiFont.Mono, 11f, t.Label, 419f, 265f, V(65f, 14f), TextAlignmentOptions.Center, true, spacing: 16f);
            var beats = new Object[4];
            for (int i = 0; i < 4; i++) beats[i] = f.Rect(canvas, $"Beat{i}", 416.5f + i * 20f, 292f, V(10f, 10f), UITheme.Fade(t.Presence, t.BeatOffAlpha), 5f);
            TextMeshProUGUI snap = f.Text(canvas, "Snap", LooperFormat.SnapOff, UiFont.Body, 12f, t.Label, m, 308f, V(173f, 16f), TextAlignmentOptions.Center);

            // BEAT (GM-34): under a hairline, Click and the drum loops as option cards (86 × 54), the chosen one lit.
            f.Rect(canvas, "BeatDivider", 22f, 340f, V(516f, 1f), UITheme.Fade(t.Presence, t.DividerAlpha));
            f.Text(canvas, "BeatLabel", "BEAT", UiFont.Mono, 11f, t.Label, 22f, 352f, V(54f, c.ConsoleMinButtonUnits), TextAlignmentOptions.Left, true, spacing: 16f);
            UiSegmented beatRow = f.Group(canvas, "Beats", (parent, i) =>
            {
                UiFactory.ButtonParts card = f.Button(parent, $"Beat{i}", UiButtonStyle.Card, 76f + i * 94f, 352f, V(86f, c.ConsoleMinButtonUnits));
                TextMeshProUGUI title = f.Text(card.Body, "Title", beatNames[i], UiFont.Title, 15f, Color.white, 0f, 9f, V(86f, 20f), TextAlignmentOptions.Center);
                TextMeshProUGUI meter = f.Text(card.Body, "Meter", beatMeters[i], UiFont.Mono, 11f, Color.white, 0f, 30f, V(86f, 14f), TextAlignmentOptions.Center);
                return f.Finish(card, new TMP_Text[] { title, meter });
            }, beatNames.Length);

            LooperConsoleView view = SetupUtils.EnsureComponent<LooperConsoleView>(root);
            SetupUtils.Wire(view, "_config", c);
            SetupUtils.Wire(view, "_theme", t);
            SetupUtils.Wire(view, "_canvas", canvas.GetComponent<Canvas>());
            SetupUtils.Wire(view, "_raycaster", canvas.GetComponent<TrackedDeviceGraphicRaycaster>());
            SetupUtils.Wire(view, "_group", canvas.GetComponent<CanvasGroup>());
            SetupUtils.Wire(view, "_chip", chip);
            SetupUtils.Wire(view, "_chipFill", chipFill);
            SetupUtils.Wire(view, "_chipDot", chipDot);
            SetupUtils.Wire(view, "_chipText", chipText);
            SetupUtils.Wire(view, "_time", time);
            ScenarioSetupUtils.WireArray(view, "_laneLabels", labels);
            ScenarioSetupUtils.WireArray(view, "_lanes", marks);
            ScenarioSetupUtils.WireArray(view, "_laneFills", fills);
            ScenarioSetupUtils.WireArray(view, "_heads", heads);
            SetupUtils.Wire(view, "_rec", rec.Button);
            SetupUtils.Wire(view, "_recDim", rec.Dim);
            SetupUtils.Wire(view, "_recFill", rec.Fill);
            SetupUtils.Wire(view, "_recLine", rec.Line);
            SetupUtils.Wire(view, "_recGlow", rec.Glow);
            SetupUtils.Wire(view, "_recDot", recDot);
            SetupUtils.Wire(view, "_recLabel", recLabel);
            SetupUtils.Wire(view, "_undo", undo);
            SetupUtils.Wire(view, "_clear", clear);
            SetupUtils.Wire(view, "_clearFill", clearFill);
            SetupUtils.Wire(view, "_play", play);
            SetupUtils.Wire(view, "_playIcon", playIcon);
            SetupUtils.Wire(view, "_stopIcon", stopIcon);
            SetupUtils.Wire(view, "_playLabel", playLabel);
            SetupUtils.Wire(view, "_metronome", metronome);
            SetupUtils.Wire(view, "_slower", slower);
            SetupUtils.Wire(view, "_faster", faster);
            SetupUtils.Wire(view, "_bpm", bpm);
            ScenarioSetupUtils.WireArray(view, "_beats", beats);
            SetupUtils.Wire(view, "_snap", snap);
            SetupUtils.Wire(view, "_beatRow", beatRow);

            // REC at rest: a Low ring and faint face, its glow off.
            rec.Line.color = UITheme.Fade(t.Low, t.RecLineAlpha);
            rec.Fill.color = UITheme.Fade(t.Low, t.RecFillAlpha);
            rec.Glow.color = UITheme.Fade(t.Low, 0f);
            undo.interactable = false;
            clear.interactable = false;
            play.interactable = false;
        }

        /// <summary>
        /// A 64-unit tile (mockup UNDO / CLEAR, Secondary style): its icon and mono label. CLEAR also gets a hold fill (a
        /// Low wash rising from the bottom), PLAY a stop square shown instead of the play icon while the loop plays.
        /// </summary>
        static UiButton Tile(UiFactory f, RectTransform canvas, string name, float x, UiIcon icon, string label, out Image holdFill, out Image stopIcon)
        {
            UITheme t = f.Theme;
            const float size = 64f;
            UiFactory.ButtonParts parts = f.Button(canvas, name, UiButtonStyle.Secondary, x, 214f, V(size, size));
            holdFill = null;
            stopIcon = null;
            if (name == "Clear")
            {
                holdFill = f.Rect(parts.Body, "Hold", 0f, 0f, V(size, size), UITheme.Fade(t.Low, t.HoldFillAlpha));
                holdFill.sprite = t.White;
                holdFill.type = Image.Type.Filled;
                holdFill.fillMethod = Image.FillMethod.Vertical;
                holdFill.fillOrigin = (int)Image.OriginVertical.Bottom;
                holdFill.fillAmount = 0f;
            }

            Image image = f.Icon(parts.Body, "Icon", icon, 19f, 8f, 26f, Color.white);
            Image[] icons = { image };
            if (name == "Play")
            {
                stopIcon = f.Rect(parts.Body, "Stop", 23f, 11f, V(18f, 18f), Color.white, 2f);
                stopIcon.enabled = false;
                icons = new[] { image, stopIcon };
            }

            TextMeshProUGUI text = f.Text(parts.Body, "Label", label, UiFont.Mono, 12f, Color.white, 0f, 40f, V(size, 15f), TextAlignmentOptions.Center, true, spacing: 10f);
            return f.Finish(parts, new TMP_Text[] { text }, icons);
        }

        /// <summary>BPM − / + (54 × 54, UI-01): a Secondary button with a drawn minus or plus.</summary>
        static UiButton Stepper(UiFactory f, RectTransform canvas, string name, float x, float y, bool plus)
        {
            const float size = 54f;
            UiFactory.ButtonParts parts = f.Button(canvas, name, UiButtonStyle.Secondary, x, y, V(size, size));
            Image minus = f.Rect(parts.Body, "Minus", 18f, 25.8f, V(18f, 2.4f), Color.white, 1.2f);
            Image[] icons = { minus };
            if (plus) icons = new[] { minus, f.Rect(parts.Body, "Plus", 25.8f, 18f, V(2.4f, 18f), Color.white, 1.2f) };
            return f.Finish(parts, Array.Empty<TMP_Text>(), icons);
        }

        /// <summary>A controller hint under a button, centered at <paramref name="center"/>: a ringed key and an optional word.</summary>
        static void KeyHint(UiFactory f, RectTransform canvas, string name, float center, float y, string key, string word, bool wordFirst)
        {
            UITheme t = f.Theme;
            const float chip = 22f;
            const float gap = 6f;
            // As wide as the word in the build language (UI-18), never narrower than English's 7 units a letter.
            float wordWidth = word == null ? 0f : Mathf.Max(word.Length * 7f, Mathf.Ceil(f.Measure(word, UiFont.Body, 12f)) + 2f);
            float width = chip + (word == null ? 0f : gap + wordWidth);
            RectTransform root = UiFactory.Node(canvas, name, center - width * 0.5f, y, V(width, chip));
            float keyX = wordFirst && word != null ? wordWidth + gap : 0f;
            Image ring = f.Rect(root, "Ring", keyX, 0f, V(chip, chip), t.Soft);
            ring.sprite = t.Ring;
            ring.type = Image.Type.Simple;
            f.Text(root, "Key", key, UiFont.Title, 11f, t.Soft, keyX, 0f, V(chip, chip), TextAlignmentOptions.Center);
            if (word != null) f.Text(root, "Word", word, UiFont.Body, 12f, t.Soft, wordFirst ? 0f : chip + gap, 0f, V(wordWidth, chip), TextAlignmentOptions.Center);
        }

        // ---------------------------------------------------------------- Bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupPhase0.BootstrapScenePath);

            // Load assets only now: opening a scene in Single mode unloads unreferenced assets.
            var ui = Load<UIConfig>(UIConfigPath);
            var looperConfig = Load<LooperConfig>(LooperConfigPath);
            var audioConfig = Load<AudioConfig>(AudioConfigPath);
            var feedback = Load<FeedbackConfig>(FeedbackConfigPath);
            var click = Load<AudioClip>(UiSoundGenerator.ClickPath);
            var accent = Load<AudioClip>(UiSoundGenerator.ClickAccentPath);

            XROrigin origin = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XROrigin>(true)).First(o => o != null);
            InstrumentView instrument = origin.GetComponentInChildren<InstrumentView>(true);
            InstrumentAnchor anchor = origin.GetComponentInChildren<InstrumentAnchor>(true);
            VoicePool voices = SetupUtils.EnsureRootObject(scene, "Audio").GetComponent<VoicePool>();
            if (voices == null) throw new InvalidOperationException("[Setup] Run SetupPhase2 first: no VoicePool.");

            // The looper: its service, its two click sources and the controller shortcuts.
            GameObject looperRoot = SetupUtils.EnsureRootObject(scene, "Looper");
            GameObject clicksRoot = SetupUtils.EnsureChild(looperRoot, "Clicks");
            var sources = new Object[ClickSources];
            for (int i = 0; i < ClickSources; i++)
            {
                AudioSource source = SetupUtils.EnsureComponent<AudioSource>(SetupUtils.EnsureChild(clicksRoot, $"Click{i}"));
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
                source.reverbZoneMix = 0f;
                source.priority = 32;
                sources[i] = source;
            }

            LooperService service = SetupUtils.EnsureComponent<LooperService>(looperRoot);
            SetupUtils.Wire(service, "_config", looperConfig);
            SetupUtils.Wire(service, "_audio", audioConfig);
            SetupUtils.Wire(service, "_feedback", feedback);
            SetupUtils.Wire(service, "_voices", voices);
            SetupUtils.Wire(service, "_instrument", instrument);
            ScenarioSetupUtils.WireArray(service, "_clickSources", sources);
            SetupUtils.Wire(service, "_click", click);
            SetupUtils.Wire(service, "_clickAccent", accent);

            LooperInputRouter router = SetupUtils.EnsureComponent<LooperInputRouter>(looperRoot);
            SetupUtils.Wire(router, "_config", looperConfig);
            SetupUtils.Wire(router, "_looper", service);
            SetupUtils.Wire(router, "_rec", SetupPhase8.ActionReference("LooperRec"));
            SetupUtils.Wire(router, "_undo", SetupPhase8.ActionReference("LooperUndo"));

            // The console beside the instrument (its view poses it), shown by the PanelRouter in Play; its stand under it.
            var console = SetupPhase8.Instance<LooperConsoleView>(anchor.gameObject, ConsolePrefab);
            LooperStandView stand = anchor.GetComponentInChildren<LooperStandView>(true);
            if (stand == null) throw new InvalidOperationException("[Setup] Run SetupPhase9 first: no LooperStand.");
            SetupUtils.Wire(stand, "_ui", ui);
            SetupUtils.Wire(console, "_router", router);
            PanelRouter panels = SetupUtils.EnsureRootObject(scene, "UI").GetComponent<PanelRouter>();
            if (panels == null) throw new InvalidOperationException("[Setup] Run SetupPhase8 first: no PanelRouter.");
            SetupUtils.Wire(panels, "_looper", console);

            // XR-13: the mallet tips press console buttons UIConfig.PokeDepthMm deep.
            float depth = ui.PokeDepthMm * 0.001f;
            foreach (XRPokeInteractor poke in origin.GetComponentsInChildren<XRPokeInteractor>(true))
            {
                if (Mathf.Approximately(poke.pokeDepth, depth)) continue;

                poke.pokeDepth = depth;
                EditorUtility.SetDirty(poke);
                PrefabUtility.RecordPrefabInstancePropertyModifications(poke);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
