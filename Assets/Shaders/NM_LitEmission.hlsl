#ifndef NM_LIT_EMISSION_INCLUDED
#define NM_LIT_EMISSION_INCLUDED

// NM_Lit's reactive emission (PRD GM-18, GM-15, GM-28), shared by its forward and Meta passes; the C# mirror is
// ReactiveEmissionModel (EditMode tests). Needs NM_Common.hlsl and NM_Lit's UnityPerMaterial properties.

// The demo's drive for one slot: x = min(1, value)^1.4 from the safe channel × SafeMaxBoost (large areas, GM-15) or
// the raw channel.
half NM_SlotDrive(float channel, float safeChannel)
{
    int safe = (int)round(safeChannel);
    half value = safe >= 0 ? NM_SafeChannelBoost(safe) : NM_Channel((int)round(channel));
    return pow(saturate(value), 1.4h);
}

// One slot's emission colour × strength: lerp(idle, peak × 0.45, x); a raw pitch-class channel lights at 45 % outside
// the highlighted scale, idle included (GM-28).
half3 NM_SlotEmission(half3 color, half idle, half peak, float channel, float safeChannel)
{
    half x = NM_SlotDrive(channel, safeChannel);
    half dim = safeChannel < 0.0 ? NM_PitchClassDim((int)round(channel)) : 1.0h;
    return color * lerp(idle, peak * 0.45h, x) * dim;
}

// _NM_EMISSIVE_SLOTS: three slots weighted by the vertex's COLOR.rgb, plus each slot's Surge flood in the KeyColor.
half3 NM_SlotsEmission(half3 weights)
{
    half3 emission = weights.r * NM_SlotEmission(_EmissionColor.rgb, _EmissionIdle, _EmissionPeak, _Channel, _SafeChannel)
        + weights.g * NM_SlotEmission(_EmissionColor2.rgb, _EmissionIdle2, _EmissionPeak2, _Channel2, _SafeChannel2)
        + weights.b * NM_SlotEmission(_EmissionColor3.rgb, _EmissionIdle3, _EmissionPeak3, _Channel3, _SafeChannel3);
    half flood = dot(weights, _SurgeFlood.xyz) * NM_Channel(20);
    return emission + _NM_KeyColor.rgb * flood;
}

// _NM_VCHANNEL: the vertex's own channel, lit in that channel's colour (a pitch class's lane colour: sonochromatic).
half3 NM_VChannelEmission(int channel)
{
    half x = pow(saturate(NM_Channel(channel)), 1.4h);
    return NM_ChannelColorFor(channel) * _EmissionColor.rgb * lerp(_EmissionIdle, _EmissionPeak * 0.45h, x)
        * NM_PitchClassDim(channel);
}

#endif // NM_LIT_EMISSION_INCLUDED
