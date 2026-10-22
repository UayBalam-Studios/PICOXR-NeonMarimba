using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    public enum Hand
    {
        Left,
        Right,
    }

    /// <summary>A sounded note (GM-05). Loop playback (Phase 7) publishes these with <see cref="FromLoop"/> set.</summary>
    public readonly struct StrikeEvent
    {
        public readonly int Midi;
        public readonly int BarIndex;
        public readonly float Velocity01;
        public readonly Hand Hand;

        /// <summary>The struck bar's top center in world space.</summary>
        public readonly Vector3 WorldPos;

        /// <summary>Unscaled time of the strike.</summary>
        public readonly float Time;
        public readonly bool FromLoop;

        public StrikeEvent(int midi, int barIndex, float velocity01, Hand hand, Vector3 worldPos, float time, bool fromLoop = false)
        {
            Midi = midi;
            BarIndex = barIndex;
            Velocity01 = velocity01;
            Hand = hand;
            WorldPos = worldPos;
            Time = time;
            FromLoop = fromLoop;
        }
    }

    /// <summary>A dead stroke: a mallet rested on a bar (GM-08).</summary>
    public readonly struct DampEvent
    {
        public readonly int Midi;
        public readonly int BarIndex;
        public readonly Hand Hand;

        public DampEvent(int midi, int barIndex, Hand hand)
        {
            Midi = midi;
            BarIndex = barIndex;
            Hand = hand;
        }
    }
}
