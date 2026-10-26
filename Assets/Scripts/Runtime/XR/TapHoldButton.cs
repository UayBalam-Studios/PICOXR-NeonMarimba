using UnityEngine;

namespace UayBalam.NeonMarimba.XR
{
    public enum TapHoldResult
    {
        None,

        /// <summary>Released before the hold completed.</summary>
        Tap,

        /// <summary>Held for HoldSeconds (fires once per press; the release then fires nothing).</summary>
        Hold,
    }

    /// <summary>
    /// One button with two actions (GM-26: X tap = UNDO, X hold = CLEAR), plain C#: a press released before HoldSeconds
    /// is a tap; holding it that long fires the hold once, and its release fires nothing. <see cref="Progress"/> fills
    /// toward the hold (the console's CLEAR fill).
    /// </summary>
    public sealed class TapHoldButton
    {
        readonly float _holdSeconds;
        float _held;
        bool _down;
        bool _fired;

        public TapHoldButton(float holdSeconds)
        {
            _holdSeconds = Mathf.Max(0.01f, holdSeconds);
        }

        public bool IsDown => _down;

        /// <summary>0 → 1 while held toward the hold; 0 once it fired or when released.</summary>
        public float Progress => _down && !_fired ? Mathf.Clamp01(_held / _holdSeconds) : 0f;

        /// <summary>Feeds one frame.</summary>
        public TapHoldResult Update(bool pressed, float dt)
        {
            if (pressed)
            {
                _down = true;
                _held += dt;
                if (_fired || _held < _holdSeconds - 1e-5f) return TapHoldResult.None;

                _fired = true;
                return TapHoldResult.Hold;
            }

            if (!_down) return TapHoldResult.None;

            bool tap = !_fired;
            Reset();
            return tap ? TapHoldResult.Tap : TapHoldResult.None;
        }

        /// <summary>Forgets the current press without firing (pause, or input turned off mid-press).</summary>
        public void Reset()
        {
            _down = false;
            _fired = false;
            _held = 0f;
        }
    }
}
