using System;
using UayBalam.NeonMarimba.Config;

namespace UayBalam.NeonMarimba.Looper
{
    /// <summary>The looper's states (GM-26).</summary>
    public enum LoopState
    {
        Empty,
        Armed,
        Recording,
        Playing,
        Overdubbing,
        Stopped,
    }

    /// <summary>What a looper command did, for the notices, haptics and progress it triggers.</summary>
    public enum LoopAction
    {
        None,
        Armed,
        Disarmed,
        RecordingStarted,
        Closed,
        OverdubStarted,
        OverdubCommitted,
        OverdubDropped,
        MaxLayers,
        Undone,
        Cleared,
        Played,
        Stopped,
    }

    /// <summary>
    /// The looper's recording side (GM-26, GM-27), plain C# on the DSP clock (times are passed in). REC arms; the first
    /// live strike starts Recording at its time (LoopStart, the nearest beat with the metronome on); REC closes the loop
    /// (length = now − LoopStart, rounded to whole bars with the metronome, else clamped to Min/MaxLoopSeconds, and
    /// closed on its own at MaxLoopSeconds); REC while Playing overdubs a new layer of the same length, up to MaxLayers.
    /// Every event's offset is (strike time − LoopStart) mod length. LoopStart is the DSP time of offset 0 on the current
    /// timeline: the engine moves it on PLAY and after a pause (<see cref="Rebase"/>).
    ///
    /// Cases GM-26 leaves open: REC while Armed disarms; REC while Stopped overdubs (the engine restarts the loop
    /// first); PLAY/STOP while Recording closes the loop stopped, while Overdubbing commits the layer stopped; an overdub
    /// with no notes is dropped; UNDO while Armed or Recording empties the looper, while Overdubbing drops that layer.
    /// </summary>
    public sealed class LoopRecorder
    {
        readonly LooperConfig _config;
        readonly LoopLayer[] _layers;
        int _layerCount;

        public LoopRecorder(LooperConfig config)
        {
            _config = config;
            _layers = new LoopLayer[config.MaxLayers];
            for (int i = 0; i < _layers.Length; i++) _layers[i] = new LoopLayer(config.MaxEventsPerLayer);
            StartBeatInBar = -1;
        }

        public LoopState State { get; private set; }

        /// <summary>Layers holding notes or recording them (the one being recorded included).</summary>
        public int LayerCount => _layerCount;

        public int MaxLayers => _layers.Length;

        public LoopLayer this[int index] => _layers[index];

        /// <summary>The DSP time of offset 0 on the current timeline.</summary>
        public double LoopStart { get; private set; }

        /// <summary>The loop's length (s); 0 until the first layer closes.</summary>
        public double Length { get; private set; }

        /// <summary>Where offset 0 fell in its bar when the loop was recorded with the metronome (−1 without it).</summary>
        public int StartBeatInBar { get; private set; }

        /// <summary>Bumped on every change of state or layers (not on each new event).</summary>
        public int Version { get; private set; }

        /// <summary>The layer taking notes now (Recording or Overdubbing), −1 otherwise.</summary>
        public int RecordingLayer => State == LoopState.Recording || State == LoopState.Overdubbing ? _layerCount - 1 : -1;

        /// <summary>Seconds into the loop at <paramref name="time"/> (into the recording while the first layer records).</summary>
        public double PhaseAt(double time) => Length > 0.0 ? LoopLayer.Wrap(time - LoopStart, Length) : Math.Max(0.0, time - LoopStart);

        public LoopAction Rec(double now, in BeatGrid grid)
        {
            switch (State)
            {
                case LoopState.Empty:
                    return Change(LoopState.Armed, LoopAction.Armed);
                case LoopState.Armed:
                    return Change(LoopState.Empty, LoopAction.Disarmed);
                case LoopState.Recording:
                    return Close(now, grid);
                case LoopState.Overdubbing:
                    return EndOverdub(LoopState.Playing);
                default: // Playing or Stopped: overdub a new layer.
                    if (_layerCount >= _layers.Length) return LoopAction.MaxLayers;
                    _layers[_layerCount++].Clear();
                    return Change(LoopState.Overdubbing, LoopAction.OverdubStarted);
            }
        }

