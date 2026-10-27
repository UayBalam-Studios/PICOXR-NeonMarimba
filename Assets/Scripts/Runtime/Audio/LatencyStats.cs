namespace UayBalam.NeonMarimba.Audio
{
    /// <summary>
    /// Strike-to-sound bookkeeping for LatencyProbe (AUD-02, Phase 12), plain C#: each live strike's detection frame waits
    /// in a fixed queue until its voice plays; the largest gap in frames is kept. A strike that never plays (no clip) is
    /// dropped once it is <see cref="StaleFrames"/> old. Allocates nothing after construction.
    /// </summary>
    public sealed class LatencyStats
    {
        public const int StaleFrames = 90;

        readonly int[] _pending;
        int _head;
        int _count;

        public LatencyStats(int capacity = 64)
        {
            _pending = new int[capacity];
        }

        /// <summary>Strikes whose voice has played.</summary>
        public int Measured { get; private set; }

        /// <summary>The largest number of frames between a detection and its Play().</summary>
        public int MaxFrames { get; private set; }

        public void Detected(int frame)
        {
            DropStale(frame);
            if (_count == _pending.Length) Dequeue(); // the oldest can't still be waiting
            _pending[(_head + _count) % _pending.Length] = frame;
            _count++;
        }

        public void Played(int frame)
        {
            DropStale(frame);
            if (_count == 0) return;

            int gap = frame - Dequeue();
            if (gap > MaxFrames) MaxFrames = gap;
            Measured++;
        }

        public void Reset()
        {
            _head = _count = 0;
            Measured = MaxFrames = 0;
        }

        void DropStale(int frame)
        {
            while (_count > 0 && frame - _pending[_head] > StaleFrames) Dequeue();
        }

        int Dequeue()
        {
            int frame = _pending[_head];
            _head = (_head + 1) % _pending.Length;
            _count--;
            return frame;
        }
    }
}
