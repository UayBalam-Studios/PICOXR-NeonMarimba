// Neon Marimba impostor cards (PRD TECH-10, GM-20, PERF-03): the far ceibas as pre-lit cards rendered in Blender
// (kit/Selva/SelvaImpostor.py), merged into one mesh whose cards face the origin (the player never leaves the deck).
// Albedo with alpha (alpha-tested), an emissive map lit by the card's band per vertex (TEXCOORD3.x, the demo's canopy
// rows) through its flash-limited channel × SafeMaxBoost: a card spans more than 10° both ways (GM-15). A tint toward
// the palette horizon with distance, and the demo's exponential fog × _FogScale.
// Opaque queue: no blending, no overdraw sorting. SRP Batcher compatible, instanced, single-pass stereo.
Shader "NeonMarimba/NM_Impostor"
{
    Properties
    {
        _BaseMap ("Albedo (alpha = coverage)", 2D) = "white" {}
        _BaseColor ("Albedo Tint", Color) = (1, 1, 1, 1)
        _EmissionMap ("Emissive Mask", 2D) = "black" {}
        [HDR] _EmissionColor ("Emission Tint (linear)", Color) = (1, 1, 1, 1)
        _EmissionIdle ("Emission Idle", Float) = 0.25
        _EmissionPeak ("Emission Peak", Float) = 5
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        _Ambient ("Ambient (pre-lit cards)", Float) = 1
        _HorizonTint ("Tint Toward The Horizon", Range(0, 1)) = 0.35
        _FogScale ("Fog Scale", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }

        Pass
        {
            Name "NM_Impostor"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NM_Common.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _EmissionColor;
                half _EmissionIdle;
                half _EmissionPeak;
                half _Cutoff;
                half _Ambient;
                half _HorizonTint;
                half _FogScale;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmissionMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 channelData : TEXCOORD3; // x = the card's channel
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 emission : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                int channel = (int)round(input.channelData.x);
                half x = pow(saturate(NM_SafeChannelBoost(channel)), 1.4h);
                output.emission = NM_ChannelColorFor(channel) * _EmissionColor.rgb * lerp(_EmissionIdle, _EmissionPeak * 0.45h, x);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                clip(albedo.a - _Cutoff);
                half3 color = albedo.rgb * _Ambient;
                color = lerp(color, color * _NM_SkyHorizon.rgb * 4.0h, _HorizonTint);
                half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, input.uv).rgb * input.emission;
                half fog = NM_FogFactor(input.positionWS, _FogScale);
                color = lerp(_NM_Fog.rgb, color, fog) + emission * (1.0h - 0.6h * (1.0h - fog));
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}
