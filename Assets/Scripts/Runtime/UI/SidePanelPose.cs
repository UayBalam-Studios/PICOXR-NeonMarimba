using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Where a panel stands beside the instrument (UI-12 RESONADOR; the UI-08 looper console mirrors it), plain C#: just
    /// past the frame's end on one side, so no bar or rail passes through it at any size or slide, turned to face the
    /// player's standing point and tilted back. Poses are InstrumentAnchor-local.
    /// </summary>
    public static class SidePanelPose
    {
        /// <param name="frameHalfWidth">Half the frame's length along x in instrument space (TotalWidth / 2 + FrameRailOverhang / 2).</param>
        /// <param name="slideOffset">InstrumentAnchor.SlideOffset: the Instrument sits at anchor x = −slideOffset.</param>
        /// <param name="distance">InstrumentAnchor.Distance: the player stands at anchor (0, ·, −distance).</param>
        /// <param name="side">−1 beside the low (left) end, +1 beside the high (right) end.</param>
        /// <param name="panelWidth">The panel's width (m).</param>
        /// <param name="endGap">From the frame's end to the panel's nearest possible edge (m).</param>
        /// <param name="height">Center height above the naturals' top (m).</param>
        /// <param name="depth">Center along the bars, from the naturals' front edge (m).</param>
        /// <param name="tilt">Tilted back (degrees).</param>
        public static Pose Compute(float frameHalfWidth, float slideOffset, float distance, float side, float panelWidth,
            float endGap, float height, float depth, float tilt)
        {
            side = side < 0f ? -1f : 1f;

            // Half the full width keeps the panel clear of the frame whatever its yaw.
            float x = side * (frameHalfWidth + endGap + panelWidth * 0.5f) - slideOffset;

            // The canvas faces its local −z; turn it toward the player.
            float yaw = Mathf.Atan2(x, depth + distance) * Mathf.Rad2Deg;
            return new Pose(new Vector3(x, height, depth), Quaternion.Euler(tilt, yaw, 0f));
        }

        /// <summary>
        /// A stand under a panel (UI-08, the looper console's): on the floor <paramref name="behind"/> behind the panel's
        /// center along its facing, turned with it (yaw only).
        /// </summary>
        public static Pose StandUnder(Pose panel, float floorY, float behind)
        {
            Vector3 back = panel.rotation * Vector3.forward; // the canvas faces −z
            back.y = 0f;
            back = back.sqrMagnitude > 1e-8f ? back.normalized : Vector3.forward;
            Vector3 position = panel.position + back * behind;
            position.y = floorY;
            return new Pose(position, Quaternion.LookRotation(back, Vector3.up));
        }
    }
}
