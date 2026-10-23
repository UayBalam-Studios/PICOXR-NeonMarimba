// Neon Marimba Selva sky dome (PRD GM-20, TECH-10), drawn on an inside-out sphere around the origin. Phase 7
// placeholder: the palette night gradient (horizon to top) with a haze band at the horizon and the palette ground
// color below it; Phase 10 adds the demo's sky texture and stars. A large-area element: it reads only the palette and
// the flash-limited Global boost (GM-15). Static: nothing scrolls or rotates (XR-06). Drawn after the opaque scenery.
Shader "NeonMarimba/NM_Sky"
{
    Properties
    {
        _GradientPower ("Gradient Power", Float) = 0.5
        _HazeHeight ("Haze Height (sin elevation)", Range(0.01, 1)) = 0.12
        _HazeBoost ("Haze Brightness", Float) = 1.6
        _BelowFade ("Below-Horizon Fade (sin elevation)", Range(0.01, 1)) = 0.05
        _SafeGain ("Safe Global Gain", Float) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+400" }

        Pass
        {
            Name "NM_Sky"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NM_Common.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _GradientPower;
                float _HazeHeight;
                float _HazeBoost;
                float _BelowFade;
                float _SafeGain;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float height = normalize(input.direction).y;
                float t = pow(saturate(height), _GradientPower);
                half3 color = lerp(_NM_SkyHorizon.rgb, _NM_SkyTop.rgb, t);

                // The haze: the fog color (_NM_Fog, which follows the horizon) brightened, strongest at the horizon and
                // gone by _HazeHeight.
                half haze = 1.0 - smoothstep(0.0, _HazeHeight, abs(height));
                color = lerp(color, _NM_Fog.rgb * _HazeBoost, haze);

                // Below the horizon the dome fades into the ground color, under the terrain's far edge.
                color = lerp(color, _NM_GroundColor.rgb, smoothstep(0.0, _BelowFade, -height));

                color *= 1.0 + _SafeGain * NM_SafeBoost(3);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
