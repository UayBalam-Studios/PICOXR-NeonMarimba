using System;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Strike and dead-stroke events (GM-05, GM-08). Registered in the service registry; audio, haptics and visuals
    /// subscribe once at startup, so publishing allocates nothing.
    /// </summary>
    public sealed class StrikeBus
    {
        public event Action<StrikeEvent> Struck;
        public event Action<DampEvent> Damped;

        public void PublishStrike(in StrikeEvent strike) => Struck?.Invoke(strike);

        public void PublishDamp(in DampEvent damp) => Damped?.Invoke(damp);
    }
}
