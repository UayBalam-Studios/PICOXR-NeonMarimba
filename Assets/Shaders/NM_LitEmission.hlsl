#ifndef NM_LIT_EMISSION_INCLUDED
#define NM_LIT_EMISSION_INCLUDED

// NM_Lit's reactive emission (PRD GM-18, GM-15, GM-28), shared by its forward and Meta passes; the C# mirror is
// ReactiveEmissionModel (EditMode tests). Needs NM_Common.hlsl and NM_Lit's UnityPerMaterial properties.

// The demo's drive for one slot: x = min(1, value)^1.4 from the safe channel × SafeMaxBoost (large areas, GM-15) or,
// for small areas, the raw channel held up by its energy (_NM_Energy: a band, rms or onset glows on while you play), or
// the harmony (NM_HARMONY: the strongest pitch class).
half NM_SlotDrive(float channel, float safeChannel)
{
    int safe = (int)round(safeChannel);
    int raw = (int)round(channel);
    half value = safe >= 0 ? NM_SafeChannelBoost(safe) : (raw == NM_HARMONY ? NM_Harmony() : max(NM_Channel(raw), NM_Energy(raw)));
    return pow(saturate(value), 1.4h);
}

// One slot's emission colour × strength: lerp(idle × the Intensity lift, peak × 0.45, x); a raw pitch-class channel
// lights at 45 % outside the highlighted scale, idle included (GM-28). A slot the material tints (`tint` its weight in
// _TintSlots) leans toward the note tint by _TintAmount and lifts by 1 + _SwellLift × the swell while you play.
half3 NM_SlotEmission(half3 color, half idle, half peak, float channel, float safeChannel, half tint)
{
    half x = NM_SlotDrive(channel, safeChannel);
    half dim = safeChannel < 0.0 ? NM_PitchClassDim((int)round(channel)) : 1.0h;
    half swell = 1.0h + _SwellLift * tint * _NM_NoteTint.a;
    return NM_Tinted(color, _TintAmount * tint) * lerp(idle * NM_IdleLift(), peak * 0.45h, x) * dim * swell;
}

// _NM_EMISSIVE_SLOTS: three slots weighted by the vertex's COLOR.rgb, plus each slot's Surge flood in the KeyColor.
half3 NM_SlotsEmission(half3 weights)
{
    half3 emission = weights.r * NM_SlotEmission(_EmissionColor.rgb, _EmissionIdle, _EmissionPeak, _Channel, _SafeChannel, _TintSlots.x)
        + weights.g * NM_SlotEmission(_EmissionColor2.rgb, _EmissionIdle2, _EmissionPeak2, _Channel2, _SafeChannel2, _TintSlots.y)
        + weights.b * NM_SlotEmission(_EmissionColor3.rgb, _EmissionIdle3, _EmissionPeak3, _Channel3, _SafeChannel3, _TintSlots.z);
    half flood = dot(weights, _SurgeFlood.xyz) * NM_Channel(20);
    return emission + _NM_KeyColor.rgb * flood;
}

// _NM_ZONES (GM-30: the lid, the glyph bands, the panels): four zones in the emissive map's r, g, b, a, each a slot
// (slots 1–3 and slot 4's "4" properties) with its own channel, colour, idle and peak; _SurgeFlood.xyzw floods each zone
// with the KeyColor × the Surge envelope.
half3 NM_ZonesEmission(half4 zones)
{
    half3 emission = zones.r * NM_SlotEmission(_EmissionColor.rgb, _EmissionIdle, _EmissionPeak, _Channel, _SafeChannel, _TintSlots.x)
        + zones.g * NM_SlotEmission(_EmissionColor2.rgb, _EmissionIdle2, _EmissionPeak2, _Channel2, _SafeChannel2, _TintSlots.y)
        + zones.b * NM_SlotEmission(_EmissionColor3.rgb, _EmissionIdle3, _EmissionPeak3, _Channel3, _SafeChannel3, _TintSlots.z)
        + zones.a * NM_SlotEmission(_EmissionColor4.rgb, _EmissionIdle4, _EmissionPeak4, _Channel4, _SafeChannel4, _TintSlots.w);
    half flood = dot(zones, _SurgeFlood) * NM_Channel(20);
    return emission + _NM_KeyColor.rgb * flood;
}

// _NM_VCHANNEL, note mode (TEXCOORD3.y ≥ 1, a MIDI note: the note lanterns, GM-20): the note's bar lights in the note's
// colour by the marimba's own glow (_NM_BarGlow), whitening toward its peak like the inlays, at 45 % outside the
// highlighted scale (GM-28); dark when the note is outside the current range.
half3 NM_NoteEmission(int midi)
{
    int bar = midi - (int)round(_NM_BarLowMidi);
    bool inRange = bar >= 0 && bar < NM_BAR_CAPACITY;
    int index = clamp(bar, 0, NM_BAR_CAPACITY - 1);
    half drive = inRange ? saturate(_NM_BarGlow[index]) : 0.0h;
    half3 color = inRange ? lerp(_NM_BarColor[index].rgb, half3(1.0h, 1.0h, 1.0h), drive * 0.5h) : half3(0.0h, 0.0h, 0.0h);
    half dim = lerp(0.45h, 1.0h, _NM_BarHighlight[index]);
    return color * _EmissionColor.rgb * lerp(_EmissionIdle * NM_IdleLift(), _EmissionPeak, drive) * dim;
}

// _NM_VCHANNEL: the vertex's own channel, lit in that channel's colour (a pitch class's lane colour: sonochromatic), a
// band held up by its energy.
half3 NM_VChannelEmission(int channel)
{
    half x = pow(saturate(max(NM_Channel(channel), NM_Energy(channel))), 1.4h);
    return NM_ChannelColorFor(channel) * _EmissionColor.rgb * lerp(_EmissionIdle * NM_IdleLift(), _EmissionPeak * 0.45h, x)
        * NM_PitchClassDim(channel);
}

#endif // NM_LIT_EMISSION_INCLUDED
