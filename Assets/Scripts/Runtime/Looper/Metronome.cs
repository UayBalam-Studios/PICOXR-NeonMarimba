using UayBalam.NeonMarimba.Config;

namespace UayBalam.NeonMarimba.Looper
{
    /// <summary>Where metronome clicks go: scheduled on the DSP clock (GM-27, AUD-05).</summary>
    public interface IClickSink
    {
        void ScheduleClick(double dspTime, bool accent);

        /// <summary>Stops every click scheduled and not yet heard.</summary>
        void CancelClicks();
    }

    /// <summary>
    /// The metronome (GM-27), plain C#: off by default; 4/4 with the accent on beat 1. Its clicks are scheduled on the DSP
    /// clock within the looper's lookahead window, each beat once. Turning it on puts beat 1 at now + the lookahead; a
    /// BPM change takes effect from the next beat not yet scheduled, keeping the count; <see cref="Realign"/> re-anchors
    /// the grid so a replayed loop keeps the beat it was recorded on, and <see cref="Shift"/> moves it past a pause.
    /// </summary>
    public sealed class Metronome
    {
        readonly double _lookahead;
        readonly int _beatsPerBar;
        BeatGrid _grid;
        long _nextBeat;

        public Metronome(LooperConfig config)
        {
            _lookahead = config.LookaheadSeconds;
            _beatsPerBar = config.BeatsPerBar;
            Bpm = config.BpmDefault;
        }

        public bool IsOn { get; private set; }

        public int Bpm { get; private set; }

        /// <summary>The beat grid loops snap to (<see cref="BeatGrid.Free"/> while off).</summary>
        public BeatGrid Grid => IsOn ? _grid : BeatGrid.Free;

        double BeatSeconds => 60.0 / Bpm;

        /// <summary>Where <paramref name="now"/> falls in the bar (0 = the accent), or −1 while off.</summary>
        public int BeatInBar(double now) => IsOn && now >= _grid.Anchor ? _grid.BeatInBar(_grid.BeatIndexAt(now)) : -1;

        public void SetOn(bool on, double now, IClickSink sink)
        {
            if (on == IsOn) return;
            IsOn = on;
            if (on)
            {
                _grid = new BeatGrid(now + _lookahead, 0, BeatSeconds, _beatsPerBar);
                _nextBeat = 0;
            }
            else
            {
                sink.CancelClicks();
            }
        }

        public void SetBpm(int bpm)
        {
            if (bpm == Bpm || bpm <= 0) return;
            Bpm = bpm;
            if (IsOn) _grid = new BeatGrid(_grid.TimeOf(_nextBeat), _nextBeat, BeatSeconds, _beatsPerBar);
        }

        /// <summary>Schedules the clicks within [now, now + the lookahead].</summary>
        public void Tick(double now, IClickSink sink)
        {
            if (!IsOn) return;
            double horizon = now + _lookahead;
            for (double time = _grid.TimeOf(_nextBeat); time <= horizon; time = _grid.TimeOf(_nextBeat))
            {
                if (time >= now) sink.ScheduleClick(time, _grid.BeatInBar(_nextBeat) == 0);
                _nextBeat++;
            }
        }

        /// <summary>Re-anchors the grid so beat <paramref name="beatInBar"/> falls at <paramref name="time"/> (PLAY).</summary>
        public void Realign(double time, int beatInBar, double now, IClickSink sink)
        {
            if (!IsOn) return;
            sink.CancelClicks();
            _grid = new BeatGrid(time, beatInBar, BeatSeconds, _beatsPerBar);
            _nextBeat = _grid.FirstBeatFrom(now);
        }

        /// <summary>Moves the grid by <paramref name="seconds"/> (after a pause); unheard clicks were cancelled by the pause.</summary>
        public void Shift(double seconds, double now)
        {
            if (!IsOn) return;
            _grid = new BeatGrid(_grid.Anchor + seconds, _grid.AnchorBeat, BeatSeconds, _beatsPerBar);
            _nextBeat = _grid.FirstBeatFrom(now);
        }
    }
}
