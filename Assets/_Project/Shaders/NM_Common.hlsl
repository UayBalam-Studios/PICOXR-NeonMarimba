#ifndef NM_COMMON_INCLUDED
#define NM_COMMON_INCLUDED

// Neon Marimba shader globals (PRD GM-18). Written by ReactiveGlobals (reactive globals) and InstrumentGlobals (bar
// and mallet globals). Array globals are set once at full length before anything draws. Colors are linear.
//
// Flash safety (GM-15): large-area elements (anything that can subtend > 10° in both axes) may read only
// NM_SafeBoost, the palette colors (_NM_SkyTop/_NM_SkyHorizon/_NM_GroundColor/_NM_LineColor) and ripples, never the
// visible lanes (_NM_LaneEnergy).

#define NM_LANE_COUNT 16
#define NM_RIPPLE_COUNT 8
#define NM_BAR_CAPACITY 64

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

float _NM_BarGlow[NM_BAR_CAPACITY];      // GM-11 glow per bar index
float _NM_BarHighlight[NM_BAR_CAPACITY]; // 1 = in scale or no highlight, 0 = out of scale (GM-28)
float4 _NM_BarColor[NM_BAR_CAPACITY];    // note color per bar index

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
