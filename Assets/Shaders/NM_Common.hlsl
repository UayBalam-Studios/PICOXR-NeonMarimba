#ifndef NM_COMMON_INCLUDED
#define NM_COMMON_INCLUDED

// Neon Marimba shader globals (PRD GM-18). Written by ReactiveGlobals (reactive globals) and InstrumentGlobals (bar
// and mallet globals). Array globals are set once at full length before anything draws. Colors are linear.
//
// Flash safety (GM-15): large-area elements (anything that can subtend > 10° in both axes) may read only
// NM_SafeBoost, the palette colors (_NM_SkyTop/_NM_SkyHorizon/_NM_GroundColor/_NM_LineColor), ripples, travelling
// pulses (NM_Pulse: a thin moving line) and the slow Intensity lift (NM_IdleLift), never the visible lanes
// (_NM_LaneEnergy), the raw channels (_NM_Channels) or the energy (_NM_Energy); NM_SafeChannelBoost is their channel
// input. Motion (NM_StrikeBounce, NM_Energy-driven flutter) isn't flashing: it may drive anything, within XR-06's caps.

#define NM_LANE_COUNT 16
#define NM_RIPPLE_COUNT 8
#define NM_BAR_CAPACITY 64
#define NM_CHANNEL_COUNT 24
#define NM_SAFE_CHANNEL_COUNT 8
#define NM_HARMONY 24          // not in _NM_Channels: the strongest pitch class (GM-30, the ninth lord)
#define NM_POOL_COUNT 4
#define NM_SCOPE_POINTS 64     // the console's scope (GM-30): the live waveform, downsampled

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
float4 _NM_RippleNotes[NM_RIPPLE_COUNT];  // per ripple's strike: (MIDI note or -1, the fundamental's band, strength, 1 = loop)
float4 _NM_PulseShape;                    // travelling pulses: (speed m/s, length m, lifetime s, Intensity lift)
float4 _NM_NoteTint;                      // the note tint: rgb the recent notes' hue (largest component 1), a the swell
float4 _NM_Time;                          // (reactive time: freezes on pause, ambient time: never freezes, 0, 0)

// GM-13b channels: 0–5 bands (low, lowmid, mid, presence, brilliance, click), 6 rms, 7 onset, 8–19 pitch classes,
// 20 Surge envelope, 21 Idle, 22 Mood, 23 Intensity; each 0..1.
float _NM_Channels[NM_CHANNEL_COUNT];
float _NM_ChannelsSafe[NM_SAFE_CHANNEL_COUNT];     // flash-limited bands 0–5, rms 6, onset 7 (GM-15)
float4 _NM_ChannelColor[NM_SAFE_CHANNEL_COUNT];    // band colours, rms Ink, onset Amber
float _NM_Energy[NM_SAFE_CHANNEL_COUNT];           // energy: bands 0–5, 6 overall, 7 onsets; builds while playing, ~1.5 s fall
float4 _NM_Fog;                                    // rgb color, a = exponential density (per meter)
float4 _NM_KeyLight;                               // xyz unit direction toward the key light (world), w intensity
float _NM_ScaleMask;                               // bit pc set when pitch class pc is in the highlighted scale
float4 _NM_Pools[NM_POOL_COUNT];                   // the world's light pools (GM-30): xyz position (world), w range (m)
float4 _NM_PoolColors[NM_POOL_COUNT];              // rgb colour × gain at full drive (linear), a the safe channel (-1 off)
float _NM_Scope[NM_SCOPE_POINTS];                  // the live waveform (−1..1), triggered on a rising zero crossing (ScopeFeed)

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

// The harmony (GM-30): the strongest pitch class's level, 0..1.
float NM_Harmony()
{
    float level = 0.0;
    [unroll]
    for (int pc = 0; pc < 12; pc++) level = max(level, _NM_Channels[8 + pc]);
    return level;
}

// The harmony's colour (GM-35, the kiosk's chandelier): the lane colour of the strongest pitch class.
half3 NM_HarmonyColor()
{
    float level = -1.0;
    int strongest = 0;
    [unroll]
    for (int pc = 0; pc < 12; pc++)
    {
        float l = _NM_Channels[8 + pc];
        if (l > level)
        {
            level = l;
            strongest = pc;
        }
    }
    return _NM_LaneColor[strongest].rgb;
}

// The musical envelope of the strikes (0–5 bands, 6 overall, 7 onsets): small areas and motion only.
float NM_Energy(int channel)
{
    return (channel >= 0 && channel < NM_SAFE_CHANNEL_COUNT) ? _NM_Energy[channel] : 0.0;
}

// The idle glow's lift while playing: 1 + lift × Intensity (_NM_State.y, a meter with a 1 s time constant: flash-safe).
half NM_IdleLift()
{
    return 1.0h + _NM_PulseShape.w * _NM_State.y;
}

