namespace UayBalam.NeonMarimba.Demo
{
    /// <summary>
    /// The attract mode's clock (GM-31), plain C#: it counts the time spent able to attract (in Play, not paused, no demo
    /// or loop sounding) since the player last struck a bar, and says when to start the demo. Anything that makes
    /// attracting impossible, or a strike, sets it back to zero.
    /// </summary>
    public sealed class AttractTimer
    {
        readonly float _idleSeconds;

        public AttractTimer(float idleSeconds)
        {
            _idleSeconds = idleSeconds;
        }

        public float Waited { get; private set; }

        /// <summary>Advances the clock; true when the demo should start now (the clock then starts again from zero).</summary>
        public bool Tick(float dt, bool canAttract)
        {
            if (!canAttract)
            {
                Waited = 0f;
                return false;
            }

            Waited += dt;
            if (Waited < _idleSeconds) return false;

            Waited = 0f;
            return true;
        }

        /// <summary>The player struck a bar.</summary>
        public void Reset() => Waited = 0f;
    }
}
