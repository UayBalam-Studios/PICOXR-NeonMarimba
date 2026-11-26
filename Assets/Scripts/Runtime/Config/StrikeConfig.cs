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
        [Tooltip("How far ahead strikes are predicted (GM-05; a development experiment); 0 = off (s).")]
        public float PredictionSeconds = 0f;

        [Header("Velocity (GM-06)")]
        public float MinStrikeSpeed = 0.25f;
        public float MaxStrikeSpeed = 4.0f;
        public float VelocityCurveExponent = 0.8f;
        public float MinVelocity01 = 0.02f;

        [Header("Drag (GM-05b): only while the mallet's grip is held")]
        [Tooltip("A head center this far below a bar's hit plane still slides on the bar (m): the visual clamp shows it resting on top that deep. Deeper, it has gone through.")]
        public float DragDepth = 0.10f;
        [Tooltip("...or this far above it: just touching (m).")]
        public float DragAbove = 0.006f;
        [Tooltip("Once a slide has begun (a strike with the grip held, or its first note), the head stays on the bars down to this far below the hit plane (m): a hard hit's follow-through carries the tracked hand well past DragDepth, and the slide goes on. Lifting it over the bars or letting go of the grip ends it.")]
        public float SlideHoldDepth = 0.30f;
        [Tooltip("The grip counts as held from this far in (0–1 of its travel), whether or not the controller reports its grip button pressed...")]
        public float GripHoldValue = 0.3f;
        [Tooltip("...and stays held until it eases back under this.")]
        public float GripReleaseValue = 0.15f;
        [Tooltip("A slide onto a bar slower than this along the bars doesn't sound (m/s).")]
        public float DragMinSpeed = 0.05f;
        [Tooltip("A slide that wasn't struck first starts this fast at DragMaxVelocity01 (m/s).")]
        public float DragMaxSpeed = 1.5f;
        [Tooltip("The softest a slide sounds: an unstruck slide's start at DragMinSpeed, and the floor a slide's notes fade to (unless the first note was softer). Always audible.")]
        public float DragMinVelocity01 = 0.2f;
        [Tooltip("The loudest an unstruck slide starts (a strike reaches 1).")]
        public float DragMaxVelocity01 = 0.7f;
        [Tooltip("Each next bar a slide reaches sounds this much of the note before (velocity), down to DragMinVelocity01: the force of the first note fades along the slide.")]
        public float DragDecay = 0.9f;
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
        [Tooltip("The most the mallet pitches up to keep its head on the bars; deeper pushes hold it here (GM-05b; 25 and then unclamped before).")]
        public float VisualClampMaxDegrees = 40f;
        [Tooltip("Spaces in the raised accidental row up to this wide (the E–F and B–C spaces, 6–7 cm) hold a drawn head at the accidentals' height where no natural lies beneath, so it glides across the row instead of sinking (m; 2026-11-24). Visual only: a stroke into the space still sounds nothing.")]
        public float UpperRowSpaceBridge = 0.08f;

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
