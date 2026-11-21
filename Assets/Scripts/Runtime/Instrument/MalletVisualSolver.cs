using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Visual clamp (GM-11, GM-05b): while a head center is below a bar's hit plane over that bar, or over a gap between
    /// two bars narrower than the head (<see cref="StrikeConfig.GapBridge"/>: it rests on their edges), find the extra pitch
    /// about the grip that puts the head on the plane, up to VisualClampMaxDegrees. A push deeper than that holds the
    /// mallet at the limit, so the head never drops through the bars or into a gap. Visual only: strike detection always
    /// uses the tracked pose (and counts the same surface: <see cref="StrikeDetector"/>).
    /// </summary>
    public sealed class MalletVisualSolver
    {
        readonly StrikeConfig _config;
        InstrumentLayout _layout;

        public MalletVisualSolver(StrikeConfig config)
        {
            _config = config;
        }

        public void SetLayout(InstrumentLayout layout) => _layout = layout;

        /// <summary>
        /// The extra rotation in degrees about <paramref name="axis"/> through <paramref name="pivot"/> (all in
        /// instrument space, Unity's Quaternion.AngleAxis convention) that lifts the head onto the hit plane, held at
        /// ±VisualClampMaxDegrees, or 0 when no clamp applies.
        /// </summary>
        public float SolvePitch(Vector3 pivot, Vector3 head, Vector3 axis)
        {
            if (_layout == null || !TryFindPlane(head, out float plane)) return 0f;

            axis = axis.normalized;
            Vector3 r = head - pivot;
            Vector3 parallel = Vector3.Dot(r, axis) * axis;
            Vector3 perpendicular = r - parallel;

            // head.y(θ) = C + A cos θ + B sin θ (Rodrigues; Unity's AngleAxis rotates v toward Cross(axis, v)).
            float a = perpendicular.y;
            float b = Vector3.Cross(axis, perpendicular).y;
            float c = pivot.y + parallel.y;
            float amplitude = Mathf.Sqrt(a * a + b * b);
            if (amplitude < 1e-6f) return 0f;

            float phase = Mathf.Atan2(b, a);
            float ratio = (plane - c) / amplitude;
            float theta;
            if (ratio >= 1f)
            {
                theta = WrapRadians(phase); // the plane is out of reach: lift the head as high as it goes
            }
            else
            {
                float spread = Mathf.Acos(Mathf.Max(ratio, -1f));
                float first = WrapRadians(phase + spread);
                float second = WrapRadians(phase - spread);
                theta = Mathf.Abs(first) <= Mathf.Abs(second) ? first : second;
            }

            float max = _config.VisualClampMaxDegrees;
            return Mathf.Clamp(theta * Mathf.Rad2Deg, -max, max);
        }

        /// <summary>
        /// Where the head is drawn: <paramref name="head"/> turned by <paramref name="degrees"/> (from <see cref="SolvePitch"/>)
        /// about <paramref name="axis"/> through <paramref name="pivot"/>, as MalletRig turns the mallet. The contact ring sits
        /// under this point, not under the tracked head (the clamp moves the head along its arc, toward or away from the
        /// player, as well as up).
        /// </summary>
        public static Vector3 DrawnHead(Vector3 pivot, Vector3 head, Vector3 axis, float degrees) =>
            degrees == 0f ? head : pivot + Quaternion.AngleAxis(degrees, axis.normalized) * (head - pivot);

        bool TryFindPlane(Vector3 head, out float plane)
        {
            // The raised accidental plane first: in overlap regions the head meets it first.
            for (int r = 1; r >= 0; r--)
            {
                var row = (BarRow)r;
                plane = _layout.RowTopY(row) + _config.HeadRadius;
                if (head.y < plane && _layout.FindBarBridged(row, head.x, head.z, _config.FootprintMargin, _config.GapBridge) >= 0) return true;
            }

            plane = 0f;
            return false;
        }

        static float WrapRadians(float angle)
        {
            while (angle > Mathf.PI) angle -= 2f * Mathf.PI;
            while (angle <= -Mathf.PI) angle += 2f * Mathf.PI;
            return angle;
        }
    }
}
