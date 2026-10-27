using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>Photosensitivity / reactivity levels (XR-07).</summary>
    public enum ReactivityLevel
    {
        Calm,
        Standard,
        Vivid,
    }

    /// <summary>One row of the XR-07 reactivity table.</summary>
    [Serializable]
    public struct ReactivityLevelSettings
    {
        public ReactivityLevel Level;
        [Tooltip("FlashLimiter low-pass time constant (s).")]
        public float SafeSmoothing;
        [Tooltip("_NM_SafeMaxBoost: the largest brightness boost large-area elements may take from RegisterSafe.")]
        public float SafeMaxBoost;
        public float LaneGainScale;
        public float RippleMaxAlpha;
        public float RippleLifetime;

        public ReactivityLevelSettings(ReactivityLevel level, float safeSmoothing, float safeMaxBoost, float laneGainScale,
            float rippleMaxAlpha, float rippleLifetime)
        {
            Level = level;
            SafeSmoothing = safeSmoothing;
            SafeMaxBoost = safeMaxBoost;
            LaneGainScale = laneGainScale;
            RippleMaxAlpha = rippleMaxAlpha;
            RippleLifetime = rippleLifetime;
        }
    }

    /// <summary>Reactive engine tunables (GM-12 – GM-17, XR-07).</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Reactive Config", fileName = "ReactiveConfig")]
    public sealed class ReactiveConfig : ScriptableObject
    {
        [Header("Lanes (GM-13)")]
        public int LowMaxMidi = 59;
        public int MidMaxMidi = 71;
        public float LaneGain = 1.0f;
        public float RegisterGain = 1.0f;
        public float GlobalGain = 0.5f;
        public float LaneMax = 1.5f;
        public float DecayPitch = 0.60f;
        public float DecayLow = 1.20f;
        public float DecayMid = 0.80f;
        public float DecayHigh = 0.40f;
        public float DecayGlobal = 1.00f;
        public float VisibleAttackTau = 0.03f;

        [Header("Key color and mood (GM-13)")]
        public float ChordConfidenceThreshold = 0.70f;
        public float KeyHueTau = 0.8f;
        [Tooltip("The key hue turns at most this fast (°/s): a colour channel moves at most 0.5 in 0.33 s, even across the wheel (GM-15, Phase 12's audit).")]
        public float KeyHueMaxSpeed = 90f;
        public float KeySaturation = 0.85f;
        public float StartHue = 0f;
        public float MoodTau = 2.5f;
        public float MoodStart = 0.5f;
        public float MoodIdleTau = 6.0f;

        [Header("Channels (GM-13b)")]
        [Tooltip("Band edges (Hz) for low, lowmid, mid, presence, brilliance and click: 7 edges for 6 bands.")]
        public float[] BandEdgesHz = { 110f, 200f, 330f, 560f, 2100f, 6000f, 16000f };
        [Tooltip("The strike model's partials: frequency ratios and their band weights.")]
        public float[] PartialRatios = { 1f, 4f, 10f };
        public float[] PartialWeights = { 1f, 0.7f, 0.5f };
        public float ClickVelocity = 0.8f;
        public float BandDecayLow = 0.70f;
        public float BandDecayOther = 0.40f;
        public float BandDecayClick = 0.08f;
        public float OnsetDecay = 0.12f;
        public float PitchClassDecay = 0.55f;
        [Tooltip("rms follows this × the loudest band.")]
        public float RmsBandScale = 0.8f;
        public float RmsRiseTau = 1f / 12f;
        public float RmsFallTau = 0.20f;
        [Tooltip("_NM_ChannelColor (gamma): the six band colours (UI-11), rms Ink, onset Amber.")]
        public Color[] ChannelColors =
        {
            new Color32(0xFF, 0x2E, 0x97, 0xFF), new Color32(0xFF, 0x7A, 0x2A, 0xFF), new Color32(0xA6, 0xFF, 0x00, 0xFF),
            new Color32(0x39, 0xF5, 0xE0, 0xFF), new Color32(0x4D, 0x7C, 0xFF, 0xFF), new Color32(0xB0, 0x5C, 0xFF, 0xFF),
            new Color32(0xDB, 0xF5, 0xF1, 0xFF), new Color32(0xFF, 0xB3, 0x47, 0xFF),
        };

        [Header("Harmony (GM-14)")]
        public float HarmonyTau = 1.5f;
        public float HarmonyEvalInterval = 0.1f;
        public float HarmonyMinEnergy = 0.5f;

        [Header("Energy, motion and pulses (GM-13b, GM-18)")]
        [Tooltip("Each strike adds this × its band weight × velocity to its bands' energy (_NM_Energy), which saturates at 1: it builds while you keep playing.")]
        public float EnergyGain = 0.5f;
        [Tooltip("Band and overall energy fall with this time constant (s).")]
        public float EnergyDecay = 1.5f;
        [Tooltip("Onset energy falls with this time constant (s).")]
        public float OnsetEnergyDecay = 0.5f;
        [Tooltip("Travelling pulses (_NM_PulseShape.xyz): speed (m/s), length (m), lifetime (s).")]
        public float PulseSpeed = 7f;
        public float PulseLength = 2f;
        public float PulseLifetime = 5f;
        [Tooltip("_NM_PulseShape.w: the world's idle glow × (1 + this × Intensity) while you play (slow, so flash-safe).")]
        public float IntensityLift = 1f;

        [Header("Note tint (GM-18, follow-up 3)")]
        [Tooltip("The tint remembers the notes of about this many seconds (s), the latest weighted most: a melody shows each note's colour, fast playing blends them.")]
        public float TintMemory = 0.4f;
        [Tooltip("The shown tint eases toward the notes' hue with this time constant (s).")]
        public float TintTau = 0.3f;
        [Tooltip("The swell (how strongly large areas lean toward the tint and lift) follows the overall energy × SwellGain with this time constant (s).")]
        public float SwellTau = 0.3f;
        public float SwellGain = 2.5f;

        [Header("Flash safety (GM-15)")]
        public float SafeMaxRisePerSecond = 1.0f;

        [Header("Ripples (GM-16)")]
        public float RippleSpeed = 3.0f;
        public float RippleWidth = 0.25f;

        [Header("Density (GM-17)")]
        public float DensityWindow = 2.0f;
        public float FullIntensityRate = 8f;
        public float IntensityTau = 1.0f;

        [Header("Surge (GM-17)")]
        public float SurgeDecayPerSecond = 1.2f;
        public float SurgeThreshold = 24f;
        public float SurgeAttack = 1.5f;
        public float SurgeHold = 5.0f;
        public float SurgeRelease = 1.5f;
        public float SurgeCooldown = 30f;

        [Header("Idle (GM-17)")]
        public float IdleDelay = 8.0f;
        public float IdleRise = 3.0f;
        public float IdleFall = 0.3f;

        [Header("Shooting stars and other high-note one-shots (GM-19)")]
        [Tooltip("Strikes at or above this MIDI note fire the scenario's high-note one-shots.")]
        public int HighOneShotMinMidi = 72;

        [Header("Reactivity (XR-07)")]
        public ReactivityLevel ReactivityDefault = ReactivityLevel.Standard;
        public ReactivityLevelSettings[] Levels =
        {
            new ReactivityLevelSettings(ReactivityLevel.Calm, 0.35f, 0.20f, 0.6f, 0.35f, 2.5f),
            new ReactivityLevelSettings(ReactivityLevel.Standard, 0.18f, 0.35f, 1.0f, 0.60f, 4.0f),
            new ReactivityLevelSettings(ReactivityLevel.Vivid, 0.12f, 0.50f, 1.3f, 0.80f, 5.0f),
        };

        public ReactivityLevelSettings GetLevel(ReactivityLevel level)
        {
            foreach (ReactivityLevelSettings settings in Levels)
            {
                if (settings.Level == level) return settings;
            }

            return Levels.Length > 0 ? Levels[0] : default;
        }
    }
}
