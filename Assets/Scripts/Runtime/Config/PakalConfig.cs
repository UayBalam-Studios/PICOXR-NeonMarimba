using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// Tumba de Pakal's world tunables (GM-30): the crypt's fog, the key light for dynamic objects and the gray box's
    /// ambient, from the reference standalone (Reference/tumba_de_pakal_src, app.js's environment). Phase 15 adds the
    /// baked lights and lightmap densities.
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

        [Header("Ambient (5.2; until Phase 15 bakes the crypt)")]
        [Tooltip("The standalone's hemisphere ambient: sky and ground (gamma).")]
        public Color AmbientSky = new Color32(0x3E, 0x47, 0x47, 0xFF);
        public Color AmbientGround = new Color32(0x35, 0x2F, 0x29, 0xFF);
        public float AmbientIntensity = 1f;
    }
}
