using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Demo;
using UayBalam.NeonMarimba.Editor.Audio;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Looper;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools.Constraints; // AllocatingGCMemory()
using Is = UnityEngine.TestTools.Constraints.Is;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// The songs played hands-free (GM-31, four since GM-32): their playback on the DSP clock (a whole song, or a phrase at
    /// its own tempo, transposed), the attract mode, the arrangements (La Cucaracha, La Golondrina, Sobre las Olas, Jarabe
    /// Tapatío), their lesson tunes, what their notes count as, and the wiring (the pause menu, the Songs panel, Bootstrap).
    /// </summary>
    public class DemoSongTests
    {
        sealed class Sink : ILoopSink
        {
            public readonly List<(int Midi, double Time)> Scheduled = new List<(int, double)>(16);
            public readonly List<int> Due = new List<int>(16);
            public readonly List<int> Cancelled = new List<int>(16);

            public int ScheduleNote(int midi, float velocity01, double dspTime)
            {
                Scheduled.Add((midi, dspTime));
                return Scheduled.Count - 1;
            }

            public void CancelNote(int handle, double dspTime) => Cancelled.Add(handle);

            public void NoteDue(int midi, float velocity01) => Due.Add(midi);
        }

        static DemoSong Song(params (float Beat, int Midi)[] notes)
        {
            var song = ScriptableObject.CreateInstance<DemoSong>();
            song.Bpm = 60f;
            song.Notes = new DemoNote[notes.Length];
            for (int i = 0; i < notes.Length; i++) song.Notes[i] = new DemoNote(notes[i].Beat, notes[i].Midi, 0.8f);
            return song;
        }

        static DemoConfig Config => AssetDatabase.LoadAssetAtPath<DemoConfig>(SetupSongs.DemoConfigPath);

        static IEnumerable<SongArrangement> Arrangements => DemoSongBuilder.Arrangements;

        [Test]
        public void Player_SchedulesAhead_FiresWhenDue_EndsAfterTheLastNote()
        {
            DemoSong song = Song((0f, 60), (1f, 64), (2f, 67));
            var player = new DemoPlayer(song, 0.12);
            var sink = new Sink();
            player.Play(song, 10.0);
            Assert.IsTrue(player.IsPlaying);

            player.Tick(9.9, sink);
            Assert.AreEqual(1, sink.Scheduled.Count, "the first note, 0.1 s ahead");
            Assert.AreEqual(10.0, sink.Scheduled[0].Time, 1e-9);
            Assert.AreEqual(0, sink.Due.Count);
            player.Tick(10.0, sink);
            CollectionAssert.AreEqual(new[] { 60 }, sink.Due, "its bar lights as it sounds");
            player.Tick(10.95, sink);
            Assert.AreEqual(2, sink.Scheduled.Count);
            player.Tick(11.0, sink);
            player.Tick(11.9, sink);
            player.Tick(12.0, sink);
            CollectionAssert.AreEqual(new[] { 60, 64, 67 }, sink.Due);
            Assert.IsFalse(player.IsPlaying, "over after its last note");
            Object.DestroyImmediate(song);
        }

        [Test]
        public void Player_StopCancelsWhatHasntSounded_DropsAfterAHitch_NoAllocations()
        {
            DemoSong song = Song((0f, 60), (0.05f, 62), (5f, 64));
            var player = new DemoPlayer(song, 0.12);
            var sink = new Sink();
            player.Play(song, 1.0);
            player.Tick(0.95, sink);
            Assert.AreEqual(2, sink.Scheduled.Count);
            player.Stop(1.02, sink);
            CollectionAssert.AreEqual(new[] { 60 }, sink.Due, "what was due still fires");
            CollectionAssert.AreEqual(new[] { 1 }, sink.Cancelled, "the rest is cancelled");
            Assert.IsFalse(player.IsPlaying);

            player.Play(song, 1.0);
            sink.Scheduled.Clear();
            player.Tick(3.0, sink);
            Assert.AreEqual(2, player.Dropped, "a hitch past two notes drops them");
            Assert.AreEqual(0, sink.Scheduled.Count);

            var quiet = new Sink();
            player.Play(song, 100.0);
            Assert.That(() => { player.Tick(99.9, quiet); }, Is.Not.AllocatingGCMemory());
            Object.DestroyImmediate(song);
        }

        /// <summary>GM-32: a lesson's phrase plays from its first note, at its own tempo, moved by whole octaves.</summary>
        [Test]
        public void Player_APhrase_FromItsFirstNote_AtItsTempo_Transposed()
        {
            DemoSong song = Song((0f, 60), (4f, 62), (5f, 64), (5.5f, 65), (9f, 67));
            var player = new DemoPlayer(8, 0.12);
            var sink = new Sink();
            player.Play(song.Notes, 1, 3, 120f, 12, song.Notes[1].Beat, 2.0);
            for (double t = 1.9; t < 4.0; t += 0.05) player.Tick(t, sink);
            Assert.AreEqual(3, sink.Scheduled.Count, "notes 1–3 only");
            Assert.AreEqual(2.0, sink.Scheduled[0].Time, 1e-9, "its first note at the start");
            Assert.AreEqual(2.5, sink.Scheduled[1].Time, 1e-9, "a beat later at 120 bpm");
            Assert.AreEqual(2.75, sink.Scheduled[2].Time, 1e-9);
            CollectionAssert.AreEqual(new[] { 74, 76, 77 }, sink.Due, "an octave up");
            Assert.IsFalse(player.IsPlaying);
            Object.DestroyImmediate(song);
        }

        [Test]
        public void Attract_AfterTheIdleTime_OnlyWhenItCan_ResetByAStrike()
        {
            var timer = new AttractTimer(30f);
            for (int i = 0; i < 29; i++) Assert.IsFalse(timer.Tick(1f, true));
            timer.Reset();
            for (int i = 0; i < 29; i++) Assert.IsFalse(timer.Tick(1f, true), "a strike starts the wait again");
            Assert.IsFalse(timer.Tick(0.5f, false), "a pause, a menu, a loop or a lesson sets it back");
            Assert.AreEqual(0f, timer.Waited);
            for (int i = 0; i < 29; i++) Assert.IsFalse(timer.Tick(1f, true));
            Assert.IsTrue(timer.Tick(1f, true), "30 s in Play without a strike");
            Assert.AreEqual(0f, timer.Waited, "and it starts counting again after");
        }

        [Test]
        public void Songs_FourInPanelOrder_PublicDomain_ByTheBuilder()
        {
            DemoConfig config = Config;
            Assert.IsNotNull(config, "built by SetupSongs");
            string[] titles = { "La Cucaracha", "La Golondrina", "Sobre las Olas", "Jarabe Tapatío" };
            Assert.AreEqual(titles.Length, config.Songs.Length);
            int i = 0;
            foreach (SongArrangement arrangement in Arrangements)
            {
                DemoSong song = config.Songs[i];
                Assert.AreEqual(titles[i], song.Title);
                Assert.AreEqual(AssetDatabase.LoadAssetAtPath<DemoSong>(DemoSongBuilder.SongPath(arrangement)), song, "Song_<Name>.asset");
                StringAssert.EndsWith("arranged for marimba by Uay Balam Studios", song.Credit, "our arrangement");
                Assert.AreEqual(arrangement.Arrange().Count, song.Notes.Length, "the asset is the builder's output");
                i++;
            }

            Assert.IsNull(AssetDatabase.LoadAssetAtPath<DemoSong>(DemoSongBuilder.LegacySongPath), "GM-31's DemoSong.asset became Song_LaCucaracha.asset");
            StringAssert.StartsWith("Traditional", config.Songs[0].Credit);
            StringAssert.StartsWith("Narciso Serradell", config.Songs[1].Credit);
            StringAssert.StartsWith("Juventino Rosas", config.Songs[2].Credit);
            StringAssert.StartsWith("Traditional", config.Songs[3].Credit);
        }

        /// <summary>Every song in C3–C6 (so it shows on every range), in time order, no bar struck twice at once, about as long as the PRD says.</summary>
        [Test]
        public void Songs_InTheCompactRange_InTimeOrder_AsLongAsThePrdSays()
        {
            double[] lengths = { 75.0, 66.0, 75.0, 54.0 };
            DemoConfig config = Config;
            for (int s = 0; s < config.Songs.Length; s++)
            {
                DemoSong song = config.Songs[s];
                Assert.That(song.LengthSeconds, Is.InRange(lengths[s] - 12.0, lengths[s] + 8.0), $"{song.Title}: {song.LengthSeconds:F1} s");
                var seen = new HashSet<(float, int)>();
                for (int i = 0; i < song.Notes.Length; i++)
                {
                    DemoNote note = song.Notes[i];
                    Assert.That(note.Midi, Is.InRange(RangePreset.Compact.LowMidi(), RangePreset.Compact.HighMidi()), $"{song.Title}: it shows on every range");
                    Assert.That(note.Velocity, Is.InRange(0.05f, 1f));
                    if (i > 0) Assert.GreaterOrEqual(note.Beat, song.Notes[i - 1].Beat, $"{song.Title}: in time order");
                    Assert.IsTrue(seen.Add((note.Beat, note.Midi)), $"{song.Title}: no bar struck twice at once (beat {note.Beat}, MIDI {note.Midi})");
                }
            }
        }

        /// <summary>GM-32: each lesson tune is the melody alone, one note at a time, in four to six phrases of 5–20 notes.</summary>
        [Test]
        public void LessonTunes_OneNoteAtATime_InPhrases_InTheCompactRange()
        {
            foreach (DemoSong song in Config.Songs)
            {
                Assert.Greater(song.LessonBpm, 0f, song.Title);
                Assert.Less(song.LessonBpm, song.Bpm, $"{song.Title}: a lesson plays its phrases slower");
                Assert.That(song.PhraseCount, Is.InRange(4, 6), song.Title);
                Assert.AreEqual(0, song.PhraseStarts[0], $"{song.Title}: from its pickup");
                for (int p = 0; p < song.PhraseCount; p++)
                {
                    Assert.That(song.PhraseLength(p), Is.InRange(5, 20), $"{song.Title}: phrase {p + 1}");
                    if (p > 0) Assert.Greater(song.PhraseStarts[p], song.PhraseStarts[p - 1]);
                }

                for (int i = 0; i < song.Melody.Length; i++)
                {
                    Assert.That(song.Melody[i].Midi, Is.InRange(RangePreset.Compact.LowMidi(), RangePreset.Compact.HighMidi()), song.Title);
                    if (i > 0) Assert.Greater(song.Melody[i].Beat, song.Melody[i - 1].Beat, $"{song.Title}: one note at a time");
                }

                song.MelodyRange(out int low, out int high);
                Assert.AreEqual(0, LessonCue.FitShift(low, high, RangePreset.Compact.LowMidi(), RangePreset.Compact.HighMidi()),
                    $"{song.Title}: fits Compact as written");
            }
        }

        /// <summary>Each song drives the world like live playing: the Surge fills and fires, not in its intro but within the song.</summary>
        [Test]
        public void Songs_FillTheSurge_AfterTheirIntro()
        {
            var reactive = AssetDatabase.LoadAssetAtPath<ReactiveConfig>("Assets/Config/ReactiveConfig.asset");
            int s = 0;
            foreach (SongArrangement arrangement in Arrangements)
            {
                DemoSong song = Config.Songs[s++];
                var surge = new SurgeMeter(reactive);
                var starts = new List<double>();
                double now = 0.0;
                surge.SurgeStarted += () => starts.Add(now);
                const float dt = 1f / 72f;
                int next = 0;
                while (now < song.LengthSeconds + 1.0)
                {
                    while (next < song.Notes.Length && song.TimeOf(next) <= now)
                    {
                        surge.AddStrike(song.Notes[next].Velocity, false);
                        next++;
                    }

                    surge.Tick(dt);
                    now += dt;
                }

                Debug.Log($"[Songs] {song.Title}: Surges at {string.Join(", ", starts.ConvertAll(t => t.ToString("F1")))} s of {song.LengthSeconds:F1} s.");
                Assert.GreaterOrEqual(starts.Count, 1, $"{song.Title}: a Surge during the song");
                Assert.Greater(starts[0], arrangement.IntroBeats * song.SecondsPerBeat, $"{song.Title}: not in the intro: the tune builds to it");
            }
        }

        [Test]
        public void SongNotes_DriveTheWorld_ButAreNotThePlayers()
        {
            var demo = new StrikeEvent(60, 0, 0.8f, Hand.Right, Vector3.zero, 0f, fromDemo: true);
            var loop = new StrikeEvent(60, 0, 0.8f, Hand.Right, Vector3.zero, 0f, true);
            var live = new StrikeEvent(60, 0, 0.8f, Hand.Right, Vector3.zero, 0f);
            Assert.IsFalse(demo.IsPlayer, "no haptics, flash, recording or note count; a player's strike stops it");
            Assert.IsFalse(demo.FromLoop, "the world takes it as live playing, the Surge included");
            Assert.IsFalse(loop.IsPlayer);
            Assert.IsTrue(live.IsPlayer);
        }

        [Test]
        public void Wired_PauseSongsRow_SongsPanel_BootstrapServices()
        {
            var pause = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/PauseMenu.prefab");
            Assert.IsNotNull(pause);
            var view = new SerializedObject(pause.GetComponent<PauseMenuView>());
            Assert.IsNotNull(view.FindProperty("_songs").objectReferenceValue, "Pause › Songs");
            Assert.IsNotNull(pause.transform.Find("Canvas/Menu/Songs"));
            Assert.IsNull(pause.transform.Find("Canvas/Menu/Demo"), "GM-31's Play demo song row is gone");
            var ui = AssetDatabase.LoadAssetAtPath<UIConfig>("Assets/Config/UIConfig.asset");
            Assert.AreEqual(704f, ui.PauseSize.y, "the songs' row");
            Assert.AreEqual(704f, ui.ControlsSize.y);

            Scene scene = EditorSceneManager.OpenScene(SetupPhase0.BootstrapScenePath, OpenSceneMode.Additive);
            try
            {
                DemoService service = null;
                LessonService lessons = null;
                WarmupService warmup = null;
                PanelRouter router = null;
                NoticeView notice = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    service = service != null ? service : root.GetComponentInChildren<DemoService>(true);
                    lessons = lessons != null ? lessons : root.GetComponentInChildren<LessonService>(true);
                    warmup = warmup != null ? warmup : root.GetComponentInChildren<WarmupService>(true);
                    router = router != null ? router : root.GetComponentInChildren<PanelRouter>(true);
                    notice = notice != null ? notice : root.GetComponentInChildren<NoticeView>(true);
                }

                Assert.IsNotNull(service, "Bootstrap's Demo root");
                var serialized = new SerializedObject(service);
                var config = (DemoConfig)serialized.FindProperty("_config").objectReferenceValue;
                Assert.AreEqual(Config, config);
                Assert.AreEqual(30f, config.AttractIdleSeconds, "the attract mode starts after 30 s");
                Assert.IsNotNull(serialized.FindProperty("_voices").objectReferenceValue);
                Assert.IsNotNull(serialized.FindProperty("_instrument").objectReferenceValue);

                foreach (MonoBehaviour behaviour in new MonoBehaviour[] { lessons, warmup })
                {
                    Assert.IsNotNull(behaviour, "the LessonService and WarmupService beside the DemoService");
                    Assert.AreEqual(service.gameObject, behaviour.gameObject);
                    var fields = new SerializedObject(behaviour).GetIterator();
                    while (fields.NextVisible(true))
                    {
                        if (fields.propertyType == SerializedPropertyType.ObjectReference && fields.name != "m_Script")
                        {
                            Assert.IsNotNull(fields.objectReferenceValue, $"{behaviour.GetType().Name}.{fields.propertyPath}");
                        }
                    }
                }

                Assert.IsNotNull(new SerializedObject(router).FindProperty("_songs").objectReferenceValue, "the router opens the Songs panel");
                Assert.AreEqual(config, new SerializedObject(notice).FindProperty("_demo").objectReferenceValue, "the songs' notices");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
