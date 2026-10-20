#ifndef NM_COMMON_INCLUDED
#define NM_COMMON_INCLUDED

// Neon Marimba shader globals (PRD GM-18). Written by InstrumentGlobals (bar and mallet globals, Phase 2) and
// ReactiveGlobals (reactive globals, Phase 3). Array globals are set once at full length before anything draws.

#define NM_BAR_CAPACITY 64

float _NM_BarGlow[NM_BAR_CAPACITY];      // GM-11 glow per bar index
float _NM_BarHighlight[NM_BAR_CAPACITY]; // 1 = in scale or no highlight, 0 = out of scale (GM-28)
float4 _NM_BarColor[NM_BAR_CAPACITY];    // linear note color per bar index

float4 _NM_Mallet;       // (flashL, flashR, 0, 0)
float4 _NM_MalletColorL; // linear, last struck note color per hand
float4 _NM_MalletColorR;
float4 _NM_KeyColor;     // linear KeyColor

// Half-Lambert from a fixed direction: these shaders ignore scene lights (TECH-10).
half NM_HalfLambert(float3 normalWS, float3 lightDirWS)
{
    half h = dot(normalize(normalWS), normalize(lightDirWS)) * 0.5h + 0.5h;
    return h * h;
}

#endif // NM_COMMON_INCLUDED
