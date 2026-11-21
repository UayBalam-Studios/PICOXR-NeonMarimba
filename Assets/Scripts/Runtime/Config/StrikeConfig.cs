using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>Mallet hardness: biases the sample layer choice (GM-09).</summary>
    public enum MalletHardness
    {
        Soft,
        Medium,
        Hard,
    }

    /// <summary>Mallet model, strike detection, dead stroke and layer selection tunables (GM-04 – GM-09, GM-11).</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Strike Config", fileName = "StrikeConfig")]
    public sealed class StrikeConfig : ScriptableObject
    {
        [Header("Mallet model (GM-04, controller space)")]
        public Vector3 GripLocalOffset = new Vector3(0f, -0.01f, -0.02f);
        [Tooltip("Positive pitches the head down (degrees).")]
        public float MalletAngleDefault = 20f;
        [Tooltip("UI-06: the Mallet angle stepper's range and step (degrees).")]
        public float MalletAngleMin = 0f;
        public float MalletAngleMax = 40f;
        public float MalletAngleStep = 10f;
        public float ShaftLength = 0.36f;
        public float HeadRadius = 0.016f;

        [Header("Strike detection (GM-05)")]
        [Tooltip("A larger head step between frames is a tracking glitch: no strike (m).")]
        public float MaxHeadStep = 0.5f;
        public float FootprintMargin = 0.002f;
        [Tooltip("Phase 8 experiment; 0 = off (s).")]
        public float PredictionSeconds = 0f;

        [Header("Velocity (GM-06)")]
        public float MinStrikeSpeed = 0.25f;
        public float MaxStrikeSpeed = 4.0f;
        public float VelocityCurveExponent = 0.8f;
        public float MinVelocity01 = 0.02f;

        [Header("Drag (GM-05b)")]
        [Tooltip("A head center this far below a bar's hit plane still slides on the bar (m): the visual clamp shows it resting on top that deep. Deeper, it has gone through.")]
        public float DragDepth = 0.10f;
        [Tooltip("...or this far above it: just touching (m).")]
        public float DragAbove = 0.006f;
        [Tooltip("A slide onto a bar slower than this along the bars doesn't sound (m/s).")]
        public float DragMinSpeed = 0.05f;
        [Tooltip("A slide this fast sounds at DragMaxVelocity01 (m/s).")]
        public float DragMaxSpeed = 1.5f;
        [Tooltip("The softest a slide sounds, at DragMinSpeed: always audible.")]
        public float DragMinVelocity01 = 0.2f;
        [Tooltip("The loudest a slide sounds (a strike reaches 1).")]
        public float DragMaxVelocity01 = 0.7f;
        [Tooltip("A head moving up or down faster than this (m/s)...")]
        public float DragSteepSpeed = 0.4f;
        [Tooltip("...and more than this much up or down per metre along the bars is a stroke's follow-through, not a slide.")]
        public float DragMaxSlope = 1.0f;

        /// <summary>GM-05b: gaps between neighbouring bars up to the head's width belong to the nearer bar; the head can't fall through them.</summary>
        public float GapBridge => 2f * HeadRadius;

        [Header("Re-arm and lockout (GM-07)")]
        [Tooltip("Re-armed once the head rises this far above the struck row's hit plane (m).")]
        public float RearmHeight = 0.012f;
        public float MinRestrikeInterval = 0.025f;

        [Header("Dead stroke (GM-08)")]
        public float DampContactBand = 0.006f;
        [Tooltip("3D head speed limit while resting (m/s).")]
        public float DampSpeedMax = 0.08f;
        public float DampHoldSeconds = 0.10f;
        public float DampFadeSeconds = 0.06f;

        [Header("Layers (GM-09)")]
        public MalletHardness HardnessDefault = MalletHardness.Soft;
        public float HardnessBiasSoft = -0.15f;
        public float HardnessBiasMedium = 0f;
        public float HardnessBiasHard = 0.20f;
        public float LayerThresholdMedium = 0.33f;
        public float LayerThresholdHard = 0.66f;

        [Header("Visual clamp (GM-11)")]
        [Tooltip("The most the mallet turns (about a level axis across its shaft) to keep its head on the bars; deeper pushes hold it here (GM-05b; 25 and then unclamped before).")]
        public float VisualClampMaxDegrees = 40f;
        [Tooltip("The most the mallet slides along its length through the hand to keep its head straight above the tracked head (m); past it, the mallet turns further instead.")]
        public float VisualClampMaxSlide = 0.04f;

        public float HardnessBias(MalletHardness hardness)
        {
            switch (hardness)
            {
                case MalletHardness.Medium: return HardnessBiasMedium;
                case MalletHardness.Hard: return HardnessBiasHard;
                default: return HardnessBiasSoft;
            }
        }
    }
}
