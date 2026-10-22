using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>A detected strike, before it becomes a <see cref="StrikeEvent"/>.</summary>
    public struct StrikeHit
    {
        public int BarIndex;
        public float Velocity01;

        /// <summary>Downward speed at the crossing (m/s).</summary>
        public float Speed;
    }

    /// <summary>
    /// Downward plane-crossing strike detection on mallet head centers in instrument space (GM-05 – GM-07). One
    /// instance tracks every mallet; <see cref="Step"/> runs once per frame per mallet and allocates nothing.
    /// </summary>
    public sealed class StrikeDetector
    {
        readonly StrikeConfig _config;
        readonly Vector3[] _previous;
        readonly bool[] _hasPrevious;
        readonly bool[] _armed;
        readonly float[] _rearmY;
        readonly float[] _lastStrikeTime;
        readonly int[] _lockoutBar;
        readonly float[] _lockoutUntil;
        InstrumentLayout _layout;

        public StrikeDetector(StrikeConfig config, int malletCount = 2)
        {
            _config = config;
            _previous = new Vector3[malletCount];
            _hasPrevious = new bool[malletCount];
            _armed = new bool[malletCount];
            _rearmY = new float[malletCount];
            _lastStrikeTime = new float[malletCount];
            _lockoutBar = new int[malletCount];
            _lockoutUntil = new float[malletCount];
            for (int m = 0; m < malletCount; m++)
            {
                _armed[m] = true;
                _lastStrikeTime[m] = float.NegativeInfinity;
                _lockoutBar[m] = -1;
            }
        }

        public InstrumentLayout Layout => _layout;

        /// <summary>Uses a new layout (range change) and resets every mallet's previous sample.</summary>
        public void SetLayout(InstrumentLayout layout)
        {
            _layout = layout;
            ResetAll();
        }

        /// <summary>Forgets every mallet's previous sample (anchor moved, range change, resume).</summary>
        public void ResetAll()
        {
            for (int m = 0; m < _hasPrevious.Length; m++) ResetMallet(m);
        }

        /// <summary>Forgets one mallet's previous sample (tracking lost or regained).</summary>
        public void ResetMallet(int mallet)
        {
            _hasPrevious[mallet] = false;
        }

        public float HitPlaneY(BarRow row) => _layout.RowTopY(row) + _config.HeadRadius;

        /// <summary>
        /// Feeds one head-center sample. Returns true with <paramref name="hit"/> filled when this step strikes a bar.
        /// </summary>
        public bool Step(int mallet, Vector3 p1, float dt, float time, out StrikeHit hit)
        {
            hit = default;
            if (_layout == null) return false;

            if (!_hasPrevious[mallet])
            {
                Store(mallet, p1);
                return false;
            }

            Vector3 p0 = _previous[mallet];
            float maxStep = _config.MaxHeadStep;
            if ((p1 - p0).sqrMagnitude > maxStep * maxStep || dt <= 0f)
            {
                Store(mallet, p1); // tracking glitch: resample
                return false;
            }

            bool struck = false;
            if (TryCross(p0, p1, out int bar, out BarRow row))
            {
                if (bar == _lockoutBar[mallet] && time <= _lockoutUntil[mallet])
                {
                    Disarm(mallet, row); // a predicted strike already played this crossing
                }
                else
                {
                    struck = TryStrike(mallet, bar, row, p0.y - p1.y, dt, time, out hit);
                }
            }
            else if (_config.PredictionSeconds > 0f && _armed[mallet])
            {
                // Phase 8 experiment: also test where the head will be after PredictionSeconds.
                Vector3 predicted = p1 + (p1 - p0) / dt * _config.PredictionSeconds;
                if (TryCross(p1, predicted, out bar, out row) &&
                    TryStrike(mallet, bar, row, p0.y - p1.y, dt, time, out hit))
                {
                    struck = true;
                    _lockoutBar[mallet] = bar;
                    _lockoutUntil[mallet] = time + _config.PredictionSeconds + dt;
                }
            }

            Store(mallet, p1);
            return struck;
        }

        /// <summary>GM-06: v = clamp01((speed − Min) / (Max − Min)) ^ exponent, at least MinVelocity01.</summary>
        public static float Velocity01(float speed, StrikeConfig config)
        {
            float range = Mathf.Max(0.0001f, config.MaxStrikeSpeed - config.MinStrikeSpeed);
            float v = Mathf.Pow(Mathf.Clamp01((speed - config.MinStrikeSpeed) / range), config.VelocityCurveExponent);
            return Mathf.Max(v, config.MinVelocity01);
        }

        bool TryStrike(int mallet, int bar, BarRow row, float drop, float dt, float time, out StrikeHit hit)
        {
            hit = default;
            if (!_armed[mallet]) return false;
            if (time - _lastStrikeTime[mallet] < _config.MinRestrikeInterval) return false;

            float speed = drop / dt;
            if (speed < _config.MinStrikeSpeed) return false;

            Disarm(mallet, row);
            _lastStrikeTime[mallet] = time;
            hit.BarIndex = bar;
            hit.Speed = speed;
            hit.Velocity01 = Velocity01(speed, _config);
            return true;
        }

        void Disarm(int mallet, BarRow row)
        {
            _armed[mallet] = false;
            _rearmY[mallet] = HitPlaneY(row) + _config.RearmHeight;
        }

        /// <summary>
        /// The bar whose hit plane the segment crosses downward inside its footprint. With crossings on both rows the
        /// smaller crossing fraction wins (in overlap regions the raised accidental is crossed first).
        /// </summary>
        bool TryCross(Vector3 p0, Vector3 p1, out int bar, out BarRow row)
        {
            bar = -1;
            row = BarRow.Natural;
            float bestS = float.MaxValue;

            for (int r = 0; r < 2; r++)
            {
                var candidateRow = (BarRow)r;
                float plane = HitPlaneY(candidateRow);
                if (!(p0.y > plane && plane >= p1.y)) continue;

                float s = (p0.y - plane) / (p0.y - p1.y);
                Vector3 c = Vector3.LerpUnclamped(p0, p1, s);
                int found = _layout.FindBar(candidateRow, c.x, c.z, _config.FootprintMargin);
                if (found < 0 || s >= bestS) continue;

                bestS = s;
                bar = found;
                row = candidateRow;
            }

            return bar >= 0;
        }

        void Store(int mallet, Vector3 p)
        {
            _previous[mallet] = p;
            _hasPrevious[mallet] = true;
            if (!_armed[mallet] && p.y > _rearmY[mallet]) _armed[mallet] = true;
        }
    }
}
