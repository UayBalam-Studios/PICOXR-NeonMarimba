using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// Tumba de Pakal's world tunables (GM-30): the crypt's fog, the key light for dynamic objects, the ambient, the twelve
    /// baked lights, the light pools that carry the channel-driven lights' reactive part, and the lightmap densities, from
    /// the reference standalone (Reference/tumba_de_pakal_src: app.js's environment, crypt.js's lights); and (Phase 16) its
    /// motion (crypt.js's tick, within XR-06), the drift, the Ascension Surge, the lid's fill and the console's scope.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Pakal Config", fileName = "PakalConfig")]
    public sealed class PakalConfig : ScriptableObject, IWorldLookSource, ILightPoolSource
    {
        public WorldLook Look => new WorldLook(FogColor, FogDensity, FogHorizonBlend, KeyLightPosition, KeyLightIntensity);
        LightPool[] ILightPoolSource.Pools => Pools;
        Vector3 ILightPoolSource.PoolOrigin => Vector3.zero;

        [Header("Fog (GM-30)")]
        [Tooltip("Gamma (the standalone's linear 0.012, 0.022, 0.02); blended toward the palette horizon by FogHorizonBlend (GM-17).")]
        public Color FogColor = new Color32(0x22, 0x2D, 0x2B, 0xFF);
        [Tooltip("Exponential (the standalone's): transmittance = exp(−density × distance).")]
        public float FogDensity = 0.028f;
        [Range(0f, 1f)] public float FogHorizonBlend = 0.15f;

        [Header("Key light (GM-18)")]
        [Tooltip("The standalone's cool key over the marimba (its (0.4, 3.2, 2.2), z flipped to Unity's forward).")]
        public Vector3 KeyLightPosition = new Vector3(0.4f, 3.2f, -2.2f);
        public float KeyLightIntensity = 1f;

        [Header("Ambient (5.2)")]
        [Tooltip("The standalone's hemisphere ambient: sky and ground (gamma).")]
        public Color AmbientSky = new Color32(0x3E, 0x47, 0x47, 0xFF);
        public Color AmbientGround = new Color32(0x35, 0x2F, 0x29, 0xFF);
        public float AmbientIntensity = 1f;

        [Header("Baked lights (GM-30, 5.2)")]
        [Tooltip("crypt.js's twelve point lights, all Baked (z flipped). The standalone lights a surface by colour × N·L / (1 + d²), " +
                 "a baked Unity light by intensity × N·L / d²: so the colour is the standalone's normalised to its brightest channel " +
                 "(gamma) and the intensity its brightest channel over π. The five driven by channels bake at their idle level.")]
        public BakedPointLight[] PointLights =
        {
            new BakedPointLight { Name = "Cinnabar", Position = new Vector3(0f, 2.75f, 8.8f), Color = new Color32(0xFF, 0x3A, 0x1F, 0xFF), Intensity = 0.95f, Range = 12f },
            new BakedPointLight { Name = "Mask", Position = new Vector3(0f, 7.8f, 12.3f), Color = new Color32(0x1E, 0xF5, 0xA8, 0xFF), Intensity = 2.86f, Range = 18f },
            new BakedPointLight { Name = "WorkA", Position = new Vector3(-3.6f, 5.6f, 9.6f), Color = new Color32(0xFF, 0xE4, 0xBA, 0xFF), Intensity = 2.86f, Range = 14f },
            new BakedPointLight { Name = "WorkB", Position = new Vector3(-3.4f, 4f, 7.4f), Color = new Color32(0xFF, 0xE6, 0xBD, 0xFF), Intensity = 1.59f, Range = 12f },
            new BakedPointLight { Name = "VioletL", Position = new Vector3(-5.5f, 2.4f, 17f), Color = new Color32(0x7A, 0x4D, 0xFF, 0xFF), Intensity = 2.86f, Range = 12f },
            new BakedPointLight { Name = "VioletR", Position = new Vector3(5.5f, 2.4f, 17f), Color = new Color32(0x7A, 0x4D, 0xFF, 0xFF), Intensity = 2.86f, Range = 12f },
            new BakedPointLight { Name = "Key", Position = new Vector3(0.4f, 3.2f, -2.2f), Color = new Color32(0xE3, 0xF2, 0xFF, 0xFF), Intensity = 1.72f, Range = 10f },
            new BakedPointLight { Name = "Moon", Position = new Vector3(0f, 6.5f, -12f), Color = new Color32(0xAB, 0xC5, 0xFF, 0xFF), Intensity = 1.91f, Range = 20f },
            new BakedPointLight { Name = "LampA", Position = new Vector3(-2.4f, 6.3f, 9f), Color = new Color32(0xFF, 0xDD, 0xAE, 0xFF), Intensity = 1.91f, Range = 12f },
            new BakedPointLight { Name = "LampB", Position = new Vector3(2.4f, 6.3f, 0f), Color = new Color32(0xFF, 0xDD, 0xAE, 0xFF), Intensity = 1.91f, Range = 12f },
            new BakedPointLight { Name = "Lords", Position = new Vector3(0f, 3f, 9f), Color = new Color32(0x1E, 0xF5, 0xA8, 0xFF), Intensity = 0.95f, Range = 16f },
            new BakedPointLight { Name = "Bust", Position = new Vector3(3.34f, 2.35f, 0.61f), Color = new Color32(0xFF, 0xED, 0xD5, 0xFF), Intensity = 1.08f, Range = 6f },
        };

        [Header("Light pools (GM-30, 5.5)")]
        [Tooltip("The reactive part of crypt.js's channel-driven lights (its colour × (0.55 + gain × x) per frame): NM_Lit's " +
                 "_NM_POOLS adds colour × Gain × x^1.4 × N·L / (1 + d²), windowed to Range, from each pool's flash-limited " +
                 "channel. At most four.")]
        public LightPool[] Pools =
        {
            new LightPool { Name = "Cinnabar", Position = new Vector3(0f, 2.75f, 8.8f), Color = new Color32(0xFF, 0x3A, 0x1F, 0xFF), Gain = 1.15f, Range = 14f, SafeChannel = 6 },
            new LightPool { Name = "Mask", Position = new Vector3(0f, 7.8f, 12.3f), Color = new Color32(0x1E, 0xF5, 0xA8, 0xFF), Gain = 5.16f, Range = 18f, SafeChannel = 2 },
            new LightPool { Name = "VioletL", Position = new Vector3(-5.5f, 2.4f, 17f), Color = new Color32(0x7A, 0x4D, 0xFF, 0xFF), Gain = 4.3f, Range = 12f, SafeChannel = 4 },
            new LightPool { Name = "VioletR", Position = new Vector3(5.5f, 2.4f, 17f), Color = new Color32(0x7A, 0x4D, 0xFF, 0xFF), Gain = 4.3f, Range = 12f, SafeChannel = 4 },
        };

        [Header("Lightmaps (5.2)")]
        [Tooltip("Texels per metre near the dais; the far walls, the vault's courses and the stairway bake at FarTexelsPerMeter.")]
        public float NearTexelsPerMeter = 12f;
        public float FarTexelsPerMeter = 4f;
        public int MaxLightmapSize = 2048;

        [Header("Motion (GM-30, XR-06; Phase 16): the standalone's tick, its sweep cut to ≤ 2°/s")]
        [Tooltip("The mask floats ± this (m) at MaskFloatHz (the standalone's 0.08 sin 0.6t).")]
        public float MaskFloat = 0.08f;
        public float MaskFloatHz = 0.0955f;
        [Tooltip("The mask sways ± this about the vertical at MaskSwayHz (the standalone's 0.07 rad at 0.23 rad/s).")]
        public float MaskSwayDegrees = 4f;
        public float MaskSwayHz = 0.0366f;
        [Tooltip("In Idle the mask breathes to this scale over MaskBreathPeriod seconds.")]
        public float MaskBreathScale = 1.03f;
        public float MaskBreathPeriod = 8f;
        [Tooltip("The scanner sweeps ± this at ScannerSweepHz (the standalone's ±13.8° at 0.088 Hz, cut for XR-06).")]
        public float ScannerSweepDegrees = 6f;
        public float ScannerSweepHz = 0.05f;
        [Tooltip("The bust's scan ring rises this far (m) and falls back at BustScanHz (the standalone's 0.55 (1 − cos 0.9t) / 2).")]
        public float BustScanRise = 0.55f;
        public float BustScanHz = 0.1432f;
        [Tooltip("The scan sheet travels ± this along the cinnabar bed (m: the box's inside less 10 cm) at ScanSheetHz.")]
        public float ScanSheetTravel = 1.72f;
        public float ScanSheetHz = 0.0716f;
        [Tooltip("The lords' cones pump this far (m) toward the vault's middle on each strike of their channel (XR-06: 3 cm).")]
        public float ConePump = 0.03f;
        public float ConePumpHz = 6f;
        public float ConePumpTau = 0.22f;
        [Tooltip("NM_Glow _Drift (speed m/s, height m, sway m): the motes over the sarcophagus and the copal smoke.")]
        public Vector3 MotesDrift = new Vector3(0.18f, 9f, 0.35f);
        public Vector3 SmokeDrift = new Vector3(0.2f, 2.6f, 0.14f);

        [Header("Surge \"Ascension\" (GM-30)")]
        [Tooltip("The column of light climbs the stairway over this many seconds (the Surge's attack and hold).")]
        public float AscentSeconds = 6.5f;
        [Tooltip("The holo cone lifts by 1 + this × the Surge envelope.")]
        public float HoloSurgeBoost = 2f;
        [Tooltip("The lords' beams and the column: NM_Glow's Surge alpha.")]
        public float SurgeGlowAlpha = 1f;

        [Header("The lid's fill (GM-30 Idle)")]
        [Tooltip("As Intensity builds, the lid's emission lifts below a soft line rising from the maw (its pivot) to the bird.")]
        public float LidFillHeight = 5f;
        public float LidFillSoft = 0.8f;
        public float LidFillBoost = 1f;

        [Header("The room's reactions (GM-30, after Phase 16)")]
        [Tooltip("The strikes' ripples carry on from the floor up the vault's stone; this lifts them, faded by the time they reach the walls 8 m out.")]
        public float StoneRippleGain = 2.5f;
        [Tooltip("The glyph friezes, the panels, the floor's traces and the dais frieze lean toward the notes' hue by this much…")]
        public float RoomTintAmount = 0.6f;
        [Tooltip("…and lift by 1 + this × the swell while you play (NoteTint: slow, flash-safe on large areas).")]
        public float RoomSwellLift = 0.6f;
        [Tooltip("The inscription panels' emission lifts below a line rising from their foot as Intensity builds.")]
        public float PanelFillHeight = 5.4f;
        public float PanelFillSoft = 0.8f;
        public float PanelFillBoost = 1f;

        [Header("The console's scope (GM-30)")]
        [Tooltip("Output samples the trace spans (a power of two: it reads twice as many, to find a rising zero crossing); its gain follows the peak, falling over ScopeTau s.")]
        public int ScopeWindow = 1024;
        public float ScopeTau = 0.6f;
        [Tooltip("The smallest peak the gain scales up to full height.")]
        public float ScopeFloor = 0.05f;
    }

    /// <summary>
    /// One light pool (GM-30, 5.5): the reactive part of a channel-driven light, drawn by NM_Lit's _NM_POOLS. Its
    /// SafeChannel is a flash-limited channel (0–5 bands, 6 rms, 7 onset), since pools light large areas (GM-15).
    /// </summary>
    [Serializable]
    public struct LightPool
    {
        public string Name;
        public Vector3 Position;
        [Tooltip("Gamma.")] public Color Color;
        [Tooltip("Linear colour × Gain at full drive.")] public float Gain;
        public float Range;
        public int SafeChannel;
    }
}
