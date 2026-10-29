using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>Cached shader property ids for the NM globals (GM-18).</summary>
    public static class ShaderIds
    {
        // Reactive globals (ReactiveGlobals).
        public static readonly int LaneEnergy = Shader.PropertyToID("_NM_LaneEnergy");
        public static readonly int LaneColor = Shader.PropertyToID("_NM_LaneColor");
        public static readonly int RegisterSafe = Shader.PropertyToID("_NM_RegisterSafe");
        public static readonly int SafeMaxBoost = Shader.PropertyToID("_NM_SafeMaxBoost");
        public static readonly int KeyColor = Shader.PropertyToID("_NM_KeyColor");
        public static readonly int State = Shader.PropertyToID("_NM_State");
        public static readonly int SkyTop = Shader.PropertyToID("_NM_SkyTop");
        public static readonly int SkyHorizon = Shader.PropertyToID("_NM_SkyHorizon");
        public static readonly int GroundColor = Shader.PropertyToID("_NM_GroundColor");
        public static readonly int LineColor = Shader.PropertyToID("_NM_LineColor");
        public static readonly int Ripples = Shader.PropertyToID("_NM_Ripples");
        public static readonly int RippleColors = Shader.PropertyToID("_NM_RippleColors");
        public static readonly int RippleShape = Shader.PropertyToID("_NM_RippleShape");
        public static readonly int RippleNotes = Shader.PropertyToID("_NM_RippleNotes");
        public static readonly int Energy = Shader.PropertyToID("_NM_Energy");
        public static readonly int PulseShape = Shader.PropertyToID("_NM_PulseShape");
        public static readonly int NoteTint = Shader.PropertyToID("_NM_NoteTint");
        public static readonly int Time = Shader.PropertyToID("_NM_Time");
        public static readonly int Channels = Shader.PropertyToID("_NM_Channels");
        public static readonly int ChannelsSafe = Shader.PropertyToID("_NM_ChannelsSafe");
        public static readonly int ChannelColor = Shader.PropertyToID("_NM_ChannelColor");
        public static readonly int Fog = Shader.PropertyToID("_NM_Fog");
        public static readonly int KeyLight = Shader.PropertyToID("_NM_KeyLight");
        public static readonly int ScaleMask = Shader.PropertyToID("_NM_ScaleMask");
        public static readonly int Pools = Shader.PropertyToID("_NM_Pools");
        public static readonly int PoolColors = Shader.PropertyToID("_NM_PoolColors");
        public static readonly int Scope = Shader.PropertyToID("_NM_Scope");

        // Instrument globals (InstrumentGlobals).
        public static readonly int BarGlow = Shader.PropertyToID("_NM_BarGlow");
        public static readonly int BarHighlight = Shader.PropertyToID("_NM_BarHighlight");
        public static readonly int BarColor = Shader.PropertyToID("_NM_BarColor");
        public static readonly int BarLowMidi = Shader.PropertyToID("_NM_BarLowMidi");
        public static readonly int Mallet = Shader.PropertyToID("_NM_Mallet");
        public static readonly int MalletColorLeft = Shader.PropertyToID("_NM_MalletColorL");
        public static readonly int MalletColorRight = Shader.PropertyToID("_NM_MalletColorR");
    }
}
