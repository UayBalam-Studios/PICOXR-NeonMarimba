using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>A contact ring's state for one mallet head, instrument space.</summary>
    public readonly struct ContactRing
    {
        public readonly bool Visible;
        public readonly int BarIndex;
        public readonly Vector3 Position;

        /// <summary>1 at the hit plane, fading to 0 at the contact distance.</summary>
        public readonly float Strength;

        public ContactRing(int barIndex, Vector3 position, float strength)
        {
            Visible = true;
            BarIndex = barIndex;
            Position = position;
            Strength = strength;
        }
    }

    /// <summary>
    /// The contact ring (GM-11b, mockup): a ring on the bar under a mallet head, shown while the head is within
    /// <c>distance</c> above that bar's hit plane (RowTopY + HeadRadius, the strike plane), brighter as it nears it. The
    /// raised accidental row is checked first, as the strike and visual solvers do; over a gap narrower than the head it
    /// stays on the nearer bar (GM-05b), so it doesn't blink off between the bars. Plain C#.
    /// </summary>
    public static class ContactRingModel
    {
        public static ContactRing Solve(InstrumentLayout layout, Vector3 head, float headRadius, float distance, float lift)
        {
            if (layout == null || distance <= 0f) return default;

            for (int r = 1; r >= 0; r--)
            {
                var row = (BarRow)r;
                int bar = layout.FindBarBridged(row, head.x, head.z, 0f, 2f * headRadius);
                if (bar < 0) continue;

                float top = layout.RowTopY(row);
                float height = head.y - (top + headRadius);
                if (height > distance) return default;

                float t = 1f - Mathf.Clamp01(height / distance);
                return new ContactRing(bar, new Vector3(head.x, top + lift, head.z), t * t * (3f - 2f * t));
            }

            return default;
        }
    }
}
