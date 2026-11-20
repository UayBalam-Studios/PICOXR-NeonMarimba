using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>
    /// NM_Lit's reactive emission and motion in plain C# (Assets/Shaders/NM_LitEmission.hlsl, NM_Common.hlsl, GM-18, GM-15,
    /// GM-28), so EditMode tests can audit what a material shows and how far it moves: the demo's drive x = min(1,
    /// value)^1.4, strength = lerp(idle × the Intensity lift, peak × 0.45, x), safe channels × SafeMaxBoost for large
    /// areas, a small slot's raw channel held up by its energy, the harmony (the strongest pitch class), pitch-class
    /// channels at 45 % outside the highlighted scale; the strikes' damped bounce (NM_StrikeBounce), travelling pulses
    /// (NM_Pulse), the zones (_NM_ZONES), the light pools (NM_PoolLight), NM_Glow's pitch-class lean and its drift (the
    /// crypt's motes and smoke). Keep it in step with the shaders.
    /// </summary>
    public static class ReactiveEmissionModel
    {
        public const float PeakShare = 0.45f;
        public const float OutOfScale = 0.45f;
        public const float DrivePower = 1.4f;
        public const int SurgeChannel = ChannelState.Surge;

        /// <summary>Strike match kinds (NM_StrikeMatches): any, band, pitch class, note, bands up to, none.</summary>
        public const int MatchAny = 0, MatchBand = 1, MatchPitchClass = 2, MatchNote = 3, MatchBandsUpTo = 5, MatchNone = 6;

        /// <summary>Material match kinds resolved per vertex (NM_ResolveMatch): the vertex's TEXCOORD3, or that or any strike.</summary>
        public const int MatchPerVertex = 4, MatchPerVertexOrAny = 7;

        /// <summary>
        /// A material's match with the vertex's TEXCOORD3 (NM_ResolveMatch): per vertex, a MIDI note (y ≥ 1) answers its note,
        /// a pitch-class channel its pitch class, a band channel its band, anything else nothing; PerVertexOrAny answers
        /// every strike for anything else (rms, onset, the harmony).
        /// </summary>
        public static void ResolveMatch(int match, float value, Vector2 channelData, out int kind, out float resolved)
        {
            kind = match;
            resolved = value;
            if (match != MatchPerVertex && match != MatchPerVertexOrAny) return;
            bool orAny = match == MatchPerVertexOrAny;
            if (channelData.y > 0.5f)
            {
                kind = MatchNote;
                resolved = channelData.y;
            }
            else if (channelData.x > 7.5f && channelData.x < 19.5f)
            {
                kind = MatchPitchClass;
                resolved = channelData.x - 8f;
            }
            else if (channelData.x > -0.5f && channelData.x < 5.5f)
            {
                kind = MatchBand;
                resolved = channelData.x;
            }
            else
            {
                kind = orAny ? MatchAny : MatchNone;
                resolved = orAny ? 0f : -1f;
            }
        }

        /// <summary>
        /// NM_Glow's drift (_Drift = speed, height, sway): a mote with UV0 = (phase, speed) stands phase × height above its
        /// base at rest and rises at speed × (0.5 + its speed) m/s, wrapping after height metres.
        /// </summary>
        public static float DriftHeight(float phase, float moteSpeed, float time, float speed, float height) =>
            Mod(phase * height + time * Mathf.Abs(speed) * (0.5f + moteSpeed), height);

        /// <summary>
        /// NM_Glow's drift as it moves a vertex (m, up): its height less its phase's, signed by the speed (a negative speed
        /// falls: the castillo's sparks, which the kit stands below their rest points).
        /// </summary>
        public static float DriftOffset(float phase, float moteSpeed, float time, float speed, float height) =>
            Mathf.Sign(speed) * (DriftHeight(phase, moteSpeed, time, speed, height) - phase * height);

        /// <summary>The drift's fade: in over the first 12 % of the height, out over the last 20 %.</summary>
        public static float DriftFade(float driftHeight, float height) =>
            Mathf.SmoothStep(0f, 1f, driftHeight / (0.12f * height)) * (1f - Mathf.SmoothStep(0f, 1f, (driftHeight - 0.8f * height) / (0.2f * height)));

        /// <summary>The drift's sideways sway (x, z) at a time: ±sway on each axis.</summary>
        public static Vector2 DriftSway(float phase, float time, float sway) =>
            new Vector2(Mathf.Sin(time * 0.6f + phase * 41f), Mathf.Cos(time * 0.45f + phase * 27f)) * sway;

        static float Mod(float x, float m) => x - m * Mathf.Floor(x / m);

        public static float Drive(float value) => Mathf.Pow(Mathf.Clamp01(value), DrivePower);

        /// <summary>
        /// A slot's value: the safe channel × SafeMaxBoost when safeChannel ≥ 0, else the raw channel, held up by its
        /// energy when <paramref name="energy"/> is given (bands, rms and onset have energy; pitch classes don't).
        /// </summary>
        public static float SlotValue(float[] channels, float[] channelsSafe, float safeMaxBoost, int channel, int safeChannel,
            float[] energy = null)
        {
            if (safeChannel >= 0) return safeChannel < channelsSafe.Length ? channelsSafe[safeChannel] * safeMaxBoost : 0f;
            if (channel == ChannelState.Harmony) return Harmony(channels);
            float raw = channel >= 0 && channel < channels.Length ? channels[channel] : 0f;
            float held = energy != null && channel >= 0 && channel < energy.Length ? energy[channel] : 0f;
            return Mathf.Max(raw, held);
        }

        /// <summary>The harmony (NM_Harmony): the strongest pitch class's level.</summary>
        public static float Harmony(float[] channels)
        {
            float level = 0f;
            for (int pc = 0; pc < 12; pc++) level = Mathf.Max(level, channels[ChannelState.PitchClassStart + pc]);
            return level;
        }

        /// <summary>
        /// A light pool's added diffuse light at <paramref name="position"/> (NM_PoolLight, the colour aside): the demo's
        /// drive of its safe channel's value × (1 − d²/range²)² × N·L / (1 + d²).
        /// </summary>
        public static float PoolLight(Vector3 pool, float range, float safeValue, Vector3 position, Vector3 normal)
        {
            Vector3 toLight = pool - position;
            float fall = Mathf.Clamp01(1f - toLight.sqrMagnitude / Mathf.Max(range * range, 1e-4f));
            float nl = Mathf.Clamp01(Vector3.Dot(normal.normalized, toLight.normalized));
            return Drive(safeValue) * fall * fall * nl / (1f + toLight.sqrMagnitude);
        }

        /// <summary>
        /// NM_Glow's PitchLean colour: from <paramref name="rest"/> toward the pitch class's <paramref name="lane"/> colour by
        /// 1.5 × the drive, at 45 % outside the highlighted scale (GM-28).
        /// </summary>
        public static Color PitchLean(Color rest, Color lane, float value, int channel, int scaleMask) =>
            Color.Lerp(rest, lane, Mathf.Clamp01(1.5f * Drive(value))) * PitchClassDim(channel, scaleMask);

        /// <summary>The idle glow's lift while playing (NM_IdleLift): 1 + lift × Intensity.</summary>
        public static float IdleLift(float lift, float intensity) => 1f + lift * intensity;

        /// <summary>
        /// A colour leaning toward the note tint (NM_Tinted): toward the tint's hue at the colour's largest component, by
        /// <paramref name="amount"/> × the swell (<paramref name="tint"/>.w).
        /// </summary>
        public static Color Tinted(Color color, Vector4 tint, float amount)
        {
            float peak = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
            var toward = new Color(tint.x * peak, tint.y * peak, tint.z * peak, color.a);
            return Color.Lerp(color, toward, Mathf.Clamp01(amount * tint.w));
        }

        /// <summary>A tinted slot's lift with the swell (NM_SlotEmission): 1 + lift × its tint weight × the swell.</summary>
        public static float SwellLift(float lift, float weight, float swell) => 1f + lift * weight * swell;

        /// <summary>The temple's fill level (NM_Lit's fill): saturate(perIntensity × Intensity + perSwell × swell).</summary>
        public static float FillLevel(float intensity, float swell, float perIntensity, float perSwell) =>
            Mathf.Clamp01(perIntensity * intensity + perSwell * swell);

        /// <summary>GM-28: a raw pitch-class channel (8–19) lights at 45 % outside the highlighted scale.</summary>
        public static float PitchClassDim(int channel, int scaleMask)
        {
            if (channel < 8 || channel >= 20) return 1f;
            return ((scaleMask >> (channel - 8)) & 1) != 0 ? 1f : OutOfScale;
        }

        /// <summary>One slot's emission strength (the colour aside); <paramref name="idleLift"/> from <see cref="IdleLift"/>.</summary>
        public static float SlotStrength(float idle, float peak, float value, int channel, int safeChannel, int scaleMask,
            float idleLift = 1f)
        {
            float dim = safeChannel < 0 ? PitchClassDim(channel, scaleMask) : 1f;
            return Mathf.Lerp(idle * idleLift, peak * PeakShare, Drive(value)) * dim;
        }

        /// <summary>
        /// The note mode of _NM_VCHANNEL (the note lanterns, GM-20): MIDI <paramref name="midi"/>'s bar in a range whose bar
        /// 0 is <paramref name="lowMidi"/> lights by that bar's glow, lerp(idle, peak, glow), at 45 % outside the highlighted
        /// scale (highlight 0). <paramref name="bar"/> is −1, and the strength 0 (dark), when the note is outside the range.
        /// </summary>
        public static float NoteStrength(int midi, int lowMidi, int barCount, float[] barGlow, float[] barHighlight,
            float idle, float peak, out int bar, float idleLift = 1f)
        {
            bar = midi - lowMidi;
            if (bar < 0 || bar >= barCount || bar >= barGlow.Length)
            {
                bar = -1;
                return 0f;
            }

            float dim = Mathf.Lerp(OutOfScale, 1f, barHighlight[bar]);
            return Mathf.Lerp(idle * idleLift, peak, Mathf.Clamp01(barGlow[bar])) * dim;
        }

        /// <summary>Whether a strike (its <paramref name="note"/>: MIDI, band, strength, loop) answers a match (NM_StrikeMatches).</summary>
        public static bool StrikeMatches(Vector4 note, int kind, float value)
        {
            if (note.x < 0f || kind == MatchNone) return false;
            switch (kind)
            {
                case MatchBand: return Mathf.Abs(note.y - value) < 0.5f;
                case MatchPitchClass: return Mathf.Abs(note.x % 12f - value) < 0.5f;
                case MatchNote: return Mathf.Abs(note.x - value) < 0.5f;
                case MatchBandsUpTo: return note.y <= value + 0.5f;
                default: return true;
            }
        }

        /// <summary>
        /// The damped bounce at <paramref name="time"/> (NM_StrikeBounce): the sum over the strikes that match of strength ×
        /// e^(−age/τ) × sin(2π f age), each delayed by <paramref name="lag"/> and, with <paramref name="wave"/>, by its
        /// ripple's arrival at <paramref name="position"/>; clamped to ±1, so a material's amplitude is its furthest reach.
        /// </summary>
        public static float StrikeBounce(Vector4[] origins, Vector4[] notes, float time, int kind, float value, float hz, float tau,
            float lag, bool wave, Vector3 position, float rippleSpeed)
        {
            float sum = 0f;
            for (int i = 0; i < origins.Length; i++)
            {
                float arrival = lag + (wave ? Vector2.Distance(new Vector2(position.x, position.z), new Vector2(origins[i].x, origins[i].z))
                    / Mathf.Max(rippleSpeed, 0.01f) : 0f);
                float age = time - origins[i].w - arrival;
                if (age < 0f || age > 6f * tau || !StrikeMatches(notes[i], kind, value)) continue;
                sum += notes[i].z * Mathf.Exp(-age / tau) * Mathf.Sin(2f * Mathf.PI * hz * age);
            }

            return Mathf.Clamp(sum, -1f, 1f);
        }

        /// <summary>
        /// The travelling pulses' weight at <paramref name="coord"/> metres along their axis (NM_Pulse, the colour aside):
        /// the sum over the strikes that match of e^(−((coord − speed × age) / length)²) × (1 − age / lifetime) × strength,
        /// at most 1 (overlapping pulses share one pulse's brightness).
        /// </summary>
        public static float Pulse(Vector4[] origins, Vector4[] notes, float time, float coord, int kind, float value, float speed,
            float length, float lifetime)
        {
            float sum = 0f;
            for (int i = 0; i < origins.Length; i++)
            {
                float age = time - origins[i].w;
                if (age < 0f || age > lifetime || !StrikeMatches(notes[i], kind, value)) continue;
                float x = (coord - speed * age) / Mathf.Max(length, 0.01f);
                sum += Mathf.Exp(-x * x) * (1f - age / lifetime) * notes[i].z;
            }

            return Mathf.Min(sum, 1f);
        }
    }
}
