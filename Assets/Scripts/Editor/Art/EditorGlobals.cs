using System.Collections.Generic;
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
    /// level and struck notes (their bars glowing, for the note lanterns) to preview those states. <see cref="PushStrikes"/>
    /// then plays a strike sequence through the game's own reactive state, to preview the world as it answers the mallets.
    /// </summary>
    public static class EditorGlobals
    {
        /// <summary>One strike to preview: when (s), the MIDI note, its velocity 0..1 and where the mallet hit (world).</summary>
        public readonly struct PreviewStrike
        {
            public readonly float Time;
            public readonly int Midi;
            public readonly float Velocity;
            public readonly Vector3 Position;

            public PreviewStrike(float time, int midi, float velocity, Vector3 position)
            {
                Time = time;
                Midi = midi;
                Velocity = velocity;
                Position = position;
            }
        }

        /// <summary>The game's frame step for the preview (PERF-01's 72 Hz).</summary>
        public const float PreviewStep = 1f / 72f;

        /// <param name="world">The world's config (SelvaConfig, PakalConfig, KioscoConfig): its fog and key light, and its light pools when it has any.</param>
        public static void PushIdle(ReactiveConfig config, ScriptableObject world, ScenarioDefinition definition,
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
            var notes = new Vector4[8];
            for (int i = 0; i < notes.Length; i++) notes[i] = new Vector4(-1f, -1f, 0f, 0f);

            Shader.SetGlobalVectorArray(ShaderIds.Ripples, ripples);
            Shader.SetGlobalVectorArray(ShaderIds.RippleColors, new Vector4[8]);
            Shader.SetGlobalVectorArray(ShaderIds.RippleNotes, notes);
            Shader.SetGlobalVector(ShaderIds.RippleShape,
                new Vector4(config.RippleSpeed, config.RippleWidth, level.RippleLifetime, level.RippleMaxAlpha));
            Shader.SetGlobalVector(ShaderIds.Time, Vector4.zero);
            Shader.SetGlobalFloatArray(ShaderIds.Channels, values);
            Shader.SetGlobalFloatArray(ShaderIds.ChannelsSafe, safe);
            Shader.SetGlobalFloatArray(ShaderIds.Energy, new float[ChannelState.EnergyCount]);
            Shader.SetGlobalVector(ShaderIds.PulseShape, ReactiveGlobalsWriter.PulseShape(config));
            Shader.SetGlobalVector(ShaderIds.NoteTint, new Vector4(1f, 1f, 1f, 0f));
            Shader.SetGlobalVectorArray(ShaderIds.ChannelColor, channelColors);
            WorldLook.TryRead(world, out WorldLook look);
            Shader.SetGlobalVector(ShaderIds.Fog, ReactiveGlobalsWriter.Fog(look, palette.SkyHorizon));
            Shader.SetGlobalVector(ShaderIds.KeyLight, ReactiveGlobalsWriter.KeyLight(look));
            Shader.SetGlobalFloat(ShaderIds.ScaleMask, ScaleMath.AllPitchClasses);
            var pools = new Vector4[LightPools.Capacity];
            var poolColors = new Vector4[LightPools.Capacity];
            if (world is ILightPoolSource poolSource) LightPools.Fill(poolSource.Pools, poolSource.PoolOrigin, pools, poolColors);
            else LightPools.Clear(pools, poolColors);
            Shader.SetGlobalVectorArray(ShaderIds.Pools, pools);
            Shader.SetGlobalVectorArray(ShaderIds.PoolColors, poolColors);
            // A flat scope: the bake's reflection probe captures the console's screen, which reads it (an unset array poisoned
            // the crypt's first probe bake with non-finite values).
            Shader.SetGlobalFloatArray(ShaderIds.Scope, new float[ScopeTrace.Points]);
        }

        /// <summary>
        /// Plays <paramref name="strikes"/> (in time order, none from the looper) through ReactiveState, ChannelState,
        /// FlashLimiter, RippleBuffer and the meters as ReactiveGlobals does, at 72 Hz from 0 to <paramref name="time"/>,
        /// then writes the play-dependent globals over <see cref="PushIdle"/>'s (call it first): the lanes, the channels,
        /// their safe values and energy, the ripples and their notes, the note tint, the meters and the clock. Returns the channels and the
        /// ripples (for what the scripts draw: the drones).
        /// </summary>
        public static (ChannelState channels, RippleBuffer ripples) PushStrikes(ReactiveConfig config, float a4Hz, float loopReactiveScale, IReadOnlyList<PreviewStrike> strikes,
            float time)
        {
            var state = new ReactiveState(config, loopReactiveScale);
            var channels = new ChannelState(config, loopReactiveScale, a4Hz);
            var flash = new FlashLimiter(config);
            var ripples = new RippleBuffer(loopReactiveScale);
            var density = new DensityMeter(config);
            var surge = new SurgeMeter(config);
            var idle = new IdleTracker(config);
            var tint = new NoteTint(config);
            ReactivityLevel level = config.ReactivityDefault;
            state.SetLevel(level);
            channels.SetLevel(level);
            flash.SetLevel(level);

            int next = 0;
            float now = 0f;
            while (true)
            {
                while (next < strikes.Count && strikes[next].Time <= now)
                {
                    PreviewStrike strike = strikes[next++];
                    state.Strike(strike.Midi, strike.Velocity, false);
                    channels.Strike(strike.Midi, strike.Velocity, false);
                    ripples.Push(strike.Position, PitchColorMap.NoteColor(strike.Midi).linear, strike.Velocity, now, false, strike.Midi,
                        channels.FundamentalBand(strike.Midi));
                    density.AddStrike(now);
                    surge.AddStrike(strike.Velocity, false);
                    idle.OnStrike();
                    tint.Strike(PitchColorMap.NoteColor(strike.Midi).linear, strike.Velocity);
                }

                if (now >= time) break;
                float dt = Mathf.Min(PreviewStep, time - now);
                now += dt;
                idle.Tick(dt);
                state.Tick(dt, idle.Idle);
                channels.Tick(dt);
                density.Tick(now, dt);
                surge.Tick(dt);
                flash.Tick(dt, state.Raw);
                channels.SetMeters(surge.Envelope, idle.Idle, state.Mood, density.Intensity);
                flash.TickChannels(dt, channels.Channels);
                tint.Tick(dt, channels.Energy[ChannelState.EnergyOverall]);
            }

            Shader.SetGlobalFloatArray(ShaderIds.LaneEnergy, state.Visible);
            Shader.SetGlobalVector(ShaderIds.RegisterSafe, flash.RegisterSafe);
            Shader.SetGlobalVector(ShaderIds.State, new Vector4(state.Mood, density.Intensity, surge.Envelope, idle.Idle));
            Shader.SetGlobalVectorArray(ShaderIds.Ripples, ripples.Origins);
            Shader.SetGlobalVectorArray(ShaderIds.RippleColors, ripples.Colors);
            Shader.SetGlobalVectorArray(ShaderIds.RippleNotes, ripples.Notes);
            Shader.SetGlobalVector(ShaderIds.Time, new Vector4(now, now, 0f, 0f));
            Shader.SetGlobalFloatArray(ShaderIds.Channels, channels.Channels);
            Shader.SetGlobalFloatArray(ShaderIds.ChannelsSafe, flash.ChannelsSafe);
            Shader.SetGlobalFloatArray(ShaderIds.Energy, channels.Energy);
            Shader.SetGlobalVector(ShaderIds.NoteTint, tint.Value);
            return (channels, ripples);
        }
    }
}
