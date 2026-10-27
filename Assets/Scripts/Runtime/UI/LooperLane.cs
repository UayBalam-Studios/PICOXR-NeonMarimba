using UayBalam.NeonMarimba.Looper;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>How a console lane is drawn (UI-08, mockup).</summary>
    public enum LaneLook
    {
        /// <summary>No layer yet: a dashed outline.</summary>
        Empty,

        /// <summary>A recorded layer: a Presence face and outline with its notes' dashes.</summary>
        Filled,

        /// <summary>The layer being recorded: a Low outline, its notes so far.</summary>
        Recording,
    }

    /// <summary>
    /// Where a lane's marks go (UI-08), plain C#: each event's dash starts at offset / span of the lane's width (the
    /// loop's length, or MaxLoopSeconds while the first layer records), kept inside the lane; the playhead likewise.
    /// </summary>
    public static class LooperLane
    {
        /// <summary>Fills <paramref name="xs"/> with each event's dash left edge; returns how many (up to xs.Length).</summary>
        public static int Layout(LoopLayer layer, double span, float width, float dashWidth, float[] xs)
        {
            int count = Mathf.Min(layer.Count, xs.Length);
            float max = Mathf.Max(0f, width - dashWidth);
            for (int i = 0; i < count; i++) xs[i] = span > 0.0 ? Mathf.Clamp((float)(layer.Offset(i) / span) * width, 0f, max) : 0f;
            return count;
        }

        /// <summary>The playhead's x for <paramref name="phase"/> seconds into <paramref name="span"/>.</summary>
        public static float HeadX(double phase, double span, float width) => span > 0.0 ? Mathf.Clamp01((float)(phase / span)) * width : 0f;
    }
}
