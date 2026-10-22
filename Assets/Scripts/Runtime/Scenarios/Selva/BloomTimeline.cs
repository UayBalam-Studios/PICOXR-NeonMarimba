namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// One flower's open/hold/close timing (GM-23), plain C#: a trigger opens it (Value 0 → 1 over the open time),
    /// it holds open, then closes (1 → 0 over the close time). A retrigger while opening or open restarts the hold; a
    /// retrigger while closing reopens it from where it is.
    /// </summary>
    public sealed class BloomTimeline
    {
        enum Phase
        {
            Closed,
            Opening,
            Holding,
            Closing,
        }

        readonly float _openSeconds;
        readonly float _holdSeconds;
        readonly float _closeSeconds;
        Phase _phase;
        float _holdLeft;

        public BloomTimeline(float openSeconds, float holdSeconds, float closeSeconds)
        {
            _openSeconds = openSeconds;
            _holdSeconds = holdSeconds;
            _closeSeconds = closeSeconds;
        }

        /// <summary>0 = closed, 1 = fully open.</summary>
        public float Value { get; private set; }

        public bool IsIdle => _phase == Phase.Closed;

        public void Trigger()
        {
            _holdLeft = _holdSeconds;
            if (_phase != Phase.Holding) _phase = Phase.Opening;
        }

        public float Update(float dt)
        {
            // Spend dt across phase boundaries so the timing doesn't depend on the frame rate.
            while (dt > 0f && _phase != Phase.Closed)
            {
                switch (_phase)
                {
                    case Phase.Opening:
                    {
                        float needed = (1f - Value) * _openSeconds;
                        if (dt < needed)
                        {
                            Value += dt / _openSeconds;
                            dt = 0f;
                        }
                        else
                        {
                            Value = 1f;
                            dt -= needed;
                            _phase = Phase.Holding;
                        }

                        break;
                    }
                    case Phase.Holding:
                        if (dt < _holdLeft)
                        {
                            _holdLeft -= dt;
                            dt = 0f;
                        }
                        else
                        {
                            dt -= _holdLeft;
                            _holdLeft = 0f;
                            _phase = Phase.Closing;
                        }

                        break;
                    case Phase.Closing:
                    {
                        float needed = Value * _closeSeconds;
                        if (dt < needed)
                        {
                            Value -= dt / _closeSeconds;
                            dt = 0f;
                        }
                        else
                        {
                            Value = 0f;
                            dt = 0f;
                            _phase = Phase.Closed;
                        }

                        break;
                    }
                }
            }

            return Value;
        }
    }
}
