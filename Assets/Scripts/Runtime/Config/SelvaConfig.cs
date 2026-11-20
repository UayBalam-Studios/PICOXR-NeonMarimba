using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// Selva Lacandona's world tunables (GM-20): the fog, the fixed key light for dynamic objects, the baked lights
    /// and lightmap densities (5.2) and the distance bands that pick each merged prop's level of detail (PERF-03).
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Selva Config", fileName = "SelvaConfig")]
    public sealed class SelvaConfig : ScriptableObject, IWorldLookSource
    {
        public WorldLook Look => new WorldLook(FogColor, FogDensity, FogHorizonBlend, KeyLightPosition, KeyLightIntensity);

        /// <summary>The fog colour PRD v2.0 first had: the demo's linear value read as bytes (Phase 10 migrates it).</summary>
        public static readonly Color LegacyFogColor = new Color32(0x09, 0x0B, 0x0B, 0xFF);

        [Header("Fog (GM-20)")]
        [Tooltip("Gamma (the demo's linear 0.035, 0.04, 0.045); blended toward the palette horizon by FogHorizonBlend (GM-17).")]
        public Color FogColor = new Color32(0x35, 0x38, 0x3C, 0xFF);
        [Tooltip("Exponential (the demo's): transmittance = exp(−density × distance).")]
        public float FogDensity = 0.012f;
        [Range(0f, 1f)] public float FogHorizonBlend = 0.25f;
        [Tooltip("The temple and skyline's fog scale (the demo's megastructure × 0.4).")]
        [Range(0f, 1f)] public float MegastructureFogScale = 0.4f;

        [Header("Key light (GM-18)")]
        [Tooltip("The demo's cyan overhead fill; _NM_KeyLight points from the deck center toward it.")]
        public Vector3 KeyLightPosition = new Vector3(0f, 5.5f, -0.5f);
        public float KeyLightIntensity = 1f;

        [Header("Baked lights (GM-20, 5.2)")]
        [Tooltip("Point lights baked into the lightmaps and probes (all Baked mode, none realtime).")]
        public BakedPointLight[] PointLights =
        {
            new BakedPointLight { Name = "Sodium", Color = new Color32(0xFF, 0xC5, 0x7C, 0xFF), Intensity = 2.5f, Range = 9f, AtBollards = true },
            new BakedPointLight { Name = "CyanOverhead", Position = new Vector3(0f, 5.5f, -0.5f), Color = new Color32(0xA1, 0xF7, 0xFF, 0xFF), Intensity = 6f, Range = 16f },
            new BakedPointLight { Name = "MagentaBack", Position = new Vector3(0f, 3f, 9f), Color = new Color32(0xFF, 0x97, 0xD9, 0xFF), Intensity = 6f, Range = 22f },
            new BakedPointLight { Name = "FrontFill", Position = new Vector3(0f, 2.2f, -2.6f), Color = new Color32(0xE4, 0xEB, 0xFF, 0xFF), Intensity = 1.5f, Range = 8f },
        };
        [Tooltip("The demo's moon: the direction toward it (behind-right and above the player), its colour and intensity.")]
        public Vector3 MoonDirection = new Vector3(0.318f, 0.848f, -0.424f);
        public Color MoonColor = new Color32(0xC4, 0xDA, 0xF9, 0xFF);
        public float MoonIntensity = 0.25f;
        [Tooltip("The demo's hemisphere ambient: sky and ground (gamma).")]
        public Color AmbientSky = new Color32(0x6F, 0x79, 0x8B, 0xFF);
        public Color AmbientGround = new Color32(0x4B, 0x48, 0x3F, 0xFF);
        public float AmbientIntensity = 0.35f;

        [Header("Lightmaps (5.2)")]
        public float NearTexelsPerMeter = 8f;
        public float FarTexelsPerMeter = 2f;
        [Tooltip("The deck and its rim, under the player's feet: the sodium pools and the bollards' shadows stay crisp.")]
        public float DeckTexelsPerMeter = 24f;
        [Tooltip("Renderers whose bounds start within this radius of the origin bake at the near density.")]
        public float NearRadius = 12f;
        public int MaxLightmapSize = 2048;

        [Header("Calendar wheel (GM-20, XR-06)")]
        [Tooltip("The number ring's speed at rest (°/s); the day ring turns 13/20 as fast the other way.")]
        public float CalendarIdleSpeed = 0.6f;
        [Tooltip("Its speed at the height of a Surge (°/s).")]
        public float CalendarSurgeSpeed = 2f;
        [Tooltip("The comfort cap for anything that turns in view (°/s, XR-06).")]
        public float MaxSpinSpeed = 2f;
        [Tooltip("In Idle the wheel breathes up to this scale over this period (s).")]
        public float CalendarBreathScale = 1.03f;
        public float CalendarBreathPeriod = 8f;

        [Header("Surge lasers (GM-20)")]
        public int LaserCount = 8;
        [Tooltip("The beams fan from −this to +this from vertical, over the canopy.")]
        public float LaserFanDegrees = 35f;
        [Tooltip("Each beam sweeps ±this at LaserSweepHz: peak 2π × 6° × 0.05 Hz = 1.9°/s, under the comfort cap.")]
        public float LaserSweepDegrees = 6f;
        public float LaserSweepHz = 0.05f;
        public float LaserLength = 160f;
        public float LaserWidth = 0.6f;
        [Range(0f, 1f)] public float LaserSurgeAlpha = 0.8f;

        [Header("Levels of detail (PERF-03)")]
        [Tooltip("Understory beyond this radius from the origin merges as LOD1. The ceibas have no LOD1: the five heroes stand at ~16 m, and past 30 m the far ceibas are impostor cards.")]
        public float UnderstoryLod1Radius = 12f;
    }

    /// <summary>One baked point light (GM-20). AtBollards places a copy at each of the deck's six bollards instead.</summary>
    [Serializable]
    public struct BakedPointLight
    {
        public string Name;
        public Vector3 Position;
        [Tooltip("Gamma.")] public Color Color;
        public float Intensity;
        public float Range;
        public bool AtBollards;
    }
}
