using TMPro;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Visual style tokens (UI-11): colors, radii and button offsets in millimeters (1 canvas unit = 1 mm), the font and
    /// the generated sprites. No color or size literals live in views or setup code; placeholders until an art pass.
    /// Asset: Assets/_Project/Config/UITheme.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/UI Theme", fileName = "UITheme")]
    public sealed class UITheme : ScriptableObject
    {
        /// <summary>The rounded sprite's corner radius in pixels (UiSpriteGenerator).</summary>
        public const float SpriteRadiusPixels = 128f;

        /// <summary>
        /// Stacked rounded shapes (a frame under a fill, a base under a face) get corner radii this many mm apart, so their
        /// 9-slice edges never line up: coinciding slice edges leave hairline seams under MSAA.
        /// </summary>
        public const float SliceSeparation = 1f;

        [Header("Colors (UI-11)")]
        public Color PanelFill = new Color32(0x0E, 0x0B, 0x1F, 0xFF);
        public Color PanelFrame = new Color32(0xFF, 0x3E, 0xA5, 0xFF);
        public Color PanelBase = new Color32(0x8A, 0x1B, 0x5A, 0xFF);
        public Color Well = new Color32(0x07, 0x06, 0x0F, 0xFF);
        public Color TextPrimary = new Color32(0xF2, 0xEE, 0xFF, 0xFF);
        public Color TextMuted = new Color32(0xA5, 0x9B, 0xC9, 0xFF);
        public Color TextDim = new Color32(0x62, 0x5A, 0x85, 0xFF);
        public Color Ink = new Color32(0x0B, 0x07, 0x16, 0xFF);
        public Color Accent = new Color32(0x29, 0xE7, 0xFF, 0xFF);
        public Color AccentBase = new Color32(0x12, 0x80, 0x8F, 0xFF);
        public Color Secondary = new Color32(0xE6, 0xE1, 0xF5, 0xFF);
        public Color SecondaryBase = new Color32(0x8F, 0x88, 0xAD, 0xFF);
        public Color Slate = new Color32(0x2E, 0x28, 0x50, 0xFF);
        public Color SlateText = new Color32(0x7A, 0x70, 0xA3, 0xFF);
        public Color Ok = new Color32(0x3D, 0xF5, 0xA1, 0xFF);
        public Color Warn = new Color32(0xFF, 0xC2, 0x3D, 0xFF);
        public Color Rec = new Color32(0xFF, 0x4D, 0x4D, 0xFF);

        [Header("Shapes (mm)")]
        public float PanelRadius = 40f;
        public float ButtonRadius = 24f;
        public float WellRadius = 20f;
        public float PanelFrameWidth = 6f;
        public float PanelBaseOffset = 10f;

        [Header("Button states (mm)")]
        [Tooltip("The hard base sits this far below the face at rest.")]
        public float ButtonBaseOffset = 10f;
        public float HoverRingWidth = 4f;
        public float HoverLift = 2f;
        [Tooltip("Pressed: the face drops until the base shows only this much.")]
        public float PressedBaseOffset = 1f;

        [Header("Assets")]
        public TMP_FontAsset Font;
        [Tooltip("White 9-slice rounded rectangle (UiSpriteGenerator).")]
        public Sprite Rounded;
        [Tooltip("White ring, for radial fills (UiSpriteGenerator).")]
        public Sprite Ring;

        public ButtonMetrics Metrics => new ButtonMetrics(ButtonBaseOffset, HoverLift, PressedBaseOffset);

        /// <summary>Image.pixelsPerUnitMultiplier that gives the rounded sprite a corner radius of <paramref name="radiusMm"/>.</summary>
        public static float RadiusMultiplier(float radiusMm) => SpriteRadiusPixels / Mathf.Max(0.01f, radiusMm);
    }
}
