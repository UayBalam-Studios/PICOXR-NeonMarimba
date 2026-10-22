// Neon Marimba note labels (PRD GM-28, TECH-10): the baked label atlas on the flat label quads from
// BarLabelMeshBuilder. Alpha comes from the atlas; color is _Tint (UITheme TextPrimary) × (0.5 + 0.5 × highlight),
// with highlight = _NM_BarHighlight[bar index from UV2.x], so labels outside the highlighted scale dim with their bars.
// Unlit, alpha blended, SRP Batcher compatible, single-pass stereo.
Shader "NeonMarimba/NM_BarLabels"
{
    Properties
    {
        _MainTex ("Label Atlas (alpha)", 2D) = "black" {}
        _Tint ("Tint", Color) = (0.949, 0.933, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "NM_BarLabels"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NM_Common.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Tint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 uv : TEXCOORD0;
                float2 bar : TEXCOORD1; // UV2: (bar index, 0)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv.xy, _MainTex);

                int index = clamp((int)round(input.bar.x), 0, NM_BAR_CAPACITY - 1);
                half highlight = _NM_BarHighlight[index];
                output.color = half4(_Tint.rgb * (0.5 + 0.5 * highlight), _Tint.a);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half alpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                return half4(input.color.rgb, input.color.a * alpha);
            }
            ENDHLSL
        }
    }
}
