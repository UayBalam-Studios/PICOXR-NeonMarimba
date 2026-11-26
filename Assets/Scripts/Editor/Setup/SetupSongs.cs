using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UayBalam.NeonMarimba.Audio;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Demo;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Localization;
using UayBalam.NeonMarimba.UI;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Songs, lessons and the warm-up (PRD "Feature — Songs, lessons and the warm-up"): GM-31's four songs, GM-32's lessons
    /// and GM-33's first-run warm-up. Idempotent:
    /// - The songs (<see cref="DemoSongBuilder"/>: La Cucaracha, La Golondrina, Sobre las Olas, Jarabe Tapatío) and DemoConfig's
    ///   Songs list.
    /// - The prefabs SongsPanel (UI-13), LessonStand and LessonCue (UI-14), from the mockups' numbers (the pause menu's Songs row
    ///   is SetupInterface's).
    /// - In Bootstrap: the Demo root with the DemoService, the LessonService and the WarmupService; the Songs panel under UI
    ///   (wired to the PanelRouter), the cue under UI, the stand under the InstrumentAnchor, and the notice's songs.
    /// </summary>
    public static class SetupSongs
    {
        public const string DemoConfigPath = DemoSongBuilder.Folder + "/DemoConfig.asset";
        const string ThemePath = "Assets/Config/UITheme.asset";
        const string UIConfigPath = "Assets/Config/UIConfig.asset";
        const string StrikeConfigPath = "Assets/Config/StrikeConfig.asset";

        public const string SongsPrefab = "SongsPanel";
        public const string StandPrefab = "LessonStand";
        public const string CuePrefab = "LessonCue";

        [MenuItem("Tools/NeonMarimba/Setup/Songs")]
        public static void Run()
        {
            DemoConfig config = EnsureDemoConfig();
            UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            UIConfig ui = AssetDatabase.LoadAssetAtPath<UIConfig>(UIConfigPath);
            if (theme == null || ui == null) throw new InvalidOperationException("[Setup] Run SetupInterface first (UITheme, UIConfig).");

            var f = new UiFactory(theme, ui);
            SetupInterface.BuildPrefab(SongsPrefab, f, root => BuildSongs(f, root, config));
            SetupInterface.BuildPrefab(StandPrefab, f, root => BuildStand(f, root));
            SetupInterface.BuildPrefab(CuePrefab, f, root => BuildCue(f, root));
            AssetDatabase.SaveAssets();

            BuildBootstrapScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Songs complete.");
        }

        /// <summary>The songs and DemoConfig's Songs, in the Songs panel's order.</summary>
        public static DemoConfig EnsureDemoConfig()
        {
            DemoSong[] songs = DemoSongBuilder.Build();
            var config = SetupUtils.EnsureAsset<DemoConfig>(DemoConfigPath);
            if (config.Songs == null || !config.Songs.SequenceEqual(songs))
            {
                config.Songs = songs;
                EditorUtility.SetDirty(config);
            }

            AssetDatabase.SaveAssets();
            return config;
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        // ---------------------------------------------------------------- Songs (UI-13, mockup "Songs")

        static void BuildSongs(UiFactory f, GameObject root, DemoConfig config)
        {
            UITheme t = f.Theme;
            Vector2 size = f.Config.SongsSize;
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, f.Config.CanvasScale, true);
            RectTransform face = f.Panel(canvas, "Face", 0f, 0f, size, 0.92f);
            f.Text(face, "Eyebrow", "Paused · Songs", UiFont.Mono, 15f, t.Label, 41f, 41f, V(478f, 20f), upper: true);
            f.Text(face, "Title", "Songs", UiFont.Title, 47f, t.Ink, 41f, 62f, V(600f, 60f), upper: true);
            // Not "Line": a box's hairline is its child "Line".
            f.Text(face, "Subtitle", "Listen to a song hands-free, or learn it one phrase at a time.", UiFont.Body, 19f, t.Soft, 41f, 128f,
                V(958f, 25f));
            UiButton warmup = IconButton(f, face, "Warmup", UiButtonStyle.Secondary, 815f, 52f, 184f, UiIcon.Practice, "Tour", 19f);

            DemoSong[] songs = config.Songs;
            var listen = new Object[songs.Length];
            var learn = new Object[songs.Length];
            var tags = new Object[songs.Length];
            for (int i = 0; i < songs.Length; i++)
            {
                DemoSong song = songs[i];
                RectTransform row = f.Box(face, $"Row{i}", 41f, 172f + i * 122f, V(958f, 110f), UITheme.Fade(t.Presence, t.CardFillAlpha),
                    UITheme.Fade(t.Presence, t.CardLineAlpha));
                f.Text(row, "Number", (i + 1).ToString("00"), UiFont.Mono, 15f, t.Label, 22f, 20f, V(40f, 20f));
                f.Text(row, "Title", song.Title, UiFont.Title, 24f, t.Ink, 70f, 14f, V(470f, 30f), upper: true);
                f.Text(row, "Byline", song.Line, UiFont.Body, 16f, t.Soft, 70f, 48f, V(470f, 22f));

                Color level = song.Level == SongLevel.Easy ? t.Mid : song.Level == SongLevel.Medium ? t.Amber : t.Low;
                float x = 70f;
                x += Chip(f, row, "Level", StringTable.Id("level", song.Level.ToString()), x, 76f, level, UITheme.Fade(level, 0.14f)) + 6f;
                x += Chip(f, row, "Meter", song.Meter, x, 76f, t.Chip, UITheme.Fade(t.Presence, t.ChipFillAlpha)) + 6f;
                x += Chip(f, row, "Length", DemoSongBuilder.FormatLength(song), x, 76f, t.Chip, UITheme.Fade(t.Presence, t.ChipFillAlpha)) + 6f;
                RectTransform tag = UiFactory.Node(row, "Learnt", x, 76f, V(76f, 26f));
                f.Tag(tag, "Tag", "Learnt", 0f, 0f, V(76f, 26f));
                tag.gameObject.SetActive(false);
                tags[i] = tag.gameObject;

                listen[i] = IconButton(f, row, "Listen", UiButtonStyle.Secondary, 614f, 23f, 160f, UiIcon.Sound, "Listen", 19f);
                learn[i] = IconButton(f, row, "Learn", UiButtonStyle.Primary, 786f, 23f, 150f, UiIcon.Resume, "Learn", 19f);
            }

            float bottom = 172f + songs.Length * 122f;
            f.Text(face, "Footnote", "Lessons wait for you: strike the glowing bar to go on. A wrong note just sounds.", UiFont.Body, 15f, t.Dim,
                41f, bottom + 34f, V(760f, 20f));
            UiButton back = IconButton(f, face, "Back", UiButtonStyle.Secondary, 999f - 160f, bottom + 12f, 160f, UiIcon.Resume, "Back", 19f);

            // Rows left over from a longer list.
            for (int i = songs.Length; face.Find($"Row{i}") != null; i++) Object.DestroyImmediate(face.Find($"Row{i}").gameObject);

            SongsPanelView view = SetupUtils.EnsureComponent<SongsPanelView>(root);
            WirePanel(view, canvas);
            ScenarioSetupUtils.WireArray(view, "_listen", listen);
            ScenarioSetupUtils.WireArray(view, "_learn", learn);
            ScenarioSetupUtils.WireArray(view, "_learntTags", tags);
            SetupUtils.Wire(view, "_warmup", warmup);
            SetupUtils.Wire(view, "_back", back);
        }

        // ---------------------------------------------------------------- Lesson stand (UI-14, mockups "Lesson" and "Warm-up")

        static void BuildStand(UiFactory f, GameObject root)
        {
            UITheme t = f.Theme;
            UIConfig c = f.Config;
            Vector2 size = c.LessonStandSize;
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, c.CanvasScale, true);
            f.Box(canvas, "Face", 0f, 0f, size, new Color(0x0A / 255f, 0x14 / 255f, 0x1A / 255f, UITheme.Veil(0.95f)), UITheme.Fade(t.Presence, 0.28f),
                t.DisplayChamfer, true);
            Plain(f, canvas, "AccentLow", 28f, -1f, V(272f, 2f), UITheme.Fade(t.Low, 0.85f));
            Plain(f, canvas, "AccentPresence", 300f, -1f, V(272f, 2f), UITheme.Fade(t.Presence, 0.85f));
            TextMeshProUGUI eyebrow = f.Text(canvas, "Eyebrow", "Lesson · Phrase 2 of 4", UiFont.Mono, 14f, t.Amber, 24f, 20f, V(330f, 18f), upper: true);
            TextMeshProUGUI title = f.Text(canvas, "Title", "La Golondrina", UiFont.Title, 26f, t.Ink, 24f, 40f, V(552f, 32f), upper: true);
            TextMeshProUGUI status = f.Text(canvas, "Status", "Your turn: strike the glowing bar.", UiFont.Body, 17f, t.Soft, 24f, 80f, V(552f, 22f));

            // The tour's twelve dots (GM-33), right-aligned to the face's inner edge.
            RectTransform steps = UiFactory.Node(canvas, "Steps", 0f, 0f, size);
            var dots = new Object[LessonStandView.StepCount];
            const float dotSize = 12f;
            const float dotGap = 6f;
            float dotsLeft = 576f - dots.Length * dotSize - (dots.Length - 1) * dotGap;
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i] = f.Rect(steps, $"Dot{i}", dotsLeft + i * (dotSize + dotGap), 24f, V(dotSize, dotSize), UITheme.Fade(t.Presence, 0.35f), 3f);
            }

            // Dots left over from the six-step warm-up sit past the new ones; remove any beyond the count.
            for (int i = dots.Length; steps.Find($"Dot{i}") != null; i++) Object.DestroyImmediate(steps.Find($"Dot{i}").gameObject);

            // Note chips (a lesson's phrase; the warm-up's tune).
            RectTransform chips = UiFactory.Node(canvas, "Chips", 0f, 0f, size);
            var groups = new Object[LessonStandView.ChipCount];
            var fills = new Object[LessonStandView.ChipCount];
            var lines = new Object[LessonStandView.ChipCount];
            var names = new Object[LessonStandView.ChipCount];
            var underlines = new Object[LessonStandView.ChipCount];
            for (int i = 0; i < LessonStandView.ChipCount; i++)
            {
                RectTransform chip = f.Box(chips, $"Chip{i}", 27f + i * 46f, 114f, V(40f, 54f), UITheme.Fade(t.Presence, 0.05f),
                    UITheme.Fade(t.Presence, 0.22f), 4f);
                groups[i] = SetupUtils.EnsureComponent<CanvasGroup>(chip.gameObject);
                fills[i] = chip.Find("Fill").GetComponent<Image>();
                lines[i] = chip.Find("Line").GetComponent<Image>();
                names[i] = f.Text(chip, "Name", "G", UiFont.Title, 19f, t.Ink, 0f, 9f, V(40f, 24f), TextAlignmentOptions.Top);
                underlines[i] = f.Rect(chip, "Underline", 8f, 42f, V(24f, 4f), Color.white, 2f);
            }

            // Lesson: progress and buttons.
            RectTransform lesson = UiFactory.Node(canvas, "Lesson", 0f, 0f, size);
            Image progress = Bar(f, lesson, "Progress", 24f, 186f, 552f, 6f, t.Presence);
            UiButton hearAgain = IconButton(f, lesson, "HearAgain", UiButtonStyle.Secondary, 24f, 212f, 196f, UiIcon.Sound, "Hear again", 18f);
            UiButton restart = IconButton(f, lesson, "Restart", UiButtonStyle.Secondary, 232f, 212f, 164f, UiIcon.Undo, "Restart", 18f);
            UiButton endLesson = IconButton(f, lesson, "EndLesson", UiButtonStyle.Ghost, 408f, 212f, 168f, UiIcon.Quit, "End lesson", 18f);

            // The how-to card.
            RectTransform intro = UiFactory.Node(canvas, "Intro", 0f, 0f, size);
            string[] howTo =
            {
                "Listen: the marimba plays a short phrase first.",
                "Follow the light: strike the bright bar. The dimmer ones come next.",
                "Take your time: the song waits for you, and a wrong note just sounds.",
            };
            for (int i = 0; i < howTo.Length; i++)
            {
                RectTransform number = f.Box(intro, $"Badge{i + 1}", 24f, 114f + 30f * i, V(24f, 24f), UITheme.Fade(t.Low, 0.16f), UITheme.Fade(t.Low, 0.8f), 4f);
                f.Text(number, "Text", (i + 1).ToString(), UiFont.Title, 14f, t.Ink, 0f, 0f, V(24f, 24f), TextAlignmentOptions.Center);
                f.Text(intro, $"Instruction{i + 1}", howTo[i], UiFont.Body, 16f, t.Ink, 60f, 116f + 30f * i, V(516f, 21f));
            }

            UiButton notNow = IconButton(f, intro, "NotNow", UiButtonStyle.Ghost, 24f, 212f, 168f, UiIcon.Quit, "Not now", 18f);
            UiButton start = IconButton(f, intro, "Start", UiButtonStyle.Primary, 376f, 212f, 200f, UiIcon.Resume, "Start", 20f);

            // The learnt card.
            RectTransform learnt = UiFactory.Node(canvas, "Learnt", 0f, 0f, size);
            f.Icon(learnt, "Check", UiIcon.Check, 24f, 122f, 40f, t.Mid);
            f.Text(learnt, "Label", "Song learnt", UiFont.Title, 24f, t.Mid, 78f, 126f, V(400f, 30f), upper: true);
            UiButton playAgain = IconButton(f, learnt, "PlayAgain", UiButtonStyle.Secondary, 24f, 212f, 180f, UiIcon.Undo, "Play again", 18f);
            UiButton listen = IconButton(f, learnt, "Listen", UiButtonStyle.Secondary, 216f, 212f, 164f, UiIcon.Sound, "Listen", 18f);
            UiButton done = IconButton(f, learnt, "Done", UiButtonStyle.Primary, 392f, 212f, 184f, UiIcon.Check, "Done", 20f);

            // The warm-up's strips (GM-33).
            RectTransform warmup = UiFactory.Node(canvas, "Warmup", 0f, 0f, size);
            RectTransform meter = UiFactory.Node(warmup, "Meter", 0f, 0f, size);
            RectTransform track = UiFactory.Node(meter, "Track", 24f, 128f, V(552f, 12f));
            f.Rect(track, "Rail", 0f, 0f, V(552f, 12f), UITheme.Fade(Color.white, t.MeterTrackAlpha), 6f);
            RectTransform softZone = f.Rect(track, "SoftZone", 0f, 0f, V(193f, 12f), UITheme.Fade(t.Presence, 0.2f), 6f).rectTransform;
            RectTransform loudZone = f.Rect(track, "LoudZone", 386f, 0f, V(166f, 12f), UITheme.Fade(t.Low, 0.22f), 6f).rectTransform;
            RectTransform softMark = Plain(f, track, "SoftMark", 192f, -8f, V(2f, 28f), UITheme.Fade(t.Ink, 0.45f)).rectTransform;
            RectTransform loudMark = Plain(f, track, "LoudMark", 385f, -8f, V(2f, 28f), UITheme.Fade(t.Ink, 0.45f)).rectTransform;
            Image tick = f.Rect(track, "Tick", 119f, -10f, V(4f, 32f), Color.white, 2f);
            TextMeshProUGUI softCheck = f.Text(meter, "Soft", StringTable.Id("dynamics", "Soft"), UiFont.Mono, 13f, t.Dim, 24f, 158f, V(200f, 18f), upper: true);
            TextMeshProUGUI loudCheck = f.Text(meter, "Loud", StringTable.Id("dynamics", "Loud"), UiFont.Mono, 13f, t.Dim, 376f, 158f, V(200f, 18f), TextAlignmentOptions.TopRight,
                true);
            f.Text(meter, "Hint", "Tap gently · swing hard", UiFont.Mono, 13f, t.Label, 24f, 186f, V(552f, 18f), upper: true);

            RectTransform roll = UiFactory.Node(warmup, "Roll", 0f, 0f, size);
            var rollDots = new Object[LessonStandView.RollDotCount];
            var rollLetters = new Object[LessonStandView.RollDotCount];
            for (int i = 0; i < rollDots.Length; i++)
            {
                Image dot = f.Rect(roll, $"Dot{i}", 24f + i * 52f, 118f, V(40f, 40f), UITheme.Fade(t.Presence, 0.35f), 20f);
                rollDots[i] = dot;
                rollLetters[i] = f.Text(dot.rectTransform, "Hand", i % 2 == 0 ? "L" : "R", UiFont.Title, 18f, t.Dim, 0f, 0f, V(40f, 40f),
                    TextAlignmentOptions.Center);
            }

            TextMeshProUGUI rollCount = f.Text(roll, "Count", "0 of 6", UiFont.Mono, 14f, t.Amber, 336f, 130f, V(200f, 20f), upper: true);
            f.Text(roll, "Hint", "A pause or the same mallet twice starts over", UiFont.Mono, 13f, t.Label, 24f, 176f, V(552f, 18f), upper: true);

            RectTransform slide = UiFactory.Node(warmup, "Slide", 0f, 0f, size);
            RectTransform up = f.Box(slide, "Up", 24f, 114f, V(260f, 54f), UITheme.Fade(t.Presence, 0.05f), UITheme.Fade(t.Presence, 0.35f), 4f);
            TextMeshProUGUI upText = f.Text(up, "Text", "←  High notes", UiFont.Title, 19f, t.Ink, 0f, 0f, V(260f, 54f), TextAlignmentOptions.Center);
            RectTransform down = f.Box(slide, "Down", 300f, 114f, V(260f, 54f), UITheme.Fade(t.Presence, 0.05f), UITheme.Fade(t.Presence, 0.35f), 4f);
            TextMeshProUGUI downText = f.Text(down, "Text", "→  Back", UiFont.Title, 19f, t.Ink, 0f, 0f, V(260f, 54f), TextAlignmentOptions.Center);

            RectTransform loop = UiFactory.Node(warmup, "Loop", 0f, 0f, size);
            RectTransform loopChip = f.Box(loop, "Chip", 24f, 116f, V(330f, 40f), UITheme.Fade(t.Presence, t.ChipFillAlpha), UITheme.Fade(t.Presence, 0.3f), 4f);
            TextMeshProUGUI loopStatus = f.Text(loopChip, "Text", "Ready", UiFont.Title, 15f, t.Ink, 0f, 0f, V(330f, 40f), TextAlignmentOptions.Center);
            Image loopProgress = Bar(f, loop, "Progress", 24f, 186f, 552f, 6f, t.Mid);

            UiButton skipStep = IconButton(f, warmup, "SkipStep", UiButtonStyle.Secondary, 24f, 212f, 180f, UiIcon.Resume, "Skip step", 18f);
            UiButton endWarmup = IconButton(f, warmup, "EndWarmup", UiButtonStyle.Ghost, 364f, 212f, 212f, UiIcon.Quit, "End tour", 18f);

            // The tour's end card.
            RectTransform warmupDone = UiFactory.Node(canvas, "WarmupDone", 0f, 0f, size);
            f.Icon(warmupDone, "Check", UiIcon.Check, 24f, 122f, 40f, t.Mid);
            f.Text(warmupDone, "Label", "Tour done", UiFont.Title, 24f, t.Mid, 78f, 126f, V(400f, 30f), upper: true);
            UiButton playFreely = IconButton(f, warmupDone, "PlayFreely", UiButtonStyle.Secondary, 24f, 212f, 196f, UiIcon.Quit, "Play freely", 18f);
            UiButton learnSong = IconButton(f, warmupDone, "LearnSong", UiButtonStyle.Primary, 346f, 212f, 230f, UiIcon.Resume, "Learn a song", 20f);

            // The tour's welcome card (GM-33, the first run).
            RectTransform welcome = UiFactory.Node(canvas, "Welcome", 0f, 0f, size);
            string[] tour =
            {
                "Play: strike, follow the lights, soft and loud, roll, slide, loop.",
                "Find your way: beats, the menu, note names, scales, worlds, songs.",
                "Skip a step or the whole tour whenever you like.",
            };
            for (int i = 0; i < tour.Length; i++)
            {
                RectTransform number = f.Box(welcome, $"Badge{i + 1}", 24f, 114f + 30f * i, V(24f, 24f), UITheme.Fade(t.Presence, 0.16f),
                    UITheme.Fade(t.Presence, 0.8f), 4f);
                f.Text(number, "Text", (i + 1).ToString(), UiFont.Title, 14f, t.Ink, 0f, 0f, V(24f, 24f), TextAlignmentOptions.Center);
                f.Text(welcome, $"Instruction{i + 1}", tour[i], UiFont.Body, 16f, t.Ink, 60f, 116f + 30f * i, V(516f, 21f));
            }

            UiButton skipTour = IconButton(f, welcome, "SkipTour", UiButtonStyle.Ghost, 24f, 212f, 180f, UiIcon.Quit, "Skip tour", 18f);
            UiButton startTour = IconButton(f, welcome, "StartTour", UiButtonStyle.Primary, 356f, 212f, 220f, UiIcon.Resume, "Start tour", 20f);

            LessonStandView view = SetupUtils.EnsureComponent<LessonStandView>(root);
            SetupUtils.Wire(view, "_config", c);
            SetupUtils.Wire(view, "_theme", t);
            SetupUtils.Wire(view, "_canvas", canvas.GetComponent<Canvas>());
            SetupUtils.Wire(view, "_raycaster", canvas.GetComponent<TrackedDeviceGraphicRaycaster>());
            SetupUtils.Wire(view, "_group", canvas.GetComponent<CanvasGroup>());
            SetupUtils.Wire(view, "_eyebrow", eyebrow);
            SetupUtils.Wire(view, "_title", title);
            SetupUtils.Wire(view, "_status", status);
            SetupUtils.Wire(view, "_steps", steps.gameObject);
            ScenarioSetupUtils.WireArray(view, "_stepDots", dots);
            SetupUtils.Wire(view, "_chips", chips.gameObject);
            ScenarioSetupUtils.WireArray(view, "_chipGroups", groups);
            ScenarioSetupUtils.WireArray(view, "_chipFills", fills);
            ScenarioSetupUtils.WireArray(view, "_chipLines", lines);
            ScenarioSetupUtils.WireArray(view, "_chipNames", names);
            ScenarioSetupUtils.WireArray(view, "_chipUnderlines", underlines);
            SetupUtils.Wire(view, "_lesson", lesson.gameObject);
            SetupUtils.Wire(view, "_progress", progress);
            SetupUtils.Wire(view, "_hearAgain", hearAgain);
            SetupUtils.Wire(view, "_restart", restart);
            SetupUtils.Wire(view, "_endLesson", endLesson);
            SetupUtils.Wire(view, "_intro", intro.gameObject);
            SetupUtils.Wire(view, "_notNow", notNow);
            SetupUtils.Wire(view, "_start", start);
            SetupUtils.Wire(view, "_learnt", learnt.gameObject);
            SetupUtils.Wire(view, "_playAgain", playAgain);
            SetupUtils.Wire(view, "_listen", listen);
            SetupUtils.Wire(view, "_done", done);
            SetupUtils.Wire(view, "_warmup", warmup.gameObject);
            SetupUtils.Wire(view, "_skipStep", skipStep);
            SetupUtils.Wire(view, "_endWarmup", endWarmup);
            SetupUtils.Wire(view, "_meter", meter.gameObject);
            SetupUtils.Wire(view, "_meterSoftZone", softZone);
            SetupUtils.Wire(view, "_meterLoudZone", loudZone);
            SetupUtils.Wire(view, "_meterSoftMark", softMark);
            SetupUtils.Wire(view, "_meterLoudMark", loudMark);
            SetupUtils.Wire(view, "_meterTick", tick.rectTransform);
            SetupUtils.Wire(view, "_meterTickImage", tick);
            SetupUtils.Wire(view, "_softCheck", softCheck);
            SetupUtils.Wire(view, "_loudCheck", loudCheck);
            SetupUtils.Wire(view, "_roll", roll.gameObject);
            ScenarioSetupUtils.WireArray(view, "_rollDots", rollDots);
            ScenarioSetupUtils.WireArray(view, "_rollLetters", rollLetters);
            SetupUtils.Wire(view, "_rollCount", rollCount);
            SetupUtils.Wire(view, "_slide", slide.gameObject);
            ScenarioSetupUtils.WireArray(view, "_slideLines", new Object[] { up.Find("Line").GetComponent<Image>(), down.Find("Line").GetComponent<Image>() });
            ScenarioSetupUtils.WireArray(view, "_slideTexts", new Object[] { upText, downText });
            SetupUtils.Wire(view, "_loop", loop.gameObject);
            SetupUtils.Wire(view, "_loopStatus", loopStatus);
            SetupUtils.Wire(view, "_loopProgress", loopProgress);
            SetupUtils.Wire(view, "_warmupDone", warmupDone.gameObject);
            SetupUtils.Wire(view, "_playFreely", playFreely);
            SetupUtils.Wire(view, "_learnSong", learnSong);
            SetupUtils.Wire(view, "_welcome", welcome.gameObject);
            SetupUtils.Wire(view, "_skipTour", skipTour);
            SetupUtils.Wire(view, "_startTour", startTour);
        }

        // ---------------------------------------------------------------- Lesson cue (UI-14)

        static void BuildCue(UiFactory f, GameObject root)
        {
            UITheme t = f.Theme;
            Vector2 size = f.Config.CueSize;
            RectTransform canvas = f.CreateCanvas(root, "Canvas", size, f.Config.CanvasScale, false);
            Image pointer = Plain(f, canvas, "Pointer", 0f, 0f, V(18f, 18f), Color.white);
            RectTransform pointerRect = pointer.rectTransform;
            pointerRect.pivot = new Vector2(0.5f, 0.5f);
            pointerRect.anchoredPosition = new Vector2(size.x * 0.5f, -(size.y - 20f)); // its lower half pokes out under the chip
            pointerRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            RectTransform chip = f.Box(canvas, "Chip", 0f, 0f, V(size.x, 46f), UITheme.Fade(t.Void, 0.88f), Color.white, 6f);
            TextMeshProUGUI name = f.Text(chip, "Name", "G", UiFont.Title, 26f, t.Ink, 0f, 0f, V(size.x, 46f), TextAlignmentOptions.Center);
            // GM-32: "×3" in the corner while the bar takes several strikes in a row; the name's font, so it batches (PERF-07).
            TextMeshProUGUI repeat = f.Text(chip, "Repeat", string.Empty, UiFont.Title, 14f, t.Amber, size.x - 30f, 3f, V(27f, 18f),
                TextAlignmentOptions.TopRight);

            LessonCueView view = SetupUtils.EnsureComponent<LessonCueView>(root);
            SetupUtils.Wire(view, "_config", f.Config);
            SetupUtils.Wire(view, "_canvas", canvas.GetComponent<Canvas>());
            SetupUtils.Wire(view, "_name", name);
            SetupUtils.Wire(view, "_repeat", repeat);
            SetupUtils.Wire(view, "_line", chip.Find("Line").GetComponent<Image>());
            SetupUtils.Wire(view, "_pointer", pointer);
        }

        // ---------------------------------------------------------------- parts

        /// <summary>A button with an icon and a label, centered together (the mockups' buttons).</summary>
        internal static UiButton IconButton(UiFactory f, RectTransform parent, string name, UiButtonStyle style, float x, float y, float width, UiIcon icon,
            string label, float fontSize)
        {
            const float iconSize = 22f;
            const float gap = 10f;
            var size = V(width, 64f);
            UiFactory.ButtonParts parts = f.Button(parent, name, style, x, y, size);
            TextMeshProUGUI text = f.Text(parts.Body, "Label", label, UiFont.Title, fontSize, Color.white, 0f, 0f, V(width, 64f), TextAlignmentOptions.Left);
            float textWidth = Mathf.Ceil(text.GetPreferredValues(text.text).x);
            float left = Mathf.Max(8f, (width - iconSize - gap - textWidth) * 0.5f);
            Image iconImage = f.Icon(parts.Body, "Icon", icon, left, (64f - iconSize) * 0.5f, iconSize, Color.white);
            RectTransform textRect = text.rectTransform;
            textRect.anchoredPosition = new Vector2(left + iconSize + gap, 0f);
            textRect.sizeDelta = V(Mathf.Max(10f, width - (left + iconSize + gap)), 64f);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            return f.Finish(parts, new TMP_Text[] { text }, new[] { iconImage });
        }

        /// <summary>
        /// A square-cornered rect drawn from the atlased White sprite rather than no sprite, so it batches with the chamfers
        /// and costs no draw of its own (PERF-07: the stand and the cue show together).
        /// </summary>
        static Image Plain(UiFactory f, RectTransform parent, string name, float x, float y, Vector2 size, Color color)
        {
            Image image = f.Rect(parent, name, x, y, size, color);
            image.sprite = f.Theme.White;
            image.type = Image.Type.Simple;
            return image;
        }

        /// <summary>A chip with a centered label, as wide as its text; returns its width.</summary>
        static float Chip(UiFactory f, RectTransform parent, string name, string text, float x, float y, Color textColor, Color fill)
        {
            TextMeshProUGUI measure = f.Text(parent, name + "Measure", text, UiFont.Title, 13f, textColor, 0f, 0f, V(300f, 18f));
            float width = Mathf.Ceil(measure.GetPreferredValues(measure.text).x) + 20f;
            Object.DestroyImmediate(measure.gameObject);
            RectTransform chip = f.Box(parent, name, x, y, V(width, 26f), fill, Color.clear, 4f);
            chip.sizeDelta = V(width, 26f);
            f.Text(chip, "Text", text, UiFont.Title, 13f, textColor, 0f, 0f, V(width, 26f), TextAlignmentOptions.Center);
            return width;
        }

        /// <summary>A thin track with a left-to-right fill (Image.Filled) over it; returns the fill.</summary>
        static Image Bar(UiFactory f, RectTransform parent, string name, float x, float y, float width, float height, Color color)
        {
            RectTransform node = UiFactory.Node(parent, name, x, y, V(width, height));
            f.Rect(node, "Track", 0f, 0f, V(width, height), UITheme.Fade(Color.white, f.Theme.MeterTrackAlpha), height * 0.5f);
            Image fill = f.Rect(node, "Fill", 0f, 0f, V(width, height), color);
            fill.sprite = f.Theme.White;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;
            return fill;
        }

        static void WirePanel(PanelView view, RectTransform canvas)
        {
            SetupUtils.Wire(view, "_canvas", canvas.GetComponent<Canvas>());
            SetupUtils.Wire(view, "_raycaster", canvas.GetComponent<TrackedDeviceGraphicRaycaster>());
            SetupUtils.Wire(view, "_group", canvas.GetComponent<CanvasGroup>());
        }

        // ---------------------------------------------------------------- Bootstrap

        static void BuildBootstrapScene()
        {
            Scene scene = SetupUtils.OpenOrCreateScene(SetupProject.BootstrapScenePath);

            // Load assets only now: opening a scene in Single mode unloads unreferenced assets.
            var config = AssetDatabase.LoadAssetAtPath<DemoConfig>(DemoConfigPath);
            var strikes = AssetDatabase.LoadAssetAtPath<StrikeConfig>(StrikeConfigPath);
            XROrigin origin = SetupUtils.FindOrigin(scene);
            InstrumentView instrument = origin.GetComponentInChildren<InstrumentView>(true);
            InstrumentAnchor anchor = origin.GetComponentInChildren<InstrumentAnchor>(true);
            InstrumentGlobals globals = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<InstrumentGlobals>(true)).FirstOrDefault(g => g != null);
            GameObject uiRoot = SetupUtils.EnsureRootObject(scene, "UI");
            PanelRouter router = uiRoot.GetComponent<PanelRouter>();
            NoticeView notice = uiRoot.GetComponentInChildren<NoticeView>(true);
            VoicePool voices = SetupUtils.EnsureRootObject(scene, "Audio").GetComponent<VoicePool>();
            if (instrument == null || anchor == null || globals == null || router == null || notice == null || voices == null || strikes == null)
            {
                throw new InvalidOperationException("[Setup] Run SetupInstrument, SetupInterface and SetupMarimbaKit first.");
            }

            // GM-31: the DemoService plays a song through the instrument's voices.
            GameObject demoRoot = SetupUtils.EnsureRootObject(scene, "Demo");
            DemoService demo = SetupUtils.EnsureComponent<DemoService>(demoRoot);
            SetupUtils.Wire(demo, "_voices", voices);
            SetupUtils.Wire(demo, "_instrument", instrument);

            SongsPanelView songs = SetupInterface.Instance<SongsPanelView>(uiRoot, SongsPrefab);
            LessonCueView cue = SetupInterface.Instance<LessonCueView>(uiRoot, CuePrefab);
            LessonStandView stand = SetupInterface.Instance<LessonStandView>(anchor.gameObject, StandPrefab);
            SetupUtils.Wire(cue, "_instrument", instrument);
            SetupUtils.Wire(stand, "_instrument", instrument);
            SetupUtils.Wire(router, "_songs", songs);
            SetupUtils.Wire(notice, "_demo", config);

            SetupUtils.Wire(demo, "_config", config);
            LessonService lessons = SetupUtils.EnsureComponent<LessonService>(demoRoot);
            SetupUtils.Wire(lessons, "_config", config);
            SetupUtils.Wire(lessons, "_instrument", instrument);
            SetupUtils.Wire(lessons, "_globals", globals);
            SetupUtils.Wire(lessons, "_stand", stand);
            SetupUtils.Wire(lessons, "_cue", cue);

            WarmupService warmup = SetupUtils.EnsureComponent<WarmupService>(demoRoot);
            SetupUtils.Wire(warmup, "_config", config);
            SetupUtils.Wire(warmup, "_instrument", instrument);
            SetupUtils.Wire(warmup, "_anchor", anchor);
            SetupUtils.Wire(warmup, "_globals", globals);
            SetupUtils.Wire(warmup, "_stand", stand);
            SetupUtils.Wire(warmup, "_cue", cue);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
