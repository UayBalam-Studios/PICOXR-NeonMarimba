using UayBalam.NeonMarimba.Config;

namespace UayBalam.NeonMarimba.Looper
{
    /// <summary>
    /// The looper and metronome together (GM-26, GM-27, GM-34), plain C#: commands go to the <see cref="LoopRecorder"/> with the
    /// metronome's grid (loops snap to it while it's on), and after each command and each frame the
    /// <see cref="LoopPlayer"/> and the <see cref="Metronome"/> schedule what falls in the lookahead window. PLAY restarts
    /// the loop at offset 0 (re-aligning the metronome to the beat the loop was recorded on); a pause cancels every
    /// unheard note and click and shifts the loop and the grid by its length, so playback (or a recording) continues
    /// where it was.
    /// </summary>
    public sealed class LooperEngine
    {
        readonly IDspClock _clock;
        readonly ILoopSink _notes;
        readonly IClickSink _clicks;
        double _pausedAt;

        public LooperEngine(LooperConfig config, IDspClock clock, ILoopSink notes, IClickSink clicks, DrumGroove[] grooves = null)
        {
            _clock = clock;
            _notes = notes;
            _clicks = clicks;
            Recorder = new LoopRecorder(config);
            Player = new LoopPlayer(Recorder, config);
            Metronome = new Metronome(config, grooves);
        }

        public LoopRecorder Recorder { get; }

        public LoopPlayer Player { get; }

        public Metronome Metronome { get; }

        public bool Paused { get; private set; }

        public LoopState State => Recorder.State;

        public double Now => _clock.Now;

        public LoopAction Rec()
        {
            if (Paused) return LoopAction.None;
            double now = _clock.Now;
            LoopState before = Recorder.State;
            if (before == LoopState.Stopped && Recorder.LayerCount < Recorder.MaxLayers) Restart(now);
            LoopAction action = Recorder.Rec(now, Metronome.Grid);
            if (action == LoopAction.Closed) Player.Resync(now);
            if (action == LoopAction.OverdubStarted) Player.ResetLayer(Recorder.LayerCount - 1);
            if (action == LoopAction.OverdubDropped) Player.ResetLayer(Recorder.LayerCount);
            Player.Tick(now, _notes);
            return action;
        }

        public LoopAction TogglePlay()
        {
            if (Paused) return LoopAction.None;
            double now = _clock.Now;
            LoopAction action = Recorder.TogglePlay(now, Metronome.Grid);
            if (action == LoopAction.Stopped) Player.CancelPending(now, _notes);
            if (action == LoopAction.Played) Restart(now);
            Player.Tick(now, _notes);
            return action;
        }

        public LoopAction Undo()
        {
            if (Paused) return LoopAction.None;
            double now = _clock.Now;
            int removed = Recorder.LayerCount - 1;
            LoopAction action = Recorder.Undo();
            if (action == LoopAction.Undone && removed >= 0)
            {
                Player.CancelPending(now, _notes, removed);
                Player.ResetLayer(removed);
            }

            return action;
        }

        public LoopAction Clear()
        {
            if (Paused) return LoopAction.None;
            double now = _clock.Now;
            LoopAction action = Recorder.Clear();
            if (action == LoopAction.Cleared) Player.CancelPending(now, _notes);
            return action;
        }

        /// <summary>A live strike: starts or feeds a recording (loop notes never come back here).</summary>
        public LoopAction OnLiveStrike(int midi, float velocity01)
        {
            if (Paused) return LoopAction.None;
            return Recorder.Strike(_clock.Now, midi, velocity01, Metronome.Grid);
        }

        public void SetMetronome(bool on) => Metronome.SetOn(on, _clock.Now, _clicks);

        public void SetBpm(int bpm) => Metronome.SetBpm(bpm);

        /// <summary>Click (0) or a groove (GM-34): while the metronome plays, it starts at the next bar line.</summary>
        public void SelectBeat(int beat) => Metronome.Select(beat);

        /// <summary>Every frame: closes a recording at its limit, then schedules notes and clicks. Returns Closed then.</summary>
        public LoopAction Tick()
        {
            if (Paused) return LoopAction.None;
            double now = _clock.Now;
            LoopAction action = Recorder.Tick(now, Metronome.Grid);
            if (action == LoopAction.Closed) Player.Resync(now);
            Player.Tick(now, _notes);
            Metronome.Tick(now, _clicks);
            return action;
        }

        public void Pause()
        {
            if (Paused) return;
            Paused = true;
            _pausedAt = _clock.Now;
            Player.CancelPending(_pausedAt, _notes);
            _clicks.CancelClicks();
        }

        public void Resume()
        {
            if (!Paused) return;
            Paused = false;
            double now = _clock.Now;
            double paused = now - _pausedAt;
            Recorder.Rebase(Recorder.LoopStart + paused);
            Metronome.Shift(paused, now);
            Player.Resync(now);
            Player.Tick(now, _notes);
        }

        /// <summary>Offset 0 now; the metronome's grid follows so the loop keeps the beat it was recorded on.</summary>
        void Restart(double now)
        {
            Recorder.Rebase(now);
            if (Recorder.StartBeatInBar >= 0) Metronome.Realign(now, Recorder.StartBeatInBar, now, _clicks);
            Player.Resync(now);
        }
    }
}
