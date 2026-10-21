// Neon Marimba general-purpose neon shader (PRD GM-18 – GM-24, TECH-10): a dark base plus emission whose color comes
// from a lane, the KeyColor, a fixed color or the palette line color, and whose brightness follows the visible lane
// energy (small elements) or a flash-limited register (large elements). Modes (shader_feature_local):
//   _NM_WIRE        emission only on triangle edges (UV3 barycentrics, see BarycentricBaker)
//   _NM_RIM         emission on silhouettes
//   _NM_PULSE       vertices contract along their normals with energy
//   _NM_HEIGHTFILL  a fill that rises with energy (UV2.y = height fraction)
// Uniform options: sway (kelp), a glow band rising through world height, idle glow and idle shimmer, a fill gate (the
// energy part lights only the filled height, Selva tier edges) and latitude stripes (Celestial orb banding).
// Meshes carry UV2 = (lane 0–15 or −1, height fraction). Unlit, SRP Batcher compatible, single-pass stereo.
Shader "NeonMarimba/NM_NeonUnlit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.02, 0.01, 0.04, 1)
        [Enum(Lane, 0, Key, 1, Fixed, 2, Line, 3)] _EmissionSource ("Emission Source", Float) = 0
        [HDR] _EmissionColor ("Emission Color (Fixed)", Color) = (1, 1, 1, 1)
        _EmissionBase ("Emission Base", Float) = 0.2
        _EmissionGain ("Emission Gain", Float) = 1
        [Toggle] _UseSafeRegister ("Use Safe Register (large elements)", Float) = 0
        [Enum(Low, 0, Mid, 1, High, 2, Global, 3)] _SafeChannel ("Safe Channel", Float) = 3
        _Lane ("Lane (when the mesh has none)", Float) = -1
        _IdleBreath ("Idle Breath Depth", Range(0, 1)) = 0
        _IdleBreathPeriod ("Idle Breath Period (s)", Float) = 6
        _IdleGlow ("Idle Glow (energy floor in Idle)", Float) = 0
        _IdleShimmer ("Idle Shimmer", Float) = 0
        _SurgeGain ("Surge Gain", Float) = 0
        _VertexPulse ("Vertex Pulse (m per energy)", Float) = 0
        _SwayAmplitude ("Sway Amplitude (m at the top)", Float) = 0
        _SwayHz ("Sway Frequency (Hz)", Float) = 0.15
        _BandSpeed ("Glow Band Speed (m/s, 0 = off)", Float) = 0
        _BandPeriod ("Glow Band Period (m)", Float) = 16
        _BandWidth ("Glow Band Width (m)", Float) = 1.5
        _WireWidth ("Wire Width (pixels)", Float) = 1.2
        _FillStrength ("Height Fill Strength", Float) = 0.35
        _FillScale ("Fill Level Per Energy", Float) = 1
        [Toggle] _FillGate ("Energy Only Inside The Fill", Float) = 0
        _StripeCount ("Latitude Stripes (0 = off)", Float) = 0
        _StripeFloor ("Stripe Gap Brightness", Range(0, 1)) = 0.25
        _RimPower ("Rim Power", Float) = 3
        [Toggle(_NM_WIRE)] _Wire ("Wire Edges", Float) = 0
        [Toggle(_NM_RIM)] _Rim ("Rim", Float) = 0
        [Toggle(_NM_PULSE)] _Pulse ("Pulse", Float) = 0
        [Toggle(_NM_HEIGHTFILL)] _HeightFill ("Height Fill", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "NM_NeonUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _NM_WIRE
            #pragma shader_feature_local _NM_RIM
            #pragma shader_feature_local _NM_PULSE
            #pragma shader_feature_local _NM_HEIGHTFILL

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NM_Common.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _EmissionSource;
                half4 _EmissionColor;
                float _EmissionBase;
                float _EmissionGain;
                float _UseSafeRegister;
                float _SafeChannel;
                float _Lane;
                float _IdleBreath;
                float _IdleBreathPeriod;
                float _IdleGlow;
                float _IdleShimmer;
                float _SurgeGain;
                float _VertexPulse;
                float _SwayAmplitude;
                float _SwayHz;
                float _BandSpeed;
                float _BandPeriod;
                float _BandWidth;
                float _WireWidth;
                float _FillStrength;
                float _FillScale;
                float _FillGate;
                float _StripeCount;
                float _StripeFloor;
                float _RimPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 lane : TEXCOORD1;        // UV2: (lane, height fraction)
                float3 barycentric : TEXCOORD2; // UV3
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : TEXCOORD0;         // emission color × idle factors
                half2 intensity : TEXCOORD1;     // (base + surge part, energy part)
                float energy : TEXCOORD2;
                float height : TEXCOORD3;
                float3 barycentric : TEXCOORD4;
                float3 normalWS : TEXCOORD5;
                float3 viewDirWS : TEXCOORD6;
                float worldY : TEXCOORD7;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                int lane = _Lane >= 0 ? (int)round(_Lane) : (int)round(input.lane.x);
                float energy = _UseSafeRegister > 0.5 ? NM_SafeBoost((int)round(_SafeChannel)) : NM_LaneEnergy(lane);
                energy = max(energy, _IdleGlow * _NM_State.w);

                float3 positionOS = input.positionOS.xyz;
            #if defined(_NM_PULSE)
                positionOS -= input.normalOS * (_VertexPulse * energy);
            #endif

                float3 positionWS = TransformObjectToWorld(positionOS);
                if (_SwayAmplitude > 0.0)
                {
                    // Sway grows with height; the phase varies with position so neighbors don't move in lockstep.
                    float phase = (positionWS.x * 0.37 + positionWS.z * 0.23);
                    float sway = sin(6.2831853 * _SwayHz * _NM_Time.y + phase) * _SwayAmplitude * input.lane.y;
                    positionWS.xz += float2(sway, sway * 0.6);
                }

                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceViewDir(positionWS);
                output.worldY = positionWS.y;

                int source = (int)round(_EmissionSource);
                half3 color = source == 0 ? NM_LaneColor(lane)
                    : source == 1 ? _NM_KeyColor.rgb
                    : source == 2 ? _EmissionColor.rgb
                    : _NM_LineColor.rgb;

                half idle = NM_IdleBreath(_IdleBreath, _IdleBreathPeriod);
                if (_IdleShimmer > 0.0)
                {
                    float t = _NM_Time.y * 6.2831853 * 0.3;
                    float phase = dot(positionWS, float3(1.3, 0.7, 1.1));
                    float shimmer = 0.6 * sin(t + phase) + 0.4 * sin(2.3 * t + 1.7 * phase);
                    idle *= 1.0 + _IdleShimmer * _NM_State.w * shimmer;
                }

                output.color = color * idle;
                output.intensity = half2(_EmissionBase + _SurgeGain * _NM_State.z, _EmissionGain * energy);
                output.energy = energy;
                output.height = input.lane.y;
                output.barycentric = input.barycentric;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half band = 1.0;
                if (_BandSpeed > 0.0)
                {
                    float bandY = fmod(_NM_Time.y * _BandSpeed, max(_BandPeriod, 0.01));
                    band = 1.0 - smoothstep(0.0, max(_BandWidth, 0.01), abs(input.worldY - bandY));
                }

            #if defined(_NM_HEIGHTFILL)
                float level = saturate(input.energy * _FillScale);
                float aa = max(fwidth(input.height), 1e-4);
                half fill = level > 0.001 ? 1.0 - smoothstep(level - aa, level + aa, input.height) : 0.0;
                band *= lerp(1.0, fill, _FillGate);
            #endif

                half3 emission = input.color * (input.intensity.x + input.intensity.y * band);
                if (_StripeCount > 0.0)
                {
                    // Bands of latitude: lit for the middle half of each period, antialiased.
                    float s = frac(input.height * _StripeCount);
                    float w = max(fwidth(input.height * _StripeCount), 1e-4);
                    half stripe = smoothstep(0.25 - w, 0.25 + w, s) * (1.0 - smoothstep(0.75 - w, 0.75 + w, s));
                    emission *= lerp(_StripeFloor, 1.0, stripe);
                }

                half mask = 1.0;
            #if defined(_NM_WIRE)
                float3 bary = input.barycentric;
                float3 width = max(fwidth(bary), 1e-5) * _WireWidth;
                float3 edges = smoothstep(0.0, width, bary);
                mask = 1.0 - min(edges.x, min(edges.y, edges.z));
            #elif defined(_NM_RIM)
                half rim = 1.0 - saturate(dot(normalize(input.normalWS), normalize(input.viewDirWS)));
                mask = pow(rim, _RimPower);
            #endif

                half3 color = _BaseColor.rgb + emission * mask;

            #if defined(_NM_HEIGHTFILL)
                color += emission * fill * _FillStrength;
            #endif

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
