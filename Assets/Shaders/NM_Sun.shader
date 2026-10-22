// Synth Horizon's sun (PRD GM-20, TECH-10): a disc with a vertical gradient (minor colors → major colors by Mood),
// 8 horizontal cut bands in its lower half whose gaps widen with the bass, and brightness 1 + safe × boost. A
// large-area element: it reads only RegisterSafe (Low) and Mood (GM-15). Edges use alpha-to-coverage under MSAA.
Shader "NeonMarimba/NM_Sun"
{
    Properties
    {
        _MinorTop ("Minor Top", Color) = (0.514, 0.220, 0.925, 1)
        _MinorBottom ("Minor Bottom", Color) = (0.227, 0.525, 1.0, 1)
        _MajorTop ("Major Top", Color) = (1.0, 0.745, 0.043, 1)
        _MajorBottom ("Major Bottom", Color) = (1.0, 0.0, 0.431, 1)
        _BandCount ("Band Count", Float) = 8
        _BandGapBase ("Band Gap Base", Float) = 0.08
        _BandGapGain ("Band Gap Gain", Float) = 0.20
        _BrightnessGain ("Brightness Gain", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }

        Pass
        {
            Name "NM_Sun"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NM_Common.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _MinorTop;
                half4 _MinorBottom;
                half4 _MajorTop;
                half4 _MajorBottom;
                float _BandCount;
                float _BandGapBase;
                float _BandGapGain;
                float _BrightnessGain;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.uv;
                float safe = NM_SafeBoost(0);

                // Disc, antialiased through alpha-to-coverage.
                float r = length(uv * 2.0 - 1.0);
                float aa = max(fwidth(r), 1e-4);
                half alpha = 1.0 - smoothstep(1.0 - aa, 1.0 + aa, r);

                // Cut bands in the lower half: each band loses its lowest `gap` fraction.
                if (uv.y < 0.5)
                {
                    float band = frac(uv.y * 2.0 * _BandCount);
                    float gap = _BandGapBase + _BandGapGain * safe;
                    float bandAa = max(fwidth(band), 1e-4);
                    alpha *= smoothstep(gap - bandAa, gap + bandAa, band);
                }

                clip(alpha - 0.001); // fully cut pixels never write, even without MSAA

                float mood = _NM_State.x;
                half3 top = lerp(_MinorTop.rgb, _MajorTop.rgb, mood);
                half3 bottom = lerp(_MinorBottom.rgb, _MajorBottom.rgb, mood);
                half3 color = lerp(bottom, top, uv.y) * (1.0 + _BrightnessGain * safe);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
