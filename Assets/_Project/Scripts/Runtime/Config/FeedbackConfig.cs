using UayBalam.NeonMarimba.XR;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>Haptic patterns (XR-11). Amplitude 0..1, durations in seconds.</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Feedback Config", fileName = "FeedbackConfig")]
    public sealed class FeedbackConfig : ScriptableObject
    {
        public bool HapticsEnabledDefault = true;

        [Tooltip("Striking hand; amplitude lerp(0.12, 0.75, v), duration 0.010 + 0.025 v.")]
        public HapticPattern Strike = new HapticPattern(0.12f, 0.75f, 0.010f, 0.025f);
        public HapticPattern DeadStroke = HapticPattern.Fixed(0.08f, 0.02f);
        public HapticPattern InstrumentSlide = HapticPattern.Fixed(0.15f, 0.02f);
        public HapticPattern HeightNudge = HapticPattern.Fixed(0.10f, 0.01f);
        public HapticPattern SurgeStart = HapticPattern.Fixed(0.30f, 0.12f);
        public HapticPattern Calibrated = HapticPattern.Fixed(0.40f, 0.08f);
        public HapticPattern LooperToggle = HapticPattern.Fixed(0.30f, 0.04f);
        public HapticPattern UiPress = HapticPattern.Fixed(0.10f, 0.01f);
        public HapticPattern QuickSwitch = HapticPattern.Fixed(0.25f, 0.03f, 2, 0.06f);
    }
}
