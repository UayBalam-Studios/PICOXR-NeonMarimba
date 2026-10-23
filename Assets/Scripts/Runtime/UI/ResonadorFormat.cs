using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The RESONADOR readouts (UI-12), plain C#: a channel level 0–1 becomes a 0–99 readout, written as digits into a
    /// caller-owned char buffer (shown with TMP_Text.SetCharArray), so the 30 Hz refresh allocates nothing.
    /// </summary>
    public static class ResonadorFormat
    {
        public const int MaxReadout = 99;

        /// <summary>The channels shown, in order: the six bands, rms and onset (ChannelState indices 0–7).</summary>
        public static readonly string[] MeterNames = { "low", "lowmid", "mid", "presence", "brilliance", "click", "rms", "onset" };

        public static int Readout(float level01) => Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(level01) * MaxReadout), 0, MaxReadout);

        /// <summary>Writes <paramref name="readout"/> (0–99) as one or two digits from the start of <paramref name="buffer"/>; returns the length.</summary>
        public static int Write(int readout, char[] buffer)
        {
            readout = Mathf.Clamp(readout, 0, MaxReadout);
            if (readout < 10)
            {
                buffer[0] = (char)('0' + readout);
                return 1;
            }

            buffer[0] = (char)('0' + readout / 10);
            buffer[1] = (char)('0' + readout % 10);
            return 2;
        }
    }
}
