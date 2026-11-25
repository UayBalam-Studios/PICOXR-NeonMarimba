using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// Visual clamp (GM-11, GM-05b): while a head center is below a bar's hit plane over that bar, or over a gap between
    /// two bars narrower than the head (<see cref="StrikeConfig.GapBridge"/>: it rests on their edges), find the extra pitch
    /// about the grip that puts the head on the plane, up to VisualClampMaxDegrees. A push deeper than that holds the
    /// mallet at the limit, so the head never drops through the bars or into a gap. Visual only: strike detection always
    /// uses the tracked pose (and counts the same surface: <see cref="StrikeDetector"/>). Since 2026-11-24 the turn is
    /// about a level axis (<see cref="LevelAxis"/>) and carries on from the frame before, so the head only lifts and moves
    /// along its heading: it never swings sideways or flips from one side to the other. The head is also never drawn
    /// lower than the raised accidental row where it is: a turn that carries it over an accidental lifts it onto that
    /// accidental's top, and it glides across the row's wide spaces at the accidentals' height.
    /// </summary>
    public sealed class MalletVisualSolver
    {
        /// <summary>Below this much level length (squared, of a unit right) the wrist is rolled past about 84°.</summary>
        const float MinLevelSqr = 0.01f;

        readonly StrikeConfig _config;
        InstrumentLayout _layout;

        public MalletVisualSolver(StrikeConfig config)
        {
            _config = config;
        }

        public void SetLayout(InstrumentLayout layout) => _layout = layout;

        /// <summary>
        /// GM-11 (2026-11-24): the axis the clamp turns the mallet about, in instrument space (y up): the controller's
        /// right (<paramref name="sideways"/>) with its tilt taken out. A rolled wrist tilts the controller's own right,
        /// and a turn about a tilted axis swung the head sideways as it lifted it, by about lift × tan(roll) (the human:
        /// "the mallet now moves to the right or left when the end hits a key … a bit dizzy"). About a level axis the head
        /// only rises and moves along its heading. With the wrist rolled past about 84° (the right nearly vertical), the
        /// level axis across <paramref name="shaft"/> instead.
        /// </summary>
        public static Vector3 LevelAxis(Vector3 sideways, Vector3 shaft)
        {
            var level = new Vector3(sideways.x, 0f, sideways.z);
            if (level.sqrMagnitude > MinLevelSqr * sideways.sqrMagnitude) return level.normalized;

            Vector3 across = Vector3.Cross(Vector3.up, shaft); // the controller's right, for a shaft pointing ahead
            return across.sqrMagnitude > 1e-8f ? across.normalized : Vector3.right;
        }

        /// <summary>
        /// The extra rotation in degrees about <paramref name="axis"/> through <paramref name="pivot"/> (all in
        /// instrument space, Unity's Quaternion.AngleAxis convention) that lifts the head onto the hit plane, held at
        /// ±VisualClampMaxDegrees, or 0 when no clamp applies. Of the two turns that do, the one nearer
        /// <paramref name="previousDegrees"/> (this mallet's last frame; 0 when it wasn't clamped, so the smaller turn):
        /// as the shaft passes upright the two come close, and taking the smaller one each frame flipped the mallet from
        /// leaning one way to the other.
        /// </summary>
        public float SolvePitch(Vector3 pivot, Vector3 head, Vector3 axis, float previousDegrees = 0f)
        {
            if (_layout == null || !TryFindPlane(head, out float plane)) return 0f;

            axis = axis.normalized;
            float degrees = SolveForPlane(pivot, head, axis, plane, previousDegrees);

            // The turn moves the head along its heading as it lifts it. If that carries it over a higher bar (an
            // accidental just past the end of the natural it struck), it would be drawn inside that bar: lift it onto
            // that bar's top instead (2026-11-24, the human: the mallet "render[s] lower than what is supposed to be").
            Vector3 drawn = DrawnHead(pivot, head, axis, degrees);
            if (TryFindPlane(drawn, out float higher) && higher > plane + 1e-4f)
            {
                degrees = SolveForPlane(pivot, head, axis, higher, previousDegrees);
            }

            return degrees;
        }

        /// <summary>The turn about the normalized <paramref name="axis"/> that puts the head on <paramref name="plane"/>.</summary>
        float SolveForPlane(Vector3 pivot, Vector3 head, Vector3 axis, float plane, float previousDegrees)
        {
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
                float previous = previousDegrees * Mathf.Deg2Rad;
                theta = Mathf.Abs(first - previous) <= Mathf.Abs(second - previous) ? first : second;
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
                if (row == BarRow.Accidental && head.y < plane && InUpperRowSpace(head)) return true;
            }

            plane = 0f;
            return false;
        }

        /// <summary>
        /// GM-11 (2026-11-24): in one of the accidental row's wide spaces (E–F, B–C) where no natural lies beneath (past
        /// the naturals' far ends): the head glides across at the accidentals' height instead of sinking into the space,
        /// as it does over the narrow gaps. Over a natural's far end it rests on that natural, lower, as before.
        /// </summary>
        bool InUpperRowSpace(Vector3 head)
        {
            float margin = _config.FootprintMargin;
            if (_layout.FindBarBridged(BarRow.Natural, head.x, head.z, margin, _config.GapBridge) >= 0) return false;

            return _layout.FindBarBridged(BarRow.Accidental, head.x, head.z, margin, _config.UpperRowSpaceBridge) >= 0;
        }

        static float WrapRadians(float angle)
        {
            while (angle > Mathf.PI) angle -= 2f * Mathf.PI;
            while (angle <= -Mathf.PI) angle += 2f * Mathf.PI;
            return angle;
        }
    }
}
