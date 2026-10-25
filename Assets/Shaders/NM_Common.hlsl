#ifndef NM_COMMON_INCLUDED
#define NM_COMMON_INCLUDED

// Neon Marimba shader globals (PRD GM-18). Written by ReactiveGlobals (reactive globals) and InstrumentGlobals (bar
// and mallet globals). Array globals are set once at full length before anything draws. Colors are linear.
//
// Flash safety (GM-15): large-area elements (anything that can subtend > 10° in both axes) may read only
// NM_SafeBoost, the palette colors (_NM_SkyTop/_NM_SkyHorizon/_NM_GroundColor/_NM_LineColor) and ripples, never the
// visible lanes (_NM_LaneEnergy) or the raw channels (_NM_Channels); NM_SafeChannelBoost is their channel input.

#define NM_LANE_COUNT 16
#define NM_RIPPLE_COUNT 8
#define NM_BAR_CAPACITY 64
#define NM_CHANNEL_COUNT 24
#define NM_SAFE_CHANNEL_COUNT 8

float _NM_LaneEnergy[NM_LANE_COUNT];  // visible lane energy 0..1.5 (0–11 pitch classes, 12 Low, 13 Mid, 14 High, 15 Global)
float4 _NM_LaneColor[NM_LANE_COUNT];  // 0–11 lane colors; 12–15 = KeyColor
float4 _NM_RegisterSafe;              // flash-limited Low, Mid, High, Global (0..1)
float _NM_SafeMaxBoost;               // reactivity SafeMaxBoost
float4 _NM_KeyColor;
float4 _NM_State;                     // (Mood, Intensity, Surge envelope, Idle)
float4 _NM_SkyTop;
float4 _NM_SkyHorizon;
float4 _NM_GroundColor;
float4 _NM_LineColor;
float4 _NM_Ripples[NM_RIPPLE_COUNT];      // xyz origin (world), w start time (reactive time)
float4 _NM_RippleColors[NM_RIPPLE_COUNT]; // rgb color, a strength
float4 _NM_RippleShape;                   // (speed, width, lifetime, maxAlpha)
float4 _NM_Time;                          // (reactive time: freezes on pause, ambient time: never freezes, 0, 0)

// GM-13b channels: 0–5 bands (low, lowmid, mid, presence, brilliance, click), 6 rms, 7 onset, 8–19 pitch classes,
// 20 Surge envelope, 21 Idle, 22 Mood, 23 Intensity; each 0..1.
float _NM_Channels[NM_CHANNEL_COUNT];
float _NM_ChannelsSafe[NM_SAFE_CHANNEL_COUNT];     // flash-limited bands 0–5, rms 6, onset 7 (GM-15)
float4 _NM_ChannelColor[NM_SAFE_CHANNEL_COUNT];    // band colours, rms Ink, onset Amber
float4 _NM_Fog;                                    // rgb color, a = exponential density (per meter)
float4 _NM_KeyLight;                               // xyz unit direction toward the key light (world), w intensity
float _NM_ScaleMask;                               // bit pc set when pitch class pc is in the highlighted scale

float _NM_BarGlow[NM_BAR_CAPACITY];      // GM-11 glow per bar index
float _NM_BarHighlight[NM_BAR_CAPACITY]; // 1 = in scale or no highlight, 0 = out of scale (GM-28)
float4 _NM_BarColor[NM_BAR_CAPACITY];    // note color per bar index
float _NM_BarLowMidi;                    // the MIDI note of bar 0 (the current range's lowest)

float4 _NM_Mallet;       // (flashL, flashR, 0, 0)
float4 _NM_MalletColorL; // last struck note color per hand
float4 _NM_MalletColorR;

// Half-Lambert from a fixed direction: these shaders ignore scene lights (TECH-10).
half NM_HalfLambert(float3 normalWS, float3 lightDirWS)
{
    half h = dot(normalize(normalWS), normalize(lightDirWS)) * 0.5h + 0.5h;
    return h * h;
}

float NM_LaneEnergy(int lane)
{
    return (lane >= 0 && lane < NM_LANE_COUNT) ? _NM_LaneEnergy[lane] : 0.0;
}

half3 NM_LaneColor(int lane)
{
    return (lane >= 0 && lane < NM_LANE_COUNT) ? _NM_LaneColor[lane].rgb : _NM_KeyColor.rgb;
}

// RegisterSafe × SafeMaxBoost for channel 0 Low, 1 Mid, 2 High, 3 Global: the only reactive input large surfaces may use.
float NM_SafeBoost(int channel)
{
    return _NM_RegisterSafe[clamp(channel, 0, 3)] * _NM_SafeMaxBoost;
}

float NM_Channel(int channel)
{
    return (channel >= 0 && channel < NM_CHANNEL_COUNT) ? _NM_Channels[channel] : 0.0;
}