// The note tint (GM-18, follow-up 3): a colour leans toward the hue of the notes just played by amount × the swell,
// keeping its own brightness (the hue at the colour's largest component). Hue and swell move slowly (NoteTint), so a
// large area may use it (GM-15).
half3 NM_Tinted(half3 color, half amount)
{
    half peak = max(color.r, max(color.g, color.b));
    return lerp(color, _NM_NoteTint.rgb * peak, saturate(amount * _NM_NoteTint.a));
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

// The world's light pools (GM-30, 5.5): the reactive part of its channel-driven lights, which bake at their idle level.
// Each adds colour × the demo's drive of its flash-limited channel (a safe channel × SafeMaxBoost: pools light large
// areas, GM-15) × N·L / (1 + d²) (the standalone's falloff), windowed smoothly to its range. No Unity lights; diffuse
// only.
half3 NM_PoolLight(float3 positionWS, half3 normalWS)
{
    half3 sum = 0;
    [unroll]
    for (int i = 0; i < NM_POOL_COUNT; i++)
    {
        int channel = (int)round(_NM_PoolColors[i].a);
        if (channel < 0) continue;
        float3 toLight = _NM_Pools[i].xyz - positionWS;
        float d2 = dot(toLight, toLight);
        float range = max(_NM_Pools[i].w, 0.01);
        float fall = saturate(1.0 - d2 / (range * range));
        half drive = pow(saturate(NM_SafeChannelBoost(channel)), 1.4h);
        half nl = saturate(dot(normalWS, toLight * rsqrt(max(d2, 1e-4))));
        sum += _NM_PoolColors[i].rgb * (drive * fall * fall * nl / (1.0 + d2));
    }
    return sum;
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

// Match kinds for the strikes a reaction answers (GM-18): 0 any strike, 1 its fundamental's band = value, 2 its pitch
// class = value, 3 its MIDI note = value, 5 its fundamental's band <= value; 6 none. (4, per vertex, is resolved by
// NM_ResolveMatch before these.)
float NM_StrikeMatches(int i, int kind, float value)
{
    float4 note = _NM_RippleNotes[i];
    if (note.x < 0.0 || kind == 6) return 0.0;
    if (kind == 1) return abs(note.y - value) < 0.5 ? 1.0 : 0.0;
    if (kind == 2) return abs(fmod(note.x, 12.0) - value) < 0.5 ? 1.0 : 0.0;
    if (kind == 3) return abs(note.x - value) < 0.5 ? 1.0 : 0.0;
    if (kind == 5) return note.y <= value + 0.5 ? 1.0 : 0.0;
    return 1.0;
}

// Kind 4 reads the vertex's own TEXCOORD3: a MIDI note (y >= 1) answers its note, a pitch-class channel (8–19) its pitch
// class, a band channel (0–5) its band; anything else answers nothing (kind 6). Kind 7 reads it the same way, but a
// channel that is none of those (rms, onset, the harmony: the crypt's G7–G9) answers every strike.
void NM_ResolveMatch(float match, float value, float2 channelData, out int kind, out float resolved)
{
    kind = (int)round(match);
    resolved = value;
    if (kind != 4 && kind != 7) return;
    bool orAny = kind == 7;
    if (channelData.y > 0.5) { kind = 3; resolved = channelData.y; }
    else if (channelData.x > 7.5 && channelData.x < 19.5) { kind = 2; resolved = channelData.x - 8.0; }
    else if (channelData.x > -0.5 && channelData.x < 5.5) { kind = 1; resolved = channelData.x; }
    else { kind = orAny ? 0 : 6; resolved = orAny ? 0.0 : -1.0; }
}

// A struck thing's response (GM-18): the sum over the last strikes that match of strength × e^(−age/τ) × sin(2π f age),
// a damped bounce that starts from rest, so motion never snaps. `lag` delays it (s); with `wave` = 1 it waits for the
// strike's ripple to arrive (distance from the strike / ripple speed), so plants answer as the ring passes them.
// Clamped to ±1, so a material's _ReactAmplitude is the furthest it ever moves (XR-06).
float NM_StrikeBounce(int kind, float value, float hz, float tau, float lag, float wave, float3 positionWS)
{
    float sum = 0.0;
    float speed = max(_NM_RippleShape.x, 0.01);
    [unroll]
    for (int i = 0; i < NM_RIPPLE_COUNT; i++)
    {
        float arrival = lag + wave * distance(positionWS.xz, _NM_Ripples[i].xz) / speed;
        float age = _NM_Time.x - _NM_Ripples[i].w - arrival;
        if (age < 0.0 || age > 6.0 * tau) continue;
        sum += NM_StrikeMatches(i, kind, value) * _NM_RippleNotes[i].z * exp(-age / tau) * sin(6.2831853 * hz * age);
    }
    return clamp(sum, -1.0, 1.0);
}

// Travelling light (GM-18): the sum over the last strikes that match of a band _NM_PulseShape.y long running at .x m/s
// along `coord` (metres from where pulses start), in the struck note's colour (a little whitened), fading over .z
// seconds. Overlapping pulses (a chord, a fast run) share one pulse's brightness, their colours mixed. A thin moving
// line: flash-safe on large areas, like the ripples.
half3 NM_Pulse(float coord, int kind, float value)
{
    half3 sum = 0;
    float total = 0.0;
    float speed = _NM_PulseShape.x;
    float len = max(_NM_PulseShape.y, 0.01);
    float life = max(_NM_PulseShape.z, 0.01);
    [unroll]
    for (int i = 0; i < NM_RIPPLE_COUNT; i++)
    {
        float age = _NM_Time.x - _NM_Ripples[i].w;
        if (age < 0.0 || age > life) continue;
        float x = (coord - speed * age) / len;
        float weight = exp(-x * x) * (1.0 - age / life) * _NM_RippleNotes[i].z * NM_StrikeMatches(i, kind, value);
        sum += lerp(_NM_RippleColors[i].rgb, half3(1.0h, 1.0h, 1.0h), 0.15h) * weight;
        total += weight;
    }
    return sum / max(total, 1.0);
}

// Slow idle breathing (GM-17): 1 when playing; in Idle, oscillates between 1 − depth and 1 every period seconds.
half NM_IdleBreath(float depth, float period)
{
    float idle = _NM_State.w;
    float wave = 0.5 + 0.5 * sin(_NM_Time.y * 6.2831853 / max(period, 0.01));
    return 1.0 - depth * idle * wave;
}

#endif // NM_COMMON_INCLUDED
