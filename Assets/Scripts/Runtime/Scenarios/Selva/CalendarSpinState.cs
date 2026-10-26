using UnityEngine;

namespace UayBalam.NeonMarimba.Scenarios.Selva
{
    /// <summary>
    /// The calendar wheel's turning (GM-20, XR-06), in plain C#: its two rings counter-rotate the way the 13 numbers and
    /// the 20 day names mesh in the Calendar Round — the number ring a full turn per 13 steps, the day ring per 20, so the
    /// day ring turns 13/20 as fast the other way. At rest it turns at the idle speed; a Surge raises it toward the Surge
    /// speed, and nothing ever turns faster than the comfort cap.
    /// </summary>
    public sealed class CalendarSpinState
    {
        public const float DayRatio = 13f / 20f;

        /// <summary>The number ring's angle (degrees, 0–360); the day ring's is −Angle × DayRatio.</summary>
        public float NumbersAngle { get; private set; }

        public float DaysAngle { get; private set; }

        /// <summary>The number ring's speed (°/s) for a Surge envelope (0..1), capped (the day ring is slower).</summary>
        public static float Speed(float idleSpeed, float surgeSpeed, float cap, float surgeEnvelope) =>
            Mathf.Min(cap, Mathf.Lerp(idleSpeed, surgeSpeed, Mathf.Clamp01(surgeEnvelope)));

        public void Step(float deltaSeconds, float speed)
        {
            NumbersAngle = Mathf.Repeat(NumbersAngle + speed * deltaSeconds, 360f);
            DaysAngle = Mathf.Repeat(DaysAngle - speed * DayRatio * deltaSeconds, 360f);
        }
    }
}
