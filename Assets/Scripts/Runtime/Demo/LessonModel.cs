using UayBalam.NeonMarimba.Config;

namespace UayBalam.NeonMarimba.Demo
{
    /// <summary>Where a lesson is (GM-32).</summary>
    public enum LessonState
    {
        Off,

        /// <summary>The how-to card (the first lesson ever).</summary>
        Intro,

        /// <summary>The marimba plays the phrase; striking any bar cuts it short.</summary>
        Hearing,

        /// <summary>The player's turn: the lesson waits on each note.</summary>
        Playing,

        /// <summary>"Well played!", then the next phrase is heard.</summary>
        PhraseDone,

        /// <summary>The learnt card.</summary>
        Learnt,
    }

    /// <summary>
    /// A song lesson, "follow the lights" (GM-32), plain C# and allocation-free: the song's tune phrase by phrase — each
    /// heard first (<see cref="ConsumeHear"/> asks the service to play it), then played back by the player one note at a
    /// time. The right bar moves on; any other bar just sounds and nothing is counted against the player. After a phrase,
    /// a pause and the next one; after the last, the song is learnt. Hear again, Restart and End come from the stand.
    /// </summary>
    public sealed class LessonModel
    {
        readonly float _phraseDoneSeconds;
        DemoSong _song;
        int _shift;
        int _phrase;
        int _note;
        float _timer;
        bool _hearPending;
        bool _stopPending;
        bool _justLearnt;

        public LessonModel(float phraseDoneSeconds)
        {
            _phraseDoneSeconds = phraseDoneSeconds;
        }

        public LessonState State { get; private set; }

        public bool IsActive => State != LessonState.Off;

        /// <summary>The song's index in DemoConfig.Songs.</summary>
        public int SongIndex { get; private set; } = -1;

        public DemoSong Song => _song;

        /// <summary>Octaves the tune is moved to fit the marimba (LessonCue.FitShift).</summary>
        public int Shift => _shift;

        public int Phrase => _phrase;

        public int PhraseCount => _song != null ? _song.PhraseCount : 0;

        public int PhraseFirst => _song.PhraseFirst(_phrase);

        public int PhraseLength => _song.PhraseLength(_phrase);

        /// <summary>The next note's index in the tune.</summary>
        public int NoteIndex => _note;

        /// <summary>Notes of the phrase already played.</summary>
        public int PlayedInPhrase => _note - PhraseFirst;

        /// <summary>How much of the song's tune is played (0..1).</summary>
        public float Progress => _song == null || _song.Melody.Length == 0 ? 0f : (float)_note / _song.Melody.Length;

        /// <summary>The bar to strike now, as MIDI (−1 when there is none).</summary>
        public int ExpectedMidi => State == LessonState.Playing ? MidiAt(_note) : -1;

        /// <summary>The note <paramref name="k"/> after the next one within the phrase, as MIDI (−1 past its end).</summary>
        public int AheadMidi(int k)
        {
            if (State != LessonState.Playing) return -1;
            int index = _note + k;
            return index < PhraseFirst + PhraseLength ? MidiAt(index) : -1;
        }

        /// <summary>Tune note <paramref name="index"/> as played, moved by the octave fit.</summary>
        public int MidiAt(int index) => _song.Melody[index].Midi + 12 * _shift;

        /// <summary>
        /// How many strikes the next bar takes in a row (1 for a single note; 3 for a note played three times), within the
        /// phrase; 0 when it isn't the player's turn. The cue shows "×3" so a repeated note visibly counts down.
        /// </summary>
        public int RepeatsAhead
        {
            get
            {
                if (State != LessonState.Playing) return 0;

                int end = PhraseFirst + PhraseLength;
                int midi = MidiAt(_note);
                int count = 1;
                while (_note + count < end && MidiAt(_note + count) == midi) count++;
                return count;
            }
        }

        /// <summary>The marimba's range changed mid-lesson: the tune moves by <paramref name="shift"/> octaves from now on.</summary>
        public void SetShift(int shift) => _shift = shift;

