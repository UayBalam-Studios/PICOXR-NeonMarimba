using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    public enum FlickDirection
    {
        None,
        Left,
        Right,
        Up,
        Down,
    }

    /// <summary>
    /// Thumbstick flick detector (GM-03): fires once when the dominant axis crosses the threshold and re-arms only
    /// after the stick returns below the re-arm level.
    /// </summary>
    public sealed class StickFlick
    {
        readonly float _threshold;
        readonly float _rearm;
        bool _armed = true;

        public StickFlick(float threshold, float rearm)
        {
            _threshold = threshold;
            _rearm = rearm;
        }

        /// <summary>Feed the current axis value; returns the flick fired this sample, if any.</summary>
        public FlickDirection Update(Vector2 axis)
        {
            float absX = Mathf.Abs(axis.x);
            float absY = Mathf.Abs(axis.y);
            float dominant = Mathf.Max(absX, absY);

            if (!_armed)
            {
                if (dominant < _rearm) _armed = true;
                return FlickDirection.None;
            }

            if (dominant < _threshold) return FlickDirection.None;

            _armed = false;
            if (absX >= absY) return axis.x > 0f ? FlickDirection.Right : FlickDirection.Left;
            return axis.y > 0f ? FlickDirection.Up : FlickDirection.Down;
        }

        public void Reset() => _armed = true;

        /// <summary>
        /// GM-03: the octave slide a flick asks for, so the marimba moves the way the stick is flicked. Left → +1
        /// (<see cref="InstrumentAnchor.Slide"/> brings the high notes to the player: the instrument moves left), right
        /// → −1, anything else 0. (Until 2026-11-24 right was +1, and the marimba moved against the stick.)
        /// </summary>
        public static int SlideSign(FlickDirection flick) =>
            flick == FlickDirection.Left ? 1 : flick == FlickDirection.Right ? -1 : 0;
    }
}
