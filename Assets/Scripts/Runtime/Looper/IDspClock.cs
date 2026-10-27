using UnityEngine;

namespace UayBalam.NeonMarimba.Looper
{
    /// <summary>The audio DSP clock the looper schedules on (GM-26), in seconds; tests drive a fake.</summary>
    public interface IDspClock
    {
        double Now { get; }
    }

    /// <summary>The engine's DSP clock (AudioSettings.dspTime): it advances with the audio output, not the frame.</summary>
    public sealed class AudioDspClock : IDspClock
    {
        public double Now => AudioSettings.dspTime;
    }
}
