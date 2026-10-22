using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// UI layout and timing (UI-01 – UI-11): canvas scale, panel sizes (mm) and poses (m), notices, the title card and
    /// typography (mm). Colors and shapes live in UITheme.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/UI Config", fileName = "UIConfig")]
    public sealed class UIConfig : ScriptableObject
    {
        [Header("Canvas (UI-01)")]
        [Tooltip("World-space canvas scale: 1 canvas unit = 1 mm.")]
        public float CanvasScale = 0.001f;
        public float MinButtonSizeMm = 80f;
        [Tooltip("Looper console buttons (UI-08, Phase 7).")]
        public float PokeDepthMm = 10f;

        [Header("Typography (mm, UI-11)")]
        public float TitleFontSize = 60f;
        public float HeaderFontSize = 44f;
        public float BodyFontSize = 34f;
        public float ButtonFontSize = 34f;
        public float LabelFontSize = 28f;
        public float NoticeFontSize = 44f;
        public float TitleCardFontSize = 120f;
        public float ConsoleFontSize = 18f;

        [Header("Safety panel (UI-02)")]
        public Vector2 SafetySize = new Vector2(760f, 520f);
        public float SafetyDistance = 1.4f;
        [Tooltip("Center height relative to eye height (m).")]
        public float SafetyHeight = -0.10f;

        [Header("Calibration panel (UI-03)")]
        public Vector2 CalibrationSize = new Vector2(700f, 420f);
        public float CalibrationDistance = 1.3f;
        public float CalibrationHeight = -0.15f;
        [Tooltip("The ghost plane showing where the bars will go (m).")]
        public Vector2 CalibrationGhostSize = new Vector2(1.6f, 0.5f);
        [Range(0f, 1f)] public float CalibrationGhostAlpha = 0.3f;

        [Header("World select (UI-04)")]
        public Vector2 SelectSize = new Vector2(1000f, 560f);
        [Tooltip("Along the instrument's forward from the head (m).")]
        public float SelectDistance = 1.5f;
        public float SelectHeight = 0.05f;
        public Vector2 TileSize = new Vector2(170f, 220f);

        [Header("Pause menu and Options (UI-05, UI-06)")]
        public Vector2 PauseSize = new Vector2(600f, 700f);
        public float PauseDistance = 1.2f;
        [Tooltip("Center this far below eye height (m).")]
        public float PauseHeightBelowEye = 0.15f;
        public Vector2 OptionsSize = new Vector2(1000f, 720f);

        [Header("Controls (mm, UI-11)")]
        public Vector2 ToggleSize = new Vector2(120f, 64f);

        [Header("Notices (UI-07)")]
        public float NoticeDistance = 1.5f;
        public float NoticeBelowEye = 0.30f;
        public float NoticeSeconds = 1.5f;
        public float NoticeFadeSeconds = 0.2f;
        public Vector2 NoticeSize = new Vector2(560f, 90f);

        [Header("Title card (UI-09)")]
        [Tooltip("Distance ahead of the player (m).")]
        public float TitleCardDistance = 1.8f;
        [Tooltip("Height above eye height (m).")]
        public float TitleCardAboveEye = 0.3f;
        public float TitleCardHoldSeconds = 2.0f;
        public float TitleCardFadeSeconds = 0.3f;
    }
}
