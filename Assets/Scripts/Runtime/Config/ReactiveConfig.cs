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
        [Header("Pitch colors (GM-12)")]
        public float HueOffset = 0f;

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
        public float KeySaturation = 0.85f;
        public float StartHue = 0f;
        public float MoodTau = 2.5f;
        public float MoodStart = 0.5f;
        public float MoodIdleTau = 6.0f;

        [Header("Harmony (GM-14)")]
        public float HarmonyTau = 1.5f;
        public float HarmonyEvalInterval = 0.1f;
        public float HarmonyMinEnergy = 0.5f;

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
