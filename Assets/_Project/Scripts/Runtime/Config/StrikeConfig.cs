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
        public float VisualClampMaxDegrees = 25f;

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
