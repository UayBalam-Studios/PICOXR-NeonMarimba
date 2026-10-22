using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Height calibration (UI-03), plain C#: while A is held with at least one mallet tracked, the mallet-head height is
    /// averaged; once the hold reaches HoldSeconds the play height becomes that mean minus the head radius (so the bar
    /// tops meet the heads), clamped. Releasing early or losing the mallets starts the hold over and changes nothing.
    /// Holding past completion doesn't fire again until A is released.
    /// </summary>
    public sealed class CalibrationModel
    {
        // Frame times summed in float fall a hair short of round numbers.
        const float HoldTolerance = 1e-4f;

        readonly float _holdSeconds;
        readonly float _headRadius;
        readonly float _minHeight;
        readonly float _maxHeight;
        float _held;
        double _sum;
        int _samples;
        bool _fired;

        public CalibrationModel(float holdSeconds, float headRadius, float minHeight, float maxHeight)
        {
            _holdSeconds = holdSeconds;
            _headRadius = headRadius;
            _minHeight = minHeight;
            _maxHeight = maxHeight;
        }

        /// <summary>The hold's progress, 0..1 (the fill ring).</summary>
        public float Progress01 => _fired ? 1f : Mathf.Clamp01(_held / Mathf.Max(0.0001f, _holdSeconds));

        public bool HasHeight { get; private set; }

        /// <summary>The last calibrated play height (m, Camera Offset space).</summary>
        public float Height { get; private set; }

        /// <summary>
        /// One frame. <paramref name="meanHeadY"/> is the mean center height of the tracked mallet heads in Camera Offset
        /// space. Returns true on the frame the hold completes.
        /// </summary>
        public bool Tick(bool held, bool headsTracked, float meanHeadY, float dt)
        {
            if (!held || !headsTracked)
            {
                _held = 0f;
                _sum = 0d;
                _samples = 0;
                _fired = false;
                return false;
            }

            if (_fired) return false;

            _held += dt;
            _sum += meanHeadY;
            _samples++;
            if (_held < _holdSeconds - HoldTolerance) return false;

            SetHeight((float)(_sum / _samples) - _headRadius);
            _fired = true;
            return true;
        }

        /// <summary>"Use my height" and restoring a saved height.</summary>
        public void SetHeight(float height)
        {
            Height = Mathf.Clamp(height, _minHeight, _maxHeight);
            HasHeight = true;
        }

        public void Reset()
        {
            _held = 0f;
            _sum = 0d;
            _samples = 0;
            _fired = false;
            HasHeight = false;
        }
    }
}
