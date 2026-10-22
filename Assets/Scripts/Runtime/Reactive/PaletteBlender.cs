using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Reactive
{
    /// <summary>A scenario palette: minor and major colors plus how strongly KeyColor tints them (GM-17, GM-19).</summary>
    [Serializable]
    public struct ScenarioPalette
    {
        public Color MinorSkyTop;
        public Color MinorSkyHorizon;
        public Color MinorGround;
        public Color MinorLine;
        public Color MajorSkyTop;
        public Color MajorSkyHorizon;
        public Color MajorGround;
        public Color MajorLine;
        public float KeyInfluence;
    }

    /// <summary>
    /// Palette blending (GM-17): base = lerp(minor, major, Mood); each output leans toward KeyColor rescaled to the
    /// base's luminance by KeyInfluence × 0.3 (sky top and horizon), × 0.2 (ground) and × 1.0 (line). Colors are in
    /// gamma space, as authored.
    /// </summary>
    public sealed class PaletteBlender
    {
        const float SkyKeyWeight = 0.3f;
        const float GroundKeyWeight = 0.2f;
        const float LineKeyWeight = 1.0f;

        ScenarioPalette _palette;

        public Color SkyTop { get; private set; }
        public Color SkyHorizon { get; private set; }
        public Color Ground { get; private set; }
        public Color Line { get; private set; }

        public void SetPalette(in ScenarioPalette palette) => _palette = palette;

        public void Update(float mood, Color keyColor)
        {
            float influence = _palette.KeyInfluence;
            SkyTop = Blend(_palette.MinorSkyTop, _palette.MajorSkyTop, mood, keyColor, influence * SkyKeyWeight);
            SkyHorizon = Blend(_palette.MinorSkyHorizon, _palette.MajorSkyHorizon, mood, keyColor, influence * SkyKeyWeight);
            Ground = Blend(_palette.MinorGround, _palette.MajorGround, mood, keyColor, influence * GroundKeyWeight);
            Line = Blend(_palette.MinorLine, _palette.MajorLine, mood, keyColor, influence * LineKeyWeight);
        }

        static Color Blend(Color minor, Color major, float mood, Color key, float keyWeight)
        {
            Color baseColor = Color.Lerp(minor, major, mood);
            float keyLuminance = Luminance(key);
            Color matchedKey = keyLuminance > 1e-5f ? key * (Luminance(baseColor) / keyLuminance) : baseColor;
            matchedKey.a = 1f;
            Color result = Color.Lerp(baseColor, matchedKey, keyWeight);
            result.a = 1f;
            return result;
        }

        public static float Luminance(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
    }
}
