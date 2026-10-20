using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>Cached shader property ids for the NM globals (GM-18) and NM material properties.</summary>
    public static class ShaderIds
    {
        public static readonly int BarGlow = Shader.PropertyToID("_NM_BarGlow");
        public static readonly int BarHighlight = Shader.PropertyToID("_NM_BarHighlight");
        public static readonly int BarColor = Shader.PropertyToID("_NM_BarColor");
        public static readonly int Mallet = Shader.PropertyToID("_NM_Mallet");
        public static readonly int MalletColorLeft = Shader.PropertyToID("_NM_MalletColorL");
        public static readonly int MalletColorRight = Shader.PropertyToID("_NM_MalletColorR");
        public static readonly int KeyColor = Shader.PropertyToID("_NM_KeyColor");
    }
}
