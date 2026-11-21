using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Dead stroke (GM-08): a head center resting within ±DampContactBand of a bar's hit plane, inside its footprint (or
    /// over a gap narrower than the head, the nearer bar's; GM-05b), slower than DampSpeedMax for DampHoldSeconds damps
    /// that bar once. Re-arms when the head leaves the band.
    /// </summary>
    public sealed class DeadStrokeDetector
    {
        readonly StrikeConfig _config;
        readonly Vector3[] _previous;
        readonly bool[] _hasPrevious;
        readonly int[] _contactBar;
        readonly float[] _contactTime;
        readonly bool[] _fired;
        InstrumentLayout _layout;

        public DeadStrokeDetector(StrikeConfig config, int malletCount = 2)
        {
            _config = config;
            _previous = new Vector3[malletCount];
            _hasPrevious = new bool[malletCount];
            _contactBar = new int[malletCount];
            _contactTime = new float[malletCount];
            _fired = new bool[malletCount];
            for (int m = 0; m < malletCount; m++) _contactBar[m] = -1;
        }

        public void SetLayout(InstrumentLayout layout)
        {
            _layout = layout;
            ResetAll();
        }

        public void ResetAll()
        {
            for (int m = 0; m < _hasPrevious.Length; m++) ResetMallet(m);
        }

        public void ResetMallet(int mallet)
        {
            _hasPrevious[mallet] = false;
            _contactBar[mallet] = -1;
            _contactTime[mallet] = 0f;
            _fired[mallet] = false;
        }

        /// <summary>Feeds one head-center sample. Returns true with the damped bar index once per rest.</summary>
        public bool Step(int mallet, Vector3 p, float dt, out int barIndex)
        {
            barIndex = -1;
            if (_layout == null) return false;

            float speed = _hasPrevious[mallet] && dt > 0f ? (p - _previous[mallet]).magnitude / dt : float.MaxValue;
            _previous[mallet] = p;
            _hasPrevious[mallet] = true;

            int bar = FindContactBar(p);
            if (bar < 0)
            {
                // Out of the band (or off every bar): re-arm.
                _contactBar[mallet] = -1;
                _contactTime[mallet] = 0f;
                _fired[mallet] = false;
                return false;
            }

            if (bar != _contactBar[mallet])
            {
                _contactBar[mallet] = bar;
                _contactTime[mallet] = 0f;
                _fired[mallet] = false;
            }

            if (speed >= _config.DampSpeedMax)
            {
                _contactTime[mallet] = 0f;
                return false;
            }

            _contactTime[mallet] += dt;
            if (_fired[mallet] || _contactTime[mallet] < _config.DampHoldSeconds - 1e-5f) return false;

            _fired[mallet] = true;
            barIndex = bar;
            return true;
        }

        int FindContactBar(Vector3 p)
        {
            for (int r = 0; r < 2; r++)
            {
                var row = (BarRow)r;
                float plane = _layout.RowTopY(row) + _config.HeadRadius;
                if (Mathf.Abs(p.y - plane) > _config.DampContactBand) continue;

                int bar = _layout.FindBarBridged(row, p.x, p.z, _config.FootprintMargin, _config.GapBridge); // GM-05b
                if (bar >= 0) return bar;
            }

            return -1;
        }
    }
}
