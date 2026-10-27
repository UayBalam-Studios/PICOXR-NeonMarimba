namespace UayBalam.NeonMarimba.Core
{
    /// <summary>
    /// Frame-time statistics over fixed intervals (PERF-01's development logging, Phase 12), plain C#: feed every frame's
    /// duration; when an interval completes, its average, longest frame and frames over budget are ready to read until
    /// the next one starts. Allocates nothing.
    /// </summary>
    public sealed class FrameStats
    {
        readonly float _interval;
        float _elapsed;
        float _sum;
        float _max;
        int _frames;
        int _over;

        public FrameStats(float intervalSeconds, float budgetSeconds)
        {
            _interval = intervalSeconds > 0f ? intervalSeconds : 10f;
            BudgetSeconds = budgetSeconds;
        }

        /// <summary>A frame longer than this (plus a 1 ms margin) counts as over budget: 1 / the display rate.</summary>
        public float BudgetSeconds { get; set; }

        public float AverageMs { get; private set; }
        public float MaxMs { get; private set; }
        public int Frames { get; private set; }
        public int OverBudget { get; private set; }

        /// <summary>Adds one frame of <paramref name="dt"/> seconds; true when it completed an interval.</summary>
        public bool Add(float dt)
        {
            _elapsed += dt;
            _sum += dt;
            _frames++;
            if (dt > _max) _max = dt;
            if (dt > BudgetSeconds + 0.001f) _over++;
            if (_elapsed < _interval) return false;

            AverageMs = _sum / _frames * 1000f;
            MaxMs = _max * 1000f;
            Frames = _frames;
            OverBudget = _over;
            _elapsed = _sum = _max = 0f;
            _frames = _over = 0;
            return true;
        }
    }
}
