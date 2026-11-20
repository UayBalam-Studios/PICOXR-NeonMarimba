using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// Kiosco de Jovel's world tunables (GM-35): the highland night's fog, the key light for dynamic objects, the ambient,
    /// the eleven baked lights, the light pools that carry the channel-driven lights' reactive part, and the lightmap
    /// densities, from the reference standalone (Reference/kiosco_de_jovel_src: plaza.js's env and lights, z flipped to
    /// Unity's forward). The motion, the castillo's Surge and the Idle mist are added with the feature's third part.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Kiosco Config", fileName = "KioscoConfig")]
    public sealed class KioscoConfig : ScriptableObject, IWorldLookSource, ILightPoolSource
    {
        public WorldLook Look => new WorldLook(FogColor, FogDensity, FogHorizonBlend, KeyLightPosition, KeyLightIntensity);
        LightPool[] ILightPoolSource.Pools => Pools;

        [Header("Fog (GM-35)")]
        [Tooltip("Gamma (the standalone's linear 0.03, 0.034, 0.065: the indigo of the highland night); blended toward the palette horizon by FogHorizonBlend (GM-17).")]
        public Color FogColor = new Color32(0x34, 0x37, 0x4A, 0xFF);
        [Tooltip("Exponential (the standalone's): transmittance = exp(−density × distance). The cathedral, 44 m ahead, keeps about 60%.")]
        public float FogDensity = 0.011f;
        [Range(0f, 1f)] public float FogHorizonBlend = 0.15f;

        [Header("Key light (GM-18)")]
        [Tooltip("The chandelier over the marimba (the standalone's (0, 4.2, −0.2), z flipped).")]
        public Vector3 KeyLightPosition = new Vector3(0f, 4.2f, 0.2f);
        public float KeyLightIntensity = 1f;

        [Header("Ambient (5.2)")]
        [Tooltip("The standalone's hemisphere ambient: the night sky and the sodium-warm stone (gamma).")]
        public Color AmbientSky = new Color32(0x44, 0x4A, 0x5E, 0xFF);
        public Color AmbientGround = new Color32(0x47, 0x3E, 0x34, 0xFF);
        public float AmbientIntensity = 1f;

        [Header("Baked lights (GM-35, 5.2)")]
        [Tooltip("plaza.js's eleven point lights, all Baked (z flipped), converted as Pakal's are: the colour is the standalone's " +
                 "normalised to its brightest channel (gamma), the intensity its brightest channel over π. The ones driven by " +
                 "channels bake at their idle level; their reactive part is a light pool.")]
        public BakedPointLight[] PointLights =
        {
            new BakedPointLight { Name = "Chandelier", Position = new Vector3(0f, 4.2f, 0.2f), Color = new Color32(0xFF, 0xF1, 0xDD, 0xFF), Intensity = 0.83f, Range = 10f },
            new BakedPointLight { Name = "CafeFR", Position = new Vector3(3.96f, -1.9f, 3.96f), Color = new Color32(0xFF, 0xD1, 0x9B, 0xFF), Intensity = 1.43f, Range = 9f },
            new BakedPointLight { Name = "CafeBR", Position = new Vector3(3.96f, -1.9f, -3.96f), Color = new Color32(0xFF, 0xD1, 0x9B, 0xFF), Intensity = 1.43f, Range = 9f },
            new BakedPointLight { Name = "CafeBL", Position = new Vector3(-3.96f, -1.9f, -3.96f), Color = new Color32(0xFF, 0xD1, 0x9B, 0xFF), Intensity = 1.43f, Range = 9f },
            new BakedPointLight { Name = "CafeFL", Position = new Vector3(-3.96f, -1.9f, 3.96f), Color = new Color32(0xFF, 0xD1, 0x9B, 0xFF), Intensity = 1.43f, Range = 9f },
            new BakedPointLight { Name = "LampsAhead", Position = new Vector3(0f, -0.1f, 20f), Color = new Color32(0xFF, 0xCE, 0x97, 0xFF), Intensity = 2.23f, Range = 16f },
            new BakedPointLight { Name = "LampsRight", Position = new Vector3(20f, -0.1f, 0f), Color = new Color32(0xFF, 0xCE, 0x97, 0xFF), Intensity = 2.23f, Range = 16f },
            new BakedPointLight { Name = "LampsBehind", Position = new Vector3(0f, -0.1f, -20f), Color = new Color32(0xFF, 0xCE, 0x97, 0xFF), Intensity = 2.23f, Range = 16f },
            new BakedPointLight { Name = "LampsLeft", Position = new Vector3(-20f, -0.1f, 0f), Color = new Color32(0xFF, 0xCE, 0x97, 0xFF), Intensity = 2.23f, Range = 16f },
            new BakedPointLight { Name = "Cathedral", Position = new Vector3(0f, -2.8f, 37f), Color = new Color32(0xFF, 0xC8, 0x80, 0xFF), Intensity = 14.6f, Range = 24f },
            new BakedPointLight { Name = "Castillo", Position = new Vector3(16.93f, 2.7f, 17.83f), Color = new Color32(0xFF, 0x2E, 0x88, 0xFF), Intensity = 1.91f, Range = 14f },
        };

        [Header("Light pools (GM-35, 5.5)")]
        [Tooltip("The reactive part of plaza.js's channel-driven lights (its colour × (0.6 + gain × x) per frame): NM_Lit's " +
                 "_NM_POOLS adds colour × Gain × x^1.4 × N·L / (1 + d²), windowed to Range, from each pool's flash-limited " +
                 "channel (0–5 bands, 6 rms, 7 onset). At most four.")]
        public LightPool[] Pools =
        {
            new LightPool { Name = "Chandelier", Position = new Vector3(0f, 4.2f, 0.2f), Color = new Color32(0xFF, 0xF1, 0xDD, 0xFF), Gain = 1.56f, Range = 10f, SafeChannel = 6 },
            new LightPool { Name = "LampsAhead", Position = new Vector3(0f, -0.1f, 20f), Color = new Color32(0xFF, 0xCE, 0x97, 0xFF), Gain = 2.8f, Range = 16f, SafeChannel = 6 },
            new LightPool { Name = "Cathedral", Position = new Vector3(0f, -2.8f, 37f), Color = new Color32(0xFF, 0xC8, 0x80, 0xFF), Gain = 23f, Range = 24f, SafeChannel = 0 },
            new LightPool { Name = "Castillo", Position = new Vector3(16.93f, 2.7f, 17.83f), Color = new Color32(0xFF, 0x2E, 0x88, 0xFF), Gain = 9f, Range = 14f, SafeChannel = 7 },
        };

        [Header("Lightmaps (5.2)")]
        [Tooltip("Texels per metre on the bandstand and the kiosk; the plaza, the portales, the cathedral and the hills bake at FarTexelsPerMeter.")]
        public float NearTexelsPerMeter = 10f;
        public float FarTexelsPerMeter = 3f;
        public int MaxLightmapSize = 2048;
    }
}