        /// <summary>A live strike at <paramref name="now"/>: starts or feeds the recording.</summary>
        public LoopAction Strike(double now, int midi, float velocity01, in BeatGrid grid)
        {
            switch (State)
            {
                case LoopState.Armed:
                    if (grid.Active)
                    {
                        long beat = grid.NearestBeatIndex(now);
                        LoopStart = grid.TimeOf(beat);
                        StartBeatInBar = grid.BeatInBar(beat);
                    }
                    else
                    {
                        LoopStart = now;
                        StartBeatInBar = -1;
                    }

                    Length = 0.0;
                    _layers[0].Clear();
                    _layerCount = 1;
                    _layers[0].TryAdd(now - LoopStart, midi, velocity01);
                    return Change(LoopState.Recording, LoopAction.RecordingStarted);
                case LoopState.Recording:
                    _layers[0].TryAdd(now - LoopStart, midi, velocity01);
                    return LoopAction.None;
                case LoopState.Overdubbing:
                    _layers[_layerCount - 1].TryAdd(LoopLayer.Wrap(now - LoopStart, Length), midi, velocity01);
                    return LoopAction.None;
                default:
                    return LoopAction.None;
            }
        }

        /// <summary>Closes the recording on its own at MaxLoopSeconds.</summary>
        public LoopAction Tick(double now, in BeatGrid grid) =>
            State == LoopState.Recording && now - LoopStart >= _config.MaxLoopSeconds ? Close(now, grid) : LoopAction.None;

        /// <summary>PLAY/STOP: Playing ↔ Stopped; a recording or an overdub ends stopped.</summary>
        public LoopAction TogglePlay(double now, in BeatGrid grid)
        {
            switch (State)
            {
                case LoopState.Playing:
                    return Change(LoopState.Stopped, LoopAction.Stopped);
                case LoopState.Stopped:
                    return Change(LoopState.Playing, LoopAction.Played);
                case LoopState.Recording:
                    Close(now, grid);
                    return Change(LoopState.Stopped, LoopAction.Stopped);
                case LoopState.Overdubbing:
                    EndOverdub(LoopState.Stopped);
                    return LoopAction.Stopped;
                default:
                    return LoopAction.None;
            }
        }

        /// <summary>Removes the last layer (or the recording in progress); none left → Empty.</summary>
        public LoopAction Undo()
        {
            switch (State)
            {
                case LoopState.Empty:
                    return LoopAction.None;
                case LoopState.Armed:
                case LoopState.Recording:
                    Reset();
                    return LoopAction.Undone;
                case LoopState.Overdubbing:
                    _layerCount--;
                    return Change(LoopState.Playing, LoopAction.Undone);
                default:
                    _layerCount--;
                    if (_layerCount == 0) Reset();
                    else Version++;
                    return LoopAction.Undone;
            }
        }

        /// <summary>CLEAR: every layer goes, back to Empty.</summary>
        public LoopAction Clear()
        {
            if (State == LoopState.Empty) return LoopAction.None;
            Reset();
            return LoopAction.Cleared;
        }

        /// <summary>Moves offset 0 to <paramref name="loopStart"/> (PLAY restarts the loop; a pause shifts it).</summary>
        public void Rebase(double loopStart) => LoopStart = loopStart;

        LoopAction Close(double now, in BeatGrid grid)
        {
            double raw = now - LoopStart;
            Length = grid.Active ? grid.SnapLength(raw, _config.MaxLoopSeconds)
                : Math.Min(Math.Max(raw, _config.MinLoopSeconds), _config.MaxLoopSeconds);
            _layers[0].WrapAll(Length);
            return Change(LoopState.Playing, LoopAction.Closed);
        }

        LoopAction EndOverdub(LoopState next)
        {
            if (_layers[_layerCount - 1].Count == 0)
            {
                _layerCount--;
                Change(next, LoopAction.OverdubDropped);
                return LoopAction.OverdubDropped;
            }

            return Change(next, LoopAction.OverdubCommitted);
        }

        void Reset()
        {
            _layerCount = 0;
            Length = 0.0;
            StartBeatInBar = -1;
            Change(LoopState.Empty, LoopAction.None);
        }

        LoopAction Change(LoopState state, LoopAction action)
        {
            State = state;
            Version++;
            return action;
        }
    }
}
