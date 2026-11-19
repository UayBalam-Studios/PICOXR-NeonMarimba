using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>How a menu follows the view (UI-15): its distance and the UIConfig thresholds.</summary>
    public readonly struct FollowSettings
    {
        public readonly float Distance;
        public readonly float CenterBelowEye;
        public readonly float FollowYaw;
        public readonly float FollowHeight;
        public readonly float FollowDistance;
        public readonly float Rate;
        public readonly float SettleYaw;
        public readonly float SettleHeight;
        public readonly float SettleDistance;

        public FollowSettings(float distance, float centerBelowEye, float followYaw, float followHeight, float followDistance, float rate,
            float settleYaw, float settleHeight, float settleDistance)
        {
            Distance = distance;
            CenterBelowEye = centerBelowEye;
            FollowYaw = followYaw;
            FollowHeight = followHeight;
            FollowDistance = followDistance;
            Rate = rate;
            SettleYaw = settleYaw;
            SettleHeight = settleHeight;
            SettleDistance = settleDistance;
        }

        /// <summary>A menu <paramref name="distance"/> ahead, with UIConfig's eye-level offset and thresholds.</summary>
        public static FollowSettings For(UIConfig config, float distance) =>
            new FollowSettings(distance, config.MenuCenterBelowEye, config.MenuFollowYaw, config.MenuFollowHeight, config.MenuFollowDistance,
                config.MenuFollowRate, config.MenuSettleYaw, config.MenuSettleHeight, config.MenuSettleDistance);
    }

    /// <summary>
    /// Menus that follow the view (UI-15), plain C#: a menu opens at eye level ahead of the head along its yaw, upright and
    /// facing the player. It stays still while it's read — head bob and glances don't move it — until the head turns more
    /// than FollowYaw from it, the eyes rise or drop more than FollowHeight (sitting down, standing up) or the player steps
    /// more than FollowDistance closer or away. Then it glides back around the head at Rate — its bearing, height and
    /// distance each eased, so it never cuts through the player — until it's within the settle thresholds, and stops again.
    /// </summary>
    public static class PanelFollow
    {
        /// <summary>Where a menu opens: <see cref="FollowSettings.Distance"/> ahead, its center CenterBelowEye under the eyes.</summary>
        public static Pose Place(Vector3 head, float headYaw, in FollowSettings settings) =>
            PanelPlacement.AheadOfHead(head, headYaw, settings.Distance, -settings.CenterBelowEye);

        /// <summary>
        /// One frame: starts gliding when the menu is past a follow threshold, glides while <paramref name="moving"/>, and
        /// stops once it's within the settle thresholds. Returns true when <paramref name="pose"/> moved.
        /// </summary>
        public static bool Step(ref Pose pose, ref bool moving, Vector3 head, float headYaw, in FollowSettings settings, float dt)
        {
            Vector3 offset = pose.position - head;
            offset.y = 0f;
            float distance = offset.magnitude;
            float bearing = distance > 1e-4f ? Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg : headYaw;

            float yawError = Mathf.DeltaAngle(bearing, headYaw);
            float heightError = head.y - settings.CenterBelowEye - pose.position.y;
            float distanceError = settings.Distance - distance;

            if (!moving)
            {
                moving = Mathf.Abs(yawError) > settings.FollowYaw || Mathf.Abs(heightError) > settings.FollowHeight ||
                         Mathf.Abs(distanceError) > settings.FollowDistance;
                if (!moving) return false;
            }

            float k = 1f - Mathf.Exp(-settings.Rate * Mathf.Max(0f, dt));
            float keep = 1f - k;
            bearing += yawError * k;
            distance += distanceError * k;
            float height = pose.position.y + heightError * k;

            if (Mathf.Abs(yawError) * keep <= settings.SettleYaw && Mathf.Abs(heightError) * keep <= settings.SettleHeight &&
                Mathf.Abs(distanceError) * keep <= settings.SettleDistance)
            {
                moving = false;
            }

            float radians = bearing * Mathf.Deg2Rad;
            var position = new Vector3(head.x + Mathf.Sin(radians) * distance, height, head.z + Mathf.Cos(radians) * distance);
            pose = new Pose(position, Quaternion.Euler(0f, bearing, 0f));
            return true;
        }
    }
}
