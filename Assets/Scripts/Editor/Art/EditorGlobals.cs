using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// The GM-18 shader globals in the Editor, where ReactiveGlobals doesn't run: before a lightmap bake (so the Meta
    /// pass bakes the emissives in their idle colours and the reflection probe sees the key light) and before a render
    /// check. Writes what the game starts with (ReactiveGlobalsWriter, the scenario's minor palette, KeyColor at hue 0,
    /// no ripples, every pitch class in scale, the Standard marimba's bars at rest), plus an optional Surge envelope, Idle
    /// level and struck notes (their bars glowing, for the note lanterns) to preview those states.
    /// </summary>
    public static class EditorGlobals
    {
        public static void PushIdle(ReactiveConfig config, SelvaConfig selva, ScenarioDefinition definition,
            float surge = 0f, float idle = 0f, float[] channels = null, int[] struckNotes = null)
        {
            int low = RangePreset.Standard.LowMidi();
            var barColors = new Vector4[BarGlowState.Capacity];
            var barGlow = new float[BarGlowState.Capacity];
            var highlight = new float[BarGlowState.Capacity];
            for (int i = 0; i < barColors.Length; i++)
            {
                barColors[i] = low + i <= RangePreset.Standard.HighMidi() ? (Vector4)PitchColorMap.NoteColor(low + i).linear : Vector4.zero;
                highlight[i] = 1f;
            }

            if (struckNotes != null)
                foreach (int midi in struckNotes)
                    if (midi - low >= 0 && midi - low < barGlow.Length) barGlow[midi - low] = 1f;
            Shader.SetGlobalVectorArray(ShaderIds.BarColor, barColors);
            Shader.SetGlobalFloatArray(ShaderIds.BarGlow, barGlow);
            Shader.SetGlobalFloatArray(ShaderIds.BarHighlight, highlight);
            Shader.SetGlobalFloat(ShaderIds.BarLowMidi, low);

            var lanes = new Vector4[ReactiveState.LaneCount];
            ReactiveGlobalsWriter.FillPitchLaneColors(lanes);
            Color key = Color.HSVToRGB(0f, config.KeySaturation, 1f);
            for (int lane = 12; lane < lanes.Length; lane++) lanes[lane] = key.linear;
            var channelColors = new Vector4[ChannelState.SafeCount];
            ReactiveGlobalsWriter.FillChannelColors(config, channelColors);

            var palette = new PaletteBlender();
            palette.SetPalette(definition.Palette);
            palette.Update(0f, key);
            ReactiveGlobalsWriter.WritePalette(palette.SkyTop, palette.SkyHorizon, palette.Ground, palette.Line);

            var values = new float[ChannelState.ChannelCount];
            if (channels != null) System.Array.Copy(channels, values, Mathf.Min(channels.Length, values.Length));
            values[ChannelState.Surge] = surge;
            values[ChannelState.Idle] = idle;
            var safe = new float[ChannelState.SafeCount];
            System.Array.Copy(values, safe, safe.Length);

            var ripples = new Vector4[8];
            for (int i = 0; i < ripples.Length; i++) ripples[i] = new Vector4(0f, 0f, 0f, -1000f);
            ReactivityLevelSettings level = config.GetLevel(config.ReactivityDefault);

            Shader.SetGlobalFloatArray(ShaderIds.LaneEnergy, new float[ReactiveState.LaneCount]);
            Shader.SetGlobalVectorArray(ShaderIds.LaneColor, lanes);
            Shader.SetGlobalVector(ShaderIds.RegisterSafe, Vector4.zero);
            Shader.SetGlobalFloat(ShaderIds.SafeMaxBoost, level.SafeMaxBoost);
            Shader.SetGlobalColor(ShaderIds.KeyColor, key.linear);
            Shader.SetGlobalVector(ShaderIds.State, new Vector4(0f, 0f, surge, idle));
            Shader.SetGlobalVectorArray(ShaderIds.Ripples, ripples);
            Shader.SetGlobalVectorArray(ShaderIds.RippleColors, new Vector4[8]);
            Shader.SetGlobalVector(ShaderIds.RippleShape,
                new Vector4(config.RippleSpeed, config.RippleWidth, level.RippleLifetime, level.RippleMaxAlpha));
            Shader.SetGlobalVector(ShaderIds.Time, Vector4.zero);
            Shader.SetGlobalFloatArray(ShaderIds.Channels, values);
            Shader.SetGlobalFloatArray(ShaderIds.ChannelsSafe, safe);
            Shader.SetGlobalVectorArray(ShaderIds.ChannelColor, channelColors);
            Shader.SetGlobalVector(ShaderIds.Fog, ReactiveGlobalsWriter.Fog(selva, palette.SkyHorizon));
            Shader.SetGlobalVector(ShaderIds.KeyLight, ReactiveGlobalsWriter.KeyLight(selva));
            Shader.SetGlobalFloat(ShaderIds.ScaleMask, ScaleMath.AllPitchClasses);
        }
    }
}
