// Neon Marimba instrument shader (PRD GM-11, TECH-10): bars, resonators + frame, and mallets.
// Unlit with fixed-direction half-Lambert shading, SRP Batcher compatible, single-pass instanced/multiview stereo.
// Meshes carry UV0 = (u, v, faceWidth, faceHeight) in meters for the edge lines and UV2 (TEXCOORD1).x = bar index
// (−1 = frame).
Shader "NeonMarimba/NM_Bars"
{
    Properties
    {
        [Enum(Bar, 0, Resonator, 1, MalletHead, 2, MalletShaft, 3)] _Mode ("Mode", Float) = 0
        _BaseColor ("Base Color", Color) = (0.231, 0.133, 0.098, 1)
        _FrameColor ("Frame Color", Color) = (0.133, 0.086, 0.071, 1)
        _EdgeWidth ("Edge Width (m)", Float) = 0.0025
        _EdgeBase ("Edge Base", Float) = 0.25
        _EdgeGlowScale ("Edge Glow Scale", Float) = 0.75
        _GlowScale ("Glow Scale (resonators 0.5)", Float) = 1
        _OutOfScaleScale ("Out Of Scale Scale", Float) = 0.45
        [Enum(Left, 0, Right, 1)] _Hand ("Hand (mallet head)", Float) = 0
        _KeyColorWeight ("Key Color Weight (mallet head)", Float) = 0.3
        _LightDir ("Light Direction (world)", Vector) = (0.3, 1, -0.4, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "NM_Bars"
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
                half4 _BaseColor;
                half4 _FrameColor;
                float _EdgeWidth;
                float _EdgeBase;
                float _EdgeGlowScale;
                float _GlowScale;
                float _OutOfScaleScale;
                float _Hand;
                float _KeyColorWeight;
                float4 _LightDir;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 edge : TEXCOORD0;
                float2 bar : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 edge : TEXCOORD0;
                half3 baseColor : TEXCOORD1;
                half3 neonColor : TEXCOORD2;
                // x = top-face fill, y = edge line intensity
                half2 neon : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.edge = input.edge;

                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                half shade = NM_HalfLambert(normalWS, _LightDir.xyz);
                int mode = (int)round(_Mode);
                int index = (int)round(input.bar.x);

                if (mode <= 1)
                {
                    if (index >= 0 && index < NM_BAR_CAPACITY)
                    {
                        // Bars and resonators (GM-11). Per-bar values are looked up once per vertex.
                        half glow = _NM_BarGlow[index] * _GlowScale;
                        half highlight = lerp(_OutOfScaleScale, 1.0, _NM_BarHighlight[index]);
                        half isTop = input.normalOS.y > 0.5 ? 1.0 : 0.0;
                        output.baseColor = _BaseColor.rgb * shade * highlight;
                        output.neonColor = _NM_BarColor[index].rgb;
                        output.neon = half2(isTop * glow, (_EdgeBase + _EdgeGlowScale * glow) * highlight);
                    }
                    else
                    {
                        output.baseColor = _FrameColor.rgb * shade; // frame: base only
                    }
                }
                else if (mode == 2)
                {
                    // Mallet head: KeyColor × weight + last struck note color × flash.
                    bool left = _Hand < 0.5;
                    half flash = left ? _NM_Mallet.x : _NM_Mallet.y;
                    half3 noteColor = left ? _NM_MalletColorL.rgb : _NM_MalletColorR.rgb;
                    output.baseColor = _BaseColor.rgb * shade + _NM_KeyColor.rgb * _KeyColorWeight + noteColor * flash;
                }
                else
                {
                    output.baseColor = _BaseColor.rgb * shade; // mallet shaft
                }

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Distance (m) to the nearest face edge; the line is antialiased over one pixel.
                float4 e = input.edge;
                float d = min(min(e.x, e.z - e.x), min(e.y, e.w - e.y));
                float aa = max(fwidth(d), 1e-5);
                half edgeLine = 1.0 - smoothstep(_EdgeWidth - aa, _EdgeWidth + aa, d);

                half neon = max(edgeLine * input.neon.y, input.neon.x);
                return half4(input.baseColor + input.neonColor * neon, 1.0);
            }
            ENDHLSL
        }
    }
}
