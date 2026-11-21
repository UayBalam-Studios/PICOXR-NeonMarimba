using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Instrument
{
    /// <summary>
    /// How the visual clamp draws one mallet (GM-11, instrument space): turned by <see cref="Degrees"/> about the level
    /// <see cref="Axis"/> through the grip, then moved by <see cref="Shift"/> along its own length, so its head is drawn
    /// at <see cref="Head"/>. <see cref="None"/> draws the tracked pose.
    /// </summary>
    public readonly struct MalletLift
    {
        public readonly float Degrees;
        public readonly Vector3 Axis;
        public readonly Vector3 Shift;
        public readonly Vector3 Head;
        public readonly bool Active;

        public MalletLift(float degrees, Vector3 axis, Vector3 shift, Vector3 head)
        {
            Degrees = degrees;
            Axis = axis;
            Shift = shift;
            Head = head;
            Active = true;
        }

        MalletLift(Vector3 head)
        {
            Degrees = 0f;
            Axis = Vector3.right;
            Shift = Vector3.zero;
            Head = head;
            Active = false;
        }

        /// <summary>No clamp: the mallet as tracked, its head at <paramref name="head"/>.</summary>
        public static MalletLift None(Vector3 head) => new MalletLift(head);
    }

    /// <summary>
    /// Visual clamp (GM-11, GM-05b): while a head center is below a bar's hit plane over that bar, or over a gap between
    /// two bars narrower than the head (<see cref="StrikeConfig.GapBridge"/>: it rests on their edges), the head is drawn
    /// on the plane straight above the tracked head, so a push past the bar holds it where it landed (2026-11-21: it
    /// drifted sideways and kept moving). The mallet turns up about a level axis across its shaft through the grip, never
    /// the controller's own right (with the wrist rolled, that turn swung the head sideways), and slides along its length
    /// through the hand by the little the turn leaves, up to <see cref="StrikeConfig.VisualClampMaxSlide"/>; past that it
    /// turns further to stay on the plane, up to <see cref="StrikeConfig.VisualClampMaxDegrees"/>, and a deeper push holds
    /// it at the limit, so the head never drops through the bars or into a gap. Visual only: strike detection always uses
    /// the tracked pose (and counts the same surface: <see cref="StrikeDetector"/>). Allocation-free.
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
        /// The clamp for a mallet held at <paramref name="grip"/> with its tracked head center at <paramref name="head"/>
        /// (instrument space; y is up). <paramref name="sideways"/> (the controller's right) picks the turn's axis only
        /// when the shaft points straight down and has no heading.
        /// </summary>
        public MalletLift Solve(Vector3 grip, Vector3 head, Vector3 sideways)
        {
            if (_layout == null || !TryFindPlane(head, out float plane)) return MalletLift.None(head);

            Vector3 shaft = head - grip;
            float length = shaft.magnitude;
            if (length < 1e-5f) return MalletLift.None(head);

            Vector3 axis = LevelAxis(shaft, sideways);
            float reach = new Vector2(shaft.x, shaft.z).magnitude; // the shaft's run along its heading
            float rise = plane - grip.y; // the plane above the grip (negative below it)

            // Straight above the tracked head: aim the shaft there and slide it to that length.
            float slide = Mathf.Sqrt(reach * reach + rise * rise) - length;
            float elevation = Mathf.Atan2(rise, reach);
            float maxSlide = _config.VisualClampMaxSlide;
            if (Mathf.Abs(slide) > maxSlide)
            {
                // Out of the slide's reach: slide as far as it goes and turn the rest of the way onto the plane.
                slide = Mathf.Clamp(slide, -maxSlide, maxSlide);
                elevation = Mathf.Asin(Mathf.Clamp(rise / (length + slide), -1f, 1f));
            }

            float max = _config.VisualClampMaxDegrees;
            float degrees = Mathf.Clamp((elevation - Mathf.Atan2(shaft.y, reach)) * Mathf.Rad2Deg, -max, max);

            Vector3 turned = Quaternion.AngleAxis(degrees, axis) * shaft;
            Vector3 shift = turned * (slide / length);
            return new MalletLift(degrees, axis, shift, grip + turned + shift);
        }

        /// <summary>
        /// The level axis across the shaft that turns the head up for positive degrees (Unity's AngleAxis turns v toward
        /// Cross(axis, v), here up): Cross(shaft, up). A vertical shaft has no heading: the levelled <paramref name="sideways"/>.
        /// </summary>
        public static Vector3 LevelAxis(Vector3 shaft, Vector3 sideways)
        {
            Vector3 axis = Vector3.Cross(shaft, Vector3.up);
            if (axis.sqrMagnitude > 1e-8f * shaft.sqrMagnitude) return axis.normalized;

            axis = new Vector3(sideways.x, 0f, sideways.z);
            return axis.sqrMagnitude > 1e-8f ? axis.normalized : Vector3.right;
        }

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
    }
}
