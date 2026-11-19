using UayBalam.NeonMarimba.Config;

namespace UayBalam.NeonMarimba.Looper
{
    /// <summary>Where metronome clicks and drum hits go: scheduled on the DSP clock (GM-27, GM-34, AUD-05).</summary>
    public interface IClickSink
    {
        void ScheduleClick(double dspTime, bool accent);

        /// <summary>A drum loop's hit (GM-34).</summary>
        void ScheduleHit(double dspTime, DrumVoice voice, float velocity01);

        /// <summary>Stops every click and hit scheduled and not yet heard.</summary>
        void CancelClicks();
    }

    /// <summary>
    /// The metronome (GM-27) and its drum loops (GM-34), plain C#: off by default. Its beat is <see cref="Click"/> (4/4,
    /// the accent on beat 1) or one of the grooves, whose bars set the grid loops snap to (3 beats for a vals, 2 dotted
    /// quarters for a son). Clicks and hits are scheduled on the DSP clock within the looper's lookahead window, each
    /// step once. Turning it on puts beat 1 at now + the lookahead; choosing another beat while it plays takes effect at
    /// the next bar line; a BPM change takes effect from the next beat not yet scheduled, keeping the count;
    /// <see cref="Realign"/> re-anchors the grid so a replayed loop keeps the beat it was recorded on, and
    /// <see cref="Shift"/> moves it past a pause. Allocates nothing after construction.
    /// </summary>
    public sealed class Metronome
    {
        /// <summary>The plain click (beat 0 of <see cref="Selected"/>); beat k + 1 is groove k.</summary>
        public const int Click = 0;

        readonly double _lookahead;
        readonly int _clickBeatsPerBar;
        readonly GroovePattern[] _grooves;
        BeatGrid _grid;
        long _nextBeat;
        int _nextSub;
        int _playing;

        public Metronome(LooperConfig config, DrumGroove[] grooves = null)
        {
            _lookahead = config.LookaheadSeconds;
            _clickBeatsPerBar = config.BeatsPerBar;
            Bpm = config.BpmDefault;
            int count = grooves?.Length ?? 0;
            _grooves = new GroovePattern[count];
            for (int i = 0; i < count; i++) _grooves[i] = grooves[i] != null ? new GroovePattern(grooves[i]) : null;
        }

        public bool IsOn { get; private set; }

        public int Bpm { get; private set; }

        /// <summary>The beats there are to choose: Click and each groove.</summary>
        public int BeatChoices => 1 + _grooves.Length;

        /// <summary>The beat chosen (it plays from the next bar line if another one is playing).</summary>
        public int Selected { get; private set; }

        /// <summary>The beat playing (the chosen one while off).</summary>
        public int Playing => IsOn ? _playing : Selected;

        /// <summary>The beats in a bar of what plays (or will, while off).</summary>
        public int BeatsPerBar => BarBeats(Playing);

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
                _playing = Selected;
                _grid = new BeatGrid(now + _lookahead, 0, BeatSeconds, BarBeats(_playing));
                _nextBeat = 0;
                _nextSub = 0;
            }
            else
            {
                sink.CancelClicks();
            }
        }

        /// <summary>Chooses Click (0) or groove <paramref name="beat"/> − 1: while on, it starts at the next bar line.</summary>
        public void Select(int beat)
        {
            if (beat < 0 || beat >= BeatChoices || (beat > Click && _grooves[beat - 1] == null)) return;
            Selected = beat;
        }

        /// <summary>The next step not yet scheduled keeps its time; the steps after it follow the new tempo.</summary>
        public void SetBpm(int bpm)
        {
            if (bpm == Bpm || bpm <= 0) return;
            int steps = Groove(_playing)?.StepsPerBeat ?? 1;
            double next = _grid.TimeOf(_nextBeat) + _nextSub * (_grid.BeatSeconds / steps);
            Bpm = bpm;
            if (IsOn) _grid = new BeatGrid(next - _nextSub * (BeatSeconds / steps), _nextBeat, BeatSeconds, _grid.BeatsPerBar);
        }

        /// <summary>Schedules the clicks or hits within [now, now + the lookahead].</summary>
        public void Tick(double now, IClickSink sink)
        {
            if (!IsOn) return;
            double horizon = now + _lookahead;
            while (true)
            {
                if (_nextSub == 0 && Selected != _playing && _grid.BeatInBar(_nextBeat) == 0) Switch(_grid.TimeOf(_nextBeat), 0);

                GroovePattern groove = Groove(_playing);
                int steps = groove?.StepsPerBeat ?? 1;
                double time = _grid.TimeOf(_nextBeat) + _nextSub * (_grid.BeatSeconds / steps);
                if (time > horizon) return;

                if (time >= now)
                {
                    if (groove == null)
                    {
                        sink.ScheduleClick(time, _grid.BeatInBar(_nextBeat) == 0);
                    }
                    else
                    {
                        int step = groove.StepAt(_nextBeat, _nextSub);
                        for (int hit = groove.First(step); hit < groove.End(step); hit++)
                        {
                            sink.ScheduleHit(time, groove.Voice(hit), groove.Velocity(hit));
                        }
                    }
                }

                if (++_nextSub >= steps)
                {
                    _nextSub = 0;
                    _nextBeat++;
                }
            }
        }

        /// <summary>Re-anchors the grid so beat <paramref name="beatInBar"/> falls at <paramref name="time"/> (PLAY).</summary>
        public void Realign(double time, int beatInBar, double now, IClickSink sink)
        {
            if (!IsOn) return;
            sink.CancelClicks();
            _playing = Selected;
            int beats = BarBeats(_playing);
            _grid = new BeatGrid(time, ((beatInBar % beats) + beats) % beats, BeatSeconds, beats);
            _nextBeat = _grid.FirstBeatFrom(now);
            _nextSub = 0;
        }

        /// <summary>Moves the grid by <paramref name="seconds"/> (after a pause); unheard clicks were cancelled by the pause.</summary>
        public void Shift(double seconds, double now)
        {
            if (!IsOn) return;
            _grid = new BeatGrid(_grid.Anchor + seconds, _grid.AnchorBeat, BeatSeconds, _grid.BeatsPerBar);
            _nextBeat = _grid.FirstBeatFrom(now);
            _nextSub = 0;
        }

        /// <summary>The bar line at <paramref name="time"/> starts the chosen beat.</summary>
        void Switch(double time, long beat)
        {
            _playing = Selected;
            _grid = new BeatGrid(time, beat, BeatSeconds, BarBeats(_playing));
            _nextBeat = beat;
            _nextSub = 0;
        }

        GroovePattern Groove(int beat) => beat > Click && beat <= _grooves.Length ? _grooves[beat - 1] : null;

        int BarBeats(int beat) => Groove(beat)?.BeatsPerBar ?? _clickBeatsPerBar;
    }
}
