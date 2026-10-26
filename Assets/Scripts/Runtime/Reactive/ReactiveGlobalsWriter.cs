using UayBalam.NeonMarimba.Config;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// The GM-18 globals that don't depend on play: pitch-class lane colours (sonochromatic, GM-12), channel colours,
    /// the key light, the fog and the palette. ReactiveGlobals writes them with the live palette every frame; the
    /// Editor writes them with idle values before a lightmap bake or a render check (EditorGlobals), so baked emission
    /// and the key light match the game. Allocates nothing.
    /// </summary>
    public static class ReactiveGlobalsWriter
    {
        /// <summary>Lanes 0–11: the pitch classes' colours (linear); lanes 12+ are the KeyColor, set per frame.</summary>
        public static void FillPitchLaneColors(Vector4[] laneColors)
        {
            for (int pc = 0; pc < 12; pc++) laneColors[pc] = PitchColorMap.LaneColor(pc).linear;
        }

        public static void FillChannelColors(ReactiveConfig config, Vector4[] channelColors)
        {
            for (int c = 0; c < channelColors.Length; c++) channelColors[c] = config.ChannelColors[c].linear;
        }

        /// <summary>_NM_KeyLight: the unit direction toward the key light from the deck center, w = intensity.</summary>
        public static Vector4 KeyLight(SelvaConfig selva)
        {
            Vector3 key = selva.KeyLightPosition.normalized;
            return new Vector4(key.x, key.y, key.z, selva.KeyLightIntensity);
        }

        /// <summary>_NM_Fog: the fog colour leaning toward the palette horizon (GM-17), linear; w = exponential density.</summary>
        public static Vector4 Fog(SelvaConfig selva, Color skyHorizon)
        {
            Color fog = Color.Lerp(selva.FogColor, skyHorizon, selva.FogHorizonBlend).linear;
            return new Vector4(fog.r, fog.g, fog.b, selva.FogDensity);
        }

        /// <summary>_NM_PulseShape: travelling pulses' speed (m/s), length (m), lifetime (s); w = the Intensity lift.</summary>
        public static Vector4 PulseShape(ReactiveConfig config) =>
            new Vector4(config.PulseSpeed, config.PulseLength, config.PulseLifetime, config.IntensityLift);

        /// <summary>The palette colours (authored in gamma, written linear).</summary>
        public static void WritePalette(Color skyTop, Color skyHorizon, Color ground, Color line)
        {
            Shader.SetGlobalColor(ShaderIds.SkyTop, skyTop.linear);
            Shader.SetGlobalColor(ShaderIds.SkyHorizon, skyHorizon.linear);
            Shader.SetGlobalColor(ShaderIds.GroundColor, ground.linear);
            Shader.SetGlobalColor(ShaderIds.LineColor, line.linear);
        }
    }
}
