using System;
using UayBalam.NeonMarimba.Config;

namespace UayBalam.NeonMarimba.Looper
{
    /// <summary>Where loop notes go: their sound, scheduled on the DSP clock, and their visuals when they sound.</summary>
    public interface ILoopSink
    {
        /// <summary>Schedules a loop note to sound at <paramref name="dspTime"/>; returns a handle for CancelNote (or −1).</summary>
        int ScheduleNote(int midi, float velocity01, double dspTime);

        /// <summary>Cancels a note scheduled for <paramref name="dspTime"/> that hasn't started.</summary>
        void CancelNote(int handle, double dspTime);

        /// <summary>A scheduled loop note is sounding now: its bar lights and the world reacts (FromLoop).</summary>
        void NoteDue(int midi, float velocity01);
    }

    /// <summary>
    /// The looper's playback (GM-26), plain C# and allocation-free. Each event keeps the index k of its next cycle, and
    /// its next occurrence is computed afresh as LoopStart + k × length + offset (in doubles, so nothing drifts). Each
    /// <see cref="Tick"/> schedules the occurrences that fall within [now, now + LookaheadSeconds]: a loop is at least
    /// MinLoopSeconds (1 s) long, more than the window, so an event sounds once per cycle. An occurrence already past
    /// (a frame hitch longer than the window) is dropped. A note's visuals fire when the DSP clock reaches it, from the
    /// queue of notes actually scheduled. A note overdubbed now first replays a cycle later, never on top of its strike.
    /// </summary>
    public sealed class LoopPlayer
    {
        const double Tolerance = 1e-6;

        readonly LoopRecorder _recorder;
        readonly double _lookahead;
        readonly long[][] _cycle;
        readonly int[] _known;

        // Notes scheduled and not yet due: their visuals are pending (unordered; removed by swapping in the last).
        readonly double[] _pendingTime;
        readonly int[] _pendingMidi;
        readonly float[] _pendingVelocity;
        readonly int[] _pendingLayer;
        readonly int[] _pendingHandle;
        int _pendingCount;

        public LoopPlayer(LoopRecorder recorder, LooperConfig config)
        {
            _recorder = recorder;
            _lookahead = config.LookaheadSeconds;
            _cycle = new long[config.MaxLayers][];
            for (int i = 0; i < _cycle.Length; i++) _cycle[i] = new long[config.MaxEventsPerLayer];
            _known = new int[config.MaxLayers];
            int capacity = config.MaxLayers * config.MaxEventsPerLayer;
            _pendingTime = new double[capacity];
            _pendingMidi = new int[capacity];
            _pendingVelocity = new float[capacity];
            _pendingLayer = new int[capacity];
            _pendingHandle = new int[capacity];
        }

        /// <summary>Occurrences dropped because their time had passed before they could be scheduled (frame hitches).</summary>
        public int Dropped { get; private set; }

        public int PendingCount => _pendingCount;

        /// <summary>Schedules what falls within the lookahead window, then fires the visuals that are due.</summary>
        public void Tick(double now, ILoopSink sink)
        {
            LoopState state = _recorder.State;
            if (state == LoopState.Playing || state == LoopState.Overdubbing)
            {
                double length = _recorder.Length;
                double start = _recorder.LoopStart;
                double horizon = now + _lookahead;
                for (int layer = 0; layer < _recorder.LayerCount; layer++)
                {
                    LoopLayer events = _recorder[layer];
                    long[] cycle = _cycle[layer];

                    // Events added since the last tick (an overdub in progress) first replay a cycle after now.
                    for (; _known[layer] < events.Count; _known[layer]++)
                    {
                        int added = _known[layer];
                        cycle[added] = (long)Math.Floor((now - start - events.Offset(added)) / length + Tolerance) + 1;
                    }

                    for (int i = 0; i < events.Count; i++)
                    {
                        double offset = events.Offset(i);
                        double time = start + cycle[i] * length + offset;
                        if (time > horizon) continue;
                        if (time >= now)
                        {
                            int handle = sink.ScheduleNote(events.Midi(i), events.Velocity(i), time);
                            AddPending(time, events.Midi(i), events.Velocity(i), layer, handle);
                            cycle[i]++;
                        }
                        else
                        {
                            Dropped++;
                            cycle[i] = FirstCycleFrom(now, start, length, offset);
                        }
                    }
                }
            }

            FireDue(now, sink);
        }

        /// <summary>
        /// Recomputes every event's next cycle from <paramref name="now"/>, an occurrence exactly at now included (after
        /// the loop closes, PLAY or a resume, so offset 0 sounds on time).
        /// </summary>
        public void Resync(double now)
        {
            double length = _recorder.Length;
            double start = _recorder.LoopStart;
            for (int layer = 0; layer < _cycle.Length; layer++)
            {
                if (layer >= _recorder.LayerCount || length <= 0.0)
                {
                    _known[layer] = 0;
                    continue;
                }

                LoopLayer events = _recorder[layer];
                long[] cycle = _cycle[layer];
                for (int i = 0; i < events.Count; i++) cycle[i] = FirstCycleFrom(now, start, length, events.Offset(i));
                _known[layer] = events.Count;
            }
        }

        /// <summary>Forgets a layer's events (a new layer recording in its place starts from scratch).</summary>
        public void ResetLayer(int layer) => _known[layer] = 0;

        /// <summary>Fires the visuals already due, then cancels the rest of a layer's (or every) pending note.</summary>
        public void CancelPending(double now, ILoopSink sink, int layer = -1)
        {
            FireDue(now, sink);
            for (int p = _pendingCount - 1; p >= 0; p--)
            {
                if (layer >= 0 && _pendingLayer[p] != layer) continue;
                sink.CancelNote(_pendingHandle[p], _pendingTime[p]);
                RemovePending(p);
            }
        }

        void FireDue(double now, ILoopSink sink)
        {
            for (int p = _pendingCount - 1; p >= 0; p--)
            {
                if (_pendingTime[p] > now) continue;
                sink.NoteDue(_pendingMidi[p], _pendingVelocity[p]);
                RemovePending(p);
            }
        }

        static long FirstCycleFrom(double now, double start, double length, double offset) =>
            (long)Math.Ceiling((now - start - offset) / length - Tolerance);

        void AddPending(double time, int midi, float velocity01, int layer, int handle)
        {
            if (_pendingCount >= _pendingTime.Length) return;
            _pendingTime[_pendingCount] = time;
            _pendingMidi[_pendingCount] = midi;
            _pendingVelocity[_pendingCount] = velocity01;
            _pendingLayer[_pendingCount] = layer;
            _pendingHandle[_pendingCount] = handle;
            _pendingCount++;
        }

        void RemovePending(int index)
        {
            int last = --_pendingCount;
            _pendingTime[index] = _pendingTime[last];
            _pendingMidi[index] = _pendingMidi[last];
            _pendingVelocity[index] = _pendingVelocity[last];
            _pendingLayer[index] = _pendingLayer[last];
            _pendingHandle[index] = _pendingHandle[last];
        }
    }
}
