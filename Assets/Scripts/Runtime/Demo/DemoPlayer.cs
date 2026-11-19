using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Looper;

namespace UayBalam.NeonMarimba.Demo
{
    /// <summary>
    /// Plays a run of notes on the DSP clock (GM-31, GM-32), plain C# and allocation-free after construction, like the
    /// looper's (<see cref="ILoopSink"/>): a whole song, or a lesson's phrase at its own tempo, moved by whole octaves to
    /// fit the marimba. Each <see cref="Tick"/> schedules the notes that fall within [now, now + lookahead] (a note already
    /// past, after a hitch, is dropped) and fires the visuals of those that are due. It ends after the last note has
    /// sounded; <see cref="Stop"/> fires what is due and cancels the rest.
    /// </summary>
    public sealed class DemoPlayer
    {
        readonly double _lookahead;
        readonly double[] _pendingTime;
        readonly int[] _pendingNote;
        readonly int[] _pendingHandle;
        DemoNote[] _notes;
        int _end;
        int _transpose;
        double _secondsPerBeat;
        double _originBeat;
        int _pendingCount;
        int _next;
        double _start;

        /// <param name="capacity">The most notes any run holds (they may all be pending at once).</param>
        public DemoPlayer(int capacity, double lookahead)
        {
            _lookahead = lookahead;
            _pendingTime = new double[capacity];
            _pendingNote = new int[capacity];
            _pendingHandle = new int[capacity];
        }

        /// <summary>A player sized for <paramref name="song"/>.</summary>
        public DemoPlayer(DemoSong song, double lookahead)
            : this(song.Notes.Length, lookahead)
        {
        }

        public bool IsPlaying { get; private set; }

        /// <summary>Notes dropped because their time had passed before they could be scheduled (frame hitches).</summary>
        public int Dropped { get; private set; }

        public int PendingCount => _pendingCount;

        /// <summary>Seconds since the run's first beat (negative during the lead-in).</summary>
        public double Elapsed(double now) => now - _start;

        /// <summary>Starts <paramref name="song"/> from its beat 0 at <paramref name="startTime"/> (DSP seconds).</summary>
        public void Play(DemoSong song, double startTime) => Play(song.Notes, 0, song.Notes.Length, song.Bpm, 0, 0.0, startTime);

        /// <summary>
        /// Starts notes [<paramref name="first"/>, <paramref name="first"/> + <paramref name="count"/>) at
        /// <paramref name="bpm"/>, <paramref name="transpose"/> semitones away, with <paramref name="originBeat"/> sounding at
        /// <paramref name="startTime"/> (DSP seconds).
        /// </summary>
        public void Play(DemoNote[] notes, int first, int count, float bpm, int transpose, double originBeat, double startTime)
        {
            _notes = notes;
            _next = first;
            _end = first + count;
            if (_end > notes.Length) _end = notes.Length;
            if (_end - first > _pendingTime.Length) _end = first + _pendingTime.Length;
            _transpose = transpose;
            _secondsPerBeat = 60.0 / (bpm < 1f ? 1f : bpm);
            _originBeat = originBeat;
            _start = startTime;
            _pendingCount = 0;
            Dropped = 0;
            IsPlaying = _next < _end;
        }

        /// <summary>When note <paramref name="index"/> of the run sounds (DSP seconds).</summary>
        public double TimeOf(int index) => _start + (_notes[index].Beat - _originBeat) * _secondsPerBeat;

        /// <summary>When the run's last note sounds (DSP seconds).</summary>
        public double EndTime => _end > 0 ? TimeOf(_end - 1) : _start;

        public void Tick(double now, ILoopSink sink)
        {
            if (!IsPlaying) return;

            double horizon = now + _lookahead;
            while (_next < _end)
            {
                double time = TimeOf(_next);
                if (time > horizon) break;
                if (time >= now)
                {
                    _pendingTime[_pendingCount] = time;
                    _pendingNote[_pendingCount] = _next;
                    _pendingHandle[_pendingCount] = sink.ScheduleNote(_notes[_next].Midi + _transpose, _notes[_next].Velocity, time);
                    _pendingCount++;
                }
                else
                {
                    Dropped++;
                }

                _next++;
            }

            FireDue(now, sink);
            if (_next >= _end && _pendingCount == 0) IsPlaying = false;
        }

        /// <summary>Fires the visuals already due, cancels the notes not yet sounding, and ends the run.</summary>
        public void Stop(double now, ILoopSink sink)
        {
            if (!IsPlaying) return;

            FireDue(now, sink);
            for (int p = 0; p < _pendingCount; p++) sink.CancelNote(_pendingHandle[p], _pendingTime[p]);
            _pendingCount = 0;
            IsPlaying = false;
        }

        void FireDue(double now, ILoopSink sink)
        {
            // Pending notes are in time order: scheduled in the run's order.
            int fired = 0;
            while (fired < _pendingCount && _pendingTime[fired] <= now)
            {
                DemoNote note = _notes[_pendingNote[fired]];
                sink.NoteDue(note.Midi + _transpose, note.Velocity);
                fired++;
            }

            if (fired == 0) return;

            for (int p = fired; p < _pendingCount; p++)
            {
                _pendingTime[p - fired] = _pendingTime[p];
                _pendingNote[p - fired] = _pendingNote[p];
                _pendingHandle[p - fired] = _pendingHandle[p];
            }

            _pendingCount -= fired;
        }
    }
}
