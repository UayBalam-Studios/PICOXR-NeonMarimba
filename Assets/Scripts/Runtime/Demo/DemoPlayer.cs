using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Looper;

namespace UayBalam.NeonMarimba.Demo
{
    /// <summary>
    /// The demo song's playback (GM-31), plain C# and allocation-free after construction, on the DSP clock like the
    /// looper's (<see cref="ILoopSink"/>): each <see cref="Tick"/> schedules the notes that fall within [now, now +
    /// lookahead] (a note already past, after a hitch, is dropped) and fires the visuals of those that are due. It ends
    /// after the last note has sounded; <see cref="Stop"/> fires what is due and cancels the rest.
    /// </summary>
    public sealed class DemoPlayer
    {
        readonly DemoSong _song;
        readonly double _lookahead;
        readonly double[] _pendingTime;
        readonly int[] _pendingNote;
        readonly int[] _pendingHandle;
        int _pendingCount;
        int _next;
        double _start;

        public DemoPlayer(DemoSong song, double lookahead)
        {
            _song = song;
            _lookahead = lookahead;
            int capacity = song.Notes.Length;
            _pendingTime = new double[capacity];
            _pendingNote = new int[capacity];
            _pendingHandle = new int[capacity];
        }

        public bool IsPlaying { get; private set; }

        /// <summary>Notes dropped because their time had passed before they could be scheduled (frame hitches).</summary>
        public int Dropped { get; private set; }

        public int PendingCount => _pendingCount;

        /// <summary>Seconds since the song's first beat (negative during the lead-in).</summary>
        public double Elapsed(double now) => now - _start;

        /// <summary>Starts the song: its first beat at <paramref name="startTime"/> (DSP seconds).</summary>
        public void Play(double startTime)
        {
            _start = startTime;
            _next = 0;
            _pendingCount = 0;
            Dropped = 0;
            IsPlaying = _song.Notes.Length > 0;
        }

        public void Tick(double now, ILoopSink sink)
        {
            if (!IsPlaying) return;

            double horizon = now + _lookahead;
            DemoNote[] notes = _song.Notes;
            while (_next < notes.Length)
            {
                double time = _start + _song.TimeOf(_next);
                if (time > horizon) break;
                if (time >= now)
                {
                    _pendingTime[_pendingCount] = time;
                    _pendingNote[_pendingCount] = _next;
                    _pendingHandle[_pendingCount] = sink.ScheduleNote(notes[_next].Midi, notes[_next].Velocity, time);
                    _pendingCount++;
                }
                else
                {
                    Dropped++;
                }

                _next++;
            }

            FireDue(now, sink);
            if (_next >= notes.Length && _pendingCount == 0) IsPlaying = false;
        }

        /// <summary>Fires the visuals already due, cancels the notes not yet sounding, and ends the song.</summary>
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
            // Pending notes are in time order: scheduled in the song's order.
            int fired = 0;
            while (fired < _pendingCount && _pendingTime[fired] <= now)
            {
                DemoNote note = _song.Notes[_pendingNote[fired]];
                sink.NoteDue(note.Midi, note.Velocity);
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
