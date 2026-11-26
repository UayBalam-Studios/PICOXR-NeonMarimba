using UayBalam.NeonMarimba.Instrument;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>Instrument tuning, layout and visual tunables (GM-01, GM-02, GM-11).</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Instrument Config", fileName = "InstrumentConfig")]
    public sealed class InstrumentConfig : ScriptableObject
    {
        [Header("Tuning and range (GM-01)")]
        public float A4Hz = 440f;

        [Tooltip("GM-10: the charleo (membrane buzz) level relative to partial 1, before its per-layer scale.")]
        public float CharleoGain = 0.09f;
        public RangePreset RangeDefault = RangePreset.Standard;

        [Header("Bars (GM-02, m)")]
        [Tooltip("Center-to-center distance of neighboring naturals.")]
        public float NaturalPitch = 0.056f;
        public float BarWidthLow = 0.052f;
        public float BarWidthHigh = 0.044f;
        public float NaturalLengthLow = 0.38f;
        public float NaturalLengthHigh = 0.24f;
        public float AccidentalLengthScale = 0.95f;
        [Tooltip("Accidental FrontZ = L(m) - this.")]
        public float AccidentalOverlap = 0.04f;
        [Tooltip("Accidental TopY above the naturals' top surface.")]
        public float AccidentalRaise = 0.022f;
        public float BarThickness = 0.020f;

        [Header("Resonators (GM-02, visual only, m)")]
        public float ResonatorRadiusScale = 0.40f;
        public float ResonatorLengthLow = 0.70f;
        public float ResonatorLengthHigh = 0.08f;
        [Tooltip("Resonator top = bar TopY - this.")]
        public float ResonatorTopOffset = 0.06f;
        [Tooltip("Resonators are clipped so their bottom stays at least this far above the tracking floor.")]
        public float ResonatorFloorClearance = 0.10f;
        [Min(3)] public int ResonatorSides = 12;

        [Header("Frame (GM-02, visual only, m)")]
        [Tooltip("Front rail z; the back rail runs along the accidentals' BackZ minus this.")]
        public float FrameRailInset = 0.06f;
        public float FrameRailSize = 0.03f;
        [Tooltip("Rail center height.")]
        public float FrameRailY = -0.035f;
        [Tooltip("Rails span TotalWidth + this.")]
        public float FrameRailOverhang = 0.08f;
        public float FrameLegSize = 0.03f;

        [Header("Bar glow (GM-11)")]
        [Tooltip("Strike glow = max(glow, StrikeBase + StrikeScale x velocity).")]
        public float BarGlowStrikeBase = 0.35f;
        public float BarGlowStrikeScale = 0.65f;
        public float BarGlowTau = 0.40f;
        [Tooltip("Glow decay of a damped bar until it next sounds (s).")]
        public float BarGlowDampedTau = 0.08f;

        [Header("Out-of-scale bars (GM-28)")]
        [Tooltip("Brightness multiplier for out-of-scale bars (NM_Lit's _OutOfScaleScale).")]
        public float OutOfScaleScale = 0.45f;

        [Header("Practice aids (GM-28; first-run settings)")]
        public NoteLabelMode NoteLabelsDefault = NoteLabelMode.Off;
        public bool ScaleHighlightDefault = false;
        [Range(0, 11)] public int ScaleRootDefault = 0;
        public ScaleType ScaleTypeDefault = ScaleType.MajorPentatonic;
        [Tooltip("Label center distance from each bar's front edge (m): on the plain wood between the front cross strip and the inlay (GM-11b).")]
        public float LabelFrontInset = 0.064f;
        [Tooltip("Cap height of the bar labels (m).")]
        public float LabelCapHeight = 0.018f;
        [Tooltip("Labels float this far above the bar tops (m).")]
        public float LabelLift = 0.0005f;

        [Header("Mallets (GM-11)")]
        [Tooltip("Decay of a mallet head's flash after its strike (s).")]
        public float MalletFlashTau = 0.15f;
    }
}
