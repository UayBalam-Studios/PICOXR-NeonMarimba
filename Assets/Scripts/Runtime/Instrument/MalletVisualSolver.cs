using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Visual clamp (GM-11): while a head center is below a bar's hit plane inside its footprint, find the extra pitch
    /// about the grip that puts the head on the plane, up to VisualClampMaxDegrees; beyond that, render unclamped.
    /// Visual only: strike detection always uses the tracked pose.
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
        /// instrument space, Unity's Quaternion.AngleAxis convention) that lifts the head onto the hit plane, or 0 when
        /// no clamp applies.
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

            float ratio = (plane - c) / amplitude;
            if (ratio < -1f || ratio > 1f) return 0f;

            float phase = Mathf.Atan2(b, a);
            float spread = Mathf.Acos(ratio);
            float first = WrapRadians(phase + spread);
            float second = WrapRadians(phase - spread);
            float theta = Mathf.Abs(first) <= Mathf.Abs(second) ? first : second;

            float degrees = theta * Mathf.Rad2Deg;
            return Mathf.Abs(degrees) <= _config.VisualClampMaxDegrees ? degrees : 0f;
        }

        bool TryFindPlane(Vector3 head, out float plane)
        {
            // The raised accidental plane first: in overlap regions the head meets it first.
            for (int r = 1; r >= 0; r--)
            {
                var row = (BarRow)r;
                plane = _layout.RowTopY(row) + _config.HeadRadius;
                if (head.y < plane && _layout.FindBar(row, head.x, head.z, 0f) >= 0) return true;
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