// A flash-limited channel × SafeMaxBoost (0–5 bands, 6 rms, 7 onset): the channel input large surfaces may use.
float NM_SafeChannelBoost(int channel)
{
    return (channel >= 0 && channel < NM_SAFE_CHANNEL_COUNT) ? _NM_ChannelsSafe[channel] * _NM_SafeMaxBoost : 0.0;
}

half3 NM_ChannelColor(int channel)
{
    return _NM_ChannelColor[clamp(channel, 0, NM_SAFE_CHANNEL_COUNT - 1)].rgb;
}

// 1 when pitch class pc is in the highlighted scale (or highlighting is off), else 0 (GM-28). Float math: no integer ops.
half NM_InScale(int pitchClass)
{
    return fmod(floor(_NM_ScaleMask / exp2((float)pitchClass)), 2.0);
}

// The colour a channel lights in: a pitch class's lane colour (8–19, sonochromatic, GM-12), a band's (0–5) or the
// rms/onset meter colour (6–7), else the KeyColor.
half3 NM_ChannelColorFor(int channel)
{
    bool pitchClass = channel >= 8 && channel < 20;
    bool meter = channel >= 0 && channel < NM_SAFE_CHANNEL_COUNT;
    half3 lane = _NM_LaneColor[clamp(channel - 8, 0, 11)].rgb;
    half3 band = _NM_ChannelColor[clamp(channel, 0, NM_SAFE_CHANNEL_COUNT - 1)].rgb;
    return pitchClass ? lane : (meter ? band : _NM_KeyColor.rgb);
}

// GM-28: a pitch-class channel outside the highlighted scale lights at 45 %; every other channel at 100 %.
half NM_PitchClassDim(int channel)
{
    return (channel >= 8 && channel < 20) ? lerp(0.45h, 1.0h, NM_InScale(channel - 8)) : 1.0h;
}

// The share of a surface's light that reaches the eye through the fog (GM-20, the demo's exponential fog): 1 at the
// eye, exp(−density × scale × distance) beyond. `scale` thins it for the megastructure (0.4) and removes it (0) for the
// sky.
half NM_FogFactor(float3 positionWS, float scale)
{
    float d = distance(positionWS, _WorldSpaceCameraPos);
    return saturate(exp(-_NM_Fog.a * scale * d));
}

// Fog toward _NM_Fog.rgb by the distance from the camera.
half3 NM_ApplyFog(half3 color, float3 positionWS)
{
    return lerp(_NM_Fog.rgb, color, NM_FogFactor(positionWS, 1.0));
}

// The Idle sway (GM-20): ≤ amplitude meters × weight, horizontal, at ~0.1 Hz on ambient time, a travelling wave so
// merged meshes sway smoothly; none while playing.
float3 NM_Wind(float3 positionWS, half weight, float amplitude, float hz)
{
    float idle = NM_Channel(21);
    float phase = dot(positionWS.xz, float2(0.37, 0.23));
    float t = 6.2831853 * hz * _NM_Time.y;
    float2 sway = float2(0.8 * sin(t + phase), 0.6 * sin(1.3 * t + 1.7 * phase));
    return float3(sway.x, 0.0, sway.y) * (amplitude * weight * idle);
}

float NM_Hash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float NM_Hash3(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.x + p.y) * p.z);
}

// Sum of the live ripples at a world position (GM-16): rgb = color-weighted rings, a = total intensity. Rings run at
// _NM_RippleShape.x m/s, are .y wide, live .z seconds and fade linearly from .w.
half4 NM_Ripples(float3 positionWS, float use3D)
{
    half4 sum = 0;
    float now = _NM_Time.x;
    float speed = _NM_RippleShape.x;
    float width = max(_NM_RippleShape.y, 1e-3);
    float lifetime = max(_NM_RippleShape.z, 1e-3);
    float maxAlpha = _NM_RippleShape.w;

    [unroll]
    for (int i = 0; i < NM_RIPPLE_COUNT; i++)
    {
        float age = now - _NM_Ripples[i].w;
        if (age < 0.0 || age > lifetime) continue;

        float3 origin = _NM_Ripples[i].xyz;
        float d = use3D > 0.5 ? distance(positionWS, origin) : distance(positionWS.xz, origin.xz);
        float ring = 1.0 - smoothstep(0.0, width, abs(d - speed * age));
        float intensity = ring * maxAlpha * (1.0 - age / lifetime) * _NM_RippleColors[i].a;
        sum.rgb += _NM_RippleColors[i].rgb * intensity;
        sum.a += intensity;
    }

    return sum;
}

float NM_RippleIntensity(float3 positionWS, float use3D)
{
    return NM_Ripples(positionWS, use3D).a;
}

// Slow idle breathing (GM-17): 1 when playing; in Idle, oscillates between 1 − depth and 1 every period seconds.
half NM_IdleBreath(float depth, float period)
{
    float idle = _NM_State.w;
    float wave = 0.5 + 0.5 * sin(_NM_Time.y * 6.2831853 / max(period, 0.01));
    return 1.0 - depth * idle * wave;
}

#endif // NM_COMMON_INCLUDED