        /// <summary>Starts a lesson on <paramref name="song"/>, with the how-to card first when <paramref name="showIntro"/>.</summary>
        public void Begin(DemoSong song, int songIndex, int shift, bool showIntro)
        {
            _song = song;
            SongIndex = songIndex;
            _shift = shift;
            _justLearnt = false;
            if (song == null || song.PhraseCount == 0)
            {
                End();
                return;
            }

            if (showIntro)
            {
                _phrase = 0;
                _note = 0;
                _hearPending = false;
                State = LessonState.Intro;
                return;
            }

            StartPhrase(0);
        }

        /// <summary>The how-to card's Start.</summary>
        public void AcceptIntro()
        {
            if (State == LessonState.Intro) StartPhrase(0);
        }

        public void End()
        {
            if (State == LessonState.Hearing) _stopPending = true;
            State = LessonState.Off;
            _hearPending = false;
        }

        /// <summary>Hear again: the phrase again, then play it from its start.</summary>
        public void HearAgain()
        {
            if (State == LessonState.Hearing || State == LessonState.Playing || State == LessonState.PhraseDone) StartPhrase(_phrase);
        }

        /// <summary>Restart (and the learnt card's Play again): from the first phrase.</summary>
        public void Restart()
        {
            if (State != LessonState.Off && State != LessonState.Intro) StartPhrase(0);
        }

        /// <summary>The phrase being heard has finished playing: the player's turn.</summary>
        public void HeardDone()
        {
            if (State == LessonState.Hearing && !_hearPending) State = LessonState.Playing;
        }

        /// <summary>A pause: a phrase being heard stops, and it's the player's turn on resume.</summary>
        public void Pause()
        {
            if (State != LessonState.Hearing) return;
            _stopPending = true;
            _hearPending = false;
            State = LessonState.Playing;
        }

        /// <summary>
        /// The player struck <paramref name="midi"/>. True when it was the right bar and the lesson moved on. While a phrase is
        /// heard, striking any bar cuts it short and it's the player's turn — and when that bar is the phrase's first note, it
        /// counts as played (a player who joins in right away isn't asked for it again).
        /// </summary>
        public bool OnStrike(int midi)
        {
            if (State == LessonState.Hearing)
            {
                _stopPending = true;
                _hearPending = false;
                State = LessonState.Playing;
            }

            if (State != LessonState.Playing || midi != MidiAt(_note)) return false;

            _note++;
            if (_note < PhraseFirst + PhraseLength) return true;

            if (_phrase + 1 >= _song.PhraseCount)
            {
                State = LessonState.Learnt;
                _justLearnt = true;
                return true;
            }

            State = LessonState.PhraseDone;
            _timer = 0f;
            return true;
        }

        public void Tick(float dt)
        {
            if (State != LessonState.PhraseDone) return;

            _timer += dt;
            if (_timer >= _phraseDoneSeconds) StartPhrase(_phrase + 1);
        }

        /// <summary>True once when a phrase should be heard now: its first tune index and its length.</summary>
        public bool ConsumeHear(out int first, out int count)
        {
            first = 0;
            count = 0;
            if (!_hearPending) return false;

            _hearPending = false;
            first = PhraseFirst;
            count = PhraseLength;
            return true;
        }

        /// <summary>True once when a phrase being heard must stop (cut short, a pause, the end).</summary>
        public bool ConsumeStop()
        {
            bool stop = _stopPending;
            _stopPending = false;
            return stop;
        }

        /// <summary>True once after the last phrase is played.</summary>
        public bool ConsumeLearnt()
        {
            bool learnt = _justLearnt;
            _justLearnt = false;
            return learnt;
        }

        void StartPhrase(int phrase)
        {
            if (State == LessonState.Hearing) _stopPending = true;
            _phrase = phrase;
            _note = _song.PhraseFirst(phrase);
            _timer = 0f;
            _hearPending = true;
            State = LessonState.Hearing;
        }
    }
}
