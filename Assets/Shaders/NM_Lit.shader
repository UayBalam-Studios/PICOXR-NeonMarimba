// Neon Marimba lit surface for the Blender art (PRD TECH-10, GM-18, 5.7): PBR-lite from albedo, normal, ORM
// (occlusion, roughness, metallic) and emissive maps. Diffuse comes from the lightmap on static objects
// (_NM_LIGHTMAP with a baked lightmap) or from light probes; specular is GGX from the reflection probe plus the fixed
// key light (_NM_KeyLight, tinted by the palette line colour: cyan in minor). Emission follows reactive channels the
// demo's way: x = min(1, value)^1.4, strength = lerp(idle, peak × 0.45, x). Large-area materials read only the
// flash-limited channels × SafeMaxBoost (GM-15). Pitch-class channels light at 45 % outside the highlighted scale
// (GM-28). The demo's exponential fog from _NM_Fog (× _FogScale), with emission added after it the demo's way:
// lit × fog + emission × (1 − 0.6 × fogged). A Meta pass feeds albedo and idle emission to the lightmap bake. No
// realtime lights or shadows (5.5). SRP Batcher compatible, instanced, single-pass stereo.
//
// Emission modes (one per material):
// - Single (no keyword): one channel (_Channel or _SafeChannel); emission = map × _EmissionColor × strength.
// - _NM_EMISSIVE_SLOTS: up to three channels, weighted per vertex by COLOR.rgb (Blender writes which part is which);
//   slot 1 is _Channel/_SafeChannel/_EmissionColor/_EmissionIdle/_EmissionPeak, slots 2 and 3 their "2" and "3"
//   twins; _SurgeFlood.xyz adds the KeyColor × the Surge envelope per slot. The map keeps its colours (brocade).
// - _NM_VCHANNEL: the channel per vertex (TEXCOORD3.x), lit in that channel's colour (a pitch class's sonochromatic
//   lane colour, or a band's) × _EmissionColor. Small areas only (merged heliconias, fibres). Note mode: a MIDI note in
//   TEXCOORD3.y (≥ 1) lights by that note's bar instead (_NM_BarGlow, _NM_BarColor, from _NM_BarLowMidi): the note
//   lanterns; the Meta pass bakes x's colour.
// - _NM_INLAY (the marimba kit, GM-11b): TEXCOORD1 = (bar index or glow slot, channel), TEXCOORD2 = (idle, peak),
//   COLOR = (tint, mask). A bar index lights the masked faces in _NM_BarColor[i] with _NM_BarGlow[i] and dims the whole
//   bar outside the highlighted scale (GM-28); otherwise a channel lights them in the tint. Never with _NM_LIGHTMAP:
//   TEXCOORD1 is the lightmap UV there.
// Options: _NM_WIND (Idle sway ≤ _WindAmplitude × COLOR.a), _NM_ALPHACLIP (albedo alpha against _Cutoff),
// _NM_RIPPLES (the deck's ripples, GM-16, allowed on large areas).
Shader "NeonMarimba/NM_Lit"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Albedo Tint", Color) = (1, 1, 1, 1)
        [Normal] _NormalMap ("Normal", 2D) = "bump" {}
        _NormalScale ("Normal Scale", Float) = 1
        _ORMMap ("Occlusion Roughness Metallic", 2D) = "white" {}
        _RoughnessScale ("Roughness Scale", Range(0, 1)) = 1
        _MetallicScale ("Metallic Scale", Range(0, 1)) = 1
        _EmissionMap ("Emissive Mask", 2D) = "black" {}
        [HDR] _EmissionColor ("Emission Color (linear)", Color) = (1, 1, 1, 1)
        _Channel ("Channel (_NM_Channels index, -1 = none)", Float) = -1
        _SafeChannel ("Safe Channel (_NM_ChannelsSafe index, -1 = none; large areas)", Float) = -1
        _EmissionIdle ("Emission Idle", Float) = 0
        _EmissionPeak ("Emission Peak", Float) = 0
        [HDR] _EmissionColor2 ("Slot 2: Emission Color", Color) = (1, 1, 1, 1)
        _Channel2 ("Slot 2: Channel", Float) = -1
        _SafeChannel2 ("Slot 2: Safe Channel", Float) = -1
        _EmissionIdle2 ("Slot 2: Emission Idle", Float) = 0
        _EmissionPeak2 ("Slot 2: Emission Peak", Float) = 0
        [HDR] _EmissionColor3 ("Slot 3: Emission Color", Color) = (1, 1, 1, 1)
        _Channel3 ("Slot 3: Channel", Float) = -1
        _SafeChannel3 ("Slot 3: Safe Channel", Float) = -1
        _EmissionIdle3 ("Slot 3: Emission Idle", Float) = 0
        _EmissionPeak3 ("Slot 3: Emission Peak", Float) = 0
        _SurgeFlood ("Surge Flood per Slot (KeyColor × Surge envelope)", Vector) = (0, 0, 0, 0)
        _AlbedoIdle ("Albedo Idle", Color) = (1, 1, 1, 1)
        _AlbedoPeak ("Albedo Peak", Color) = (1, 1, 1, 1)
        _KeyLightSpecular ("Key Light Specular", Float) = 1
        _FogScale ("Fog Scale (1 = full, 0.4 megastructure)", Float) = 1
        _MetaEmissionScale ("Emission Into The Bake", Float) = 1
        _RippleGain ("Ripple Gain", Float) = 1
        _WindAmplitude ("Wind Amplitude (m)", Float) = 0.05
        _WindHz ("Wind Frequency (Hz)", Float) = 0.1
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        [Toggle(_NM_LIGHTMAP)] _Lightmapped ("Static (Lightmap)", Float) = 0
        [Toggle(_NM_EMISSIVE_SLOTS)] _Slots ("Emission Slots (COLOR.rgb weights)", Float) = 0
        [Toggle(_NM_VCHANNEL)] _VChannel ("Per-Vertex Channel (TEXCOORD3.x)", Float) = 0
        [Toggle(_NM_INLAY)] _Inlay ("Per-Vertex Reactive Emission (Marimba)", Float) = 0
        [Toggle(_NM_WIND)] _Wind ("Idle Sway (COLOR.a weight)", Float) = 0
        [Toggle(_NM_ALPHACLIP)] _AlphaClip ("Alpha Clip", Float) = 0
        [Toggle(_NM_RIPPLES)] _Ripples ("Ripples (GM-16)", Float) = 0
        [Toggle] _InlayUseMap ("Inlay: Multiply By Emissive Map", Float) = 0
        _OutOfScaleScale ("Inlay: Out-Of-Scale Bar Scale", Range(0, 1)) = 0.45
        _InlayWhiten ("Inlay: Whiten At Full Glow", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _NormalScale;
            half _RoughnessScale;
            half _MetallicScale;
            half4 _EmissionColor;
            float _Channel;
            float _SafeChannel;
            half _EmissionIdle;
            half _EmissionPeak;
            half4 _EmissionColor2;
            float _Channel2;
            float _SafeChannel2;
            half _EmissionIdle2;
            half _EmissionPeak2;
            half4 _EmissionColor3;
            float _Channel3;
            float _SafeChannel3;
            half _EmissionIdle3;
            half _EmissionPeak3;
            half4 _SurgeFlood;
            half4 _AlbedoIdle;
            half4 _AlbedoPeak;
            half _KeyLightSpecular;
            half _FogScale;
            half _MetaEmissionScale;
            half _RippleGain;
            float _WindAmplitude;
            float _WindHz;
            half _Cutoff;
            half _InlayUseMap;
            half _OutOfScaleScale;
            half _InlayWhiten;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_NormalMap);
        TEXTURE2D(_ORMMap);
        TEXTURE2D(_EmissionMap);
        ENDHLSL

        Pass
        {
            Name "NM_Lit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma shader_feature_local _NM_LIGHTMAP
            #pragma shader_feature_local _ _NM_INLAY _NM_EMISSIVE_SLOTS _NM_VCHANNEL
            #pragma shader_feature_local _NM_WIND
            #pragma shader_feature_local _NM_ALPHACLIP
            #pragma shader_feature_local _NM_RIPPLES

            #if defined(_NM_INLAY) && defined(_NM_LIGHTMAP)
                #error "_NM_INLAY reads TEXCOORD1, the lightmap UV of _NM_LIGHTMAP: never enable both."
            #endif
            #if defined(_NM_INLAY) || defined(_NM_EMISSIVE_SLOTS) || defined(_NM_VCHANNEL)
                #define NM_VERTEX_EMISSION
            #endif
            #if defined(_NM_INLAY) || defined(_NM_EMISSIVE_SLOTS) || defined(_NM_WIND)
                #define NM_VERTEX_COLOR
            #endif

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "NM_Common.hlsl"
            #include "NM_LitEmission.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1; // _NM_INLAY: (bar index or glow slot, channel)
                #if defined(_NM_INLAY)
                    float2 emissionRange : TEXCOORD2;
                #endif
                #if defined(_NM_VCHANNEL)
                    float2 channelData : TEXCOORD3; // x = channel index, y = MIDI note (note mode) or 0
                #endif
                #if defined(NM_VERTEX_COLOR)
                    half4 color : COLOR;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 tangentWS : TEXCOORD3; // w = bitangent sign
                float2 lightmapUV : TEXCOORD4;
                #if defined(NM_VERTEX_EMISSION)
                    half4 emission : TEXCOORD5; // rgb emission, a = albedo dim (the inlay's scale highlight)
                #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            #if defined(_NM_INLAY)
            // Per-vertex reactive emission (GM-11b): a bar or glow slot glows in its colour, else a channel in the tint.
            half4 InlayEmission(Attributes input)
            {
                int bar = (int)round(input.lightmapUV.x);
                int channel = (int)round(input.lightmapUV.y);
                half3 color = 0.0h;
                half drive = 0.0h;
                half dim = 1.0h;
                if (bar >= 0 && bar < NM_BAR_CAPACITY)
                {
                    drive = saturate(_NM_BarGlow[bar]);
                    // A hot core: the glow whitens toward its peak, so a strike reads without bloom.
                    color = lerp(_NM_BarColor[bar].rgb, half3(1.0h, 1.0h, 1.0h), drive * _InlayWhiten);
                    dim = lerp(_OutOfScaleScale, 1.0h, _NM_BarHighlight[bar]);
                }
                else if (channel >= 0)
                {
                    color = input.color.rgb;
                    drive = pow(saturate(NM_Channel(channel)), 1.4h);
                }

                half strength = lerp(input.emissionRange.x, input.emissionRange.y, drive);
                return half4(color * input.color.a * strength * dim, dim);
            }
            #endif

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                #if defined(_NM_WIND)
                    positionWS += NM_Wind(positionWS, input.color.a, _WindAmplitude, _WindHz);
                #endif
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = normal.normalWS;
                output.tangentWS = half4(normal.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.lightmapUV = input.lightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
                #if defined(_NM_INLAY)
                    output.emission = InlayEmission(input);
                #elif defined(_NM_EMISSIVE_SLOTS)
                    output.emission = half4(NM_SlotsEmission(input.color.rgb), 1.0h);
                #elif defined(_NM_VCHANNEL)
                    output.emission = half4(input.channelData.y > 0.5 ? NM_NoteEmission((int)round(input.channelData.y))
                        : NM_VChannelEmission((int)round(input.channelData.x)), 1.0h);
                #endif
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Slot 1's drive tints the albedo the demo's way (idle → peak).
                half x = NM_SlotDrive(_Channel, _SafeChannel);
                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                #if defined(_NM_ALPHACLIP)
                    clip(baseSample.a * _BaseColor.a - _Cutoff);
                #endif
                half3 albedo = baseSample.rgb * _BaseColor.rgb * lerp(_AlbedoIdle.rgb, _AlbedoPeak.rgb, x);
                #if defined(NM_VERTEX_EMISSION)
                    albedo *= input.emission.a;
                #endif
                half3 orm = SAMPLE_TEXTURE2D(_ORMMap, sampler_BaseMap, input.uv).rgb;
                half occlusion = orm.r;
                half perceptualRoughness = max(orm.g * _RoughnessScale, 0.045h);
                half metallic = orm.b * _MetallicScale;

                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_BaseMap, input.uv), _NormalScale);
                half3 bitangent = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);
                half3 normalWS = normalize(mul(normalTS, half3x3(input.tangentWS.xyz, bitangent, input.normalWS)));
                half3 viewWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Diffuse: the lightmap on static objects once baked, else the light probes.
                #if defined(_NM_LIGHTMAP) && defined(LIGHTMAP_ON)
                    half3 gi = SampleLightmap(input.lightmapUV, normalWS);
                #else
                    half3 gi = SampleSHPixel(SampleSHVertex(normalWS), normalWS);
                #endif
                half3 diffuseColor = albedo * (1.0h - metallic);
                half3 f0 = lerp(half3(0.04h, 0.04h, 0.04h), albedo, metallic);
                half3 color = diffuseColor * gi * occlusion;

                // Specular: the reflection probe, plus GGX from the key light (URP's minimalist Cook-Torrance).
                half roughness = perceptualRoughness * perceptualRoughness;
                half3 reflection = GlossyEnvironmentReflection(reflect(-viewWS, normalWS), perceptualRoughness, occlusion);
                half nv = saturate(dot(normalWS, viewWS));
                half3 fresnel = f0 + (max(1.0h - roughness, f0) - f0) * pow(1.0h - nv, 5.0h);
                color += reflection * fresnel;

                // SafeNormalize: before ReactiveGlobals runs (the Editor, a bake) the key light is zero.
                half3 keyDir = SafeNormalize(_NM_KeyLight.xyz);
                half3 halfDir = SafeNormalize(keyDir + viewWS);
                half nl = saturate(dot(normalWS, keyDir));
                half nh = saturate(dot(normalWS, halfDir));
                half lh = saturate(dot(keyDir, halfDir));
                half a2 = roughness * roughness;
                half d = nh * nh * (a2 - 1.0h) + 1.00001h;
                half specular = a2 / ((d * d) * max(0.1h, lh * lh) * (roughness * 4.0h + 2.0h));
                color += f0 * specular * nl * _NM_KeyLight.w * _KeyLightSpecular * _NM_LineColor.rgb * occlusion;

                // Reactive emission (GM-18), per material or per vertex.
                #if defined(_NM_INLAY)
                    half3 map = _InlayUseMap > 0.5h ? SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, input.uv).rgb : half3(1.0h, 1.0h, 1.0h);
                    half3 emission = map * input.emission.rgb;
                #elif defined(NM_VERTEX_EMISSION)
                    half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, input.uv).rgb * input.emission.rgb;
                #else
                    half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, input.uv).rgb
                        * NM_SlotEmission(_EmissionColor.rgb, _EmissionIdle, _EmissionPeak, _Channel, _SafeChannel);
                #endif
                #if defined(_NM_RIPPLES)
                    emission += NM_Ripples(input.positionWS, 0.0).rgb * _RippleGain;
                #endif

                // The demo's order: the lit surface fades into the fog; its emission mostly shines through.
                half fog = NM_FogFactor(input.positionWS, _FogScale);
                color = lerp(_NM_Fog.rgb, color, fog) + emission * (1.0h - 0.6h * (1.0h - fog));
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        // Albedo and idle emission for the lightmap bake. The Editor pushes the idle globals before a bake
        // (EditorGlobals.PushIdle), so lane and band colours are set.
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex VertMeta
            #pragma fragment FragMeta
            #pragma shader_feature_local _ _NM_INLAY _NM_EMISSIVE_SLOTS _NM_VCHANNEL
            #pragma shader_feature_local _NM_ALPHACLIP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            #include "NM_Common.hlsl"
            #include "NM_LitEmission.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1;
                float2 dynamicLightmapUV : TEXCOORD2;
                float2 channelData : TEXCOORD3;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 emission : TEXCOORD1;
            };

            Varyings VertMeta(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = MetaVertexPosition(input.positionOS, input.lightmapUV, input.dynamicLightmapUV,
                    unity_LightmapST, unity_DynamicLightmapST);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                #if defined(_NM_EMISSIVE_SLOTS)
                    output.emission = input.color.r * _EmissionColor.rgb * _EmissionIdle
                        + input.color.g * _EmissionColor2.rgb * _EmissionIdle2
                        + input.color.b * _EmissionColor3.rgb * _EmissionIdle3;
                #elif defined(_NM_VCHANNEL)
                    output.emission = NM_ChannelColorFor((int)round(input.channelData.x)) * _EmissionColor.rgb * _EmissionIdle;
                #elif defined(_NM_INLAY)
                    output.emission = 0.0h; // dynamic: never baked
                #else
                    output.emission = _EmissionColor.rgb * _EmissionIdle;
                #endif
                return output;
            }

            half4 FragMeta(Varyings input) : SV_Target
            {
                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                #if defined(_NM_ALPHACLIP)
                    clip(baseSample.a * _BaseColor.a - _Cutoff);
                #endif
                MetaInput meta = (MetaInput)0;
                meta.Albedo = baseSample.rgb * _BaseColor.rgb * _AlbedoIdle.rgb;
                meta.Emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, input.uv).rgb * input.emission * _MetaEmissionScale;
                return MetaFragment(meta);
            }
            ENDHLSL
        }
    }
}
