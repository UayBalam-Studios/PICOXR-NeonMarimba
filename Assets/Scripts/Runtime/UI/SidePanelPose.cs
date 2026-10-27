using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Where the side panels stand, plain C#: the looper console (UI-08) beside the player on the dominant side and the
    /// RESONADOR (UI-12) mirroring it on the other, clear of the marimba at every size and slide, turned to face the
    /// player's standing point and tilted back; the console's stand under it. Poses are InstrumentAnchor-local.
    /// </summary>
    public static class SidePanelPose
    {
        /// <summary>
        /// A panel beside the player: <paramref name="radius"/> from where they stand, straight out to one side and facing
        /// them, so they turn to it. When the marimba is too close for that, it swings back just far enough that its
        /// nearest point stays <paramref name="frontClear"/> on the player's side of the naturals' front edge. It doesn't
        /// depend on the size or slide.
        /// </summary>
        /// <param name="distance">InstrumentAnchor.Distance: the player stands at anchor (0, ·, −distance).</param>
        /// <param name="side">−1 on the player's left, +1 on their right.</param>
        /// <param name="panelSize">The panel's size (m).</param>
        /// <param name="radius">From the player's standing point to the panel's center, horizontally (m).</param>
        /// <param name="frontClear">How far the panel's nearest point stays from the naturals' front edge (anchor z = 0), toward the player (m).</param>
        /// <param name="height">Center height above the naturals' top (m).</param>
        /// <param name="tilt">Tilted back (degrees).</param>
        public static Pose BesidePlayer(float distance, float side, Vector2 panelSize, float radius, float frontClear,
            float height, float tilt)
        {
            side = side < 0f ? -1f : 1f;

            // At an angle θ from straight ahead, facing the player, the panel reaches radius·cos θ + halfWidth·sin θ +
            // lean·|cos θ| toward the marimba (lean: how far its tilted top or bottom edge leans along its facing).
            // Straight out to the side (90°) that's halfWidth.
            float halfWidth = panelSize.x * 0.5f;
            float lean = panelSize.y * 0.5f * Mathf.Sin(tilt * Mathf.Deg2Rad);
            float room = distance - frontClear;
            float angle = 90f;
            if (halfWidth > room)
            {
                // Past 90°: (radius − lean)·cos θ + halfWidth·sin θ = room, which is c·cos(θ − φ) = room.
                float a = radius - lean;
                float c = Mathf.Sqrt(a * a + halfWidth * halfWidth);
                angle = (Mathf.Atan2(halfWidth, a) + Mathf.Acos(Mathf.Clamp(room / c, -1f, 1f))) * Mathf.Rad2Deg;
            }

            float theta = angle * Mathf.Deg2Rad;
            var position = new Vector3(side * radius * Mathf.Sin(theta), height, radius * Mathf.Cos(theta) - distance);

            // The canvas faces its local −z; turn it toward the player.
            return new Pose(position, Quaternion.Euler(tilt, side * angle, 0f));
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
