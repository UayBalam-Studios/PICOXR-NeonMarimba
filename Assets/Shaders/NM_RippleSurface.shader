// Neon Marimba floor and wall surfaces (PRD GM-16, GM-20 – GM-24, TECH-10): the palette ground color with a pattern
// in the palette line color, plus the ground ripples. A large-area element: it reads only RegisterSafe (Global), the
// palette colors, the Surge/Idle state and ripples (GM-15). Modes: 0 Grid, 1 Sand, 2 Veins, 3 Plain, 4 Hex (the
// Selva deck, GM-20: tiles _CellSize across the flats with seams in the line color). An optional hazard rim (amber
// stripes from _RimInner to the mesh edge) frames a deck.
Shader "NeonMarimba/NM_RippleSurface"
{
    Properties
    {
        [Enum(Grid, 0, Sand, 1, Veins, 2, Plain, 3, Hex, 4)] _Mode ("Mode", Float) = 0
        _CellSize ("Cell Size (m)", Float) = 2
        _LineWidth ("Line Width (m)", Float) = 0.04
        _FadeStart ("Fade Start (m)", Float) = 60
        _FadeEnd ("Fade End (m)", Float) = 200
        [Toggle] _Use3DDistance ("Ripples Use 3D Distance", Float) = 0
        _SafeChannel ("Safe Channel (lines)", Float) = 3
        _SafeBand ("Safe Band (lines: _NM_ChannelsSafe index, -1 = Safe Channel)", Float) = -1
        _LineBase ("Line Base Brightness", Float) = 1
        _SafeLineGain ("Safe Line Gain", Float) = 1
        _SurgeLineGain ("Surge Line Gain", Float) = 0.5
        _IdleDim ("Idle Line Dim", Range(0, 1)) = 0.5
        _RippleGain ("Ripple Gain", Float) = 1
        _Sparkle ("Surge Sparkle Gain", Float) = 0
        _SparkleCell ("Sparkle Cell (m)", Float) = 0.6
        _RimInner ("Hazard Rim Inner Radius (m, 0 = off)", Float) = 0
        _RimStripe ("Hazard Stripe Width (m)", Float) = 0.2
        _RimColor ("Hazard Rim Color", Color) = (1, 0.69, 0, 1)
        _RimBrightness ("Hazard Rim Brightness", Float) = 0.6
        _RimOnsetGain ("Hazard Rim Safe Onset Gain", Float) = 0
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
                float _SafeBand;
                float _LineBase;
                float _SafeLineGain;
                float _SurgeLineGain;
                float _IdleDim;
                float _RippleGain;
                float _Sparkle;
                float _SparkleCell;
                float _RimInner;
                float _RimStripe;
                half4 _RimColor;
                float _RimBrightness;
                float _RimOnsetGain;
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

            // Hex tiles: the distance (m) from p to the nearest tile edge, for tiles `cell` across the flats.
            float HexEdgeDistance(float2 p, float cell)
            {
                const float2 r = float2(1.0, 1.7320508);
                float2 q = p / cell;
                float2 a = q - r * floor(q / r) - r * 0.5;
                float2 qb = q - r * 0.5;
                float2 b = qb - r * floor(qb / r) - r * 0.5;
                float2 g = dot(a, a) < dot(b, b) ? a : b;
                float2 ag = abs(g);
                return (0.5 - max(dot(ag, float2(0.5, 0.8660254)), ag.x)) * cell;
            }

            // Antialiased hex seams; like GridLines, they fade instead of shimmering under a pixel.
            half HexSeams(float2 p, float cell, float width)
            {
                float d = HexEdgeDistance(p, cell);
                float2 pw = fwidth(p);
                float w = max(max(pw.x, pw.y), 1e-5);
                half coverage = saturate(width / (2.0 * w));
                return (1.0 - smoothstep(width * 0.5, width * 0.5 + w, d)) * coverage;
            }

            // Diagonal hazard stripes from _RimInner outward, a whole number of them around the circle so they close.
            half HazardRim(float2 p)
            {
                float radius = length(p);
                if (radius < _RimInner) return 0.0;

                float count = max(round(6.2831853 * _RimInner / max(_RimStripe * 2.0, 0.01)), 1.0);
                float u = (atan2(p.x, p.y) / 6.2831853) * count + (radius - _RimInner) / max(_RimStripe * 2.0, 0.01);
                // u jumps by `count` across the atan2 seam, which is a whole number, so frac(u) is continuous; clamp the
                // derivative there instead of letting it spike.
                float aa = clamp(fwidth(u), 1e-4, 0.25);
                float t = frac(u);
                return smoothstep(0.5 - aa, 0.5 + aa, t) * (1.0 - smoothstep(1.0 - aa, 1.0, t));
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
                else if (mode == 4)
                {
                    pattern = HexSeams(p.xz, _CellSize, _LineWidth);
                }

                float safe = _SafeBand >= 0.0 ? NM_SafeChannelBoost((int)round(_SafeBand)) : NM_SafeBoost((int)round(_SafeChannel));
                half lineBrightness = (_LineBase + _SafeLineGain * safe)
                    * (1.0 + _SurgeLineGain * _NM_State.z)
                    * (1.0 - _IdleDim * _NM_State.w);
                color += _NM_LineColor.rgb * pattern * lineBrightness * fade;
                if (_RimInner > 0.0)
                {
                    half rimBrightness = _RimBrightness * (1.0 + _RimOnsetGain * NM_SafeChannelBoost(7));
                    color = lerp(color, _RimColor.rgb * rimBrightness, HazardRim(p.xz));
                }

                half4 ripples = NM_Ripples(p, _Use3DDistance);
                color += ripples.rgb * _RippleGain * fade;

                // Surge sparkle layer (Abyss seabed): sparse twinkling points whose alpha is the Surge envelope.
                if (_Sparkle > 0.0 && _NM_State.z > 0.001)
                {
                    float2 grid = p.xz / max(_SparkleCell, 0.01);
                    float2 cell = floor(grid);
                    float present = step(NM_Hash(cell), 0.12);
                    float d = length(frac(grid) - (float2(NM_Hash(cell + 3.1), NM_Hash(cell + 9.7)) * 0.6 + 0.2));
                    float aa = clamp(max(fwidth(grid.x), fwidth(grid.y)), 1e-4, 0.25);
                    half spark = 1.0 - smoothstep(0.06 - aa, 0.06 + aa, d);
                    half twinkle = 0.5 + 0.5 * sin(_NM_Time.y * 3.0 + NM_Hash(cell + 5.3) * 6.2831853);
                    color += _NM_LineColor.rgb * present * spark * twinkle * _Sparkle * _NM_State.z * fade;
                }

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
