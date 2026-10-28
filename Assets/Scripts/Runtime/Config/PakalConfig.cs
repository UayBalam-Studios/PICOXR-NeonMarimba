using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// Tumba de Pakal's world tunables (GM-30): the crypt's fog, the key light for dynamic objects, the ambient, the twelve
    /// baked lights, the light pools that carry the channel-driven lights' reactive part, and the lightmap densities, from
    /// the reference standalone (Reference/tumba_de_pakal_src: app.js's environment, crypt.js's lights).
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Pakal Config", fileName = "PakalConfig")]
    public sealed class PakalConfig : ScriptableObject
    {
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
