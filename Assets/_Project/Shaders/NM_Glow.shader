// Neon Marimba additive glow (PRD GM-20 – GM-24, TECH-10): trails, particles, lasers, shafts, star quads, halos and
// the aurora. Color = vertex color × (_Tint, KeyColor × _Tint or palette line color × _Tint), shaped by _Shape (a soft
// strip across one UV axis with optional fades along the other, a round dot, a four-point star, flat, or a thin ring),
// optionally scaled by a lane's energy (_LaneBase + energy), a flash-limited register (_SafeBase + _SafeGain × safe ×
// boost, for large elements, GM-15) and/or the Surge envelope. Optional camera-facing billboard, or a vertical vertex
// wave traveling along the strip on ambient time.
Shader "NeonMarimba/NM_Glow"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1, 1, 1, 1)
        [Enum(Tint, 0, KeyColor, 1, Line, 2)] _ColorSource ("Color Source", Float) = 0
        [Enum(Strip, 0, Round, 1, Star, 2, Flat, 3, Ring, 4)] _Shape ("Shape", Float) = 0
        _Intensity ("Intensity", Float) = 1
        [Toggle] _UseLaneEnergy ("Scale By Lane Energy", Float) = 0
        _Lane ("Lane", Float) = 0
        _LaneBase ("Lane Base (added to the energy)", Float) = 0
        [Toggle] _UseSafeRegister ("Scale By Safe Register", Float) = 0
        [Enum(Low, 0, Mid, 1, High, 2, Global, 3)] _SafeChannel ("Safe Channel", Float) = 3
        _SafeBase ("Safe Base", Float) = 1
        _SafeGain ("Safe Gain", Float) = 1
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
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                if (_Billboard > 0.5)
                {
                    // The object's origin stays put; its local XY offset is applied in view space.
                    float3 centerVS = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                    float3 scale = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), 1.0);
                    float3 positionVS = centerVS + float3(input.positionOS.xy * scale.xy, 0.0);
                    output.positionCS = TransformWViewToHClip(positionVS);
                }
                else
                {
                    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                    if (_WaveAmplitude > 0.0)
                    {
                        float along = _AcrossAxis > 0.5 ? input.uv.x : input.uv.y;
                        positionWS.y += _WaveAmplitude * sin(6.2831853 * (_WaveHz * _NM_Time.y + _WaveCycles * along));
                    }

                    output.positionCS = TransformWorldToHClip(positionWS);
                }

                int colorSource = (int)round(_ColorSource);
                half3 source = colorSource == 1 ? _NM_KeyColor.rgb * _Tint.rgb
                    : colorSource == 2 ? _NM_LineColor.rgb * _Tint.rgb
                    : _Tint.rgb;
                half scale = _Intensity;
                if (_UseLaneEnergy > 0.5) scale *= _LaneBase + NM_LaneEnergy((int)round(_Lane));
                if (_UseSafeRegister > 0.5) scale *= _SafeBase + _SafeGain * NM_SafeBoost((int)round(_SafeChannel));
                if (_SurgeDrive > 0.5) scale *= _NM_State.z * _SurgeAlpha;

                output.color = half4(input.color.rgb * source * scale * input.color.a, 1.0);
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
                    // A thin ring at 85% of the quad's half-size (Celestial orb halos).
                    float r = length(input.uv * 2.0 - 1.0);
                    float aa = max(fwidth(r), 1e-4);
                    profile = 1.0 - smoothstep(_RingWidth - aa, _RingWidth + aa, abs(r - 0.85));
                }
                else
                {
                    profile = smoothstep(0.0, _Softness, across) * smoothstep(0.0, _Softness, 1.0 - across);
                }

                profile *= lerp(1.0, 1.0 - saturate(along), _AlongFade);
                if (_EndSoftness > 0.0) profile *= smoothstep(0.0, _EndSoftness, along) * smoothstep(0.0, _EndSoftness, 1.0 - along);
                return half4(input.color.rgb * profile, 1.0);
            }
            ENDHLSL
        }
    }
}
