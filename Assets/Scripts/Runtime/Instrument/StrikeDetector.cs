using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>A detected strike, before it becomes a <see cref="StrikeEvent"/>.</summary>
    public struct StrikeHit
    {
        public int BarIndex;
        public float Velocity01;

        /// <summary>Downward speed at the crossing, or the speed along the bars for a slide (m/s).</summary>
        public float Speed;

        /// <summary>GM-05b: the head slid onto the bar instead of coming down on it.</summary>
        public bool Dragged;
    }

    /// <summary>
    /// Downward plane-crossing strike detection on mallet head centers in instrument space (GM-05 – GM-07), and slides
    /// (GM-05b): while its grip is held (<see cref="SetGrip"/>), a head that stays at bar level and slides onto another
    /// bar sounds that bar, as a mallet dragged across a real marimba does. The force of the strike that began the slide
    /// carries into it and fades bar by bar (DragDecay), and once begun the slide holds down to SlideHoldDepth, through a
    /// hard hit's follow-through; without the grip a mallet only strikes, and each strike's force is its own note's. One instance tracks every mallet; <see cref="Step"/> runs once per frame per mallet and
    /// allocates nothing.
    /// </summary>
    public sealed class StrikeDetector
    {
        const float NoChain = -1f;

        readonly StrikeConfig _config;
        readonly Vector3[] _previous;
        readonly bool[] _hasPrevious;
        readonly bool[] _armed;
        readonly float[] _rearmY;
        readonly float[] _lastStrikeTime;
        readonly int[] _lockoutBar;
        readonly float[] _lockoutUntil;
        readonly int[] _slideBar;
        readonly bool[] _grip;
        readonly float[] _chainVelocity;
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
            _slideBar = new int[malletCount];
            _grip = new bool[malletCount];
            _chainVelocity = new float[malletCount];
            for (int m = 0; m < malletCount; m++)
            {
                _armed[m] = true;
                _lastStrikeTime[m] = float.NegativeInfinity;
                _lockoutBar[m] = -1;
                _slideBar[m] = -1;
                _chainVelocity[m] = NoChain;
            }
        }

        /// <summary>
        /// GM-05b: whether the mallet's grip is held, sampled before each <see cref="Step"/>. Only a held grip slides;
        /// letting go ends the slide, and the next one starts afresh.
        /// </summary>
        public void SetGrip(int mallet, bool held)
        {
            if (!held) _chainVelocity[mallet] = NoChain;
            _grip[mallet] = held;
        }

        public bool GripHeld(int mallet) => _grip[mallet];

        /// <summary>
        /// GM-05b (2026-11-24): the grip as the controller reports it. Held while its grip button reports pressed, or
        /// once the grip's travel reaches GripHoldValue, until it eases back under GripReleaseValue: the PICO grip button
        /// alone missed grips held lightly. Calls <see cref="SetGrip"/>.
        /// </summary>
        public void SampleGrip(int mallet, bool buttonPressed, float value)
        {
            float threshold = _grip[mallet] ? _config.GripReleaseValue : _config.GripHoldValue;
            SetGrip(mallet, buttonPressed || value >= threshold);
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
            _slideBar[mallet] = -1;
            _chainVelocity[mallet] = NoChain;
        }

        public float HitPlaneY(BarRow row) => _layout.RowTopY(row) + _config.HeadRadius;

        /// <summary>
        /// Feeds one head-center sample. Returns true with <paramref name="hit"/> filled when this step strikes a bar or
        /// slides onto one.
        /// </summary>
        public bool Step(int mallet, Vector3 p1, float dt, float time, out StrikeHit hit)
        {
            hit = default;
            if (_layout == null) return false;

            float depth = SlideDepth(mallet);
            int contact = ContactBar(p1, depth, out BarRow contactRow);
            if (!_hasPrevious[mallet])
            {
                Store(mallet, p1, contact);
                return false;
            }

            Vector3 p0 = _previous[mallet];
            float maxStep = _config.MaxHeadStep;
            if ((p1 - p0).sqrMagnitude > maxStep * maxStep || dt <= 0f)
            {
                Store(mallet, p1, contact); // tracking glitch: resample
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

            bool deferred = false;
            if (!struck) struck = TrySlide(mallet, p0, p1, contact, contactRow, depth, dt, time, out hit, out deferred);

            // A bar the head reached in a stroke's follow-through isn't taken as passed: it sounds once the head moves
            // along it (2026-11-24; it was skipped, so a slide begun with a hard hit lost its first bars).
            Store(mallet, p1, deferred ? -1 : contact);
            return struck;
        }

        /// <summary>GM-06: v = clamp01((speed − Min) / (Max − Min)) ^ exponent, at least MinVelocity01.</summary>
        public static float Velocity01(float speed, StrikeConfig config)
        {
            float range = Mathf.Max(0.0001f, config.MaxStrikeSpeed - config.MinStrikeSpeed);
            float v = Mathf.Pow(Mathf.Clamp01((speed - config.MinStrikeSpeed) / range), config.VelocityCurveExponent);
            return Mathf.Max(v, config.MinVelocity01);
        }

        /// <summary>
        /// GM-05b: the first note of a slide that wasn't struck first (the grip held with the head already at bar level),
        /// from its speed along the bars: DragMinVelocity01 at DragMinSpeed to DragMaxVelocity01 at DragMaxSpeed,
        /// lerp(min, max, clamp01((speed − DragMin) / (DragMax − DragMin)) ^ exponent).
        /// </summary>
        public static float DragVelocity01(float speed, StrikeConfig config)
        {
            float range = Mathf.Max(0.0001f, config.DragMaxSpeed - config.DragMinSpeed);
            float t = Mathf.Pow(Mathf.Clamp01((speed - config.DragMinSpeed) / range), config.VelocityCurveExponent);
            return Mathf.Max(Mathf.Lerp(config.DragMinVelocity01, config.DragMaxVelocity01, t), config.MinVelocity01);
        }

        /// <summary>
        /// GM-05b: the next bar of a slide after a note of <paramref name="previous"/>: DragDecay of it, fading to
        /// DragMinVelocity01 and staying there (never louder than the note before, so a soft first note stays soft).
        /// </summary>
        public static float NextDragVelocity01(float previous, StrikeConfig config)
        {
            float floor = Mathf.Min(previous, config.DragMinVelocity01);
            return Mathf.Max(Mathf.Max(previous * config.DragDecay, floor), config.MinVelocity01);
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

            // A strike with the grip held is a slide's first note: its force carries into the slide. Without the grip
            // the force is this note's alone.
            _chainVelocity[mallet] = _grip[mallet] ? hit.Velocity01 : NoChain;
            return true;
        }

        /// <summary>
        /// GM-05b: the grip is held, the head is on <paramref name="contact"/> now, came from bar level (on another bar, or
        /// past a bar's end or a wide space at bar level), moved along the bars at DragMinSpeed or faster, and isn't a
        /// stroke's follow-through (faster than DragSteepSpeed up or down and steeper than DragMaxSlope). Armed or not: a
        /// slide is how a mallet that stays down plays. It sounds <see cref="NextDragVelocity01"/> of the slide's last
        /// note (the strike that began it, or the bar before), or <see cref="DragVelocity01"/> when it's the first.
        /// </summary>
        bool TrySlide(int mallet, Vector3 p0, Vector3 p1, int contact, BarRow row, float depth, float dt, float time, out StrikeHit hit,
            out bool deferred)
        {
            hit = default;
            deferred = false;
            if (!_grip[mallet]) return false;
            if (contact < 0 || contact == _slideBar[mallet]) return false;
            if (!AtBarLevel(p0.y, row, depth)) return false; // came down onto it (a strike's job) or up from under it

            float dx = p1.x - p0.x;
            float dz = p1.z - p0.z;
            float along = Mathf.Sqrt(dx * dx + dz * dz);
            float speed = along / dt;
            if (speed < _config.DragMinSpeed) return false;
            float rise = Mathf.Abs(p1.y - p0.y);
            if ((rise > _config.DragSteepSpeed * dt && rise > _config.DragMaxSlope * along) ||
                time - _lastStrikeTime[mallet] < _config.MinRestrikeInterval)
            {
                deferred = true; // a follow-through, or too soon after the last note: this bar may still sound
                return false;
            }

            Disarm(mallet, row);
            _lastStrikeTime[mallet] = time;
            float previous = _chainVelocity[mallet];
            hit.BarIndex = contact;
            hit.Speed = speed;
            hit.Velocity01 = previous >= 0f ? NextDragVelocity01(previous, _config) : DragVelocity01(speed, _config);
            hit.Dragged = true;
            _chainVelocity[mallet] = hit.Velocity01;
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
                int found = _layout.FindBarBridged(candidateRow, c.x, c.z, _config.FootprintMargin, _config.GapBridge);
                if (found < 0 || s >= bestS) continue;

                bestS = s;
                bar = found;
                row = candidateRow;
            }

            return bar >= 0;
        }

        /// <summary>
        /// GM-05b: the bar the head is on: over its footprint or a gap narrower than the head beside it (the nearer bar's),
        /// from <paramref name="depth"/> below its hit plane to DragAbove over it. The raised accidentals first, as the
        /// visual clamp and the strikes take them, so the bar that sounds is the bar the mallet is drawn on. −1 when it's
        /// on none.
        /// </summary>
        int ContactBar(Vector3 p, float depth, out BarRow row)
        {
            for (int r = 1; r >= 0; r--)
            {
                row = (BarRow)r;
                if (!AtBarLevel(p.y, row, depth)) continue;

                int found = _layout.FindBarBridged(row, p.x, p.z, _config.FootprintMargin, _config.GapBridge);
                if (found >= 0) return found;
            }

            row = BarRow.Natural;
            return -1;
        }

        bool AtBarLevel(float y, BarRow row, float depth)
        {
            float plane = HitPlaneY(row);
            return y <= plane + _config.DragAbove && y >= plane - depth;
        }

        /// <summary>
        /// How far under the bars the head still counts as on them: DragDepth, or SlideHoldDepth once a slide has begun
        /// (a strike with the grip held, or its first note), so a hard hit's follow-through doesn't end it.
        /// </summary>
        float SlideDepth(int mallet) =>
            _chainVelocity[mallet] >= 0f ? Mathf.Max(_config.DragDepth, _config.SlideHoldDepth) : _config.DragDepth;

        void Store(int mallet, Vector3 p, int contact)
        {
            _previous[mallet] = p;
            _hasPrevious[mallet] = true;
            if (!_armed[mallet] && p.y > _rearmY[mallet]) _armed[mallet] = true;

            // The bar a slide comes from: kept between bars and off the ends at bar level, forgotten above or below it,
            // and with it the slide's fading force: a mallet lifted off the bars ends its slide.
            if (contact >= 0)
            {
                _slideBar[mallet] = contact;
            }
            else if (!AtBarLevel(p.y, BarRow.Natural, SlideDepth(mallet)) && !AtBarLevel(p.y, BarRow.Accidental, SlideDepth(mallet)))
            {
                _slideBar[mallet] = -1;
                _chainVelocity[mallet] = NoChain;
            }
        }
    }
}
