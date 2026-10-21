// Neon Marimba sky (PRD GM-19, TECH-10), drawn on an inside-out icosphere around the origin: a gradient from the
// palette horizon color to the palette top color, hashed stars by _StarDensity, and a flash-limited Global boost
// (GM-15). Static: nothing scrolls or rotates (XR-06). Drawn after the opaque scenery to save fill rate. _Mirror
// repeats the gradient and the stars below the horizon, for worlds with no ground (Celestial, GM-24).
Shader "NeonMarimba/NM_NeonSky"
{
    Properties
    {
        _StarDensity ("Star Density", Range(0, 1)) = 0.3
        _StarGrid ("Star Grid Cells", Float) = 180
        _StarSize ("Star Size (cell fraction)", Range(0.01, 0.5)) = 0.05
        _StarBrightness ("Star Brightness", Float) = 1.0
        _GradientPower ("Gradient Power", Float) = 0.6
        _SafeGain ("Safe Global Gain", Float) = 1
        [Toggle] _Mirror ("Mirror Below The Horizon", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+400" }

        Pass
        {
            Name "NM_NeonSky"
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
                float _StarDensity;
                float _StarGrid;
                float _StarSize;
                float _StarBrightness;
                float _GradientPower;
                float _SafeGain;
                float _Mirror;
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

            half Stars(float3 direction, float height)
            {
                float azimuth = atan2(direction.x, direction.z) / 6.2831853 + 0.5;
                float elevation = asin(clamp(direction.y, -1.0, 1.0)) / 3.1415927 + 0.5;
                float2 grid = float2(azimuth * _StarGrid, elevation * _StarGrid * 0.5);
                float2 cell = floor(grid);
                // Azimuth cells narrow toward the poles by cos(elevation): thin their stars out by the same factor and
                // measure the star disc in true angle, so stars near the zenith stay round and evenly spread.
                float squash = max(sqrt(saturate(1.0 - direction.y * direction.y)), 0.02);
                float present = step(NM_Hash(cell), _StarDensity * 0.12 * squash);
                float2 center = float2(NM_Hash(cell + 7.1), NM_Hash(cell + 3.7)) * 0.6 + 0.2;
                float d = length((frac(grid) - center) * float2(squash, 1.0));
                // Antialias with the grid's own derivative: d jumps at cell borders, so fwidth(d) would spike there.
                float2 gridWidth = fwidth(grid);
                float aa = clamp(max(gridWidth.x * squash, gridWidth.y), 1e-4, 0.25);
                half star = 1.0 - smoothstep(_StarSize - aa, _StarSize + aa, d);
                half brightness = 0.4 + 0.6 * NM_Hash(cell + 11.3);
                return present * star * brightness * smoothstep(0.0, 0.15, height);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 direction = normalize(input.direction);
                float height = _Mirror > 0.5 ? abs(direction.y) : direction.y;
                float t = pow(saturate(height), _GradientPower);
                half3 color = lerp(_NM_SkyHorizon.rgb, _NM_SkyTop.rgb, t);
                color += Stars(direction, height) * _StarBrightness;
                color *= 1.0 + _SafeGain * NM_SafeBoost(3);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
