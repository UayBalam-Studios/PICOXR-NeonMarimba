using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// The marimba kit's look (GM-11b): the per-vertex reactive emission (_NM_INLAY) of the bars' inlays, the charleo
    /// membranes, the mallet rims and the frame lights; the kit's placement on the layout; the contact ring and the
    /// looper console stand. The frame lights' rows come from the ReactiveMaterialTable (synced by SetupMarimbaKit).
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Marimba Visual Config", fileName = "MarimbaVisualConfig")]
    public sealed class MarimbaVisualConfig : ScriptableObject
    {
        /// <summary>One frame light: the _NM_Channels index it follows, its tint and its emission range.</summary>
        [Serializable]
        public struct Light
        {
            public string Row;
            public int Channel;
            [ColorUsage(false, true)] public Color Color;
            public float Idle;
            public float Peak;
        }

        [Header("Bars (GM-11b)")]
        [Tooltip("Inlay emission at rest and at full glow, in the bar's note colour.")]
        public float InlayIdle = 0.3f;
        public float InlayPeak = 8.0f;
        [Tooltip("How far a glowing inlay (or membrane, or mallet rim) whitens at full glow: a hot core that reads without bloom (NM_Lit _InlayWhiten).")]
        [Range(0f, 1f)] public float InlayWhiten = 0.6f;
        [Tooltip("Plank variants in the wood atlas; each bar takes one.")]
        public int WoodVariants = 8;

        [Header("Resonators")]
        [Tooltip("Charleo membrane emission at rest and at full glow, in the bar's note colour.")]
        public float MembraneIdle = 0.15f;
        public float MembranePeak = 3.0f;

        [Header("Mallets")]
        [Tooltip("_NM_BarGlow / _NM_BarColor slots for the left and right rims (no bar uses them: at most 61 bars).")]
        public int RimSlotLeft = 62;
        public int RimSlotRight = 63;
        [ColorUsage(false, true)] public Color RimColor = new Color(0.0409f, 0.9131f, 0.7454f);
        public float RimIdle = 0.6f;
        public float RimPeak = 6.0f;

        [Header("Frame (m, instrument space)")]
        [Tooltip("The back board's front, behind the accidentals' back ends.")]
        public float BackBoardGap = 0.012f;
        [Tooltip("The end frames start this far in front of the front rail.")]
        public float EndFrameFront = 0.03f;
        [Tooltip("Legs stand this far in from the rail ends.")]
        public float LegInset = 0.03f;
        [Tooltip("The display and status LEDs sit this far in from the back board's ends.")]
        public float PanelInset = 0.05f;
        [Tooltip("Gap between the frieze and the emblem or a panel.")]
        public float FriezeGap = 0.02f;
        [Tooltip("Cable runs: height and depth in front of the back board's foot.")]
        public float CableY = -0.12f;
        public float CableDepth = 0.03f;

        [Header("Frame lights (rows of the ReactiveMaterialTable)")]
        public Light Frieze = new Light { Row = "Marimba_Frieze", Channel = 1, Color = Color.white, Idle = 0.35f, Peak = 3.0f };
        public Light Emblem = new Light { Row = "Marimba_Emblem", Channel = 2, Color = Color.white, Idle = 0.6f, Peak = 5.0f };
        public Light LedStrip = new Light { Row = "Marimba_LedStrip", Channel = 0, Color = new Color(1f, 0.352f, 0.033f), Idle = 0.8f, Peak = 6.0f };
        public Light StatusLeds = new Light { Row = "Marimba_StatusLeds", Channel = 6, Color = new Color(0.0409f, 0.9131f, 0.7454f), Idle = 1.0f, Peak = 6.0f };
        public Light Display = new Light { Row = "Marimba_Display", Channel = 3, Color = Color.white, Idle = 0.8f, Peak = 3.0f };

        [Header("Contact ring (GM-11b)")]
        [Tooltip("The ring shows while a head is within this height above its hit plane over a bar (m).")]
        public float ContactRingDistance = 0.02f;
        [Tooltip("Ring diameter on the bar (m).")]
        public float ContactRingSize = 0.05f;
        [Tooltip("Above the bar's top (m).")]
        public float ContactRingLift = 0.0008f;
        public float ContactRingIntensity = 2.5f;

        [Header("Looper console stand (UI-08: under the console)")]
        [Tooltip("Behind the console's center along its facing (m), turned with it: the post and collar clear its tilted back, and the kit's bracket (a plate tilted 20° from horizontal) meets its back about 1 cm behind the panel.")]
        public float StandBehind = 0.05f;
        [Tooltip("The bracket's height above the naturals' top (m): behind the console's center, 0.015 below UIConfig.LooperHeight.")]
        public float StandHeight = 0.385f;
        [Tooltip("The stand's footprint radius (m); the console's pose keeps it clear of the frame.")]
        public float StandRadius = 0.16f;
    }
}
