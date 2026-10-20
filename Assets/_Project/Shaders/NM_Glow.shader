// Neon Marimba additive glow (PRD GM-20 – GM-24, TECH-10): trails, particles, lasers, shafts and star quads.
// Color = vertex color × (_Tint, KeyColor × _Tint or palette line color × _Tint), shaped by _Shape (a soft strip
// across one UV axis with an optional fade along the other, a round dot, a four-point star, or flat), optionally
// scaled by a lane's energy and/or the Surge envelope. Optional camera-facing billboard.
Shader "NeonMarimba/NM_Glow"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1, 1, 1, 1)
        [Enum(Tint, 0, KeyColor, 1, Line, 2)] _ColorSource ("Color Source", Float) = 0
        [Enum(Strip, 0, Round, 1, Star, 2, Flat, 3)] _Shape ("Shape", Float) = 0
        _Intensity ("Intensity", Float) = 1
        [Toggle] _UseLaneEnergy ("Scale By Lane Energy", Float) = 0
        _Lane ("Lane", Float) = 0
        [Toggle] _SurgeDrive ("Scale By Surge Envelope", Float) = 0
        _SurgeAlpha ("Surge Alpha", Float) = 0.8
        [Enum(U, 0, V, 1)] _AcrossAxis ("Across Axis", Float) = 0
        _Softness ("Edge Softness (0..0.5)", Range(0.001, 0.5)) = 0.5
        _AlongFade ("Fade Along (0..1)", Range(0, 1)) = 0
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
                float _SurgeDrive;
                float _SurgeAlpha;
                float _AcrossAxis;
                float _Softness;
                float _AlongFade;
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
                    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                }

                int colorSource = (int)round(_ColorSource);
                half3 source = colorSource == 1 ? _NM_KeyColor.rgb * _Tint.rgb
                    : colorSource == 2 ? _NM_LineColor.rgb * _Tint.rgb
                    : _Tint.rgb;
                half scale = _Intensity;
                if (_UseLaneEnergy > 0.5) scale *= NM_LaneEnergy((int)round(_Lane));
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
                else
                {
                    profile = smoothstep(0.0, _Softness, across) * smoothstep(0.0, _Softness, 1.0 - across);
                }

                profile *= lerp(1.0, 1.0 - saturate(along), _AlongFade);
                return half4(input.color.rgb * profile, 1.0);
            }
            ENDHLSL
        }
    }
}
