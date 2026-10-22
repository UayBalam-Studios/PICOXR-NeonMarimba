// Neon Marimba nebula (PRD GM-24, TECH-10): an additive cloud of 3-octave value noise on a quad, fading to nothing at
// the quad's edge, tinted between the palette line color and the KeyColor. A large-area element: its brightness reads
// only a flash-limited register (_SafeBase + _SafeGain × safe × boost, GM-15) and/or the Surge envelope. With _Arms > 0
// the cloud is shaped into a spiral (the Celestial Surge galaxy). The noise is seeded by the object's position, so
// several quads sharing one material differ. Static: nothing scrolls (XR-06).
Shader "NeonMarimba/NM_Nebula"
{
    Properties
    {
        [Enum(LineToKey, 0, Line, 1, KeyColor, 2)] _ColorSource ("Color Source", Float) = 0
        _Intensity ("Intensity", Float) = 1
        [Toggle] _UseSafeRegister ("Scale By Safe Register", Float) = 1
        [Enum(Low, 0, Mid, 1, High, 2, Global, 3)] _SafeChannel ("Safe Channel", Float) = 0
        _SafeBase ("Safe Base", Float) = 0.4
        _SafeGain ("Safe Gain", Float) = 1.5
        [Toggle] _SurgeDrive ("Scale By Surge Envelope", Float) = 0
        _SurgeAlpha ("Surge Alpha", Float) = 1
        _NoiseScale ("Noise Scale (cells across)", Float) = 3
        _Contrast ("Contrast (power)", Float) = 1.8
        _Arms ("Spiral Arms (0 = cloud)", Float) = 0
        _Twist ("Spiral Twist", Float) = 4
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "NM_Nebula"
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
                float _ColorSource;
                float _Intensity;
                float _UseSafeRegister;
                float _SafeChannel;
                float _SafeBase;
                float _SafeGain;
                float _SurgeDrive;
                float _SurgeAlpha;
                float _NoiseScale;
                float _Contrast;
                float _Arms;
                float _Twist;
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
                float2 seed : TEXCOORD1;
                half scale : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;

                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                output.seed = frac(origin.xz * 0.0137 + origin.y * 0.0071) * 97.0;

                half scale = _Intensity;
                if (_UseSafeRegister > 0.5) scale *= _SafeBase + _SafeGain * NM_SafeBoost((int)round(_SafeChannel));
                if (_SurgeDrive > 0.5) scale *= _NM_State.z * _SurgeAlpha;
                output.scale = scale;
                return output;
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = NM_Hash(i);
                float b = NM_Hash(i + float2(1, 0));
                float c = NM_Hash(i + float2(0, 1));
                float d = NM_Hash(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm3(float2 p)
            {
                return 0.5714 * ValueNoise(p) + 0.2857 * ValueNoise(p * 2.03 + 17.1) + 0.1429 * ValueNoise(p * 4.07 + 31.7);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 p = input.uv * 2.0 - 1.0;
                float r = length(p);
                float edge = saturate(1.0 - r);
                float cloud = Fbm3(p * _NoiseScale + input.seed);

                float density;
                if (_Arms > 0.0)
                {
                    // Logarithmic spiral arms, broken up by the noise, over a disc that fades outward, and a bright core.
                    float angle = atan2(p.y, p.x);
                    float arms = 0.5 + 0.5 * cos(_Arms * angle - _Twist * log(r + 0.05));
                    float disc = exp(-r * 1.8);
                    float core = exp(-r * 9.0);
                    density = saturate(arms * (0.35 + 0.9 * cloud) * disc + core) * edge;
                }
                else
                {
                    density = pow(saturate(cloud), _Contrast) * edge * edge;
                }

                int colorSource = (int)round(_ColorSource);
                float mix = Fbm3(p * _NoiseScale * 0.5 + input.seed + 53.0);
                half3 color = colorSource == 1 ? _NM_LineColor.rgb
                    : colorSource == 2 ? _NM_KeyColor.rgb
                    : lerp(_NM_LineColor.rgb, _NM_KeyColor.rgb, smoothstep(0.3, 0.7, mix));

                return half4(color * density * input.scale, 1.0);
            }
            ENDHLSL
        }
    }
}
