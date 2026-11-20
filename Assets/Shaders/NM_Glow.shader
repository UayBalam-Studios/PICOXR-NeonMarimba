// Neon Marimba additive glow (PRD GM-20 – GM-24, TECH-10): trails, particles, lasers, shafts, star quads, halos and
// the aurora. Color = vertex color × (_Tint, KeyColor × _Tint or palette line color × _Tint), shaped by _Shape (a soft
// strip across one UV axis with optional fades along the other, a round dot, a four-point star, flat, or a thin ring),
// optionally scaled by a lane's energy (_LaneBase + energy), a flash-limited register (_SafeBase + _SafeGain × safe ×
// boost, for large elements, GM-15) and/or the Surge envelope. Optional camera-facing billboard, or a vertical vertex
// wave traveling along the strip on ambient time.
// GM-18 (Selva, Phase 10): _Channel scales by a channel (_ChannelBase + _ChannelGain × x, x = the demo's drive) from
// _NM_Channels, or from the flash-limited _NM_ChannelsSafe × SafeMaxBoost with _ChannelSafe; _VertexChannel takes the
// channel per vertex from TEXCOORD1.x instead (merged glow cards); colour source Channel lights in that channel's
// colour. _Fog multiplies by the demo's fog factor (additive glows fade, they don't turn grey).
// GM-30 (the crypt's jade mask): colour source PitchLean starts at _Tint and leans toward its pitch class's lane colour as
// the channel rises (fully at 2/3 of the drive), at 45 % outside the highlighted scale (GM-28).
// GM-30, Phase 16: _Drift (the standalone's drift: the motes and the copal smoke). Every vertex of a mote shares UV0 = (its
// phase, its speed) and stands at its phase × _Drift.y above its base, so the mesh fills the volume it drifts through:
// it rises at _Drift.x × (0.5 + speed) m/s, wraps after _Drift.y metres, sways ±_Drift.z, and fades in and out at the
// ends. _SurgeRise: the glow fills along its strip from 0 up to the Surge envelope (the lords' beams); _SurgeBoost lifts
// it by 1 + boost × the envelope (the holo cone's peak).
// GM-35 (the kiosk's chandelier): channel 24 is the harmony (the strongest pitch class's level, as NM_Lit reads it), and
// colour source Harmony lights in that pitch class's lane colour. A negative drift speed falls instead (the castillo's
// sparks): the kit stands each one its phase × the height below its rest point, and it sinks from there.
Shader "NeonMarimba/NM_Glow"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1, 1, 1, 1)
        [Enum(Tint, 0, KeyColor, 1, Line, 2, Channel, 3, PitchLean, 4, Harmony, 5)] _ColorSource ("Color Source", Float) = 0
        [Enum(Strip, 0, Round, 1, Star, 2, Flat, 3, Ring, 4)] _Shape ("Shape", Float) = 0
        _Intensity ("Intensity", Float) = 1
        [Toggle] _UseLaneEnergy ("Scale By Lane Energy", Float) = 0
        _Lane ("Lane", Float) = 0
        _LaneBase ("Lane Base (added to the energy)", Float) = 0
        [Toggle] _UseSafeRegister ("Scale By Safe Register", Float) = 0
        [Enum(Low, 0, Mid, 1, High, 2, Global, 3)] _SafeChannel ("Safe Channel", Float) = 3
        _SafeBase ("Safe Base", Float) = 1
        _SafeGain ("Safe Gain", Float) = 1
        _Channel ("Channel (_NM_Channels index, -1 = none)", Float) = -1
        [Toggle] _ChannelSafe ("Channel Is Flash-Limited (_NM_ChannelsSafe)", Float) = 0
        [Toggle] _VertexChannel ("Channel Per Vertex (TEXCOORD1.x)", Float) = 0
        _ChannelBase ("Channel Base", Float) = 0.2
        _ChannelGain ("Channel Gain", Float) = 1
        [Toggle] _Fog ("Fog", Float) = 0
        _FogScale ("Fog Scale", Float) = 1
        [Toggle] _SurgeDrive ("Scale By Surge Envelope", Float) = 0
        _SurgeAlpha ("Surge Alpha", Float) = 0.8
        [Enum(U, 0, V, 1)] _AcrossAxis ("Across Axis", Float) = 0
        _Softness ("Edge Softness (0..0.5)", Range(0.001, 0.5)) = 0.5
        _AlongFade ("Fade Along (0..1)", Range(0, 1)) = 0
        _EndSoftness ("Soft Ends Along (0 = off)", Range(0, 0.5)) = 0
        _RingWidth ("Ring Width (UV radius)", Range(0.01, 0.5)) = 0.08
        _WaveAmplitude ("Vertical Wave Amplitude (m)", Float) = 0
        _WaveHz ("Wave Frequency (Hz)", Float) = 0.08
        _WaveCycles ("Wave Cycles Along The Strip", Float) = 2
        _Drift ("Drift (speed m/s, negative falls; height m; sway m; height 0 = off)", Vector) = (0, 0, 0, 0)
        [Toggle] _SurgeRise ("Fill Along To The Surge Envelope", Float) = 0
        _SurgeBoost ("Surge Boost (× envelope)", Float) = 0
        [Toggle] _Billboard ("Billboard", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "NM_Glow"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NM_Common.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _ColorSource;
                float _Shape;
                float _Intensity;
                float _UseLaneEnergy;
                float _Lane;
                float _LaneBase;
                float _UseSafeRegister;
                float _SafeChannel;
                float _SafeBase;
                float _SafeGain;
                float _Channel;
                float _ChannelSafe;
                float _VertexChannel;
                float _ChannelBase;
                float _ChannelGain;
                float _Fog;
                float _FogScale;
                float _SurgeDrive;
                float _SurgeAlpha;
                float _AcrossAxis;
                float _Softness;
                float _AlongFade;
                float _EndSoftness;
                float _RingWidth;
                float _WaveAmplitude;
                float _WaveHz;
                float _WaveCycles;
                float _Billboard;
                float4 _Drift;
                float _SurgeRise;
                float _SurgeBoost;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 channelData : TEXCOORD1; // _VertexChannel: x = channel
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                half drift = 1.0h;

                if (_Billboard > 0.5)
                {
                    // The object's origin stays put; its local XY offset is applied in view space.
                    float3 centerVS = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                    float3 scale = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), 1.0);
                    float3 positionVS = centerVS + float3(input.positionOS.xy * scale.xy, 0.0);
                    output.positionCS = TransformWViewToHClip(positionVS);
                    output.positionWS = TransformObjectToWorld(float3(0, 0, 0));
                }
                else
                {
                    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                    if (_Drift.y > 0.0)
                    {
                        // The mote's height above its base: its phase at rest, rising and wrapping as time passes.
                        float time = _NM_Time.y;
                        float start = input.uv.x * _Drift.y;
                        float height = fmod(start + time * abs(_Drift.x) * (0.5 + input.uv.y), _Drift.y);
                        positionWS.y += (_Drift.x < 0.0 ? -1.0 : 1.0) * (height - start);
                        positionWS.x += sin(time * 0.6 + input.uv.x * 41.0) * _Drift.z;
                        positionWS.z += cos(time * 0.45 + input.uv.x * 27.0) * _Drift.z;
                        drift = smoothstep(0.0, 0.12 * _Drift.y, height) * (1.0 - smoothstep(0.8 * _Drift.y, _Drift.y, height));
                    }
                    if (_WaveAmplitude > 0.0)
                    {
                        float along = _AcrossAxis > 0.5 ? input.uv.x : input.uv.y;
                        positionWS.y += _WaveAmplitude * sin(6.2831853 * (_WaveHz * _NM_Time.y + _WaveCycles * along));
                    }

                    output.positionCS = TransformWorldToHClip(positionWS);
                    output.positionWS = positionWS;
                }

                int channel = (int)round(_VertexChannel > 0.5 ? input.channelData.x : _Channel);
                half x = 0.0h;
                if (channel >= 0)
                {
                    float level = _ChannelSafe > 0.5 ? NM_SafeChannelBoost(channel) : (channel == NM_HARMONY ? NM_Harmony() : NM_Channel(channel));
                    x = pow(saturate(level), 1.4h);
                }
                int colorSource = (int)round(_ColorSource);
                half3 source = colorSource == 1 ? _NM_KeyColor.rgb * _Tint.rgb
                    : colorSource == 2 ? _NM_LineColor.rgb * _Tint.rgb
                    : colorSource == 3 ? NM_ChannelColorFor(channel) * _Tint.rgb
                    : colorSource == 4 ? lerp(_Tint.rgb, NM_ChannelColorFor(channel), saturate(1.5h * x)) * NM_PitchClassDim(channel)
                    : colorSource == 5 ? NM_HarmonyColor() * _Tint.rgb
                    : _Tint.rgb;
                half scale = _Intensity;
                if (channel >= 0) scale *= _ChannelBase + _ChannelGain * x;
                if (_UseLaneEnergy > 0.5) scale *= _LaneBase + NM_LaneEnergy((int)round(_Lane));
                if (_UseSafeRegister > 0.5) scale *= _SafeBase + _SafeGain * NM_SafeBoost((int)round(_SafeChannel));
                if (_SurgeDrive > 0.5) scale *= _NM_State.z * _SurgeAlpha;
                scale *= 1.0 + _SurgeBoost * _NM_State.z;

                output.color = half4(input.color.rgb * source * scale * input.color.a * drift, 1.0);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                int shape = (int)round(_Shape);
                float across = _AcrossAxis > 0.5 ? input.uv.y : input.uv.x;
                float along = _AcrossAxis > 0.5 ? input.uv.x : input.uv.y;
                half profile;
                if (shape == 1)
                {
                    float r = length(input.uv * 2.0 - 1.0);
                    profile = saturate(1.0 - r) * saturate(1.0 - r);
                }
                else if (shape == 2)
                {
                    float2 p = abs(input.uv * 2.0 - 1.0);
                    half core = saturate(1.0 - length(p) * 2.5);
                    half rays = saturate(1.0 - p.x * 12.0) * saturate(1.0 - p.y) + saturate(1.0 - p.y * 12.0) * saturate(1.0 - p.x);
                    profile = saturate(core + rays);
                }
                else if (shape == 3)
                {
                    profile = 1.0;
                }
                else if (shape == 4)
                {
                    // A thin ring at 85% of the quad's half-size.
                    float r = length(input.uv * 2.0 - 1.0);
                    float aa = max(fwidth(r), 1e-4);
                    profile = 1.0 - smoothstep(_RingWidth - aa, _RingWidth + aa, abs(r - 0.85));
                }
                else
                {
                    profile = smoothstep(0.0, _Softness, across) * smoothstep(0.0, _Softness, 1.0 - across);
                }

                profile *= lerp(1.0, 1.0 - saturate(along), _AlongFade);
                if (_SurgeRise > 0.5) profile *= saturate((_NM_State.z * 1.15 - along) / 0.15);
                if (_EndSoftness > 0.0) profile *= smoothstep(0.0, _EndSoftness, along) * smoothstep(0.0, _EndSoftness, 1.0 - along);
                if (_Fog > 0.5) profile *= NM_FogFactor(input.positionWS, _FogScale);
                return half4(input.color.rgb * profile, 1.0);
            }
            ENDHLSL
        }
    }
}
