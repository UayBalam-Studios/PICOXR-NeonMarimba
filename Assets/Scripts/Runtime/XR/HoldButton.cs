namespace UayBalam.NeonMarimba.XR
{
    /// <summary>
    /// A button that fires once after being held for HoldSeconds (GM-25 quick switch, GM-26 clear). Releasing early
    /// fires nothing; it re-arms on release.
    /// </summary>
    public sealed class HoldButton
    {
        readonly float _holdSeconds;
        float _held;
        bool _fired;

        public HoldButton(float holdSeconds)
        {
            _holdSeconds = holdSeconds;
        }

        public bool IsHeld => _held > 0f;

        /// <summary>Feeds one frame; returns true on the frame the hold completes.</summary>
        public bool Update(bool pressed, float dt)
        {
            if (!pressed)
            {
                _held = 0f;
                _fired = false;
                return false;
            }

            _held += dt;
            if (_fired || _held < _holdSeconds - 1e-5f) return false;

            _fired = true;
            return true;
        }
    }
}
