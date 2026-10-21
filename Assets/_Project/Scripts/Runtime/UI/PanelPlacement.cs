using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Panel poses (UI-01 – UI-05), plain C#. Panels are yaw-only and never head-locked: placed once when shown, upright,
    /// facing the player. A world-space canvas reads correctly when it faces the same way as the player, so the pose's
    /// rotation looks away from the head.
    /// </summary>
    public static class PanelPlacement
    {
        /// <summary><paramref name="distance"/> ahead of the head along its yaw, centered <paramref name="heightOffset"/> from eye height.</summary>
        public static Pose AheadOfHead(Vector3 head, float headYawDegrees, float distance, float heightOffset)
        {
            Quaternion yaw = Quaternion.Euler(0f, headYawDegrees, 0f);
            Vector3 position = head + yaw * Vector3.forward * distance;
            position.y = head.y + heightOffset;
            return new Pose(position, yaw);
        }

        /// <summary>
        /// <paramref name="distance"/> from the head along <paramref name="forward"/> flattened to the floor (the world-select
        /// panel goes along the instrument's forward, UI-04), centered <paramref name="heightOffset"/> from eye height.
        /// </summary>
        public static Pose AlongForward(Vector3 head, Vector3 forward, float distance, float heightOffset)
        {
            var flat = new Vector3(forward.x, 0f, forward.z);
            flat = flat.sqrMagnitude > 1e-6f ? flat.normalized : Vector3.forward;
            Vector3 position = head + flat * distance;
            position.y = head.y + heightOffset;
            return new Pose(position, Quaternion.LookRotation(flat, Vector3.up));
        }
    }
}
