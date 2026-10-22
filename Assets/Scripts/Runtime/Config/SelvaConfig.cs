using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>Selva Lacandona's world tunables (GM-20): fog and the fixed key light for dynamic objects.</summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Selva Config", fileName = "SelvaConfig")]
    public sealed class SelvaConfig : ScriptableObject
    {
        [Header("Fog (GM-20)")]
        [Tooltip("Gamma; blended toward the palette horizon by FogHorizonBlend (GM-17).")]
        public Color FogColor = new Color32(0x09, 0x0B, 0x0B, 0xFF);
        [Tooltip("Exponential squared.")]
        public float FogDensity = 0.012f;
        [Range(0f, 1f)] public float FogHorizonBlend = 0.25f;

        [Header("Key light (GM-18)")]
        [Tooltip("The demo's cyan overhead fill; _NM_KeyLight points from the deck center toward it.")]
        public Vector3 KeyLightPosition = new Vector3(0f, 5.5f, -0.5f);
        public float KeyLightIntensity = 1f;
    }
}
