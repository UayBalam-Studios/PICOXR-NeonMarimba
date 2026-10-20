// Neon Marimba floor and wall surfaces (PRD GM-16, GM-20 – GM-24, TECH-10): the palette ground color with a pattern
// in the palette line color, plus the ground ripples. A large-area element: it reads only RegisterSafe (Global), the
// palette colors, the Surge/Idle state and ripples (GM-15). Modes: 0 Grid, 1 Sand, 2 Veins, 3 Plain.
Shader "NeonMarimba/NM_RippleSurface"
{
    Properties
    {
        [Enum(Grid, 0, Sand, 1, Veins, 2, Plain, 3)] _Mode ("Mode", Float) = 0
        _CellSize ("Cell Size (m)", Float) = 2
        _LineWidth ("Line Width (m)", Float) = 0.04
        _FadeStart ("Fade Start (m)", Float) = 60
        _FadeEnd ("Fade End (m)", Float) = 200
        [Toggle] _Use3DDistance ("Ripples Use 3D Distance", Float) = 0
        _SafeChannel ("Safe Channel (lines)", Float) = 3
        _SafeLineGain ("Safe Line Gain", Float) = 1
        _SurgeLineGain ("Surge Line Gain", Float) = 0.5
        _IdleDim ("Idle Line Dim", Range(0, 1)) = 0.5
        _RippleGain ("Ripple Gain", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "NM_RippleSurface"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NM_Common.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Mode;
                float _CellSize;
                float _LineWidth;
                float _FadeStart;
                float _FadeEnd;
                float _Use3DDistance;
                float _SafeChannel;
                float _SafeLineGain;
                float _SurgeLineGain;
                float _IdleDim;
                float _RippleGain;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            // Antialiased grid lines; thin lines fade instead of shimmering once they get under a pixel.
            half GridLines(float2 p, float cell, float width)
            {
                float2 w = max(fwidth(p), 1e-5);
                float2 d = abs(frac(p / cell + 0.5) - 0.5) * cell;
                float2 lines = 1.0 - smoothstep(width * 0.5, width * 0.5 + w, d);
                half coverage = saturate(width / (2.0 * max(w.x, w.y)));
                return max(lines.x, lines.y) * coverage;
            }

            // Cellular veins: thin where the two nearest feature points are equally close (F2 − F1 ≈ 0).
            half Veins(float3 p, float cell, float width)
            {
                float3 q = p / cell;
                float3 base = floor(q);
                float f1 = 10.0;
                float f2 = 10.0;
                [unroll]
                for (int z = -1; z <= 1; z++)
                [unroll]
                for (int y = -1; y <= 1; y++)
                [unroll]
                for (int x = -1; x <= 1; x++)
                {
                    float3 c = base + float3(x, y, z);
                    float3 feature = c + float3(NM_Hash3(c), NM_Hash3(c + 17.0), NM_Hash3(c + 31.0));
                    float d = distance(q, feature);
                    if (d < f1) { f2 = f1; f1 = d; }
                    else if (d < f2) { f2 = d; }
                }

                float edge = f2 - f1;
                float aa = max(fwidth(edge), 1e-4);
                return 1.0 - smoothstep(width - aa, width + aa, edge);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 p = input.positionWS;
                float fade = 1.0 - smoothstep(_FadeStart, _FadeEnd, length(p.xz));
                int mode = (int)round(_Mode);

                half3 color = _NM_GroundColor.rgb;
                half pattern = 0.0;
                if (mode == 0)
                {
                    pattern = GridLines(p.xz, _CellSize, _LineWidth);
                }
                else if (mode == 1)
                {
                    half grain = NM_Hash(floor(p.xz * 40.0));
                    color *= 0.85 + 0.3 * grain;
                }
                else if (mode == 2)
                {
                    pattern = Veins(p, _CellSize, _LineWidth);
                }

                half lineBrightness = (1.0 + _SafeLineGain * NM_SafeBoost((int)round(_SafeChannel)))
                    * (1.0 + _SurgeLineGain * _NM_State.z)
                    * (1.0 - _IdleDim * _NM_State.w);
                color += _NM_LineColor.rgb * pattern * lineBrightness * fade;

                half4 ripples = NM_Ripples(p, _Use3DDistance);
                color += ripples.rgb * _RippleGain * fade;

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
