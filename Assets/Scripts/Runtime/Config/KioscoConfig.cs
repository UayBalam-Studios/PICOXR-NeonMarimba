using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// Kiosco de Jovel's world tunables (GM-35): the highland night's fog, the key light for dynamic objects, the ambient,
    /// the eleven baked lights, the light pools that carry the channel-driven lights' reactive part, and the lightmap
    /// densities, from the reference standalone (Reference/kiosco_de_jovel_src: plaza.js's env and lights, z flipped to
    /// Unity's forward); and the feature's third part: Idle's fog, the flowers opening, the vane's sway, the globos', sparks'
    /// and mist's drift and light, and the castillo's Surge (<see cref="Scenarios.Kiosco.CastilloModel"/>'s timings).
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Kiosco Config", fileName = "KioscoConfig")]
    public sealed class KioscoConfig : ScriptableObject, IWorldLookSource, ILightPoolSource
    {
        public WorldLook Look => new WorldLook(FogColor, FogDensity, FogHorizonBlend, KeyLightPosition, KeyLightIntensity, IdleFogColor,
            IdleFogDensity);
        LightPool[] ILightPoolSource.Pools => Pools;
        /// <summary>The World stands at −PlayerSpot, so the player is at the scene's origin, 1.5 m from the kiosk's centre.</summary>
        Vector3 ILightPoolSource.PoolOrigin => -Scenarios.Kiosco.KioscoLayout.PlayerSpot;

        /// <summary>The config's tuning revision: 2 since the Kiosco realism feature retuned the air (SetupKiosco migrates an
        /// older asset's fog and ambient to the new defaults once).</summary>
        public const int CurrentRevision = 3;

        [HideInInspector] public int Revision;

        [Header("Fog (GM-35)")]
        [Tooltip("Gamma: a thin blue-grey highland haze (the Kiosco realism feature; the standalone's was an indigo-violet); " +
                 "blended toward the palette horizon by FogHorizonBlend (GM-17).")]
        public Color FogColor = new Color32(0x2C, 0x30, 0x3A, 0xFF);
        [Tooltip("Exponential: transmittance = exp(−density × distance). The cathedral, 44 m ahead, keeps about 70%.")]
        public float FogDensity = 0.008f;
        [Range(0f, 1f)] public float FogHorizonBlend = 0.1f;
        [Tooltip("Idle (GM-35): the fog closes in and turns a lamplit grey-violet (the standalone's FOG_IDLE, linear 0.075, " +
                 "0.072, 0.115) as Idle rises; playing clears it as Idle falls.")]
        public Color IdleFogColor = new Color32(0x4E, 0x4D, 0x5F, 0xFF);
        public float IdleFogDensity = 0.03f;

        [Header("Key light (GM-18)")]
        [Tooltip("The chandelier over the marimba (the standalone's (0, 4.2, −0.2), z flipped).")]
        public Vector3 KeyLightPosition = new Vector3(0f, 4.2f, 0.2f);
        public float KeyLightIntensity = 1f;

        [Header("Ambient (5.2)")]
        [Tooltip("The hemisphere ambient (gamma): a cool moonlit sky over the lamps' warm bounce from the stone, dimmer than the " +
                 "standalone's so the fixtures carry the night (the Kiosco realism feature).")]
        public Color AmbientSky = new Color32(0x2F, 0x37, 0x49, 0xFF);
        public Color AmbientGround = new Color32(0x4A, 0x3D, 0x30, 0xFF);
        public float AmbientIntensity = 0.85f;

        [Header("Baked lights (GM-35, 5.2)")]
        [Tooltip("plaza.js's eleven point lights, all Baked (z flipped), converted as Pakal's are: the colour is the standalone's " +
                 "normalised to its brightest channel (gamma), the intensity its brightest channel over π. The ones driven by " +
                 "channels bake at their idle level; their reactive part is a light pool. Since the Kiosco visual-quality pass " +
                 "each castillo has its own rosa light 3 m in front of its tower, as the front-right one's (Castillo2–4).")]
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
            new BakedPointLight { Name = "Castillo", Position = new Vector3(17.38f, 2.7f, 17.38f), Color = new Color32(0xFF, 0x2E, 0x88, 0xFF), Intensity = 1.91f, Range = 14f },
            new BakedPointLight { Name = "Castillo2", Position = new Vector3(-17.38f, 2.7f, 17.38f), Color = new Color32(0xFF, 0x2E, 0x88, 0xFF), Intensity = 1.91f, Range = 14f },
            new BakedPointLight { Name = "Castillo3", Position = new Vector3(-17.38f, 2.7f, -17.38f), Color = new Color32(0xFF, 0x2E, 0x88, 0xFF), Intensity = 1.91f, Range = 14f },
            new BakedPointLight { Name = "Castillo4", Position = new Vector3(17.38f, 2.7f, -17.38f), Color = new Color32(0xFF, 0x2E, 0x88, 0xFF), Intensity = 1.91f, Range = 14f },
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
            new LightPool { Name = "Castillo", Position = new Vector3(17.38f, 2.7f, 17.38f), Color = new Color32(0xFF, 0x2E, 0x88, 0xFF), Gain = 9f, Range = 14f, SafeChannel = 7 },
        };

        [Header("Lightmaps (5.2)")]
        [Tooltip("Texels per metre on the bandstand and the kiosk; the plaza, the portales, the cathedral and the hills bake at FarTexelsPerMeter.")]
        public float NearTexelsPerMeter = 10f;
        public float FarTexelsPerMeter = 3f;
        public int MaxLightmapSize = 2048;

        [Header("Motion (GM-35, XR-06; part 3)")]
        [Tooltip("The garland's flowers open toward the player on each strike of their pitch class (NM_Lit's pump, the tips " +
                 "most): metres, ≤ XR-06's 0.08.")]
        public float FlowerOpen = 0.04f;
        public float FlowerOpenHz = 1.2f;
        public float FlowerOpenTau = 0.5f;
        [Tooltip("The vane's slow sway about its spindle (the standalone's 0.25 rad × sin(0.07 t)): peak 1°/s, within XR-06's 2°/s.")]
        public float VaneSwayDegrees = 14.3f;
        public float VaneSwayHz = 0.0111f;
        [Tooltip("NM_Glow's drift (speed m/s, height m, sway m): the globos rise always, more of them in the Surge; the " +
                 "wheels' sparks fall (a negative speed) in the Surge. The kit stands each at its phase × the height.")]
        public Vector3 GlobosDrift = new Vector3(0.42f, 75f, 1.4f);
        public Vector3 GlobosSurgeDrift = new Vector3(0.9f, 60f, 1.2f);
        public Vector3 SparksDrift = new Vector3(-1.3f, 6.5f, 0.3f);
        [Tooltip("The mist sheets on the Idle channel: base + gain × Idle^1.4 (the standalone's 0.2 → 0.85).")]
        public float MistBase = 0.2f;
        public float MistGain = 0.65f;

        [Header("The castillo's Surge (GM-35; part 3)")]
        [Tooltip("Each wheel lights WheelStagger s after the one below it, over WheelLightUp s, and goes dark between " +
                 "WheelFadeStart and WheelFadeEnd s into the Surge.")]
        public float WheelStagger = 0.7f;
        public float WheelLightUp = 0.6f;
        public float WheelFadeStart = 8f;
        public float WheelFadeEnd = 9f;
        [Tooltip("Spin, rad/s: the wheels turn slowly always and fast when lit (alternate wheels the other way).")]
        public float WheelIdleSpin = 0.15f;
        public float WheelSurgeSpin = 7.5f;
        [Tooltip("A lit wheel's glow over its resting glow (the standalone's 0.35 → 7).")]
        public float WheelSurgeGlow = 20f;
        [Tooltip("The wheels' fire at rest (the Kiosco realism feature, part 3): 0, the cane pinwheels dark until the Surge.")]
        public float WheelRestGlow = 0f;
        [Tooltip("The crown lights at CrownLit s, rises CrownRise m between CrownRiseStart and CrownRiseEnd s, spinning at " +
                 "CrownSpin rad/s, and is gone at CrownEnd s.")]
        public float CrownLit = 3.8f;
        public float CrownRiseStart = 4.6f;
        public float CrownRiseEnd = 7.2f;
        public float CrownRise = 22f;
        public float CrownSpin = 9f;
        public float CrownIdleSpin = 0.2f;
        public float CrownEnd = 9.5f;
        [Tooltip("The crown's glow lit over its resting glow (the standalone's 0.5 → 7).")]
        public float CrownSurgeGlow = 14f;
        [Tooltip("The crown's fire at rest (the Kiosco realism feature, part 3): 0, dark until it lights in the Surge.")]
        public float CrownRestGlow = 0f;
        [Tooltip("The burst at the top of the crown's flight: from CrownRiseEnd for BurstSeconds, growing to " +
                 "0.5 + BurstScale × √t m and fading from BurstGlow.")]
        public float BurstSeconds = 2.5f;
        public float BurstScale = 9f;
        public float BurstGlow = 6f;
    }
}
