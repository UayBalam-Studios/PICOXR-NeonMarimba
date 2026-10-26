using System;

namespace UayBalam.NeonMarimba.Looper
{
    /// <summary>
    /// One loop layer's events (GM-26): each strike's offset into the loop (s), MIDI note and velocity, in arrays sized
    /// once; strikes past the capacity are dropped. While the first layer records, offsets are raw (from LoopStart, so
    /// they can be negative or past the end until the loop's length is known); <see cref="WrapAll"/> folds them in.
    /// </summary>
    public sealed class LoopLayer
    {
        readonly double[] _offsets;
        readonly int[] _midi;
        readonly float[] _velocity;

        public LoopLayer(int capacity)
        {
            _offsets = new double[capacity];
            _midi = new int[capacity];
            _velocity = new float[capacity];
        }

        public int Count { get; private set; }

        public int Capacity => _offsets.Length;

        public double Offset(int index) => _offsets[index];

        public int Midi(int index) => _midi[index];

        public float Velocity(int index) => _velocity[index];

        /// <summary>Adds an event; false (dropped) when the layer is full.</summary>
        public bool TryAdd(double offset, int midi, float velocity01)
        {
            if (Count >= Capacity) return false;
            _offsets[Count] = offset;
            _midi[Count] = midi;
            _velocity[Count] = velocity01;
            Count++;
            return true;
        }

        /// <summary>Folds every offset into [0, length): offset = offset mod length (GM-26, GM-27's negative offsets).</summary>
        public void WrapAll(double length)
        {
            for (int i = 0; i < Count; i++) _offsets[i] = Wrap(_offsets[i], length);
        }

        public void Clear() => Count = 0;

        /// <summary>t mod length in [0, length), negatives included.</summary>
        public static double Wrap(double t, double length)
        {
            double wrapped = t - length * Math.Floor(t / length);
            return wrapped >= length ? 0.0 : wrapped;
        }
    }
}
