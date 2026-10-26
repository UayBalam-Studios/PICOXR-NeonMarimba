using System;
using TMPro;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>The line icons of UI-11, rendered by ArtSource/Blender/kit/UI/LineIcons.py from the mockups' SVG paths.</summary>
    public enum UiIcon
    {
        Practice,
        Instrument,
        Visuals,
        Sound,
        Comfort,
        ChooseWorld,
        Adjust,
        Options,
        Quit,
        Resume,
        Undo,
        Clear,
        Metronome,
        Check,
        Rec,
        Flash,
        Space,
        Eye,
    }

    /// <summary>
    /// The V2 design language (UI-11, mockup "Selva Lacandona UI kit"): every colour is one of the scene's reactive
    /// channels; type is Chakra Petch and IBM Plex Mono; panels, cards and buttons have chamfered corners and a Presence
    /// hairline. Sizes are canvas units: 1 unit = 1 mockup px (UIConfig.CanvasScale). Views and setup code use these
    /// tokens instead of colour or size literals. Asset: Assets/Config/UITheme.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/UI Theme", fileName = "UITheme")]
    public sealed class UITheme : ScriptableObject
    {
        /// <summary>The chamfer sprites' corner size in pixels; their line is a quarter of it (UiSpriteGenerator).</summary>
        public const float SpriteChamferPixels = 32f;

        /// <summary>The glow sprites' falloff band in pixels (UiSpriteGenerator); it maps to GlowSize units.</summary>
        public const float SpriteGlowPixels = 48f;

        /// <summary>The rounded sprite's corner radius in pixels (UiSpriteGenerator).</summary>
        public const float SpriteRadiusPixels = 128f;

        /// <summary>The design language the asset's values belong to; SetupPhase8 resets older assets to the V2 defaults.</summary>
        public const int CurrentVersion = 2;

        [Serializable]
        public struct IconSprite
        {
            public UiIcon Icon;
            public Sprite Sprite;
        }

        [Tooltip("Setup migration marker (CurrentVersion).")]
        public int Version;

        [Header("Channel colours (UI-11)")]
        public Color Void = new Color32(0x05, 0x07, 0x0C, 0xFF);
        public Color Low = new Color32(0xFF, 0x2E, 0x97, 0xFF);
        public Color Lowmid = new Color32(0xFF, 0x7A, 0x2A, 0xFF);
        public Color Mid = new Color32(0xA6, 0xFF, 0x00, 0xFF);
        public Color Presence = new Color32(0x39, 0xF5, 0xE0, 0xFF);
        public Color Brilliance = new Color32(0x4D, 0x7C, 0xFF, 0xFF);
        public Color Click = new Color32(0xB0, 0x5C, 0xFF, 0xFF);
        [Tooltip("The onset colour: hints, mono labels, the onset meter, warnings.")]
        public Color Amber = new Color32(0xFF, 0xB3, 0x47, 0xFF);

        [Header("Surfaces")]
        [Tooltip("Panel face (92% opacity).")]
        public Color Panel = new Color32(0x07, 0x0D, 0x13, 0xEB);
        [Tooltip("The Options rail behind the tabs.")]
        public Color Rail = new Color32(0x03, 0x09, 0x0C, 0x73);
        [Tooltip("Wells behind previews and meters.")]
        public Color Well = new Color32(0x02, 0x07, 0x09, 0x8C);

        [Header("Text")]
        public Color Ink = new Color32(0xDB, 0xF5, 0xF1, 0xFF);
        [Tooltip("Body copy and unselected options.")]
        public Color Soft = new Color32(0xA9, 0xCB, 0xC6, 0xFF);
        [Tooltip("Hints and descriptions.")]
        public Color Dim = new Color32(0x86, 0xA9, 0xA6, 0xFF);
        [Tooltip("Mono eyebrows and section labels.")]
        public Color Label = new Color32(0x7F, 0xA1, 0x9D, 0xFF);
        [Tooltip("Tags (DEFAULT) and the bar-height label.")]
        public Color Tag = new Color32(0x9B, 0xFF, 0xF2, 0xFF);
        [Tooltip("Slider values.")]
        public Color Value = new Color32(0xFF, 0x8C, 0xC4, 0xFF);
        [Tooltip("Key chips on the Controls panel.")]
        public Color Chip = new Color32(0xBF, 0xE3, 0xDE, 0xFF);
        [Tooltip("Text on a Low (primary) button.")]
        public Color OnLow = new Color32(0x08, 0x18, 0x1C, 0xFF);
        [Tooltip("Text on a selected card.")]
        public Color Selected = Color.white;

        [Header("Preview marimba (Options › Practice)")]
        public Color WoodLit = new Color32(0x7A, 0x46, 0x2D, 0xFF);
        public Color WoodDim = new Color32(0x2A, 0x18, 0x12, 0xFF);
        public Color WoodText = new Color32(0xFF, 0xF3, 0xE6, 0xFF);

        [Header("Opacities of Presence and Low (from the mockups)")]
        [Range(0f, 1f)] public float PanelLineAlpha = 0.22f;
        [Range(0f, 1f)] public float CardFillAlpha = 0.05f;
        [Range(0f, 1f)] public float CardLineAlpha = 0.22f;
        [Range(0f, 1f)] public float ButtonFillAlpha = 0.06f;
        [Range(0f, 1f)] public float ButtonLineAlpha = 0.24f;
        [Range(0f, 1f)] public float GhostLineAlpha = 0.14f;
        [Range(0f, 1f)] public float SelectedFillAlpha = 0.16f;
        [Range(0f, 1f)] public float RailSelectedLineAlpha = 0.6f;
        [Range(0f, 1f)] public float GlowAlpha = 0.3f;
        [Range(0f, 1f)] public float PrimaryGlowAlpha = 0.45f;
        [Range(0f, 1f)] public float HoverRingAlpha = 0.25f;
        [Range(0f, 1f)] public float ToggleOffFillAlpha = 0.08f;
        [Range(0f, 1f)] public float ToggleOffLineAlpha = 0.34f;
        [Range(0f, 1f)] public float ToggleOnFillAlpha = 0.24f;
        [Range(0f, 1f)] public float ChipFillAlpha = 0.10f;
        [Range(0f, 1f)] public float TagFillAlpha = 0.16f;
        [Range(0f, 1f)] public float TrackAlpha = 0.18f;
        [Range(0f, 1f)] public float RuleAlpha = 0.08f;
        [Range(0f, 1f)] public float MeterTrackAlpha = 0.07f;
        [Range(0f, 1f)] public float SubTextAlpha = 0.85f;

        [Header("Shapes (canvas units)")]
        [Tooltip("Panels, cards, rows, chips and toggles: all four corners. Their hairline is a quarter of it.")]
        public float Chamfer = 6f;
        [Tooltip("Primary buttons: the top-left and bottom-right corners (mockup clip-path).")]
        public float ButtonChamfer = 12f;
        [Tooltip("World cards (UI-04): the top-left and bottom-right corners.")]
        public float TileChamfer = 16f;
        [Tooltip("The in-world displays (RESONADOR).")]
        public float DisplayChamfer = 18f;
        [Tooltip("The hover ring outside a button (CSS 0 0 0 4px).")]
        public float HoverRing = 4f;
        [Tooltip("The soft glow around selected cards and primary buttons.")]
        public float GlowSize = 20f;

        [Header("States (UI-11)")]
        public float HoverLift = 2f;
        public float PressedDrop = 1f;
        [Range(0f, 1f)] public float DisabledOpacity = 0.4f;

        [Header("Type (UI-11)")]
        [Tooltip("Chakra Petch 700: titles (uppercase), buttons, card titles.")]
        public TMP_FontAsset TitleFont;
        [Tooltip("Chakra Petch 500: body and labels.")]
        public TMP_FontAsset BodyFont;
        [Tooltip("IBM Plex Mono 500: eyebrows, numbers, hints.")]
        public TMP_FontAsset MonoFont;
        [Tooltip("Letter spacing (TMP units, 1/100 em) of uppercase titles.")]
        public float TitleSpacing = 3.5f;
        [Tooltip("Letter spacing of mono eyebrows and labels.")]
        public float MonoSpacing = 12f;

        [Header("Sprites (UiSpriteGenerator)")]
        [Tooltip("White 9-slice with all four corners chamfered.")]
        public Sprite Chamfer4;
        [Tooltip("The outline of Chamfer4.")]
        public Sprite Chamfer4Line;
        [Tooltip("White 9-slice with the top-left and bottom-right corners chamfered.")]
        public Sprite Chamfer2;
        public Sprite Chamfer2Line;
        [Tooltip("A hollow 9-slice glow around a Chamfer4 shape (6-unit corners at GlowSize 20): clear inside, fading out.")]
        public Sprite Glow;
        [Tooltip("The glow around a Chamfer2 shape (12-unit corners at GlowSize 20): primary buttons.")]
        public Sprite Glow2;
        [Tooltip("White 9-slice rounded rectangle (knobs, slider tracks, dots).")]
        public Sprite Rounded;
        [Tooltip("White ring.")]
        public Sprite Ring;
        [Tooltip("A plain white square (filled meters).")]
        public Sprite White;
        [Tooltip("A thin circle outline: 3 units wide on the 96-unit REC (UI-08), also its hover ring.")]
        public Sprite RoundLine;
        [Tooltip("A hollow round glow for the 96-unit REC at GlowSize 20: clear inside the circle, fading out.")]
        public Sprite GlowRound;

        [Header("Looper console (UI-08, mockup \"Looper console\")")]
        [Tooltip("The label of an empty lane.")]
        public Color LaneEmptyLabel = new Color32(0x6F, 0x64, 0x94, 0xFF);
        [Tooltip("The label of the lane being recorded.")]
        public Color LaneRecLabel = new Color32(0xFF, 0x7A, 0xB8, 0xFF);
        [Tooltip("The Ready / Stopped chip's face (alpha included) and dot.")]
        public Color ChipIdle = new Color(120f / 255f, 200f / 255f, 190f / 255f, 0.12f);
        public Color ChipIdleDot = new Color32(0x9C, 0xC4, 0xBF, 0xFF);
        [Range(0f, 1f)] public float LaneFillAlpha = 0.10f;
        [Range(0f, 1f)] public float LaneLineAlpha = 0.38f;
        [Range(0f, 1f)] public float LaneEmptyLineAlpha = 0.22f;
        [Range(0f, 1f)] public float LaneRecLineAlpha = 0.70f;
        [Range(0f, 1f)] public float LaneRecFillAlpha = 0.28f;
        [Range(0f, 1f)] public float LanesLineAlpha = 0.12f;
        [Range(0f, 1f)] public float ChipArmedAlpha = 0.14f;
        [Range(0f, 1f)] public float ChipRecAlpha = 0.20f;
        [Range(0f, 1f)] public float ChipPlayAlpha = 0.14f;
        [Range(0f, 1f)] public float RecLineAlpha = 0.70f;
        [Range(0f, 1f)] public float RecFillAlpha = 0.08f;
        [Range(0f, 1f)] public float RecArmedFillAlpha = 0.18f;
        [Range(0f, 1f)] public float RecArmedGlowAlpha = 0.45f;
        [Range(0f, 1f)] public float RecHotGlowAlpha = 0.75f;
        [Tooltip("REC at the layer limit.")]
        [Range(0f, 1f)] public float RecFullOpacity = 0.45f;
        [Range(0f, 1f)] public float BeatOnAlpha = 0.30f;
        [Range(0f, 1f)] public float BeatOffAlpha = 0.15f;
        [Range(0f, 1f)] public float DividerAlpha = 0.16f;
        [Range(0f, 1f)] public float HoldFillAlpha = 0.30f;

        [Header("Icons (96 px, white)")]
        public IconSprite[] Icons = Array.Empty<IconSprite>();

        public ButtonMetrics Metrics => new ButtonMetrics(HoverLift, PressedDrop, DisabledOpacity);

        /// <summary>Image.pixelsPerUnitMultiplier giving a chamfer sprite corners of <paramref name="chamfer"/> units.</summary>
        public static float ChamferMultiplier(float chamfer) => SpriteChamferPixels / Mathf.Max(0.01f, chamfer);

        /// <summary>Image.pixelsPerUnitMultiplier giving the glow sprite a falloff of <paramref name="size"/> units.</summary>
        public static float GlowMultiplier(float size) => SpriteGlowPixels / Mathf.Max(0.01f, size);

        /// <summary>Image.pixelsPerUnitMultiplier giving the rounded sprite a corner radius of <paramref name="radius"/> units.</summary>
        public static float RadiusMultiplier(float radius) => SpriteRadiusPixels / Mathf.Max(0.01f, radius);

        /// <summary>The hairline width of a chamfer outline with <paramref name="chamfer"/> corners.</summary>
        public static float LineWidth(float chamfer) => chamfer * 0.25f;

        public Sprite Icon(UiIcon icon)
        {
            foreach (IconSprite entry in Icons)
            {
                if (entry.Icon == icon) return entry.Sprite;
            }

            return null;
        }

        /// <summary>
        /// <paramref name="color"/> with its alpha multiplied by <paramref name="alpha"/>, for drawing over the dark panels.
        /// The project blends in linear space, which makes faint overlays far stronger than the mockups' sRGB blending
        /// (a 6% Presence wash comes out near 25%); in linear space the alpha is chosen so that, over black, the colour's
        /// brightest channel lands where the mockup's blend puts it.
        /// </summary>
        public static Color Fade(Color color, float alpha)
        {
            color.a *= alpha;
            if (color.a >= 1f || color.a <= 0f || QualitySettings.activeColorSpace != ColorSpace.Linear) return color;

            float peak = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
            if (peak > 0f) color.a = Mathf.GammaToLinearSpace(color.a * peak) / Mathf.GammaToLinearSpace(peak);
            return color;
        }

        /// <summary>
        /// The opacity that lets a dark surface (a panel face) hide the world behind it as much as <paramref name="alpha"/>
        /// does in the mockups. In linear-space blending a bright background shows through far more (8% of a neon edge
        /// reads as about 30%); this matches the sRGB result for a mid-bright background.
        /// </summary>
        public static float Veil(float alpha)
        {
            if (alpha >= 1f || alpha <= 0f || QualitySettings.activeColorSpace != ColorSpace.Linear) return alpha;

            const float background = 0.5f;
            return 1f - Mathf.GammaToLinearSpace((1f - alpha) * background) / Mathf.GammaToLinearSpace(background);
        }
    }
}
