using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Demo;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Persistence;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints; // AllocatingGCMemory()
using Is = UnityEngine.TestTools.Constraints.Is;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// Song lessons, "follow the lights" (GM-32): the how-to card, hear then play, wrong notes waiting, the pause between
    /// phrases, learnt, Hear again, Restart, a pause during a phrase, the octave fit, the focus and the breathing glow, every
    /// shipped lesson played through on Compact, the progress flags, and no allocations.
    /// </summary>
    public class LessonTests
    {
        DemoSong _song;

        /// <summary>Two phrases: C D E | G A G F E.</summary>
        [SetUp]
        public void SetUp()
        {
            _song = ScriptableObject.CreateInstance<DemoSong>();
            _song.Title = "Test";
            _song.Bpm = 120f;
            _song.LessonBpm = 90f;
            int[] tune = { 60, 62, 64, 67, 69, 67, 65, 64 };
            _song.Melody = new DemoNote[tune.Length];
            for (int i = 0; i < tune.Length; i++) _song.Melody[i] = new DemoNote(i, tune[i], 0.75f);
            _song.PhraseStarts = new[] { 0, 3 };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_song);

        static LessonModel Model() => new LessonModel(1.2f);

        /// <summary>Plays the phrase being heard to its end, as the service does once the player has finished.</summary>
        static void Hear(LessonModel lesson)
        {
            Assert.IsTrue(lesson.ConsumeHear(out _, out _), "the phrase is heard first");
            Assert.AreEqual(LessonState.Hearing, lesson.State);
            lesson.HeardDone();
            Assert.AreEqual(LessonState.Playing, lesson.State, "then it's the player's turn");
        }

        [Test]
        public void HowToCard_First_ThenStart()
        {
            LessonModel lesson = Model();
            lesson.Begin(_song, 1, 0, showIntro: true);
            Assert.AreEqual(LessonState.Intro, lesson.State);
            Assert.IsFalse(lesson.ConsumeHear(out _, out _), "nothing plays on the how-to card");
            Assert.AreEqual(-1, lesson.ExpectedMidi);
            lesson.AcceptIntro();
            Assert.IsTrue(lesson.ConsumeHear(out int first, out int count));
            Assert.AreEqual((0, 3), (first, count), "phrase 1 from its first note");

            LessonModel later = Model();
            later.Begin(_song, 1, 0, showIntro: false);
            Assert.AreEqual(LessonState.Hearing, later.State, "later lessons skip the card");
        }

        [Test]
        public void HearThenPlay_RightBarMovesOn_WrongBarJustSounds()
        {
            LessonModel lesson = Model();
            lesson.Begin(_song, 0, 0, false);
            Hear(lesson);
            Assert.AreEqual(60, lesson.ExpectedMidi);
            Assert.AreEqual(62, lesson.AheadMidi(1), "the look-ahead");
            Assert.AreEqual(64, lesson.AheadMidi(2));
            Assert.AreEqual(-1, lesson.AheadMidi(3), "only within the phrase");

            Assert.IsFalse(lesson.OnStrike(72), "another octave is another bar");
            Assert.IsFalse(lesson.OnStrike(61));
            Assert.AreEqual(60, lesson.ExpectedMidi, "nothing is counted against the player: it waits");
            Assert.IsTrue(lesson.OnStrike(60));
            Assert.AreEqual(62, lesson.ExpectedMidi);
            Assert.AreEqual(1, lesson.PlayedInPhrase);
        }

        [Test]
        public void StrikingWhileHearing_CutsThePhraseShort()
        {
            LessonModel lesson = Model();
            lesson.Begin(_song, 0, 0, false);
            Assert.IsTrue(lesson.ConsumeHear(out _, out _));
            Assert.IsFalse(lesson.OnStrike(65), "another bar cuts the phrase");
            Assert.IsTrue(lesson.ConsumeStop(), "the service stops the phrase");
            Assert.AreEqual(LessonState.Playing, lesson.State);
            Assert.AreEqual(60, lesson.ExpectedMidi, "and the first note is still to play");
        }

        [Test]
        public void StrikingTheFirstNoteWhileHearing_Counts()
        {
            // The playtest: joining in on the first note used to leave the cue on that bar, asking for it again.
            LessonModel lesson = Model();
            lesson.Begin(_song, 0, 0, false);
            Assert.IsTrue(lesson.ConsumeHear(out _, out _));
            Assert.IsTrue(lesson.OnStrike(60), "the phrase's first note counts");
            Assert.IsTrue(lesson.ConsumeStop());
            Assert.AreEqual(62, lesson.ExpectedMidi);
        }

        [Test]
        public void RepeatedNotes_TheCueCountsThemDown()
        {
            _song.Melody = new[]
            {
                new DemoNote(0, 60, 0.75f), new DemoNote(1, 60, 0.75f), new DemoNote(2, 60, 0.75f), new DemoNote(3, 65, 0.75f),
                new DemoNote(4, 65, 0.75f), new DemoNote(5, 69, 0.75f),
            };
            _song.PhraseStarts = new[] { 0, 4 };
            LessonModel lesson = Model();
            lesson.Begin(_song, 0, 0, false);
            Assert.AreEqual(0, lesson.RepeatsAhead, "not while hearing");
            Hear(lesson);
            Assert.AreEqual(3, lesson.RepeatsAhead, "×3 on the first bar");
            Assert.IsTrue(lesson.OnStrike(60));
            Assert.AreEqual(2, lesson.RepeatsAhead);
            Assert.IsTrue(lesson.OnStrike(60));
            Assert.IsTrue(lesson.OnStrike(60));
            Assert.AreEqual(1, lesson.RepeatsAhead);
            Assert.IsTrue(lesson.OnStrike(65));
            Assert.AreEqual(LessonState.PhraseDone, lesson.State, "the repeat across the phrase line isn't counted ahead");
        }

        [Test]
        public void RangeChangeMidLesson_MovesTheTune()
        {
            LessonModel lesson = Model();
            lesson.Begin(_song, 0, 0, false);
            Hear(lesson);
            lesson.SetShift(-1);
            Assert.AreEqual(48, lesson.ExpectedMidi);
            Assert.IsTrue(lesson.OnStrike(48));
        }

        [Test]
        public void Fold_BringsEveryNoteOntoTheMarimba()
        {
            Assert.AreEqual(50, LessonCue.Fold(38, 48, 84), "an octave up");
            Assert.AreEqual(74, LessonCue.Fold(98, 48, 84), "two down");
            Assert.AreEqual(60, LessonCue.Fold(60, 48, 84), "inside stays");
            Assert.AreEqual(48, LessonCue.Fold(36, 48, 84));
        }

        [Test]
        public void EverySong_FitsEveryMarimbaSize()
        {
            // The playtest: songs must play on every range the player can choose.
            var config = AssetDatabase.LoadAssetAtPath<DemoConfig>(SetupSongs.DemoConfigPath);
            foreach (DemoSong song in config.Songs)
            {
                song.MelodyRange(out int low, out int high);
                song.NotesRange(out int notesLow, out int notesHigh);
                foreach (RangePreset preset in System.Enum.GetValues(typeof(RangePreset)))
                {
                    int rangeLow = preset.LowMidi(), rangeHigh = preset.HighMidi();
                    int shift = LessonCue.FitShift(low, high, rangeLow, rangeHigh);
                    Assert.GreaterOrEqual(low + 12 * shift, rangeLow, $"{song.Title} lesson on {preset}");
                    Assert.LessOrEqual(high + 12 * shift, rangeHigh, $"{song.Title} lesson on {preset}");

                    int listenShift = LessonCue.FitShift(notesLow, notesHigh, rangeLow, rangeHigh);
                    foreach (DemoNote note in song.Notes)
                    {
                        int played = LessonCue.Fold(note.Midi + 12 * listenShift, rangeLow, rangeHigh);
                        Assert.That(played, NUnit.Framework.Is.InRange(rangeLow, rangeHigh), $"{song.Title} Listen on {preset}");
                    }
                }
            }
        }

        [Test]
        public void PhraseDone_PausesThenHearsTheNext_LearntAfterTheLast()
        {
            LessonModel lesson = Model();
            lesson.Begin(_song, 2, 0, false);
            Hear(lesson);
            foreach (int midi in new[] { 60, 62, 64 }) lesson.OnStrike(midi);
            Assert.AreEqual(LessonState.PhraseDone, lesson.State, "Well played!");
            Assert.AreEqual(-1, lesson.ExpectedMidi, "no cue during the pause");
            lesson.Tick(1.1f);
            Assert.AreEqual(LessonState.PhraseDone, lesson.State);
            lesson.Tick(0.2f);
            Assert.AreEqual(1, lesson.Phrase, "after PhraseDoneSeconds the next phrase");
            Assert.IsTrue(lesson.ConsumeHear(out int first, out int count));
            Assert.AreEqual((3, 5), (first, count));
            lesson.HeardDone();
            foreach (int midi in new[] { 67, 69, 67, 65 }) lesson.OnStrike(midi);
            Assert.IsFalse(lesson.ConsumeLearnt());
            lesson.OnStrike(64);
            Assert.AreEqual(LessonState.Learnt, lesson.State);
            Assert.IsTrue(lesson.ConsumeLearnt(), "once");
            Assert.IsFalse(lesson.ConsumeLearnt());
            Assert.AreEqual(1f, lesson.Progress, 1e-5f);
            Assert.AreEqual(2, lesson.SongIndex);
        }

        [Test]
        public void HearAgain_Restart_End()
        {
            LessonModel lesson = Model();
            lesson.Begin(_song, 0, 0, false);
            Hear(lesson);
            foreach (int midi in new[] { 60, 62, 64 }) lesson.OnStrike(midi);
            lesson.Tick(2f);
            Hear(lesson);
            lesson.OnStrike(67);
            lesson.HearAgain();
            Assert.AreEqual(LessonState.Hearing, lesson.State, "the phrase again");
            Assert.IsTrue(lesson.ConsumeHear(out int first, out _));
            Assert.AreEqual(3, first, "from its start");
            lesson.HeardDone();
            Assert.AreEqual(67, lesson.ExpectedMidi);

            lesson.Restart();
            Assert.IsTrue(lesson.ConsumeHear(out first, out _));
            Assert.AreEqual(0, first, "from the first phrase");
            lesson.End();
            Assert.IsFalse(lesson.IsActive);
            Assert.IsTrue(lesson.ConsumeStop(), "a phrase being heard stops");
        }

        [Test]
        public void PauseDuringAPhrase_StopsIt_ThePlayersTurnOnResume()
        {
            LessonModel lesson = Model();
            lesson.Begin(_song, 0, 0, false);
            Assert.IsTrue(lesson.ConsumeHear(out _, out _));
            lesson.Pause();
            Assert.IsTrue(lesson.ConsumeStop());
            Assert.AreEqual(LessonState.Playing, lesson.State);
            Assert.AreEqual(60, lesson.ExpectedMidi);
        }

        [Test]
        public void OctaveFit_MovesAMelodyIntoTheRange()
        {
            Assert.AreEqual(0, LessonCue.FitShift(55, 76, 48, 84), "fits as written");
            Assert.AreEqual(1, LessonCue.FitShift(40, 60, 48, 84), "an octave up");
            Assert.AreEqual(-1, LessonCue.FitShift(70, 90, 48, 84), "an octave down");
            Assert.AreEqual(0, LessonCue.FitShift(40, 92, 48, 84), "too wide for any move: as written");

            LessonModel lesson = Model();
            lesson.Begin(_song, 0, -1, false);
            Hear(lesson);
            Assert.AreEqual(48, lesson.ExpectedMidi, "the tune is played moved");
            Assert.IsTrue(lesson.OnStrike(48));
        }

        [Test]
        public void Focus_NextLit_LookAheadDimmer_RestDimmed_GlowBreathes()
        {
            var highlight = new float[8];
            LessonCue.FillHighlight(5, new LessonFocus(2, 3, 4, 0.3f), 0.55f, 0f, highlight);
            CollectionAssert.AreEqual(new[] { 0f, 0f, 1f, 0.55f, 0.55f, 1f, 1f, 1f }, highlight, "past the range stays 1");
            LessonCue.FillHighlight(5, new LessonFocus(1, 1, -1, 0.3f), 0.55f, 0.1f, highlight);
            Assert.AreEqual(1f, highlight[1], "the next bar wins over a repeated look-ahead");
            Assert.AreEqual(0.1f, highlight[0]);
            Assert.IsFalse(LessonFocus.None.IsActive);

            float min = float.MaxValue, max = float.MinValue;
            for (float t = 0f; t < 2f; t += 0.01f)
            {
                float glow = LessonCue.Breath(t, 0.18f, 0.55f, 1.1f);
                min = Mathf.Min(min, glow);
                max = Mathf.Max(max, glow);
            }

            Assert.AreEqual(0.18f, min, 0.01f);
            Assert.AreEqual(0.55f, max, 0.01f);
            var config = AssetDatabase.LoadAssetAtPath<DemoConfig>(SetupSongs.DemoConfigPath);
            Assert.LessOrEqual(config.CuePulseHz, 3f, "well within XR-07: a slow breath, not a flash");
            Assert.LessOrEqual(config.CueGlowMax, 1f);
        }

        [Test]
        public void ChipNames_InTheLabelsMode_LettersWhenOff()
        {
            Assert.AreEqual("C", LessonCue.Name(60, NoteLabelMode.Off));
            Assert.AreEqual("F#", LessonCue.Name(66, NoteLabelMode.Letters));
            Assert.AreEqual("Sol", LessonCue.Name(67, NoteLabelMode.Solfege));
        }

        /// <summary>Every shipped lesson can be played through on Compact: each expected bar is on the marimba.</summary>
        [Test]
        public void EveryShippedLesson_PlayedThroughOnCompact()
        {
            var config = AssetDatabase.LoadAssetAtPath<DemoConfig>(SetupSongs.DemoConfigPath);
            var instrument = AssetDatabase.LoadAssetAtPath<InstrumentConfig>("Assets/Config/InstrumentConfig.asset");
            InstrumentLayout compact = InstrumentLayout.Build(instrument, RangePreset.Compact);
            for (int s = 0; s < config.Songs.Length; s++)
            {
                DemoSong song = config.Songs[s];
                song.MelodyRange(out int low, out int high);
                LessonModel lesson = Model();
                lesson.Begin(song, s, LessonCue.FitShift(low, high, compact.LowMidi, compact.HighMidi), false);
                int strikes = 0;
                while (lesson.State != LessonState.Learnt && strikes < 400)
                {
                    if (lesson.ConsumeHear(out _, out _)) lesson.HeardDone();
                    if (lesson.State == LessonState.PhraseDone)
                    {
                        lesson.Tick(2f);
                        continue;
                    }

                    int midi = lesson.ExpectedMidi;
                    Assert.GreaterOrEqual(compact.IndexOfMidi(midi), 0, $"{song.Title}: {midi} is on Compact");
                    Assert.IsTrue(lesson.OnStrike(midi), song.Title);
                    strikes++;
                }

                Assert.AreEqual(LessonState.Learnt, lesson.State, song.Title);
                Assert.AreEqual(song.Melody.Length, strikes, $"{song.Title}: one strike per note");
            }
        }

        [Test]
        public void Progress_LearntIntroHint_SaveAndLoad()
        {
            var progress = new ProgressService(null);
            int changes = 0;
            progress.Changed += () => changes++;
            Assert.IsFalse(progress.IsLearnt(1));
            progress.MarkLearnt(1);
            progress.MarkLearnt(1);
            Assert.IsTrue(progress.IsLearnt(1));
            Assert.IsFalse(progress.IsLearnt(0));
            progress.MarkLessonIntroSeen();
            progress.MarkSongsHintSeen();
            progress.MarkWarmupDone();
            Assert.AreEqual(4, changes, "once each: every change asks for a save");

            var reloaded = new ProgressService(progress.Data.Clone());
            Assert.IsTrue(reloaded.IsLearnt(1) && reloaded.LessonIntroSeen && reloaded.SongsHintSeen && reloaded.WarmupDone);
            var fresh = JsonUtility.FromJson<ProgressData>("{\"TotalNotes\":5}");
            Assert.IsFalse(fresh.WarmupDone || fresh.LessonIntroSeen || fresh.SongsHintSeen, "a save from before loads with the flags off");
            Assert.AreEqual(0, fresh.LearntMask);
        }

        [Test]
        public void Lesson_NoAllocations()
        {
            LessonModel lesson = Model();
            lesson.Begin(_song, 0, 0, false);
            Hear(lesson);
            Assert.That(() =>
            {
                lesson.OnStrike(61);
                lesson.Tick(0.016f);
                _ = lesson.ExpectedMidi + lesson.AheadMidi(1) + lesson.AheadMidi(2);
                lesson.ConsumeHear(out _, out _);
                lesson.ConsumeStop();
            }, Is.Not.AllocatingGCMemory());

            var highlight = new float[64];
            Assert.That(() => LessonCue.FillHighlight(37, new LessonFocus(3, 4, 5, LessonCue.Breath(1f, 0.18f, 0.55f, 1.1f)), 0.55f, 0f, highlight),
                Is.Not.AllocatingGCMemory());
        }
    }
}
