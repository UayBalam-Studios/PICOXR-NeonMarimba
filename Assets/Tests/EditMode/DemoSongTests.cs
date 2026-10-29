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
    /// The demo song (GM-31, the client's request after Phase 16): its playback on the DSP clock, the attract mode, the
    /// arrangement (La Cucaracha, traditional), what its notes count as, and its wiring (the pause menu, Bootstrap).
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

        [Test]
        public void Player_SchedulesAhead_FiresWhenDue_EndsAfterTheLastNote()
        {
            DemoSong song = Song((0f, 60), (1f, 64), (2f, 67));
            var player = new DemoPlayer(song, 0.12);
            var sink = new Sink();
            player.Play(10.0);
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
            player.Play(1.0);
            player.Tick(0.95, sink);
            Assert.AreEqual(2, sink.Scheduled.Count);
            player.Stop(1.02, sink);
            CollectionAssert.AreEqual(new[] { 60 }, sink.Due, "what was due still fires");
            CollectionAssert.AreEqual(new[] { 1 }, sink.Cancelled, "the rest is cancelled");
            Assert.IsFalse(player.IsPlaying);

            player.Play(1.0);
            sink.Scheduled.Clear();
            player.Tick(3.0, sink);
            Assert.AreEqual(2, player.Dropped, "a hitch past two notes drops them");
            Assert.AreEqual(0, sink.Scheduled.Count);

            var quiet = new Sink();
            player.Play(100.0);
            Assert.That(() => { player.Tick(99.9, quiet); }, Is.Not.AllocatingGCMemory());
            Object.DestroyImmediate(song);
        }

        [Test]
        public void Attract_AfterTheIdleTime_OnlyWhenItCan_ResetByAStrike()
        {
            var timer = new AttractTimer(30f);
            for (int i = 0; i < 29; i++) Assert.IsFalse(timer.Tick(1f, true));
            timer.Reset();
            for (int i = 0; i < 29; i++) Assert.IsFalse(timer.Tick(1f, true), "a strike starts the wait again");
            Assert.IsFalse(timer.Tick(0.5f, false), "a pause, a menu or a loop sets it back");
            Assert.AreEqual(0f, timer.Waited);
            for (int i = 0; i < 29; i++) Assert.IsFalse(timer.Tick(1f, true));
            Assert.IsTrue(timer.Tick(1f, true), "30 s in Play without a strike");
            Assert.AreEqual(0f, timer.Waited, "and it starts counting again after");
        }

        [Test]
        public void Song_LaCucaracha_Traditional_InTheCompactRange_AboutSeventyFiveSeconds()
        {
            DemoSong song = AssetDatabase.LoadAssetAtPath<DemoSong>(DemoSongBuilder.SongPath);
            Assert.IsNotNull(song, "built by SetupPhase16");
            Assert.AreEqual("La Cucaracha", song.Title);
            StringAssert.StartsWith("Traditional", song.Credit, "a public-domain folk tune, our arrangement");
            Assert.That(song.LengthSeconds, Is.InRange(65.0, 85.0));
            var seen = new HashSet<(float, int)>();
            for (int i = 0; i < song.Notes.Length; i++)
            {
                DemoNote note = song.Notes[i];
                Assert.That(note.Midi, Is.InRange(RangePreset.Compact.LowMidi(), RangePreset.Compact.HighMidi()), "it shows on every range");
                Assert.That(note.Velocity, Is.InRange(0.05f, 1f));
                if (i > 0) Assert.GreaterOrEqual(note.Beat, song.Notes[i - 1].Beat, "in time order");
                Assert.IsTrue(seen.Add((note.Beat, note.Midi)), $"no bar struck twice at once (beat {note.Beat}, MIDI {note.Midi})");
            }

            var arranged = DemoSongBuilder.Arrange();
            Assert.AreEqual(arranged.Count, song.Notes.Length, "the asset is the builder's output");
        }

        /// <summary>It drives the world like live playing: the Surge fills and fires, not at once but within the song.</summary>
        [Test]
        public void Song_FillsTheSurge()
        {
            DemoSong song = AssetDatabase.LoadAssetAtPath<DemoSong>(DemoSongBuilder.SongPath);
            var config = AssetDatabase.LoadAssetAtPath<ReactiveConfig>("Assets/Config/ReactiveConfig.asset");
            var surge = new SurgeMeter(config);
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

            Assert.GreaterOrEqual(starts.Count, 1, "a Surge during the song");
            Assert.Greater(starts[0], 4 * 4 * song.SecondsPerBeat, "not in the intro: the tune builds to it");
            Debug.Log($"[Demo] Surges at {string.Join(", ", starts.ConvertAll(t => t.ToString("F1")))} s of {song.LengthSeconds:F1} s.");
        }

        [Test]
        public void DemoNotes_DriveTheWorld_ButAreNotThePlayers()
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
        public void Wired_PauseMenuRow_BootstrapService()
        {
            var pause = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/PauseMenu.prefab");
            Assert.IsNotNull(pause);
            var view = new SerializedObject(pause.GetComponent<PauseMenuView>());
            Assert.IsNotNull(view.FindProperty("_demo").objectReferenceValue, "Pause › Play demo song");
            Assert.IsNotNull(pause.transform.Find("Canvas/Menu/Demo"));
            var ui = AssetDatabase.LoadAssetAtPath<UIConfig>("Assets/Config/UIConfig.asset");
            Assert.AreEqual(704f, ui.PauseSize.y, "the menu grew a row");
            Assert.AreEqual(704f, ui.ControlsSize.y);

            Scene scene = EditorSceneManager.OpenScene(SetupPhase0.BootstrapScenePath, OpenSceneMode.Additive);
            try
            {
                DemoService service = null;
                foreach (GameObject root in scene.GetRootGameObjects()) service = service != null ? service : root.GetComponentInChildren<DemoService>(true);
                Assert.IsNotNull(service, "Bootstrap's Demo root");
                var serialized = new SerializedObject(service);
                var config = (DemoConfig)serialized.FindProperty("_config").objectReferenceValue;
                Assert.IsNotNull(config);
                Assert.AreEqual(AssetDatabase.LoadAssetAtPath<DemoSong>(DemoSongBuilder.SongPath), config.Song);
                Assert.AreEqual(30f, config.AttractIdleSeconds, "the attract mode starts after 30 s");
                Assert.IsNotNull(serialized.FindProperty("_voices").objectReferenceValue);
                Assert.IsNotNull(serialized.FindProperty("_instrument").objectReferenceValue);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
