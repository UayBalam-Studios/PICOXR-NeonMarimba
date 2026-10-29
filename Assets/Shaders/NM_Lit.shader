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
// - _NM_ZONES (GM-30): four zones in the emissive map's r, g, b, a (a data map with alpha), each a slot: slots 1–3 and
//   slot 4 (_EmissionColor4, _Channel4, _SafeChannel4, _EmissionIdle4, _EmissionPeak4); _SurgeFlood.xyzw per zone. The
//   crypt's lid, glyph bands and panels: large areas, so safe channels.
// - _NM_INLAY (the marimba kit, GM-11b): TEXCOORD1 = (bar index or glow slot, channel), TEXCOORD2 = (idle, peak),
//   COLOR = (tint, mask). A bar index lights the masked faces in _NM_BarColor[i] with _NM_BarGlow[i] and dims the whole
//   bar outside the highlighted scale (GM-28); otherwise a channel lights them in the tint. Never with _NM_LIGHTMAP:
//   TEXCOORD1 is the lightmap UV there.
// Options: _NM_WIND (Idle sway ≤ _WindAmplitude × COLOR.a), _NM_ALPHACLIP (albedo alpha against _Cutoff),
// _NM_RIPPLES (the deck's ripples, GM-16, allowed on large areas), and the audio-reactive world (GM-18):
// - _NM_REACT: motion from the strikes, weighted per vertex by TEXCOORD2 (x weight, y phase 0..1). _ReactMode 0 bounce
//   (up and a nod toward the deck: a damped spring per matching strike, NM_StrikeBounce), 1 pump (toward the deck, level), 2
//   flutter (up, signed by the weight, on the matched band's energy). _ReactMatch picks the strikes: 0 any, 1 band, 2
//   pitch class, 3 note, 4 the vertex's own TEXCOORD3 (note, pitch class or band), 5 bands up to _ReactValue, 7 as 4
//   but any strike for another channel (the crypt's lords on rms, onset and the harmony); with
//   _ReactWave a strike's motion waits for its ripple. Amplitudes stay small (XR-06): motion is never flashing.
// - _NM_PULSE: light running along an axis (0 world height, 1 UV0.x, 2 distance from the deck) from each matching
//   strike (NM_Pulse), on the emissive map's lit parts weighted by _PulseSlots on slot materials, or everywhere with
//   _PulseUseMap 0 (thin geometry: cables). A thin moving line: flash-safe on large areas.
// - _NM_EQ: a live spectrum (six bars of band energy, in LED cells) inside _EqRect on the faces _EqSlots weights, in the
//   band colours or, with _EqPalette, the material's _EqColor0–5 (the crypt's lords); and a scope inside _ScopeRect (the
//   live waveform, _NM_Scope, GM-30) in _ScopeColor, over a faint grid. A zero-width rect is off.
// - The note tint (no keyword; off at _TintAmount 0, _SwellLift 0): the slots _TintSlots weights lean toward the hue
//   of the notes just played and lift with the swell (_NM_NoteTint, slow: GM-15); with _FillHeight > 0 the emission
//   rises from _FillBase as you play (the temple: Intensity and the swell lift a soft line up its tiers).
// - _NM_POOLS: the world's light pools (NM_PoolLight, GM-30): the reactive part of the crypt's channel-driven lights,
//   added to the diffuse.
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
        [HDR] _EmissionColor4 ("Zone 4: Emission Color", Color) = (1, 1, 1, 1)
        _Channel4 ("Zone 4: Channel", Float) = -1
        _SafeChannel4 ("Zone 4: Safe Channel", Float) = -1
        _EmissionIdle4 ("Zone 4: Emission Idle", Float) = 0
        _EmissionPeak4 ("Zone 4: Emission Peak", Float) = 0
        _SurgeFlood ("Surge Flood per Slot (KeyColor × Surge envelope)", Vector) = (0, 0, 0, 0)
        _AlbedoIdle ("Albedo Idle", Color) = (1, 1, 1, 1)
        _AlbedoPeak ("Albedo Peak", Color) = (1, 1, 1, 1)
        _KeyLightSpecular ("Key Light Specular", Float) = 1
        _FogScale ("Fog Scale (1 = full, 0.4 megastructure)", Float) = 1
        _MetaEmissionScale ("Emission Into The Bake", Float) = 1
        _RippleGain ("Ripple Gain", Float) = 1
        _Ripples3D ("Ripples: Distance In 3D (0/1; the crypt's vault: rings spreading up the walls)", Float) = 0
        _WindAmplitude ("Wind Amplitude (m)", Float) = 0.05
        _WindHz ("Wind Frequency (Hz)", Float) = 0.1
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        [Toggle(_NM_LIGHTMAP)] _Lightmapped ("Static (Lightmap)", Float) = 0
        [Toggle(_NM_EMISSIVE_SLOTS)] _Slots ("Emission Slots (COLOR.rgb weights)", Float) = 0
        [Toggle(_NM_VCHANNEL)] _VChannel ("Per-Vertex Channel (TEXCOORD3.x)", Float) = 0
        [Toggle(_NM_INLAY)] _Inlay ("Per-Vertex Reactive Emission (Marimba)", Float) = 0
        [Toggle(_NM_ZONES)] _Zones ("Emission Zones (map rgba)", Float) = 0
        [Toggle(_NM_POOLS)] _Pools ("Light Pools (GM-30)", Float) = 0
        [Toggle(_NM_WIND)] _Wind ("Idle Sway (COLOR.a weight)", Float) = 0
        [Toggle(_NM_ALPHACLIP)] _AlphaClip ("Alpha Clip", Float) = 0
        [Toggle(_NM_RIPPLES)] _Ripples ("Ripples (GM-16)", Float) = 0
        [Toggle(_NM_REACT)] _React ("Audio Motion (TEXCOORD2 = weight, phase)", Float) = 0
        _ReactMode ("Motion Mode: 0 Bounce, 1 Pump, 2 Flutter", Float) = 0
        _ReactMatch ("Motion Match: 0 Any, 1 Band, 2 Pitch Class, 3 Note, 4 Per Vertex, 5 Bands Up To, 7 Per Vertex Or Any", Float) = 0
        _ReactValue ("Motion Match Value", Float) = 0
        _ReactAmplitude ("Motion Amplitude (m)", Float) = 0.05
        _ReactHz ("Motion Frequency (Hz)", Float) = 2.5
        _ReactTau ("Motion Decay (s)", Float) = 0.5
        _ReactLag ("Motion Lag Per Phase (s)", Float) = 0.1
        _ReactWave ("Motion Waits For The Ripple (0/1)", Float) = 0
        _ReactVertexAxis ("Pump Along TEXCOORD3.zw (xz) (0/1)", Float) = 0
        [Toggle(_NM_PULSE)] _Pulse ("Travelling Pulses", Float) = 0
        _PulseAxis ("Pulse Axis: 0 Height, 1 UV0.x, 2 Distance From Deck", Float) = 0
        _PulseMatch ("Pulse Match (as Motion Match)", Float) = 0
        _PulseValue ("Pulse Match Value", Float) = 0
        _PulseScale ("Pulse Axis Scale (m per unit)", Float) = 1
        _PulseOffset ("Pulse Axis Offset (m)", Float) = 0
        _PulseGain ("Pulse Gain", Float) = 3
        _PulseUseMap ("Pulse Only On The Emissive Map (0/1)", Float) = 1
        _PulseSlots ("Pulse Slot Weights (rgb)", Vector) = (1, 1, 1, 0)
        [Toggle(_NM_EQ)] _Equalizer ("Equalizer On Display Faces", Float) = 0
        _EqRect ("Equalizer Rect (u0, u1, v0, v1)", Vector) = (0, 1, 0, 1)
        _EqSlots ("Equalizer Slot Weights (rgb)", Vector) = (1, 0, 0, 0)
        _EqGain ("Equalizer Gain", Float) = 4
        [Toggle] _EqPalette ("Equalizer: Own Bar Colours", Float) = 0
        _EqColor0 ("Equalizer Bar 1 Colour", Color) = (1, 1, 1, 1)
        _EqColor1 ("Equalizer Bar 2 Colour", Color) = (1, 1, 1, 1)
        _EqColor2 ("Equalizer Bar 3 Colour", Color) = (1, 1, 1, 1)
        _EqColor3 ("Equalizer Bar 4 Colour", Color) = (1, 1, 1, 1)
        _EqColor4 ("Equalizer Bar 5 Colour", Color) = (1, 1, 1, 1)
        _EqColor5 ("Equalizer Bar 6 Colour", Color) = (1, 1, 1, 1)
        _ScopeRect ("Scope Rect (u0, u1, v0, v1; zero width = off)", Vector) = (0, 0, 0, 1)
        _ScopeColor ("Scope Colour", Color) = (0.03, 0.9, 0.4, 1)
        _TintAmount ("Note Tint: Amount", Range(0, 1)) = 0
        _TintSlots ("Note Tint: Slot Weights (rgb)", Vector) = (1, 1, 1, 0)
        _SwellLift ("Note Tint: Lift With The Swell", Float) = 0
        _FillBase ("Fill: Base Height (m, world)", Float) = 0
        _FillHeight ("Fill: Height (m, 0 = off)", Float) = 0
        _FillSoft ("Fill: Edge Softness (m)", Float) = 2
        _FillBoost ("Fill: Boost Below The Line", Float) = 0
        _FillIntensity ("Fill: Level per Intensity", Float) = 1.5
        _FillSwell ("Fill: Level per Swell", Float) = 0.3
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
            half4 _EmissionColor4;
            float _Channel4;
            float _SafeChannel4;
            half _EmissionIdle4;
            half _EmissionPeak4;
            half4 _SurgeFlood;
            half4 _AlbedoIdle;
            half4 _AlbedoPeak;
            half _KeyLightSpecular;
            half _FogScale;
            half _MetaEmissionScale;
            half _RippleGain;
            float _Ripples3D;
            float _WindAmplitude;
            float _WindHz;
            half _Cutoff;
            half _InlayUseMap;
            half _OutOfScaleScale;
            half _InlayWhiten;
            float _ReactMode;
            float _ReactMatch;
            float _ReactValue;
            float _ReactAmplitude;
            float _ReactHz;
            float _ReactTau;
            float _ReactLag;
            float _ReactWave;
            float _ReactVertexAxis;
            float _PulseAxis;
            float _PulseMatch;
            float _PulseValue;
            float _PulseScale;
            float _PulseOffset;
            half _PulseGain;
            half _PulseUseMap;
            half4 _PulseSlots;
            float4 _EqRect;
            half4 _EqSlots;
            half _EqGain;
            half _EqPalette;
            half4 _EqColor0;
            half4 _EqColor1;
            half4 _EqColor2;
            half4 _EqColor3;
            half4 _EqColor4;
            half4 _EqColor5;
            float4 _ScopeRect;
            half4 _ScopeColor;
            half _TintAmount;
            half4 _TintSlots;
            half _SwellLift;
            float _FillBase;
            float _FillHeight;
            float _FillSoft;
            half _FillBoost;
            half _FillIntensity;
            half _FillSwell;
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
            #pragma shader_feature_local _ _NM_INLAY _NM_EMISSIVE_SLOTS _NM_VCHANNEL _NM_ZONES
            #pragma shader_feature_local _NM_WIND
            #pragma shader_feature_local _NM_ALPHACLIP
            #pragma shader_feature_local _NM_RIPPLES
            #pragma shader_feature_local _NM_REACT
            #pragma shader_feature_local _NM_PULSE
            #pragma shader_feature_local _NM_EQ
            #pragma shader_feature_local _NM_POOLS

            #if defined(_NM_INLAY) && defined(_NM_LIGHTMAP)
                #error "_NM_INLAY reads TEXCOORD1, the lightmap UV of _NM_LIGHTMAP: never enable both."
            #endif
            #if defined(_NM_INLAY) || defined(_NM_EMISSIVE_SLOTS) || defined(_NM_VCHANNEL)
                #define NM_VERTEX_EMISSION
            #endif
            #if defined(_NM_INLAY) || defined(_NM_EMISSIVE_SLOTS) || defined(_NM_WIND)
                #define NM_VERTEX_COLOR
            #endif
            #if defined(_NM_REACT) && defined(_NM_INLAY)
                #error "_NM_INLAY reads TEXCOORD2 as (idle, peak): no audio motion on the marimba kit."
            #endif
            #if defined(_NM_VCHANNEL) || defined(_NM_REACT) || defined(_NM_PULSE)
                #define NM_CHANNEL_DATA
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
                #if defined(_NM_REACT)
                    float2 motion : TEXCOORD2; // x = weight, y = phase 0..1
                #endif
                #if defined(NM_CHANNEL_DATA)
                    float4 channelData : TEXCOORD3; // x = channel index, y = MIDI note (note mode) or 0; zw a pump axis (xz)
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
                #if defined(_NM_PULSE) || defined(_NM_EQ)
                    half4 react : TEXCOORD6; // pulses: (match kind, value, slot mask); w = the equalizer's slot mask
                #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            #if defined(_NM_REACT)
            // Audio motion (GM-18): bounce up with a nod toward the deck, pump toward the deck (the speakers face it; an
            // offset from the position alone keeps split vertices together), or flutter on the band's energy; weighted per
            // vertex (TEXCOORD2.x) and delayed by its phase (TEXCOORD2.y × _ReactLag).
            float3 ReactOffset(float3 positionWS, float2 motion, float4 channelData)
            {
                int kind;
                float value;
                NM_ResolveMatch(_ReactMatch, _ReactValue, channelData.xy, kind, value);
                int mode = (int)round(_ReactMode);
                if (mode == 2)
                {
                    float energy = kind == 1 ? NM_Energy((int)round(value)) : NM_Energy(6);
                    float wobble = sin(6.2831853 * (_ReactHz * _NM_Time.x + motion.y));
                    return float3(0.0, 1.0, 0.0) * (_ReactAmplitude * motion.x * energy * wobble);
                }

                float bounce = NM_StrikeBounce(kind, value, _ReactHz, _ReactTau, motion.y * _ReactLag, _ReactWave, positionWS);
                float2 toDeck = -positionWS.xz;
                float distanceToDeck = length(toDeck);
                float2 nod = distanceToDeck > 1e-3 ? toDeck / distanceToDeck : float2(0.0, 0.0);
                if (mode == 1)
                {
                    float2 axis = _ReactVertexAxis > 0.5 ? channelData.zw : nod; // the crypt's lords face the vault's middle
                    return float3(axis.x, 0.0, axis.y) * (_ReactAmplitude * motion.x * bounce);
                }
                return float3(0.35 * nod.x, 1.0, 0.35 * nod.y) * (0.9438798 * _ReactAmplitude * motion.x * bounce); // unit length
            }
            #endif

            #if defined(_NM_EQ)
            // The scope (GM-30) inside _ScopeRect: the live waveform as a thin trace (±0.42 of the height round the middle),
            // over a faint grid of eight divisions. a = 1 inside the rect.
            half4 Scope(float2 uv)
            {
                if (_ScopeRect.y <= _ScopeRect.x) return 0;
                float u = (uv.x - _ScopeRect.x) / (_ScopeRect.y - _ScopeRect.x);
                float v = (uv.y - _ScopeRect.z) / max(_ScopeRect.w - _ScopeRect.z, 1e-4);
                if (u < 0.0 || u > 1.0 || v < 0.0 || v > 1.0) return 0;
                float x = u * (NM_SCOPE_POINTS - 1);
                int i = min((int)floor(x), NM_SCOPE_POINTS - 2);
                float level = lerp(_NM_Scope[i], _NM_Scope[i + 1], x - i);
                if (!(abs(level) <= 1.0)) level = 0.0; // NaN or out of range: a flat line, never a non-finite emission
                float distance = abs(v - (0.5 + 0.42 * level));
                float aa = max(fwidth(v), 1e-4);
                half trace = 1.0h - smoothstep(0.012, 0.012 + 1.5 * aa, distance);
                half grid = step(frac(u * 8.0 + 0.01), 0.02) * step(frac(v * 12.0), 0.5) * 0.12h;
                return half4(_ScopeColor.rgb * (0.01h + grid + trace) * _EqGain, 1.0h);
            }

            half3 EqualizerColor(int bar)
            {
                if (_EqPalette < 0.5h) return NM_ChannelColor(bar);
                return bar == 0 ? _EqColor0.rgb : bar == 1 ? _EqColor1.rgb : bar == 2 ? _EqColor2.rgb
                    : bar == 3 ? _EqColor3.rgb : bar == 4 ? _EqColor4.rgb : _EqColor5.rgb;
            }

            // A live spectrum (GM-18) inside _EqRect: six bars of band energy (the raw channel's jump on top) in the band
            // colours (or the material's), as rows of LED cells, the top cell brighter; unlit cells glow faintly. a = 1 inside
            // the rect. The scope's rect wins where they overlap.
            half4 Equalizer(float2 uv)
            {
                half4 scope = Scope(uv);
                if (scope.a > 0.5h) return scope;
                float u = (uv.x - _EqRect.x) / max(_EqRect.y - _EqRect.x, 1e-4);
                float v = (uv.y - _EqRect.z) / max(_EqRect.w - _EqRect.z, 1e-4);
                bool tiles = _EqRect.y - _EqRect.x > 0.999;
                if (v < 0.0 || v > 1.0 || (!tiles && (u < 0.0 || u > 1.0))) return 0;
                float across = frac(u) * 6.0;
                int bar = min(5, (int)floor(across));
                float level = saturate(max(NM_Energy(bar), NM_Channel(bar)) * 1.15);
                const float rows = 10.0;
                float row = floor(v * rows);
                float cellU = frac(across);
                float cellV = frac(v * rows);
                half cell = step(0.12, cellU) * step(cellU, 0.88) * step(0.14, cellV) * step(cellV, 0.9);
                half lit = step((row + 0.5) / rows, level);
                half top = lit * step(level - 1.0 / rows, (row + 0.5) / rows);
                half3 color = EqualizerColor(bar);
                return half4(color * cell * (0.06h + lit * (1.0h + top)) * _EqGain, 1.0h);
            }
            #endif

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
                #if defined(_NM_REACT)
                    positionWS += ReactOffset(positionWS, input.motion, input.channelData);
                #endif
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
                #if defined(_NM_PULSE)
                    int pulseKind;
                    float pulseValue;
                    NM_ResolveMatch(_PulseMatch, _PulseValue, input.channelData.xy, pulseKind, pulseValue);
                    output.react.xy = float2(pulseKind, pulseValue);
                    #if defined(_NM_EMISSIVE_SLOTS)
                        output.react.z = _PulseUseMap > 0.5 ? dot(input.color.rgb, _PulseSlots.rgb) : 1.0h; // unmasked: everywhere
                    #else
                        output.react.z = 1.0h;
                    #endif
                #endif
                #if defined(_NM_EQ) && defined(_NM_EMISSIVE_SLOTS)
                    output.react.w = dot(input.color.rgb, _EqSlots.rgb);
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
                #if defined(_NM_POOLS)
                    gi += NM_PoolLight(input.positionWS, normalWS);
                #endif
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
                half4 emissionSample = SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, input.uv);
                half3 emissionMap = emissionSample.rgb;
                #if defined(_NM_ZONES)
                    half3 emission = NM_ZonesEmission(emissionSample);
                    emissionMap = max(emissionMap, emissionSample.aaa);
                #elif defined(_NM_INLAY)
                    half3 map = _InlayUseMap > 0.5h ? emissionMap : half3(1.0h, 1.0h, 1.0h);
                    half3 emission = map * input.emission.rgb;
                #elif defined(NM_VERTEX_EMISSION)
                    half3 emission = emissionMap * input.emission.rgb;
                #else
                    half3 emission = emissionMap * NM_SlotEmission(_EmissionColor.rgb, _EmissionIdle, _EmissionPeak, _Channel, _SafeChannel, 1.0h);
                #endif
                #if defined(_NM_EQ) && defined(_NM_EMISSIVE_SLOTS)
                    half4 spectrum = Equalizer(input.uv);
                    emission = lerp(emission, spectrum.rgb, spectrum.a * saturate(input.react.w));
                #endif
                // The fill (the temple): below a soft line that rises with Intensity and the swell, the emission lifts.
                if (_FillHeight > 0.0)
                {
                    half level = saturate(_FillIntensity * _NM_State.y + _FillSwell * _NM_NoteTint.a);
                    float fillLine = _FillBase + _FillHeight * level;
                    half below = 1.0h - smoothstep(fillLine - _FillSoft, fillLine + _FillSoft, input.positionWS.y);
                    emission *= 1.0h + _FillBoost * below * level;
                }
                #if defined(_NM_RIPPLES)
                    emission += NM_Ripples(input.positionWS, _Ripples3D).rgb * _RippleGain;
                #endif
                #if defined(_NM_PULSE)
                    float along = _PulseAxis < 0.5 ? input.positionWS.y : (_PulseAxis < 1.5 ? input.uv.x : length(input.positionWS.xz));
                    half pulseMask = lerp(1.0h, max(emissionMap.r, max(emissionMap.g, emissionMap.b)), _PulseUseMap) * input.react.z;
                    emission += NM_Pulse(along * _PulseScale - _PulseOffset, (int)round(input.react.x), input.react.y)
                        * (_PulseGain * pulseMask);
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
            #pragma shader_feature_local _ _NM_INLAY _NM_EMISSIVE_SLOTS _NM_VCHANNEL _NM_ZONES
            #pragma shader_feature_local _NM_ALPHACLIP

            // The bake reads this pass: when its output changes for materials that exist, bump WorldLighting.MetaPassVersion
            // so every world's lightmaps go stale (a new mode no material uses yet needs no bump).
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
                #if defined(_NM_ZONES)
                    half4 zones = SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, input.uv);
                    meta.Emission = (zones.r * _EmissionColor.rgb * _EmissionIdle + zones.g * _EmissionColor2.rgb * _EmissionIdle2
                        + zones.b * _EmissionColor3.rgb * _EmissionIdle3 + zones.a * _EmissionColor4.rgb * _EmissionIdle4) * _MetaEmissionScale;
                #else
                    meta.Emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, input.uv).rgb * input.emission * _MetaEmissionScale;
                #endif
                return MetaFragment(meta);
            }
            ENDHLSL
        }
    }
}
